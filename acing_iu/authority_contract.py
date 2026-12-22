"""Closed wire contracts and the version 1 Genesis authority digest profile."""

from __future__ import annotations

import hashlib
import json
import re
from dataclasses import dataclass, field
from datetime import datetime, timezone
from decimal import Decimal
from typing import Any


class InvalidRequest(ValueError):
    """The request is ambiguous, malformed, or outside the supported profile."""


_IDENTIFIER = re.compile(r"[A-Za-z0-9][A-Za-z0-9._:@/\-]{0,127}\Z")
_TIMESTAMP = re.compile(r"\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d{1,6})?(?:Z|[+-]\d\d:\d\d)\Z", re.ASCII)
_DIGEST = re.compile(r"[a-f0-9]{64}\Z")
_BOUND_FIELDS = (
    "subjectId", "agentId", "resource", "target", "action",
    "materialParameters", "scope", "policyVersion",
)
_PROPOSAL = {*_BOUND_FIELDS, "correlationId"}
_SCOPE = {"allowedActions", "allowedResources", "allowedTargets", "maxInvocations"}
_GRANT = {
    "grantId", "correlationId", "approverId", "payloadDigest", "policyVersion", "scope",
    "decision", "revocationState", "issuedAt", "expiresAt",
}
_MAX_BYTES = 65536
_MAX_DEPTH = 24
_MAX_NODES = 8192


@dataclass(frozen=True)
class Scope:
    actions: tuple[str, ...]
    resources: tuple[str, ...]
    targets: tuple[str, ...]


@dataclass(frozen=True)
class BoundAction:
    subject_id: str
    agent_id: str
    resource: str
    target: str
    action: str
    policy_version: str
    scope: Scope
    correlation_id: str
    payload_digest: str
    canonical_payload: bytes = field(repr=False)


@dataclass(frozen=True)
class Approval:
    grant_id: str
    correlation_id: str
    approver_id: str
    payload_digest: str
    policy_version: str
    scope: Scope
    decision: str
    revocation_state: str
    issued_at: datetime
    expires_at: datetime
    canonical_grant: bytes = field(repr=False)


def identifier(value: Any) -> str:
    if type(value) is not str or _IDENTIFIER.fullmatch(value) is None:
        raise InvalidRequest("invalid identifier")
    return value


