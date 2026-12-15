"""Enforce a registered human approval before calling a trusted action adapter."""

from __future__ import annotations

import hashlib
import hmac
from collections.abc import Callable
from dataclasses import dataclass, field, replace
from enum import Enum
from typing import Protocol

from .authority_contract import Approval, BoundAction, InvalidRequest, identifier, parse_grant, parse_proposal
from .authority_storage import AuthorityLedger, GrantBinding, RevokeResult, timestamp


class ActorKind(Enum):
    HUMAN = "HUMAN"
    AGENT = "AGENT"


class Operation(Enum):
    APPROVE = "APPROVE"
    EXECUTE = "EXECUTE"
    REVOKE = "REVOKE"


@dataclass(frozen=True)
class Principal:
    id: str
    kind: ActorKind


@dataclass(frozen=True)
class PolicyDecision:
    allowed: bool
    version: str


class AuthorityProvider(Protocol):
    """Authenticate the supplied credential and authorize using trusted policy."""

    def authenticate(self, credential: object) -> Principal | None:
        ...

    def authorize(self, principal: Principal, operation: Operation, action: BoundAction) -> PolicyDecision:
        ...


@dataclass(frozen=True)
class Outcome:
    status: str
    reason: str


@dataclass(frozen=True)
class Dispatch:
    authorized_payload: bytes = field(repr=False)
    execution_id: str
    checkpoint: Callable[[], None] = field(repr=False)


class ExecutionStopped(RuntimeError):
    """A trusted adapter must stop when a gateway checkpoint raises."""


class _Denied(ValueError):
    pass


def _match(proposal: BoundAction, approval: Approval) -> None:
    if approval.approver_id == proposal.agent_id:
        raise _Denied("SELF_APPROVAL")
    if proposal.correlation_id != approval.correlation_id:
        raise _Denied("CORRELATION_MISMATCH")
    if not hmac.compare_digest(proposal.payload_digest, approval.payload_digest):
        raise _Denied("PAYLOAD_MISMATCH")
    if approval.policy_version != proposal.policy_version:
        raise _Denied("POLICY_VERSION_MISMATCH")
    scope = approval.scope
    if (
        scope != proposal.scope or proposal.action not in scope.actions
        or proposal.resource not in scope.resources or proposal.target not in scope.targets
    ):
        raise _Denied("OUTSIDE_SCOPE")
    if approval.decision != "APPROVED":
        raise _Denied("APPROVAL_REQUIRED")
    if approval.revocation_state != "ACTIVE":
        raise _Denied("GRANT_REVOKED")


