# Emulated DeviceTrust Integration Notes

**Status:** Research-grade only  
**Date:** 2026-12-23

## Emulated signals

All trust scores originating from the Android/Guardian path (`AcingVaultEmulator`, `DeviceTrustEngine`, boot scripts, threat stubs) are **software-emulated**. They do not represent real hardware root-of-trust, attestation, or firmware verification.

## Fail-closed telemetry

`POST /api/trust/telemetry/submit` no longer creates devices. Unknown hardware identifiers return HTTP 404. Enrollment is a separate authorized workflow.

Ownership is enforced atomically in the repository `UPDATE ... WHERE` clause. Non-owners and non-privileged callers receive 404 (anti-enumeration). Success audit and mutation share one transaction. Non-privileged below-threshold requests return the same HTTP 404 without changing device state; the service attempts a denial audit before returning. A denial remains a denial if audit storage is unavailable. Existing privileged telemetry handling is unchanged. This contract requires regression verification on the resulting revision.

## Fixture client

`tools/EmulatedTelemetryFixture` is a minimal console client that posts emulated telemetry and optionally reads the device (subject to ownership).

Set `DEVICE_TRUST_JWT` in the environment using a dedicated test identity before running the fixture. Never pass the token as a command-line argument. Supply the intended absolute endpoint explicitly; only HTTPS or loopback HTTP is accepted. For a local API listening on port 5000, for example:

```bash
cd tools/EmulatedTelemetryFixture
dotnet run -- http://localhost:5000 EMULATED-FIXTURE-001
```

Omitting the endpoint or supplying an invalid or disallowed URI fails before any HTTP request is sent.

## Residual

Devices must still be provisioned through controlled ops/DB paths until a dedicated enrollment API exists.
