# GEN-PKI-001-ADR-001 — Genesis Certificate Authority Architecture

**Status:** PROPOSED — design only; not adopted  
**Version:** 0.1.0  
**Date:** 2026-12-25  
**Scope:** Genesis service TLS identity and enrolled-device identity  
**Initial test devices:** Samsung Galaxy S8+ SM-G955U (legacy compatibility target); Samsung Galaxy S25 Ultra SM-S938U (primary target)  
**Security classification:** High assurance design; no CA keys or certificates created by this ADR.

## 1. Decision

Establish two cryptographically and operationally separate PKI trust domains:

1. **Genesis Service PKI** — identifies approved Genesis HTTPS services and supports service-to-service TLS.
2. **Genesis Device Identity PKI** — issues client identity certificates to individually enrolled devices for mutual TLS or equivalent device authentication.

Do not share a root key, issuing key, certificate profile, or revocation namespace between these trust domains. Separation limits compromise blast radius and prevents a device identity issuer from becoming a server trust authority.

This ADR does not create a CA, generate keys, install certificates, alter Android trust stores, or authorize production use.

## 2. Rationale and trust boundaries

A CA certificate being installed in Android's user credential store does not make every Android application trust it. Modern Android applications generally trust system CAs by default; user-added CAs are trusted only when the application/network stack explicitly opts in or the device is managed under applicable enterprise policy. Android platform behavior varies by OS version, target SDK, app configuration, OEM build, and management state.

Genesis MUST NOT attempt to silently or globally enable trust in user-added CAs, modify the system trust store, bypass Android security controls, or require rooting. Genesis applications should use explicit, narrowly scoped trust configuration and validate the intended server identity.

## 3. Proposed hierarchy

### 3.1 Service PKI

- Offline Genesis Service Root CA.
- Restricted Genesis Service Issuing CA.
- Short-lived TLS server certificates with DNS SANs and serverAuth EKU.
- Issuance only for approved Genesis-controlled hostnames and services.

### 3.2 Device Identity PKI

- Separate offline Genesis Device Root CA.
- Restricted Device Issuing CA.
- Per-device client certificates with clientAuth EKU and unique enrollment identifiers.
- Private keys generated on the enrolled device where supported and marked non-exportable.
- Device certificate revocation on unenrollment, loss, compromise, or ownership transfer.

Root keys MUST remain offline or in appropriately protected HSM/secure signing infrastructure. Private CA keys MUST NEVER be placed in Android user storage, source control, app assets, chat, shared cloud folders, or device backups.

## 4. Device enrollment model

1. Device owner initiates enrollment through an authenticated Genesis workflow.
2. Genesis validates the user's authority and device eligibility.
3. Device generates its own key pair using Android Keystore where available.
4. Device submits a certificate signing request (CSR) containing only approved public-key and enrollment metadata.
5. Issuer validates enrollment authorization and issues a narrowly scoped client certificate.
6. Device stores the private key in Android Keystore and the public certificate chain in app-managed storage.
7. Genesis records enrollment, issuer, certificate fingerprint, key properties, validity, and revocation reference.
8. Unenrollment or compromise revokes the device credential; revocation must be checked by relying services.

Do not export or clone the device private key to transfer identity between phones. The S8+ and S25 Ultra must enroll independently and receive different device keys/certificates.

## 5. Android trust model

### Service trust
Preferred: Genesis applications use an app-scoped Network Security Configuration or a narrowly scoped platform trust manager that trusts only the intended Genesis Service CA for specified Genesis hostnames, while preserving normal platform trust as appropriate to the product design.

Never use a permissive trust-all manager, hostname-verification bypass, debug override in release builds, or global user-CA trust requirement.

### Device identity
Use Android Keystore to generate a non-exportable client private key where device capability supports it. StrongBox or hardware-backed protection and key attestation are optional capabilities that MUST be detected and verified, not assumed. Software-backed keys must be explicitly classified as lower assurance.

