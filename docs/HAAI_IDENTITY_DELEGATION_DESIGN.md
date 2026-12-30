# GEN-HAAI-004 — Identity and delegation design

Status: PLANNED. Companion to issue #309 and the Gateway API proposal. No runtime capability is established.

## Baseline findings
At master e217dddaf40d712da104f16a5067bb87cda129bc, Identity TokenService issues HS256 user access tokens with subject, email, roles, issuer, audience, lifetime and jti. Program.cs validates issuer, audience, signature and lifetime, and checks Redis revocation when jti is present. Missing jti returns from the revocation callback without explicit rejection. This is a source observation, not proof of an exploitable path. TokenService does not itself include an explicit authentication assurance or transaction approval claim. Existing user tokens are not sufficient proof of action-specific approval or workload identity.

## Proposed trust model
- Human identity: validated issuer and stable subject; require current session, appropriate assurance and fresh action-specific confirmation for protected actions.
- Workload identity: separate issuer/trust domain, short-lived mutually authenticated credentials, explicit audience and workload registration. Evaluate SPIFFE-compatible mTLS as a candidate, not an adopted dependency.
- Approval issuer: separate privileged service verifies human entitlement and explicit confirmation, then signs a bounded grant. Agents cannot issue grants. Prefer asymmetric signatures so verifiers cannot mint approvals.
- Gateway: independently validates identity, issuer, audience, signature, expiry, revocation, policy and action binding; authoritative clock and ledger. No trust in model-generated identity or time.
- Executor: separate identity and resource credentials; only accepts a valid execution permit through an authenticated channel. Agent must not possess direct protected-resource credentials.

## Grant contract requirements
Bind version, issuer, audience, unique grant ID, human subject and issuer, workload subject and issuer, tenant, action, resource, target, canonical payload digest, policy digest, issued-at, not-before, expiry, and approval evidence reference. Use domain-separated canonical signed bytes and strict schema validation. Reject unknown critical fields, ambiguous encodings, unapproved algorithms and untrusted key IDs. Resolve keys only from configured trust roots. No raw personal data or secrets in evidence.

Initial scope: direct delegation only; no onward delegation. Grant consumption is atomic and single-use. Revocation denies future claims and checkpoints; already completed effects cannot be undone by revocation. No guarantee of instantaneous cancellation of in-flight external effects.

## Migration and acceptance
1. Define separate human, workload and executor authentication contexts.
2. Require mandatory token identifiers and fail closed on revocation-store errors for protected paths; assess existing identity compatibility before modifying it.
3. Define transaction confirmation and assurance evidence; do not infer MFA from a generic access token.
4. Remove authoritative caller identity/time fields from adapter DTOs.
5. Define signing key lifecycle, rotation, compromise response and historical verification.
6. Test wrong issuer/audience/subject, missing jti, revoked sessions, insufficient assurance, forged approval, cross-tenant access, changed payload, expired grant, self-approval, replay, concurrent claim, unavailable dependencies and direct executor access.
7. Require independent review and exact-commit test evidence before release.

## Open decisions
Identity provider, workload issuer, signing format, assurance freshness, grant lifetime, clock tolerance, tenant model and revocation propagation SLA require review. No new paid services, credentials, deployments or permission changes are authorized by this proposal.
