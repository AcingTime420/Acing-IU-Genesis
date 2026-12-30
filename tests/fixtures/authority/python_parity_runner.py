"""Execute the shared authority golden fixtures against the real Python Gateway."""

from __future__ import annotations

import argparse
import copy
import json
import re
import sqlite3
import tempfile
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

from acing_iu.authority_contract import InvalidRequest, parse_grant, payload_digest
from acing_iu.authority_gateway import (
    ActorKind,
    AuthorityGateway,
    Operation,
    PolicyDecision,
    Principal,
)
from acing_iu.authority_storage import AuthorityLedger


REPOSITORY_ROOT = Path(__file__).resolve().parents[3]
FIXTURE_PATH = Path(__file__).with_name("golden-authority-fixtures.json")
AUDIT_KEY = b"golden-fixture-test-only-audit-key-32-bytes-minimum"
HUMAN_ID = "human-approver-01"
AGENT_ID = "agent-ops-01"


def _wire(value: Any) -> bytes:
    return json.dumps(value, ensure_ascii=False, separators=(",", ":")).encode("utf-8")


def _instant(value: str) -> datetime:
    return datetime.fromisoformat(value.replace("Z", "+00:00")).astimezone(timezone.utc)


def _load_fixtures() -> dict[str, Any]:
    document = json.loads(FIXTURE_PATH.read_text(encoding="utf-8"))
    if document.get("schemaVersion") != "1.0.0":
        raise ValueError("unsupported golden fixture schemaVersion")
    return document


def _proposal_for(fixture: dict[str, Any]) -> dict[str, Any]:
    test_id = fixture["testId"]
    if test_id == "TC-DRF-02":
        return copy.deepcopy(fixture["mutatedProposal"])
    proposal = copy.deepcopy(_load_fixtures()["fixtures"][0]["proposalA"])
    if test_id != "TC-DRF-01":
        proposal["correlationId"] = "corr-" + test_id.lower()
    return proposal


def _grant_for(
    raw_grant: dict[str, Any],
    proposal: dict[str, Any],
    baseline_digest: str,
) -> dict[str, Any]:
    """Adapt the fixture shorthand into the closed Python v1 wire grant.

    The fixture deliberately keeps correlationId, policyVersion and scope on the
    proposal side. This adapter binds those values from the exact proposal under
    test. Top-level agentId/maxInvocations/invocationCount are consistency checks,
    not authority-bearing grant fields. Revocation metadata is validated here;
    the signed wire grant carries revocationState only.
    """
    if raw_grant.get("agentId") != proposal["agentId"]:
        raise ValueError("fixture grant agentId differs from its proposal")
    if raw_grant.get("maxInvocations") != proposal["scope"]["maxInvocations"]:
        raise ValueError("fixture maxInvocations differs from proposal scope")
    if raw_grant.get("invocationCount") != 0:
        raise ValueError("golden fixture must begin with invocationCount zero")

    if raw_grant.get("revocationState") == "REVOKED":
        if "revokedAt" not in raw_grant or "revokedBy" not in raw_grant:
            raise ValueError("revoked fixture must include revokedAt and revokedBy")
        _instant(raw_grant["revokedAt"])
        if not isinstance(raw_grant["revokedBy"], str) or not raw_grant["revokedBy"]:
            raise ValueError("revokedBy must be a non-empty identifier")
    elif "revokedAt" in raw_grant or "revokedBy" in raw_grant:
        raise ValueError("active fixture cannot carry revocation metadata")

    digest_value = raw_grant.get("payloadDigest")
    if digest_value != "expected_canonical_sha256_for_proposalA":
        raise ValueError("unexpected fixture digest token")
    return {
        "grantId": raw_grant["grantId"],
        "correlationId": proposal["correlationId"],
        "approverId": raw_grant["approverId"],
        "payloadDigest": baseline_digest,
        "policyVersion": proposal["policyVersion"],
        "scope": copy.deepcopy(proposal["scope"]),
        "decision": raw_grant["decision"],
        "revocationState": raw_grant["revocationState"],
        "issuedAt": raw_grant["issuedAt"],
        "expiresAt": raw_grant["expiresAt"],
    }