class AuthorityGateway:
    """The composition root supplies identity, policy, storage and the only executor."""

    def __init__(
        self,
        ledger: AuthorityLedger,
        authority: AuthorityProvider,
        executor: Callable[[Dispatch], None],
        *,
        cancel: Callable[[str], None] | None = None,
    ):
        self._ledger = ledger
        self._authority = authority
        self._executor = executor
        self._cancel = cancel

    def _principal(self, credential: object, kind: ActorKind) -> Principal:
        principal = self._authority.authenticate(credential)
        if type(principal) is not Principal or principal.kind is not kind:
            raise _Denied("AUTHENTICATION_REQUIRED")
        identifier(principal.id)
        return principal

    def _policy(self, principal: Principal, operation: Operation, proposal: BoundAction) -> None:
        decision = self._authority.authorize(principal, operation, proposal)
        if type(decision) is not PolicyDecision or decision.allowed is not True:
            raise _Denied("POLICY_DENIED")
        version = identifier(decision.version)
        if operation is not Operation.REVOKE and version != proposal.policy_version:
            raise _Denied("STALE_POLICY")

    def _window(self, binding: GrantBinding) -> None:
        if not binding.issued_at <= timestamp(self._ledger.now()) < binding.expires_at:
            raise _Denied("OUTSIDE_WINDOW")

    def _deny(self, binding: GrantBinding | None, actor: str | None, reason: str) -> Outcome:
        try:
            self._ledger.deny(binding, actor, reason)
        except Exception:
            # Reporting failures must never enable dispatch or expose backend details.
            return Outcome("DENIED", "AUTHORITY_UNAVAILABLE")
        return Outcome("DENIED", reason)

    def approve(self, proposal_json: bytes, grant_json: bytes, *, credential: object) -> Outcome:
        binding = None
        actor = None
        try:
            approval = parse_grant(grant_json)
            binding = self._ledger.binding(approval)
            proposal = parse_proposal(proposal_json)
            _match(proposal, approval)
            principal = self._principal(credential, ActorKind.HUMAN)
            actor = principal.id
            if actor != approval.approver_id:
                raise _Denied("APPROVER_MISMATCH")
            self._window(binding)
            self._policy(principal, Operation.APPROVE, proposal)
            reason = self._ledger.approve(binding, actor)
            return Outcome("APPROVED" if reason == "APPROVED" else "DENIED", reason)
        except InvalidRequest:
            return self._deny(binding, actor, "INVALID_REQUEST")
        except _Denied as exc:
            return self._deny(binding, actor, str(exc))
        except Exception:
            return self._deny(binding, actor, "AUTHORITY_UNAVAILABLE")

    def execute(
        self, proposal_json: bytes, grant_json: bytes, *, idempotency_key: str, credential: object,
    ) -> Outcome:
        binding = None
        actor = None
        try:
            approval = parse_grant(grant_json)
            binding = self._ledger.binding(approval)
            proposal = parse_proposal(proposal_json)
            idempotency_key = identifier(idempotency_key)
            _match(proposal, approval)
            principal = self._principal(credential, ActorKind.AGENT)
            actor = principal.id
            if actor != proposal.agent_id:
                raise _Denied("AGENT_MISMATCH")
            self._window(binding)
            self._policy(principal, Operation.EXECUTE, proposal)
            reason, token = self._ledger.claim(binding, actor, idempotency_key)
            if token is None:
                return Outcome("DENIED", reason)
        except InvalidRequest:
            return self._deny(binding, actor, "INVALID_REQUEST")
        except _Denied as exc:
            return self._deny(binding, actor, str(exc))
        except Exception:
            return self._deny(binding, actor, "AUTHORITY_UNAVAILABLE")

        def checkpoint() -> None:
            try:
                if not hmac.compare_digest(
                    hashlib.sha256(proposal.canonical_payload).hexdigest(), approval.payload_digest,
                ):
                    raise _Denied("PAYLOAD_MISMATCH")
                current = self._principal(credential, ActorKind.AGENT)
                if current != principal:
                    raise _Denied("AGENT_MISMATCH")
                self._policy(current, Operation.EXECUTE, proposal)
                denied = self._ledger.checkpoint(binding, token)
                if denied:
                    raise _Denied(denied)
            except _Denied as exc:
                raise ExecutionStopped(str(exc)) from None
            except Exception:
                raise ExecutionStopped("AUTHORITY_UNAVAILABLE") from None

        def finish(lifecycle: str, status: str, reason: str, *, dispatched: bool) -> Outcome:
            try:
                self._ledger.finish(binding, actor, token, lifecycle, status, reason)
            except Exception:
                return Outcome("OUTCOME_UNKNOWN" if dispatched else "DENIED", "AUTHORITY_UNAVAILABLE")
            return Outcome(status, reason)

        dispatch = Dispatch(proposal.canonical_payload, binding.grant, checkpoint)
        try:
            checkpoint()
        except ExecutionStopped as exc:
            reason = str(exc)
            lifecycle = "REVOKED" if reason == "GRANT_REVOKED" else "FAILED"
            return finish(lifecycle, "DENIED", reason, dispatched=False)

        try:
            self._executor(dispatch)
        except ExecutionStopped as exc:
            # Classify cancellation from the ledger, including when an adapter raises independently.
            try:
                cancelled = self._ledger.checkpoint(binding, token) == "GRANT_REVOKED"
            except Exception:
                cancelled = False
            if cancelled:
                return finish("REVOKED", "REVOKED", "DOWNSTREAM_STOPPED", dispatched=True)
            safe_reason = str(exc) if str(exc) in {
                "AUTHORITY_UNAVAILABLE", "PAYLOAD_MISMATCH", "AGENT_MISMATCH",
                "AUTHENTICATION_REQUIRED", "POLICY_DENIED", "STALE_POLICY", "OUTSIDE_WINDOW",
                "EXECUTION_INACTIVE",
            } else "DOWNSTREAM_ERROR"
            return finish("FAILED", "OUTCOME_UNKNOWN", safe_reason, dispatched=True)
        except Exception:
            return finish("FAILED", "OUTCOME_UNKNOWN", "DOWNSTREAM_ERROR", dispatched=True)
        return finish("COMPLETED", "COMPLETED", "DISPATCH_CONFIRMED", dispatched=True)

    def revoke(self, proposal_json: bytes, grant_json: bytes, *, credential: object) -> RevokeResult:
        binding = None
        actor = None
        try:
            approval = parse_grant(grant_json)
            binding = self._ledger.binding(approval)
            proposal = parse_proposal(proposal_json)
            _match(proposal, approval)
            principal = self._principal(credential, ActorKind.HUMAN)
            actor = principal.id
            self._policy(principal, Operation.REVOKE, proposal)
            result = self._ledger.revoke(binding, actor)
        except InvalidRequest:
            return RevokeResult(False, self._deny(binding, actor, "INVALID_REQUEST").reason)
        except _Denied as exc:
            return RevokeResult(False, self._deny(binding, actor, str(exc)).reason)
        except Exception:
            return RevokeResult(False, self._deny(binding, actor, "AUTHORITY_UNAVAILABLE").reason)
        if result.reason == "GRANT_REVOKED" and result.prior_lifecycle == "EXECUTING" and self._cancel:
            try:
                self._cancel(binding.grant)
            except Exception:
                return replace(result, notification="FAILED")
            return replace(result, notification="DELIVERED")
        return result
