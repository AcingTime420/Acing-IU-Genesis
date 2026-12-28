# DeviceTrust ownership cutover — reconciliation note

**Date:** 2026-12-24  
**Related:** PR #283

## Context

Before the fail-closed change, `POST /api/trust/telemetry/submit` used an upsert that could create a row and bind `owner_user_id` to the submitting caller. After the change, those existing bindings become authoritative: only that owner (or Admin/Operator) can read or update the device. Unknown hardware identifiers no longer create rows.

## Required operator action before production cutover

1. Obtain explicit change-control authorization for a maintenance window. Block legacy telemetry writes and device enrollment at every reachable ingress before exporting; drain in-flight writes, isolate old instances, and verify there are no alternate writers. Keep the write freeze in place until the cutover is verified.
2. Take a verified backup and export the current `registered_devices` (id, hw_identifier, owner_user_id, last_seen_at) to a restricted evidence location; minimize and protect identity data.
3. Reconcile every row, including NULL-owner rows, against the intended existing Identity subject. Unverified bindings remain blocked for non-privileged callers.
4. For incorrect or NULL bindings, require explicit owner/change-control approval and a narrowly scoped, transactional database update to the verified intended Identity subject. Record the authorized actor, old/new binding, reason and trace; verify affected-row count and audit evidence. Do not delete and re-enroll an existing row: enrollment is insert-only and binds ownership to the enrolling privileged subject.
5. Confirm every reachable instance uses the new code and old instances cannot receive traffic. Reconcile and verify the final inventory under the freeze. Only then may the authorized operator lift the freeze and switch traffic.
6. If verification fails, keep writes blocked until reviewed. This procedure is a required operational control, not evidence that a production cutover has occurred.

## Rollback

Rollback to legacy code re-opens silent enrollment. Re-establish or retain the write freeze before rollback; do not return legacy telemetry writes to service without explicit risk authorization. Reconcile any rows created under old rules before rolling forward again.

## Research fixtures

The emulated telemetry fixture now requires `DEVICE_TRUST_JWT` from the environment and rejects non-loopback HTTP. Use only with a dedicated test identity and pre-enrolled device.