class _FixturePolicy:
    def __init__(self) -> None:
        self.operations: list[Operation] = []

    def authenticate(self, credential: object) -> Principal | None:
        if credential in (self.human, self.agent):
            return credential
        return None

    @property
    def human(self) -> Principal:
        return Principal(HUMAN_ID, ActorKind.HUMAN)

    @property
    def agent(self) -> Principal:
        return Principal(AGENT_ID, ActorKind.AGENT)

    def authorize(
        self,
        principal: Principal,
        operation: Operation,
        action: Any,
    ) -> PolicyDecision:
        self.operations.append(operation)
        expected = {
            Operation.APPROVE: self.human,
            Operation.EXECUTE: self.agent,
            Operation.REVOKE: self.human,
        }[operation]
        return PolicyDecision(principal == expected, action.policy_version)


def _audit_trace(
    test_id: str,
    proposal: dict[str, Any],
    grant: dict[str, Any],
    ledger: AuthorityLedger,
) -> dict[str, Any]:
    events = ledger.audit_entries()
    if not events:
        raise AssertionError(f"{test_id}: expected a correlated audit event")
    event = events[-1]
    correlation_ref = event.get("correlationId")
    grant_ref = event.get("grantId")
    if not correlation_ref or not grant_ref:
        raise AssertionError(f"{test_id}: audit correlation references are missing")
    serialized = json.dumps(events, sort_keys=True)
    raw_values = (
        proposal["correlationId"],
        grant["grantId"],
        proposal["agentId"],
        grant["approverId"],
    )
    if any(value in serialized for value in raw_values):
        raise AssertionError(f"{test_id}: raw identifiers leaked into audit evidence")
    return {
        "testId": test_id,
        "correlationIdRef": correlation_ref,
        "grantIdRef": grant_ref,
        "outcome": event["outcome"],
        "reasonCode": event["detail"],
        "rawIdentifiersRedacted": True,
    }


