"""Gate 04 coverage for the Python Human Authority Gateway boundary."""

from __future__ import annotations

import copy
import json
import multiprocessing
import sqlite3
from datetime import datetime, timedelta, timezone

import pytest

from acing_iu.authority_contract import InvalidRequest, payload_digest
from acing_iu.authority_gateway import ActorKind, AuthorityGateway, Operation, PolicyDecision, Principal
from acing_iu.authority_storage import AuthorityLedger


NOW = datetime(2026, 1, 1, tzinfo=timezone.utc)
TEST_AUDIT_KEY = b"synthetic-test-only-audit-key-at-least-32-bytes"
AGENT = Principal("agent-secret-marker-47856", ActorKind.AGENT)
HUMAN = Principal("human-secret-marker-47856", ActorKind.HUMAN)
REVOKER = Principal("revoker-secret-marker-47856", ActorKind.HUMAN)
OTHER = Principal("other-agent", ActorKind.AGENT)


class Policy:
    def __init__(self):
        self.version = "policy-v1"
        self.operations = []
        self.execute_check = None

    def authenticate(self, credential):
        return credential if credential in (AGENT, HUMAN, REVOKER, OTHER) else None

    def authorize(self, principal, operation, proposal):
        self.operations.append(operation)
        if operation is Operation.EXECUTE and self.execute_check:
            self.execute_check()
        return PolicyDecision(
            principal in {Operation.APPROVE: {HUMAN}, Operation.REVOKE: {REVOKER}, Operation.EXECUTE: {AGENT}}[operation],
            self.version,
        )


def wire(value):
    return json.dumps(value, ensure_ascii=False).encode("utf-8")


def proposal():
    return {
        "correlationId": "correlation-secret-marker-47856", "subjectId": "subject-secret-marker",
        "agentId": AGENT.id, "action": "write-draft", "resource": "draft-001",
        "target": "draft-store", "materialParameters": {"z": {"title": "payload-secret-marker"}, "a": [1, 2]},
        "scope": {"allowedActions": ["write-draft"], "allowedResources": ["draft-001"],
                  "allowedTargets": ["draft-store"], "maxInvocations": 1},
        "policyVersion": "policy-v1", "deviceContext": {"trust": "HIGH"},
    }


def approval(action, **changes):
    return {
        "grantId": "grant-secret-marker-47856", "correlationId": action["correlationId"],
        "approverId": HUMAN.id, "decision": "APPROVED", "revocationState": "ACTIVE",
        "policyVersion": action["policyVersion"], "scope": copy.deepcopy(action["scope"]),
        "payloadDigest": payload_digest(wire(action)),
        "issuedAt": NOW.isoformat(), "expiresAt": (NOW + timedelta(minutes=1)).isoformat(),
        **changes,
    }


def frozen_now():
    return NOW


class Scenario:
    def __init__(self, tmp_path):
        self.now = NOW
        self.path = tmp_path / "authority.sqlite3"
        self.db = AuthorityLedger(self.path, TEST_AUDIT_KEY, clock=lambda: self.now)
        self.db.initialize()
        self.policy = Policy()
        self.dispatched = []
        self.gateway = AuthorityGateway(self.db, self.policy, self.dispatched.append)
        self.action = proposal()
        self.grant = approval(self.action)

    def approve(self, credential=HUMAN):
        return self.gateway.approve(wire(self.action), wire(self.grant), credential=credential)

    def execute(self, *, action=None, grant=None, key="idempotency-secret-marker", credential=AGENT):
        return self.gateway.execute(wire(self.action if action is None else action),
                                    wire(self.grant if grant is None else grant),
                                    idempotency_key=key, credential=credential)

    def revoke(self, credential=REVOKER):
        return self.gateway.revoke(wire(self.action), wire(self.grant), credential=credential)


@pytest.fixture
def scenario(tmp_path):
    return Scenario(tmp_path)


def _worker(path, action, grant, ready, start, outcomes):
    ledger = AuthorityLedger(path, TEST_AUDIT_KEY, clock=frozen_now)
    called = []
    gateway = AuthorityGateway(ledger, Policy(), called.append)
    ready.put(True)
    if not start.wait(30):
        return
    result = gateway.execute(action, grant, credential=AGENT, idempotency_key="same-retry-key")
    outcomes.put((result.status, result.reason, len(called)))


