"""Same-host SQLite grant ledger and correlated audit for the authority gateway."""

from __future__ import annotations

import hashlib
import hmac
import secrets
import sqlite3
from collections.abc import Callable, Iterator
from contextlib import contextmanager
from dataclasses import dataclass, field
from datetime import datetime, timezone
from pathlib import Path

from .authority_contract import Approval


_SCHEMA = (
    """CREATE TABLE authority_meta (audit_key_id TEXT PRIMARY KEY NOT NULL)""",
    """CREATE TABLE approval_grants (
           grant_ref TEXT PRIMARY KEY NOT NULL,
           correlation_ref TEXT NOT NULL,
           fingerprint TEXT NOT NULL,
           issued_at TEXT NOT NULL,
           expires_at TEXT NOT NULL CHECK (issued_at < expires_at),
           lifecycle TEXT NOT NULL DEFAULT 'APPROVED'
               CHECK (lifecycle IN ('APPROVED','EXECUTING','COMPLETED','FAILED','REVOKED')),
           use_count INTEGER NOT NULL DEFAULT 0 CHECK (use_count IN (0, 1)),
           idempotency_ref TEXT,
           worker_token_hash TEXT,
           revoked_at TEXT,
           revoked_by TEXT,
           prior_lifecycle TEXT CHECK (prior_lifecycle IN ('APPROVED','EXECUTING','COMPLETED','FAILED')),
           irreversible_reversal_promised INTEGER NOT NULL DEFAULT 0
               CHECK (irreversible_reversal_promised = 0),
           UNIQUE (correlation_ref, idempotency_ref),
           CHECK ((use_count = 0 AND lifecycle IN ('APPROVED','REVOKED')
                   AND idempotency_ref IS NULL AND worker_token_hash IS NULL)
               OR (use_count = 1 AND lifecycle IN ('EXECUTING','COMPLETED','FAILED','REVOKED')
                   AND idempotency_ref IS NOT NULL AND worker_token_hash IS NOT NULL)),
           CHECK ((revoked_at IS NULL AND revoked_by IS NULL AND prior_lifecycle IS NULL
                   AND lifecycle <> 'REVOKED')
               OR (revoked_at IS NOT NULL AND revoked_by IS NOT NULL AND prior_lifecycle IS NOT NULL
                   AND lifecycle <> 'APPROVED'))
       )""",
    """CREATE TABLE authority_audit (
           event_id INTEGER PRIMARY KEY,
           correlationId TEXT,
           grantId TEXT,
           actor TEXT,
           timestamp TEXT NOT NULL,
           outcome TEXT NOT NULL,
           detail TEXT NOT NULL,
           priorLifecycleState TEXT,
           irreversibleReversalPromised INTEGER CHECK (irreversibleReversalPromised = 0)
       )""",
    """CREATE INDEX authority_audit_correlation ON authority_audit(correlationId, event_id)""",
)
_DB_VERSION = 1


@dataclass(frozen=True)
class GrantBinding:
    grant: str
    correlation: str
    fingerprint: str = field(repr=False)
    issued_at: str
    expires_at: str


@dataclass(frozen=True)
class RevokeResult:
    accepted: bool
    reason: str
    prior_lifecycle: str | None = None
    notification: str = "NOT_APPLICABLE"
    irreversible_reversal_promised: bool = field(default=False, init=False)


def utc_now() -> datetime:
    return datetime.now(timezone.utc)


def timestamp(value: datetime) -> str:
    if not isinstance(value, datetime) or value.utcoffset() is None:
        raise ValueError("trusted clock must return a timezone-aware datetime")
    return value.astimezone(timezone.utc).isoformat(timespec="microseconds")


def _token_hash(token: str) -> str:
    return hashlib.sha256(token.encode("ascii")).hexdigest()


def _window_reason(issued_at: str, expires_at: str, now: str) -> str | None:
    if now < issued_at:
        return "GRANT_NOT_YET_VALID"
    if now >= expires_at:
        return "GRANT_EXPIRED"
    return None


