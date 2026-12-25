# GEN-PKI-001 — Certificate Infrastructure Threat Model

**Status:** PROPOSED — review required  
**Version:** 0.1.0  
**Scope:** Genesis Service PKI, Device Identity PKI, Android enrollment, and relying-service validation.

## 1. Assets

- Service Root CA and Device Root CA private keys.
- Service and device issuing keys.
- Certificate signing requests and issuance approvals.
- Device Keystore private keys.
- Certificate inventory and revocation state.
- Trust configuration distributed to Genesis applications.
- TLS service endpoints and device enrollment APIs.
- Audit, recovery, and key-ceremony evidence.

## 2. Principal threats and controls

| ID | Threat | Required control | Verification |
|---|---|---|---|
| PKI-T01 | Root CA key compromise | Offline/HSM custody, dual control, restricted signing ceremony | Custody review and key non-exportability evidence |
| PKI-T02 | Issuer key compromise | Separate issuers, constrained profiles, rotation and revocation | Issuer compromise exercise |
| PKI-T03 | Unauthorized certificate issuance | Authenticated approval, CSR proof-of-possession, allow-listed identifiers | Unauthorized CSR and SAN substitution tests |
| PKI-T04 | Wrong-host certificate accepted | SAN validation and strict hostname verification | Hostname mismatch tests |
| PKI-T05 | User CA globally trusted unintentionally | App-scoped trust; no system trust-store modification | Device/app trust matrix |
| PKI-T06 | Private key copied between phones | Per-device local key generation, non-exportable Keystore key | Export and enrollment tests |
| PKI-T07 | Weak/software-only key misrepresented as hardware-backed | Detect and report actual security level; fail policy where hardware backing is required | Keystore/attestation evidence |
| PKI-T08 | Device certificate stolen or device lost | Non-exportable key, revocation, short validity, re-enrollment | Lost-device revocation drill |
| PKI-T09 | Revocation outage or stale cache | Bounded cache and fail-safe policy | OCSP/CRL/status outage tests |
| PKI-T10 | Certificate expiry disrupts services | Automated renewal, monitoring, staged rotation | Expiry and renewal exercise |
| PKI-T11 | Trust-anchor update substituted | Signed distribution, versioning, rollback protection | Tamper and downgrade tests |
| PKI-T12 | Enrollment bypasses human authority | Gateway approval and independent enrollment policy | Direct API bypass negative tests |
| PKI-T13 | Certificate mistaken for action permission | Separate PKI identity and Gateway authorization | Authenticated-but-unauthorized action tests |
| PKI-T14 | Recovery restores revoked credentials | Reconcile post-backup issuance/revocation events | Restore drill |
| PKI-T15 | Debug trust configuration ships to production | Build variants, CI checks, release signing and static analysis | Release artifact inspection |
| PKI-T16 | Legacy S8+ support weakens global security baseline | Separate compatibility profile and risk acceptance; no downgrade of S25 policy | Per-device policy tests |

## 3. Trust boundaries

- Root ceremony ↔ issuing CA.
- Issuer ↔ enrollment service.
- Device app ↔ Android Keystore.
- Device ↔ enrollment API.
- Genesis app ↔ TLS endpoint.
- Certificate status service ↔ relying service.
- Trust bundle distribution ↔ application release.
- Audit/recovery administrator ↔ PKI records.

Each boundary requires authentication, authorization, cryptographic integrity, least privilege, and auditable operations.

## 4. Critical invariants

1. Service and Device Identity roots and signing keys are separate.
2. Root private keys never reside on phones.
3. Device private keys are generated on each device and are not copied.
4. User-installed CA trust is not enabled globally by Genesis.
5. TLS hostname verification is never disabled.
6. No production certificate is issued without approved enrollment/issuance authorization.
7. Certificate identity does not confer human action authority.
8. Revocation and expiry are enforced by relying services.
9. Unknown trust or revocation status fails safely for protected operations.
10. All test roots are clearly labelled and isolated from production.

## 5. Current status

No Genesis CA, certificate, issuer, Android enrollment application, trust configuration, or device identity has been created or installed by this initiative. The threat model is a design artifact awaiting review and implementation planning.
