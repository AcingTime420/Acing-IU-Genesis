# GEN-HAAI-005 — Verifiable authority grants

Status: PLANNED. Companion to haai-authority-grant-v1.schema.json. This is a proposed new wire contract, not a replacement for the existing parity fixtures.

## Signature profile proposal
Use compact JWS with ES256 and a dedicated approval issuer key, protected typ genesis-authority-grant+jwt, alg ES256 and kid. Pin algorithm and issuer trust configuration; reject unknown headers, duplicate keys, detached payloads, untrusted key references and noncanonical encodings. Verify the original signed bytes before trusting claims. Use RFC 8785 canonical JSON for the proposed claims payload, subject to cross-language compatibility review. The existing action payload digest algorithm is separately versioned and must not silently change. Schema validation alone is insufficient. No signing keys or credentials are included.

## Enforcement
Validate schema with date-time format assertions enabled; enforce UTC timestamps, issuedAt <= notBefore < expiresAt, bounded lifetime, trusted Gateway time and configured clock tolerance. Resolve issuer, audience, human entitlement, workload identity, tenant, policy digest and exact action binding from trusted sources. Confirm approval evidence refers to the same action and human session. Direct delegation only. Reject self-approval and missing or unavailable authority. Atomically consume the grant in the authoritative ledger. Duplicate requests must never cause a second dispatch. Recheck revocation and policy at protected checkpoints. A signature proves issuer authenticity, not legal entitlement or execution success.

## Lifecycle
Proposed states: REGISTERED, CLAIMED, REVOKED, EXPIRED. Execution outcomes are separate. Terminal states cannot restore a grant to active status. Revocation after claim blocks subsequent protected checkpoints, not already completed effects. Use durable evidence and explicit outcome-unknown reconciliation.

## Negative test specifications
G01 malformed or duplicate JSON; G02 unknown field; G03 invalid digest; G04 wrong signature or algorithm; G05 unknown or revoked signing key; G06 wrong issuer/audience; G07 wrong workload or tenant; G08 mismatched action/resource/target/payload; G09 stale policy; G10 missing or mismatched approval evidence; G11 invalid timestamp ordering or excessive lifetime; G12 expired or not-yet-valid grant; G13 caller clock manipulation; G14 revoked grant; G15 concurrent claims and replay; G16 dependency failure; G17 onward delegation; G18 direct executor bypass; G19 key rotation and historical receipt verification. All denial cases must demonstrate no unauthorized dispatch. Tests are specified, not executed.

## Review gates
Confirm JWS profile, canonicalization, identity and key custody, lifetime bounds, revocation semantics and migration against PR #282 before implementation. No deployment, new credentials or production integration authorized.