class AuthorityLedger:
    """Use a dedicated database file on a restricted local filesystem."""

    def __init__(self, database: Path, audit_key: bytes, *, clock: Callable[[], datetime] = utc_now):
        if type(audit_key) is not bytes or len(audit_key) < 32:
            raise ValueError("a stable audit HMAC key of at least 32 bytes is required")
        self._database = Path(database).resolve()
        self._key = audit_key
        self._key_id = self._ref("config", b"genesis-authority-ledger-v1")
        self.now = clock

    def _ref(self, domain: str, value: bytes) -> str:
        message = domain.encode("ascii") + b"\x00" + value
        return hmac.new(self._key, message, hashlib.sha256).hexdigest()

    def binding(self, approval: Approval) -> GrantBinding:
        return GrantBinding(
            self._ref("grant", approval.grant_id.encode("ascii")),
            self._ref("correlation", approval.correlation_id.encode("ascii")),
            self._ref("approval", approval.canonical_grant),
            timestamp(approval.issued_at),
            timestamp(approval.expires_at),
        )

    @contextmanager
    def _connect(self, *, write: bool = False, initialize: bool = False) -> Iterator[sqlite3.Connection]:
        mode = "rwc" if initialize else "rw"
        connection = sqlite3.connect(
            self._database.as_uri() + "?mode=" + mode, uri=True, isolation_level=None, timeout=5,
        )
        connection.row_factory = sqlite3.Row
        try:
            if write:
                connection.execute("PRAGMA synchronous = FULL")
                connection.execute("BEGIN IMMEDIATE")
            version = connection.execute("PRAGMA user_version").fetchone()[0]
            if initialize and version == 0:
                if connection.execute("SELECT 1 FROM sqlite_schema LIMIT 1").fetchone():
                    raise RuntimeError("grant ledger requires a dedicated database")
                for statement in _SCHEMA:
                    connection.execute(statement)
                connection.execute("INSERT INTO authority_meta VALUES (?)", (self._key_id,))
                connection.execute(f"PRAGMA user_version = {_DB_VERSION}")
            elif version != _DB_VERSION:
                raise RuntimeError("unsupported authority ledger schema")
            identity = connection.execute("SELECT audit_key_id FROM authority_meta").fetchone()
            if identity is None or not hmac.compare_digest(identity[0], self._key_id):
                raise RuntimeError("authority ledger audit key mismatch")
            yield connection
            if write:
                connection.commit()
        finally:
            connection.close()

    def initialize(self) -> None:
        """Create or verify the protected ledger before taking traffic."""
        with self._connect(write=True, initialize=True) as connection:
            integrity = connection.execute("PRAGMA quick_check(1)").fetchone()
            if integrity is None or integrity[0] != "ok":
                raise RuntimeError("authority ledger integrity check failed")

    def _event(
        self,
        connection: sqlite3.Connection,
        binding: GrantBinding | None,
        actor: str | None,
        now: str,
        outcome: str,
        detail: str,
        *,
        prior: str | None = None,
    ) -> None:
        actor_ref = self._ref("actor", actor.encode("ascii")) if actor is not None else None
        connection.execute(
            """INSERT INTO authority_audit
               (correlationId, grantId, actor, timestamp, outcome, detail,
                priorLifecycleState, irreversibleReversalPromised)
               VALUES (?, ?, ?, ?, ?, ?, ?, ?)""",
            (binding.correlation if binding else None, binding.grant if binding else None,
             actor_ref, now, outcome, detail, prior, 0 if prior else None),
        )

    def deny(self, binding: GrantBinding | None, actor: str | None, reason: str) -> None:
        with self._connect(write=True) as connection:
            self._event(connection, binding, actor, timestamp(self.now()), "DENIED", reason)

    def audit_entries(self) -> list[dict]:
        """Return pseudonymized entries to trusted operators through an authorized adapter."""
        with self._connect() as connection:
            return [dict(row) for row in connection.execute("SELECT * FROM authority_audit ORDER BY event_id")]

    def approve(self, binding: GrantBinding, actor: str) -> str:
        with self._connect(write=True) as connection:
            now = timestamp(self.now())
            window_reason = _window_reason(binding.issued_at, binding.expires_at, now)
            if window_reason is not None:
                self._event(connection, binding, actor, now, "DENIED", window_reason)
                return window_reason
            inserted = connection.execute(
                """INSERT INTO approval_grants
                       (grant_ref, correlation_ref, fingerprint, issued_at, expires_at)
                   VALUES (?, ?, ?, ?, ?) ON CONFLICT(grant_ref) DO NOTHING""",
                (binding.grant, binding.correlation, binding.fingerprint,
                 binding.issued_at, binding.expires_at),
            ).rowcount
            reason = "APPROVED" if inserted else "GRANT_ALREADY_REGISTERED"
            self._event(connection, binding, actor, now, "APPROVED" if inserted else "DENIED", reason)
            return reason

    def _load(self, connection: sqlite3.Connection, binding: GrantBinding) -> sqlite3.Row | None:
        return connection.execute(
            """SELECT * FROM approval_grants
               WHERE grant_ref = ? AND correlation_ref = ? AND fingerprint = ?
                   AND issued_at = ? AND expires_at = ?""",
            (binding.grant, binding.correlation, binding.fingerprint,
             binding.issued_at, binding.expires_at),
        ).fetchone()

    def claim(self, binding: GrantBinding, actor: str, idempotency_key: str) -> tuple[str, str | None]:
        with self._connect(write=True) as connection:
            now = timestamp(self.now())
            grant = self._load(connection, binding)
            key_ref = self._ref("idempotency", idempotency_key.encode("ascii"))
            if grant is None:
                reason = "GRANT_NOT_REGISTERED"
            elif grant["revoked_at"] is not None:
                reason = "GRANT_REVOKED"
            elif (window_reason := _window_reason(grant["issued_at"], grant["expires_at"], now)) is not None:
                reason = window_reason
            elif grant["use_count"] != 0:
                reason = "GRANT_ALREADY_CONSUMED"
            elif grant["lifecycle"] != "APPROVED":
                reason = "GRANT_INELIGIBLE"
            elif connection.execute(
                "SELECT 1 FROM approval_grants WHERE correlation_ref = ? AND idempotency_ref = ?",
                (binding.correlation, key_ref),
            ).fetchone():
                reason = "IDEMPOTENCY_CONFLICT"
            else:
                token = secrets.token_urlsafe(32)
                updated = connection.execute(
                    """UPDATE approval_grants
                       SET lifecycle = 'EXECUTING', use_count = 1, idempotency_ref = ?, worker_token_hash = ?
                       WHERE grant_ref = ? AND lifecycle = 'APPROVED' AND use_count = 0
                           AND revoked_at IS NULL AND issued_at <= ? AND ? < expires_at""",
                    (key_ref, _token_hash(token), binding.grant, now, now),
                ).rowcount
                if updated != 1:
                    raise RuntimeError("authority claim lost its transactional preconditions")
                self._event(connection, binding, actor, now, "CLAIMED", "APPROVED")
                return "CLAIMED", token
            self._event(connection, binding, actor, now, "DENIED", reason)
            return reason, None

    def checkpoint(self, binding: GrantBinding, token: str) -> str | None:
        with self._connect() as connection:
            grant = self._load(connection, binding)
            if grant is None or grant["lifecycle"] != "EXECUTING":
                return "EXECUTION_INACTIVE"
            if not hmac.compare_digest(grant["worker_token_hash"], _token_hash(token)):
                return "EXECUTION_INACTIVE"
            if grant["revoked_at"] is not None:
                return "GRANT_REVOKED"
            window_reason = _window_reason(grant["issued_at"], grant["expires_at"], timestamp(self.now()))
            if window_reason is not None:
                return window_reason
            return None

    def finish(
        self, binding: GrantBinding, actor: str, token: str, lifecycle: str, outcome: str, reason: str,
    ) -> None:
        with self._connect(write=True) as connection:
            updated = connection.execute(
                """UPDATE approval_grants SET lifecycle = ?
                   WHERE grant_ref = ? AND lifecycle = 'EXECUTING' AND worker_token_hash = ?
                     AND (? <> 'REVOKED' OR revoked_at IS NOT NULL)""",
                (lifecycle, binding.grant, _token_hash(token), lifecycle),
            ).rowcount
            if updated != 1:
                raise RuntimeError("cannot record terminal execution state")
            self._event(connection, binding, actor, timestamp(self.now()), outcome, reason)

    def revoke(self, binding: GrantBinding, actor: str) -> RevokeResult:
        with self._connect(write=True) as connection:
            now = timestamp(self.now())
            grant = self._load(connection, binding)
            if grant is None:
                self._event(connection, binding, actor, now, "DENIED", "GRANT_NOT_REGISTERED")
                return RevokeResult(False, "GRANT_NOT_REGISTERED")
            if grant["revoked_at"] is not None:
                prior = grant["prior_lifecycle"]
                self._event(connection, binding, actor, now, "REVOKED", "ALREADY_REVOKED", prior=prior)
                notification = "POLLING_REQUIRED" if prior == "EXECUTING" else "NOT_APPLICABLE"
                return RevokeResult(True, "ALREADY_REVOKED", prior, notification)
            prior = grant["lifecycle"]
            connection.execute(
                """UPDATE approval_grants SET revoked_at = ?, revoked_by = ?, prior_lifecycle = ?,
                       lifecycle = CASE WHEN lifecycle = 'APPROVED' THEN 'REVOKED' ELSE lifecycle END
                   WHERE grant_ref = ?""",
                (now, self._ref("actor", actor.encode("ascii")), prior, binding.grant),
            )
            self._event(connection, binding, actor, now, "REVOKED", "GRANT_REVOKED", prior=prior)
            notification = "POLLING_REQUIRED" if prior == "EXECUTING" else "NOT_APPLICABLE"
            return RevokeResult(True, "GRANT_REVOKED", prior, notification)
