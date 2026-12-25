# DeviceTrust ownership cutover — reconciliation note

**Date:** 2026-12-24  
**Related:** PR #283

## Context

Before the fail-closed change, `POST /api/trust/telemetry/submit` used an upsert that could create a row and bind `owner_user_id` to the submitting caller. After the change, those existing bindings become authoritative: only that owner (or Admin/Operator) can read or update the device. Unknown hardware identifiers no longer create rows.

## Required operator action before production cutover

1. Export current `registered_devices` (id, hw_identifier, owner_user_id, last_seen_at).
2. Reconcile each non-null `owner_user_id` against the intended Identity subject.
3. For any incorrect binding:
   - Use the new privileged `POST /api/trust/devices/enroll` (after correcting or removing the old row), or
   - Perform a controlled database update under change control.
4. Devices with `owner_user_id IS NULL` are accessible only to Admin/Operator until explicitly enrolled.
5. Confirm every reachable DeviceTrust instance is running the new code before switching traffic. Old instances can still upsert.

## Rollback

Rolling back the application re-opens silent enrollment. Any rows created under the old rules must be re-reconciled before rolling forward again.

## Research fixtures

The emulated telemetry fixture now requires `DEVICE_TRUST_JWT` from the environment and rejects non-loopback HTTP. Use only with a dedicated test identity and pre-enrolled device.