def _object(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
    obj = dict(pairs)
    if len(obj) != len(pairs):
        raise InvalidRequest("duplicate JSON member")
    return obj


def _number(token: str) -> Decimal:
    if len(token) > 136:
        raise InvalidRequest("numeric value exceeds the digest profile")
    value = Decimal(token)
    if not value.is_finite() or not -128 <= value.as_tuple().exponent <= 128:
        raise InvalidRequest("numeric value exceeds the digest profile")
    return value


def _validate_tree(value: Any, depth: int, budget: list[int]) -> None:
    budget[0] -= 1
    if depth > _MAX_DEPTH or budget[0] < 0:
        raise InvalidRequest("JSON exceeds the structural limits")
    if isinstance(value, dict):
        for key, child in value.items():
            key.encode("utf-8", "strict")
            _validate_tree(child, depth + 1, budget)
    elif isinstance(value, list):
        for child in value:
            _validate_tree(child, depth + 1, budget)
    elif isinstance(value, str):
        value.encode("utf-8", "strict")


def _decode(raw: bytes) -> dict[str, Any]:
    if type(raw) is not bytes or len(raw) > _MAX_BYTES:
        raise InvalidRequest("expected a bounded UTF-8 JSON document")
    try:
        value = json.loads(
            raw.decode("utf-8"), object_pairs_hook=_object,
            parse_float=_number, parse_int=_number, parse_constant=_number,
        )
        if type(value) is not dict:
            raise InvalidRequest("expected a JSON object")
        _validate_tree(value, 0, [_MAX_NODES])
        return value
    except (ArithmeticError, UnicodeError, RecursionError, json.JSONDecodeError) as exc:
        raise InvalidRequest("invalid JSON document") from exc


def _emit(value: Any) -> str:
    if isinstance(value, dict):
        return "{" + ",".join(_emit(key) + ":" + _emit(value[key]) for key in sorted(value)) + "}"
    if isinstance(value, list):
        return "[" + ",".join(map(_emit, value)) + "]"
    if isinstance(value, Decimal):
        if value.is_zero():
            return "0"
        decimal = format(value, "f")
        return decimal.rstrip("0").rstrip(".") if "." in decimal else decimal
    return json.dumps(value, ensure_ascii=False, separators=(",", ":"), allow_nan=False)


def _canonical(value: dict[str, Any]) -> bytes:
    buffer = _emit(value).encode("utf-8")
    if len(buffer) > _MAX_BYTES:
        raise InvalidRequest("canonical JSON exceeds the byte limit")
    return buffer


def _closed(value: Any, required: set[str], optional: frozenset[str] = frozenset()) -> None:
    if type(value) is not dict or not required <= value.keys() <= required | optional:
        raise InvalidRequest("missing or undeclared JSON member")


def _scope(value: Any) -> Scope:
    _closed(value, _SCOPE)
    if type(value["maxInvocations"]) is not Decimal or value["maxInvocations"] != 1:
        raise InvalidRequest("an approval must be single-use")

    def member(key: str) -> tuple[str, ...]:
        values = value[key]
        if type(values) is not list or not 1 <= len(values) <= 64:
            raise InvalidRequest("invalid scope list")
        identifiers = tuple(map(identifier, values))
        if len(set(identifiers)) != len(identifiers):
            raise InvalidRequest("repeated scope member")
        return identifiers

    return Scope(member("allowedActions"), member("allowedResources"), member("allowedTargets"))


def _instant(value: Any) -> datetime:
    if type(value) is not str or _TIMESTAMP.fullmatch(value) is None or value.endswith("-00:00"):
        raise InvalidRequest("expected an unambiguous timestamp with a UTC offset")
    # fromisoformat accepts out-of-range minute components and carries them.
    if not value.endswith("Z") and (int(value[-5:-3]) > 23 or int(value[-2:]) > 59):
        raise InvalidRequest("invalid timestamp offset")
    try:
        return datetime.fromisoformat(value.replace("Z", "+00:00")).astimezone(timezone.utc)
    except (ValueError, OverflowError) as exc:
        raise InvalidRequest("invalid timestamp") from exc


def parse_proposal(raw: bytes) -> BoundAction:
    value = _decode(raw)
    _closed(value, _PROPOSAL, frozenset({"deviceContext", "clientHints"}))
    if type(value["materialParameters"]) is not dict:
        raise InvalidRequest("materialParameters must be an object")
    for metadata_key in ("deviceContext", "clientHints"):
        if metadata_key in value and type(value[metadata_key]) is not dict:
            raise InvalidRequest(f"{metadata_key} must be an object")
    canonical = _canonical({key: value[key] for key in _BOUND_FIELDS})
    return BoundAction(
        subject_id=identifier(value["subjectId"]),
        agent_id=identifier(value["agentId"]),
        resource=identifier(value["resource"]),
        target=identifier(value["target"]),
        action=identifier(value["action"]),
        policy_version=identifier(value["policyVersion"]),
        scope=_scope(value["scope"]),
        correlation_id=identifier(value["correlationId"]),
        payload_digest=hashlib.sha256(canonical).hexdigest(),
        canonical_payload=canonical,
    )


def payload_digest(proposal: bytes) -> str:
    """Return SHA-256 over the eight Genesis v1 bound fields."""
    return parse_proposal(proposal).payload_digest


def parse_grant(raw: bytes) -> Approval:
    value = _decode(raw)
    _closed(value, _GRANT)
    digest = value["payloadDigest"]
    if type(digest) is not str or _DIGEST.fullmatch(digest) is None:
        raise InvalidRequest("invalid payloadDigest")
    if value["decision"] not in ("APPROVED", "DENIED", "PENDING"):
        raise InvalidRequest("invalid approval decision")
    if value["revocationState"] not in ("ACTIVE", "REVOKED"):
        raise InvalidRequest("invalid revocation state")
    issued, expires = _instant(value["issuedAt"]), _instant(value["expiresAt"])
    if expires <= issued:
        raise InvalidRequest("grant expiry must follow issuance")
    return Approval(
        grant_id=identifier(value["grantId"]),
        correlation_id=identifier(value["correlationId"]),
        approver_id=identifier(value["approverId"]),
        payload_digest=digest,
        policy_version=identifier(value["policyVersion"]),
        scope=_scope(value["scope"]),
        decision=value["decision"],
        revocation_state=value["revocationState"],
        issued_at=issued,
        expires_at=expires,
        canonical_grant=_canonical(value),
    )