def test_TC_RPL_01_replay_after_reopen_or_new_retry_key(scenario):
    assert scenario.approve().status == "APPROVED"
    assert scenario.execute().status == "COMPLETED"
    reopened = AuthorityLedger(scenario.path, TEST_AUDIT_KEY, clock=frozen_now)
    scenario.gateway = AuthorityGateway(reopened, Policy(), scenario.dispatched.append)
    assert scenario.execute().reason == "GRANT_ALREADY_CONSUMED"
    assert scenario.execute(key="other-key").reason == "GRANT_ALREADY_CONSUMED"
    assert len(scenario.dispatched) == 1


def test_TC_RPL_02_concurrent_single_use_across_worker_processes(scenario):
    assert scenario.approve().status == "APPROVED"
    context = multiprocessing.get_context("spawn")
    start, ready, outcomes = context.Event(), context.Queue(), context.Queue()
    args = (scenario.path, wire(scenario.action), wire(scenario.grant), ready, start, outcomes)
    workers = [context.Process(target=_worker, args=args) for _ in range(4)]
    started = []
    try:
        for worker in workers:
            worker.start()
            started.append(worker)
        for _ in started:
            assert ready.get(timeout=30)
        start.set()
        results = [outcomes.get(timeout=30) for _ in started]
        for worker in started:
            worker.join(timeout=30)
            assert worker.exitcode == 0
        assert results.count(("COMPLETED", "DISPATCH_CONFIRMED", 1)) == 1
        assert results.count(("DENIED", "GRANT_ALREADY_CONSUMED", 0)) == 3
    finally:
        for worker in started:
            if worker.is_alive():
                worker.kill()
            worker.join(timeout=5)
            worker.close()
        ready.close()
        outcomes.close()


def test_retry_key_is_bound_within_correlation(scenario):
    assert scenario.approve().status == "APPROVED"
    assert scenario.execute().status == "COMPLETED"
    scenario.grant = approval(scenario.action, grantId="independent-second-grant")
    assert scenario.approve().status == "APPROVED"
    assert scenario.execute().reason == "IDEMPOTENCY_CONFLICT"
    assert scenario.execute(key="new-request-key").status == "COMPLETED"


@pytest.mark.parametrize("field", [
    "subjectId", "agentId", "resource", "target", "action", "materialParameters", "scope", "policyVersion",
])
def test_TC_DRF_01_bound_field_mutation_denied(scenario, field):
    assert scenario.approve().status == "APPROVED"
    changed = copy.deepcopy(scenario.action)
    if field == "materialParameters":
        changed[field]["z"]["title"] = "drift"
    elif field == "scope":
        changed[field]["allowedTargets"].append("another-target")
    else:
        changed[field] = "changed"
    assert payload_digest(wire(changed)) != scenario.grant["payloadDigest"]
    assert scenario.execute(action=changed).reason == "PAYLOAD_DIGEST_MISMATCH"
    assert scenario.dispatched == []


def test_TC_DRF_02_object_order_and_device_metadata_are_nonmaterial(scenario):
    assert scenario.approve().status == "APPROVED"
    reordered = dict(reversed(list(scenario.action.items())))
    reordered["materialParameters"] = {"a": [1, 2], "z": {"title": "payload-secret-marker"}}
    reordered["deviceContext"] = {"secret": "device-secret-marker"}
    assert payload_digest(wire(reordered)) == scenario.grant["payloadDigest"]
    assert scenario.execute(action=reordered).status == "COMPLETED"
    assert b"deviceContext" not in scenario.dispatched[0].authorized_payload


def test_TC_DRF_03_scope_and_material_object_key_order_is_nonmaterial(scenario):
    assert scenario.approve().status == "APPROVED"
    reordered = copy.deepcopy(scenario.action)
    reordered["materialParameters"] = dict(reversed(list(reordered["materialParameters"].items())))
    reordered["scope"] = dict(reversed(list(reordered["scope"].items())))
    assert payload_digest(wire(reordered)) == scenario.grant["payloadDigest"]
    assert scenario.execute(action=reordered).status == "COMPLETED"


