# GEN-HAAI-007 — Verifiable execution evidence and accountability

Status: PLANNED. Design only; issue #309. No signed receipt implementation or independent verification is claimed.

## Evidence boundary
Separate approval evidence, Gateway decisions, executor observations and independent resource observations. Each attests only to facts its issuer can establish. A valid signature establishes integrity and signer authenticity, not truth of an external outcome or legality. A claim receipt is never a completion receipt.

## Proposed event contract
Each event binds schema version, event ID, stream ID, sequence number, previous event digest, event type, issuer, signing key ID, Gateway or observer timestamp, correlation ID, grant ID, execution ID when assigned, tenant reference, pseudonymous human/workload references, action/resource/target references, payload digest, policy digest, decision/reason, and evidence references. Outcome events additionally bind observed result digest and downstream operation reference where available. Fields unavailable for a particular event must be explicitly absent under its event-specific schema, not fabricated. Never include bearer tokens, execution secrets, raw credentials or unnecessary personal data.

Event types: APPROVAL_RECORDED, CLAIM_ALLOWED, CLAIM_DENIED, CHECKPOINT_ALLOWED, CHECKPOINT_DENIED, GRANT_REVOKED, DISPATCH_INTENT, EXECUTOR_OUTCOME, RESOURCE_OBSERVED, RECONCILIATION_RECORDED. Outcomes: COMPLETED, FAILED, CANCELLED, OUTCOME_UNKNOWN. An executor report alone is not independent confirmation.

## Integrity and custody
Propose domain-separated signed canonical event payloads using the reviewed JWS profile from HAAI-005, with separate keys and trust roles for approval issuer, Gateway, executor and observer. Bind stream and sequence to prevent cross-stream substitution. Serialize append operations and persist intent before dispatch. Protect signing keys outside agent access. Maintain key history, rotation and compromise response. Verify signatures against configured issuer/key trust and event-type permissions.

Hash chaining detects modification and gaps relative to a trusted checkpoint; it does not alone detect truncation or a rewritten history. Export signed stream checkpoints to independently controlled storage and verify continuity against them. Define checkpoint frequency, retention and recovery objectives before implementation. No claim of immutable storage is made.

## Failure and reconciliation
Before dispatch, inability to persist required evidence denies dispatch. After a possible effect, evidence failure triggers incident handling and OUTCOME_UNKNOWN until reconciled. Never blindly retry a non-idempotent action. Preserve original events; corrections append new linked events. Distinguish denial, cancellation, observed failure and unknown outcome. Do not claim an effect was prevented solely from a denial receipt.

## Privacy and access
Minimize evidence, use tenant-scoped pseudonymous references, separate identity resolution from audit access, enforce least privilege and access logging. Define retention and lawful deletion requirements before deployment; do not promise permanent retention of personal data. Keep sensitive payloads outside receipts; protect low-entropy digest inputs against disclosure.

## Verification acceptance specifications
V01 valid signature and trusted issuer; V02 altered payload/signature rejected; V03 wrong issuer, key or event role rejected; V04 duplicate or reordered events detected; V05 missing event or truncated stream detected against independent checkpoint; V06 cross-stream substitution rejected; V07 key rotation preserves historical verification; V08 compromised-key evidence flagged according to documented policy; V09 claim receipt cannot prove completion; V10 independent resource observation matches execution reference; V11 unknown outcome remains unknown until corroborated; V12 pre-dispatch evidence outage prevents mutation; V13 post-effect evidence outage reconciled without duplicate effect; V14 unauthorized audit access denied; V15 secrets absent from receipts and telemetry; V16 recovery verifies stream continuity and checkpoint integrity. All tests NOT EXECUTED.

## HAAI-008 entry gate
Before integrated security validation, reconcile PR #280/#282 and current CI, review HAAI-003 through HAAI-007 contracts, implement the missing API/identity/grant/executor/evidence components in an isolated environment, define synthetic fixtures and independent observer, and establish reproducible exact-commit test commands. HAAI-008 remains BLOCKED until these prerequisites are satisfied. No deployment or merge authorization implied.
