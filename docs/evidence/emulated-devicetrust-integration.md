# Emulated DeviceTrust Integration Notes

**Status:** Research-grade only  
**Date:** 2026-12-23

## Emulated signals

All trust scores originating from the Android/Guardian path (`AcingVaultEmulator`, `DeviceTrustEngine`, boot scripts, threat stubs) are **software-emulated**. They do not represent real hardware root-of-trust, attestation, or firmware verification.

## Fail-closed telemetry

`POST /api/trust/telemetry/submit` no longer creates devices. Unknown hardware identifiers return HTTP 404. Enrollment is a separate authorized workflow.

Ownership is enforced atomically in the repository `UPDATE ... WHERE` clause. Non-owners and non-privileged callers receive 404 (anti-enumeration). Success audit and mutation share one transaction.

## Fixture client

`tools/EmulatedTelemetryFixture` is a minimal console client that posts emulated telemetry and optionally reads the device (subject to ownership).

```bash
cd tools/EmulatedTelemetryFixture
dotnet run -- http://localhost:5000 <jwt> EMULATED-FIXTURE-001
```

## Residual

Devices must still be provisioned through controlled ops/DB paths until a dedicated enrollment API exists.