def test_exact_decimal_profile_preserves_array_order_and_material_numeric_changes(scenario):
    original = wire(scenario.action)
    assert payload_digest(original.replace(b"[1, 2]", b"[1.00, 2e0]")) == payload_digest(original)
    assert payload_digest(original.replace(b"[1, 2]", b"[2, 1]")) != payload_digest(original)
    assert payload_digest(original.replace(b"[1, 2]", b"[1.00000000000000000001, 2]")) != payload_digest(original)


@pytest.mark.parametrize("parameters", [
    b'{"a": 1, "a": 2}', b'{"a": NaN}', b'{"a": 1e999999}', b'{"a": "\\ud800"}',
    b'{"a": ' + b'[' * 30 + b'0' + b']' * 30 + b'}', b'{"a":"' + b' ' * 65537 + b'"}',
], ids=["duplicate-key", "nan", "exponent-limit", "surrogate", "depth-limit", "byte-limit"])
def test_ambiguous_or_excessive_json_denied_before_policy(scenario, parameters):
    valid = dict(scenario.action, materialParameters={})
    message = wire(valid).replace(b'"materialParameters": {}', b'"materialParameters": ' + parameters)
    assert message != wire(valid)
    with pytest.raises(InvalidRequest):
        payload_digest(message)
    result = scenario.gateway.execute(message, wire(scenario.grant), credential=AGENT, idempotency_key="k1")
    assert result.reason == "INVALID_REQUEST"
    assert scenario.policy.operations == []


@pytest.mark.parametrize("part,field,missing", [
    ("action", "subjectId", True), ("action", "extra", False),
    ("grant", "approverId", True), ("grant", "extra", False),
])
def test_closed_envelopes_rejected_before_policy(scenario, part, field, missing):
    obj = getattr(scenario, part)
    if missing:
        del obj[field]
    else:
        obj[field] = "undescribed"
    assert scenario.approve().reason == "INVALID_REQUEST"
    assert scenario.policy.operations == []


def test_closed_scope_requires_single_use(scenario):
    scenario.grant["scope"]["unexpected"] = "extra"
    assert scenario.approve().reason == "INVALID_REQUEST"
    scenario.grant["scope"] = dict(scenario.action["scope"], maxInvocations=True)
    assert scenario.approve().reason == "INVALID_REQUEST"
    scenario.grant["scope"]["maxInvocations"] = 2
    assert scenario.approve().reason == "INVALID_REQUEST"
    assert scenario.policy.operations == []


def test_TC_AUTH_02_correlation_mismatch_is_denied_and_audited(scenario):
    scenario.grant["correlationId"] = "different-correlation"
    assert scenario.approve().reason == "CORRELATION_MISMATCH"
    assert scenario.execute().reason == "CORRELATION_MISMATCH"
    assert scenario.dispatched == []
    assert scenario.policy.operations == []
    events = scenario.db.audit_entries()
    assert len(events) == 2
    assert all(event["correlationId"] and event["grantId"] for event in events)
    assert len({event["correlationId"] for event in events}) == 1
    assert len({event["grantId"] for event in events}) == 1
    assert all(event["outcome"] == "DENIED" for event in events)


def test_non_self_approval_requires_authenticated_human(scenario):
    scenario.grant["approverId"] = AGENT.id
    assert scenario.approve().reason == "SELF_APPROVAL_FORBIDDEN"
    assert scenario.execute().reason == "SELF_APPROVAL_FORBIDDEN"
    assert scenario.policy.operations == []
    scenario.grant["approverId"] = HUMAN.id
    assert scenario.approve(credential=AGENT).reason == "AUTHENTICATION_REQUIRED"
    assert scenario.approve(credential=REVOKER).reason == "APPROVER_MISMATCH"
    assert scenario.execute(credential=OTHER).reason == "AGENT_MISMATCH"
    assert scenario.policy.operations == []


