# GEN-PKI-001 — Certificate Lifecycle Requirements

**Status:** DRAFT — proposed; not approved for implementation  
**Version:** 0.1.0  
**Parent:** GEN-PKI-001-ADR-001  
**Scope:** Genesis Service PKI and Genesis Device Identity PKI

## 1. Functional requirements

| ID | Requirement | Acceptance evidence |
|---|---|---|
| PKI-001 | Maintain separate Service and Device Identity PKI trust domains. | Separate root/issuer keys, profiles, inventories, policies, and revocation tests. |
| PKI-002 | Protect root private keys offline or in approved HSM custody. | Key ceremony, access controls, custody evidence, no-export proof where applicable. |
| PKI-003 | Restrict issuer keys to the relevant certificate profile. | CA constraints, EKU/key-usage validation, negative issuance tests. |
| PKI-004 | Issue service certificates only for approved DNS SANs. | SAN allow-list and hostname-validation tests. |
| PKI-005 | Issue device certificates only after authenticated, authorized enrollment. | Approval evidence and unauthorized enrollment denial tests. |
| PKI-006 | Generate device private keys locally using Android Keystore where supported. | Key properties inspection and non-exportability test; hardware backing classified accurately. |
| PKI-007 | Do not transfer private keys between devices. | Enrollment tests prove each device has a distinct key and certificate. |
| PKI-008 | Support certificate inventory, expiry, renewal, revocation, and root rollover. | Lifecycle integration tests and operational runbooks. |
| PKI-009 | Relying services validate chain, validity, EKU, SAN/identity, and revocation policy. | Positive and negative TLS/mTLS integration tests. |
| PKI-010 | Genesis apps use narrowly scoped service trust. | Network Security Configuration review and hostname/pin/CA tests as applicable. |
| PKI-011 | Do not silently enable global trust of user-added CAs or modify system trust stores. | Static review and device verification. |
| PKI-012 | Do not use trust-all TLS managers or hostname-verification bypasses. | Static analysis and negative TLS tests. |
| PKI-013 | Distinguish certificate identity from human authorization and device posture. | Gateway integration tests deny actions without independent authority approval. |
| PKI-014 | Fail safely on unknown or unavailable certificate status for protected operations. | OCSP/CRL/status outage and stale-cache tests. |
| PKI-015 | Audit issuance, renewal, revocation, trust changes, and evidence access. | Integrity-protected audit tests with sensitive-data redaction. |
| PKI-016 | Maintain separate S8+ and S25 Ultra compatibility results. | On-device test matrix with exact OS build, patch, API, Keystore and Knox state. |

## 2. Certificate validation requirements

A relying service must validate:
- Chain to an explicitly configured trust anchor.
- Validity interval using trusted time.
- Subject Alternative Name appropriate to the use (DNS for server identity; approved enrollment identifier for device identity).
- Basic Constraints and path length.
- Key Usage and Extended Key Usage.
- Signature algorithm and key size against approved cryptographic baseline.
- Revocation status according to policy.
- Intended audience/service and tenant binding where applicable.

Common Name alone is not sufficient for modern hostname validation. A valid chain does not prove human consent or legal identity.

## 3. Device enrollment states

PROPOSED, AUTHENTICATION_PENDING, APPROVAL_PENDING, KEY_GENERATED, CSR_SUBMITTED, ISSUED, ACTIVE, RENEWAL_PENDING, REVOKED, EXPIRED, SUSPENDED, UNENROLLED, COMPROMISED.

Transitions must be authenticated, attributable, explicit, and audited. Installing a public CA certificate is not an enrollment transition.

## 4. Device test matrix

For each device, record:
- Exact model and carrier variant.
- Android version, One UI version, build fingerprint, security patch level.
- Bootloader/verified boot state as exposed by supported APIs.
- Knox warranty/security state where available through supported interfaces.
- Android Keystore key generation result.
- StrongBox availability (if API/device supports detection).
- Key attestation chain availability and verification result, if applicable.
- User CA store behavior.
- App-scoped trust configuration behavior.
- TLS hostname mismatch, expired cert, untrusted issuer, revoked cert, wrong EKU, and wrong SAN denial.
- Private-key export attempt result without exposing key material.

Do not infer Android version, Knox status, StrongBox, or hardware-backed key support solely from marketing model or chipset.

## 5. Evidence and classification

Use status vocabulary: VERIFIED IMPLEMENTED, IMPLEMENTED UNVERIFIED, EXPERIMENTAL, SIMULATED, PLANNED, BLOCKED, UNSUPPORTED.

A successful certificate installation proves only that the OS accepted the installation operation. It does not prove that applications trust the CA, that the private key is protected, that the device is uncompromised, or that Genesis authorization works.

## 6. Release gates

No production trust anchor distribution or device identity enrollment until cryptographic design, key custody, issuance authorization, revocation, renewal, recovery, Android compatibility, independent review, and owner approval are complete.