### User certificate installation
Manual installation of a public CA certificate into Android's user credential store may be used for controlled diagnostics or a specifically justified system integration. It is not the default deployment model for Genesis apps. It does not install a private key, enroll a device, or cause all apps to trust that CA.

## 6. Galaxy S8+ and S25 Ultra compatibility

The S8+ SM-G955U is a legacy compatibility target. Its exact Android build, patch level, boot state, Keystore capabilities, credential-store behavior, and application target-SDK interactions must be inspected on-device before support claims. Do not infer capabilities from model name alone.

The S25 Ultra SM-S938U is the primary test target, but its exact Android/One UI version, security patch, Knox state, Keystore/StrongBox availability, and device policy state must likewise be measured.

Both devices must be tested independently. Transfer only public CA certificates or public trust bundles when needed. Never copy a device private key to the other phone.

## 7. Certificate profiles

Service TLS profile:
- Basic Constraints: CA:FALSE.
- EKU: serverAuth.
- SAN: exact approved DNS names; CN is not used as a hostname substitute.
- Key usage and algorithm follow a reviewed, current cryptographic baseline.
- Short validity; automated renewal and revocation process.
- No wildcard SAN unless a separately approved threat/risk analysis justifies it.

Device identity profile:
- Basic Constraints: CA:FALSE.
- EKU: clientAuth.
- Unique enrollment identifier in an approved SAN URI or other constrained identifier.
- No DNS server identity unless separately required and approved.
- Validity bounded by enrollment policy.
- Revocation on device unenrollment, loss, compromise, or credential rotation.

CA profiles:
- CA:TRUE and path length constraints.
- Key usage restricted to certificate signing and CRL signing as applicable.
- Separate signing keys and policies for Service PKI and Device Identity PKI.
- Audited issuance, rotation, revocation, and offline root ceremonies.

## 8. Revocation and lifecycle

Define certificate inventory, issuance approval, renewal, revocation, CRL/OCSP or an authenticated online status mechanism, cache bounds, outage behavior, key rotation, backup/recovery, and root rollover. Relying services must fail safely when certificate status cannot be established for high-risk operations. Revocation of a device certificate does not reverse actions already completed.

## 9. Security invariants

1. No CA private key on either phone.
2. No shared root or issuing key between Service PKI and Device Identity PKI.
3. No private-key transfer between S8+ and S25 Ultra.
4. No global/system trust-store modification.
5. No trust-all TLS or hostname-verification bypass.
6. No device enrollment solely because a CA certificate was installed.
7. No device posture or certificate identity alone grants human action authority.
8. No certificate issued without authenticated enrollment authorization.
9. No production issuance until root protection, issuance controls, revocation, monitoring, recovery, and independent review pass.
10. Certificate trust remains separate from Human Authority Gateway authorization.

## 10. Adoption and implementation gates

Before implementation:
- Inspect actual Android application modules and supported minimum SDK.
- Record exact OS/build/security patch on both phones.
- Confirm Android Keystore APIs and hardware-backed/StrongBox availability on each device.
- Define cryptographic profiles and key ceremony.
- Select a maintained CA/PKI implementation and review licensing, security, and operations.
- Complete threat model and privacy review.
- Approve isolated test environment and test data.

Before production:
- Offline root ceremony and independent custody.
- HSM or equivalent protected issuing-key custody.
- Authenticated issuance workflow and least-privilege roles.
- Revocation and renewal tested end to end.
- Monitoring, incident response, backup/recovery, and root rollover runbooks.
- Independent security assessment and explicit owner release approval.

## 11. Consequences

Genesis will have separate service and device trust domains, independent enrollment and revocation, and reduced compromise blast radius. The design adds operational complexity: two CA hierarchies, key ceremonies, certificate inventory, renewal, revocation, and recovery must be maintained.

**Decision status: PROPOSED.** No certificate authority or device trust has been deployed or installed.