@pytest.mark.parametrize("field", ["action", "resource", "target"])
def test_matching_digest_does_not_authorize_out_of_scope_operation(scenario, field):
    scenario.action[field] = "outside-scope"
    scenario.grant = approval(scenario.action)
    assert scenario.approve().reason == "OUTSIDE_SCOPE"
    assert scenario.execute().reason == "OUTSIDE_SCOPE"


@pytest.mark.parametrize(
    "change,reason",
    [({"decision": "DENIED"}, "APPROVAL_REQUIRED"), ({"decision": "PENDING"}, "APPROVAL_REQUIRED"),
     ({"revocationState": "REVOKED"}, "GRANT_REVOKED"),
     ({"policyVersion": "different"}, "POLICY_VERSION_MISMATCH")],
)
def test_approval_flags_and_version_are_enforced(scenario, change, reason):
    scenario.grant.update(change)
    assert scenario.approve().reason == reason
    assert scenario.execute().reason == reason


def test_stale_policy_is_rechecked_after_claim(scenario):
    assert scenario.approve().status == "APPROVED"

    def change_policy():
        if scenario.policy.operations.count(Operation.EXECUTE) == 2:
            scenario.policy.version = "policy-v2"

    scenario.policy.execute_check = change_policy
    assert scenario.execute().reason == "STALE_POLICY"
    assert scenario.dispatched == []
    scenario.policy.version = "policy-v1"
    assert scenario.execute().reason == "GRANT_ALREADY_CONSUMED"


def test_forged_or_altered_grant_requires_authoritative_registration(scenario):
    assert scenario.execute().reason == "GRANT_NOT_REGISTERED"
    assert scenario.approve().status == "APPROVED"
    changes = {"approverId": "another-human", "expiresAt": (NOW + timedelta(minutes=5)).isoformat()}
    assert scenario.execute(grant=approval(scenario.action, **changes)).reason == "GRANT_NOT_REGISTERED"
    assert scenario.execute().status == "COMPLETED"


def test_TC_EXP_01_issuance_is_inclusive(scenario):
    scenario.now = NOW - timedelta(microseconds=1)
    assert scenario.approve().reason == "GRANT_NOT_YET_VALID"
    scenario.now = NOW
    assert scenario.approve().status == "APPROVED"
    assert scenario.execute().status == "COMPLETED"


@pytest.mark.parametrize("delta", [0, 1])
def test_TC_EXP_02_expiry_is_exclusive(scenario, delta):
    assert scenario.approve().status == "APPROVED"
    scenario.now = NOW + timedelta(minutes=1, microseconds=delta)
    assert scenario.execute().reason == "GRANT_EXPIRED"
    assert scenario.dispatched == []


def test_TC_EXP_03_clock_after_policy_is_checked_before_claim(scenario):
    assert scenario.approve().status == "APPROVED"

    def advance_clock():
        scenario.now = NOW + timedelta(minutes=1)

    scenario.policy.execute_check = advance_clock
    assert scenario.execute().reason == "GRANT_EXPIRED"
    assert scenario.dispatched == []
    assert not any(event["outcome"] == "CLAIMED" for event in scenario.db.audit_entries())


def test_TC_REV_01_revoke_approved_grant_with_current_authority(scenario):
    assert scenario.approve().status == "APPROVED"
    assert scenario.revoke(credential=HUMAN).reason == "POLICY_DENIED"
    scenario.policy.version = "policy-v2"
    revoked = scenario.revoke()
    assert revoked.accepted
    assert revoked.prior_lifecycle == "APPROVED"
    scenario.policy.version = "policy-v1"
    assert scenario.execute().reason == "GRANT_REVOKED"
    assert scenario.revoke().reason == "ALREADY_REVOKED"
    assert scenario.dispatched == []


def test_TC_REV_02_revoked_between_claim_and_dispatch(scenario):
    assert scenario.approve().status == "APPROVED"
    seen = []

    def revoke_after_claim():
        if scenario.policy.operations.count(Operation.EXECUTE) == 2:
            seen.append(scenario.revoke())

    scenario.policy.execute_check = revoke_after_claim
    assert scenario.execute().reason == "GRANT_REVOKED"
    assert seen[0].prior_lifecycle == "EXECUTING"
    assert scenario.dispatched == []