def run_python_golden_suite() -> dict[str, Any]:
    document = _load_fixtures()
    fixtures = {item["testId"]: item for item in document["fixtures"]}
    digest_fixture = fixtures["TC-DRF-01"]
    proposal_a = copy.deepcopy(digest_fixture["proposalA"])
    proposal_b = copy.deepcopy(digest_fixture["proposalBKeyReordered"])

    # Exercise both metadata names from the canonicalization specification.
    proposal_a["clientHints"] = {"locale": "en-US", "source": "test"}
    proposal_b["clientHints"] = {"locale": "fr-FR", "source": "test"}
    digest_a = payload_digest(_wire(proposal_a))
    digest_b = payload_digest(_wire(proposal_b))
    if digest_a != digest_b:
        raise AssertionError("TC-DRF-01: Python digest differs for reordered keys/metadata")

    results: dict[str, Any] = {
        "TC-DRF-01": {
            "decision": "ALLOW_GRANT_EVALUATION",
            "digestsMatch": digest_a == digest_b,
            "payloadDigest": digest_a,
            "failClosed": False,
            "audit": None,
        }
    }

    with tempfile.TemporaryDirectory(prefix="genesis-authority-fixtures-") as temp_root:
        for test_id in ("TC-DRF-02", "TC-AUTH-01", "TC-EXP-01", "TC-RPL-01", "TC-REV-01"):
            fixture = fixtures[test_id]
            proposal = _proposal_for(fixture)
            raw_grant = fixture.get("grant") or fixture.get("grantBeforeFirstClaim")
            grant = _grant_for(raw_grant, proposal, digest_a)
            reference_now = _instant(fixture["referenceNow"])
            database = Path(temp_root) / f"{test_id}.sqlite3"
            ledger = AuthorityLedger(database, AUDIT_KEY, clock=lambda now=reference_now: now)
            ledger.initialize()
            policy = _FixturePolicy()
            dispatched: list[Any] = []
            gateway = AuthorityGateway(ledger, policy, dispatched.append)
            audit_trace: dict[str, Any]

            if test_id == "TC-RPL-01":
                approval_outcome = gateway.approve(
                    _wire(proposal), _wire(grant), credential=policy.human
                )
                if approval_outcome.status != "APPROVED":
                    raise AssertionError(f"{test_id}: grant registration failed: {approval_outcome}")

                first_outcome = gateway.execute(
                    _wire(proposal),
                    _wire(grant),
                    idempotency_key="golden-replay-key",
                    credential=policy.agent,
                )
                first_dispatch_count = len(dispatched)
                second_outcome = gateway.execute(
                    _wire(proposal),
                    _wire(grant),
                    idempotency_key="golden-replay-key",
                    credential=policy.agent,
                )
                binding = ledger.binding(parse_grant(_wire(grant)))
                connection = sqlite3.connect(database)
                try:
                    invocation_count = connection.execute(
                        "SELECT use_count FROM approval_grants WHERE grant_ref = ?",
                        (binding.grant,),
                    ).fetchone()[0]
                finally:
                    connection.close()

                if first_outcome.status != "COMPLETED" or first_dispatch_count != 1:
                    raise AssertionError(f"{test_id}: first gateway execution did not dispatch exactly once")
                if second_outcome.status != "DENIED" or second_outcome.reason != "GRANT_ALREADY_CONSUMED":
                    raise AssertionError(f"{test_id}: gateway replay was not denied: {second_outcome}")
                if len(dispatched) != 1:
                    raise AssertionError(f"{test_id}: replay caused an additional dispatch")
                if invocation_count != fixture["expected"]["firstAttemptInvocationCount"]:
                    raise AssertionError(f"{test_id}: invocation count mismatch")

                audit_trace = _audit_trace(test_id, proposal, grant, ledger)
                results[test_id] = {
                    "firstAttemptDecision": "APPROVED_FOR_EXECUTION",
                    "firstAttemptInvocationCount": invocation_count,
                    "secondAttemptDecision": "DENIED",
                    "secondAttemptReasonCode": second_outcome.reason,
                    "dispatchCount": len(dispatched),
                    "failClosed": True,
                    "audit": audit_trace,
                }
                continue

            outcome = gateway.approve(
                _wire(proposal), _wire(grant), credential=policy.human
            )
            if outcome.status != "DENIED":
                raise AssertionError(f"{test_id}: expected denial, received {outcome}")
            if dispatched:
                raise AssertionError(f"{test_id}: denied fixture caused execution side effects")
            audit_trace = _audit_trace(test_id, proposal, grant, ledger)
            results[test_id] = {
                "decision": "DENIED",
                "reasonCode": outcome.reason,
                "failClosed": True,
                "dispatchCount": len(dispatched),
                "audit": audit_trace,
            }

    expected_reasons = {
        "TC-DRF-02": "PAYLOAD_DIGEST_MISMATCH",
        "TC-AUTH-01": "SELF_APPROVAL_FORBIDDEN",
        "TC-EXP-01": "GRANT_EXPIRED",
        "TC-REV-01": "GRANT_REVOKED",
    }
    for test_id, expected_reason in expected_reasons.items():
        if results[test_id]["reasonCode"] != expected_reason:
            raise AssertionError(
                f"{test_id}: expected {expected_reason}, got {results[test_id]['reasonCode']}"
            )
    if results["TC-RPL-01"]["secondAttemptReasonCode"] != "GRANT_ALREADY_CONSUMED":
        raise AssertionError("TC-RPL-01: replay reason code mismatch")

    return {
        "schemaVersion": "1.0.0",
        "runtime": "python",
        "payloadDigest": digest_a,
        "proposalBPayloadDigest": digest_b,
        "results": results,
    }


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    report = run_python_golden_suite()
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2, sort_keys=True) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2, sort_keys=True))
    print(f"PYTHON_PARITY_REPORT={args.output}")


if __name__ == "__main__":
    main()
