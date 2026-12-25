# GEN-PKI-002 — Android Device Compatibility Baseline

**Status:** INITIAL OBSERVATION — user-supplied screenshots; independent device interrogation not performed  
**Version:** 0.1.0  
**Observation date:** 2026-12-25  
**Related:** GEN-PKI-001-ADR-001, GEN-PKI-001 certificate requirements, GEN-PKI-001 threat model  
**Privacy:** Device serial numbers, IMEIs, phone numbers, and account identifiers intentionally excluded.

## 1. Purpose

Record the visible software and security information from user-supplied Samsung Settings screenshots to scope Genesis PKI compatibility testing. This is not a device attestation, integrity certification, or proof of hardware-backed key protection.

## 2. Galaxy S8+ — legacy compatibility target

Model shown: Samsung Galaxy S8+ (SM-G955U).

Observed values:
- Android version: 9.
- One UI version: 1.0.
- Knox version: 3.2.1.
- Knox API level: 27.
- TIMA: 3.3.0.
- SE for Android: Enforcing.
- Android security patch level: 2020-12-01.
- Security software shown: MDF v3.1 Release 4; WLAN v1.0 Release 2; VPN PP-MOD v2.1 Release 2.0; ASKS v3.1.1 Release 20200120; ADP v3.0 Release 20191001; FIPS BoringSSL v1.3; FIPS SKC v1.8; FIPS SCrypto v2.0; SMR Dec-2020 Release 1.

Assessment:
- Use only as a legacy compatibility test target.
- Its observed patch level is old. Do not use as production PKI root/issuer, privileged signing authority, or high-assurance device identity without a separate current risk assessment.
- The screenshot's handwritten/overlay label says "Galaxy S25 Ultra" on some S8+ photographs; the visible About phone page identifies SM-G955U, so this record classifies those images as S8+ evidence.

## 3. Galaxy S25 Ultra — primary test target

Model shown: Samsung Galaxy S25 Ultra (SM-S938U).

Observed values:
- Android version field: 17.
- One UI version: 9.0.
- Knox version: 3.14.
- Knox API level: 41.
- SE for Android: Enforcing.
- Android security patch level: 2026-12-05.
- Google Play system update: 2026-06-01.
- Security software shown: MDF v3.3 Release 1; BT v1.0 Release 1; WLAN v1.0 Release 2; VPN Client v2.4 Release 2.0; ASKS v10.3 Release 20261026; ADP v3.6 Release 20261026; FIPS BoringSSL v1.11; FIPS SKC v2.5; FIPS SCrypto v2.9; SMR Dec-2026 Release 1; eSE COS 00454C48.60a3.

### Version consistency issue

The Software information screenshot reports Android 17, while the visible kernel version string includes `android15`. This discrepancy is unresolved. Do not represent Android 17 as independently verified until a read-only build-property check confirms the platform release, SDK level, build fingerprint, and security patch. The displayed kernel string alone is not conclusive proof of the OS version.

Assessment:
- Primary candidate for app-scoped Genesis PKI and device-enrollment experiments.
- Knox version/API and SELinux Enforcing are observed Settings values, not independent proof of device integrity or Knox attestation.
- eSE software version is visible, but it does not establish that Android Keystore keys are hardware-backed, StrongBox-protected, or attested.

## 4. What these screenshots do not establish

The screenshots do not establish:
- Android Keystore availability or security level for a generated key.
- StrongBox availability.
- Hardware-backed key attestation or verified attestation chain.
- Bootloader lock state, Verified Boot state, or device integrity.
- Whether a user-installed CA is trusted by any specific application.
- Whether a Genesis application has a safe app-scoped trust configuration.
- Whether certificate revocation is enforced by a relying service.
- Whether either device is suitable for production enrollment.

## 5. Next read-only verification steps

For each device, record only non-sensitive outputs:
1. Exact Android release, SDK level, build fingerprint, One UI version, and security patch.
2. Verified Boot state and bootloader-lock state through supported read-only diagnostics.
3. Android Keystore key generation capability and reported security level using a test key only.
4. StrongBox feature availability, where exposed by platform APIs.
5. Key attestation availability and independent chain-verification result, if supported.
6. User CA installation behavior and a test app's explicitly configured trust behavior.
7. Negative TLS tests: wrong hostname, untrusted issuer, expired certificate, invalid EKU, and revoked certificate.

Do not collect or store IMEI, serial number, phone number, SIM identifiers, private keys, authentication secrets, or full attestation identifiers in this report. Use random test enrollment IDs.

## 6. Proposed test allocation

| Test | S8+ | S25 Ultra |
|---|---|---|
| Public CA certificate parsing | Compatibility test | Primary test |
| App-scoped CA trust | Legacy compatibility | Primary validation |
| Android Keystore key generation | Capability discovery | Primary validation |
| Hardware-backed key level | Discover; do not assume | Verify empirically |
| StrongBox | Discover; may be unsupported | Verify empirically |
| Device certificate enrollment | Isolated test only if prerequisites pass | Primary candidate |
| Production device identity | Not approved | Not approved |

## 7. Security and privacy note

The supplied photographs visibly contain device-unique identifiers and a phone number. Those values are intentionally omitted from this repository record. Avoid posting the original images publicly; redact IMEI, serial number, phone number, and account identifiers before sharing screenshots.

## 8. Status

- Screenshot transcription: RECORDED.
- Independent device interrogation: NOT EXECUTED.
- Keystore/StrongBox capability: UNVERIFIED.
- User-CA and app-scoped trust behavior: NOT TESTED.
- Genesis CA issuance: NOT STARTED.
- Device enrollment: NOT IMPLEMENTED.
- Production PKI: NOT AUTHORIZED.

No certificate was generated, installed, or transferred as part of this assessment.