def test_TC_REV_03_checkpoint_observes_committed_revocation_when_wakeup_fails(scenario):
    assert scenario.approve().status == "APPROVED"
    observed = []

    def broken_signal(execution_id):
        raise RuntimeError("hook-secret-marker")

    revoker = AuthorityGateway(AuthorityLedger(scenario.path, TEST_AUDIT_KEY, clock=frozen_now),
                               Policy(), scenario.dispatched.append, cancel=broken_signal)

    def downstream(dispatch):
        dispatch.checkpoint()
        observed.append(revoker.revoke(wire(scenario.action), wire(scenario.grant), credential=REVOKER))
        dispatch.checkpoint()
        scenario.dispatched.append(dispatch)

    scenario.gateway = AuthorityGateway(scenario.db, scenario.policy, downstream)
    assert scenario.execute().status == "REVOKED"
    assert observed[0].prior_lifecycle == "EXECUTING"
    assert observed[0].notification == "FAILED"
    assert observed[0].irreversible_reversal_promised is False
    assert scenario.dispatched == []
    assert "hook-secret-marker" not in json.dumps(scenario.db.audit_entries())


@pytest.mark.parametrize("fail", [False, True])
def test_TC_REV_04_terminal_outcome_retained_and_no_reversal_promised(scenario, fail):
    assert scenario.approve().status == "APPROVED"

    def downstream(dispatch):
        if fail:
            raise RuntimeError("provider-payload-secret-marker")

    scenario.gateway = AuthorityGateway(scenario.db, scenario.policy, downstream)
    result = scenario.execute()
    assert result.status == ("OUTCOME_UNKNOWN" if fail else "COMPLETED")
    revoked = scenario.revoke()
    assert revoked.prior_lifecycle == ("FAILED" if fail else "COMPLETED")
    assert not revoked.irreversible_reversal_promised
    events = scenario.db.audit_entries()
    assert len({event["correlationId"] for event in events}) == 1
    assert len({event["grantId"] for event in events}) == 1
    assert len({event["actor"] for event in events}) == 3
    assert events[-1]["irreversibleReversalPromised"] == 0
    assert all(event["timestamp"].endswith("+00:00") for event in events)
    assert "secret-marker" not in json.dumps(events)


def test_audit_failure_rolls_back_claim_before_dispatch(scenario):
    assert scenario.approve().status == "APPROVED"
    with sqlite3.connect(scenario.path) as db:
        db.execute("DROP TABLE authority_audit")
    assert scenario.execute().reason == "AUTHORITY_UNAVAILABLE"
    assert scenario.dispatched == []
    with sqlite3.connect(scenario.path) as db:
        assert db.execute("SELECT use_count FROM approval_grants").fetchone()[0] == 0


def test_missing_or_corrupt_ledger_denies_without_dispatch(scenario):
    assert scenario.approve().status == "APPROVED"
    scenario.path.unlink()
    assert scenario.execute().reason == "AUTHORITY_UNAVAILABLE"
    scenario.path.write_bytes(b"synthetic corrupt ledger")
    assert scenario.execute().reason == "AUTHORITY_UNAVAILABLE"
    assert scenario.dispatched == []


def test_replaced_audit_key_denies(scenario):
    assert scenario.approve().status == "APPROVED"
    wrong_ledger = AuthorityLedger(scenario.path, bytes(32), clock=frozen_now)
    scenario.gateway = AuthorityGateway(wrong_ledger, scenario.policy, scenario.dispatched.append)
    assert scenario.execute().reason == "AUTHORITY_UNAVAILABLE"
    assert scenario.dispatched == []


def test_invalid_timestamp_encoding_and_malformed_offsets(scenario):
    scenario.grant["expiresAt"] = "2026-01-01T01:00:00-00:99"
    assert scenario.approve().reason == "INVALID_REQUEST"
    malformed_action = dict(scenario.action, scope=None)
    malformed_payload = wire(malformed_action)
    with pytest.raises(InvalidRequest):
        payload_digest(malformed_payload)
