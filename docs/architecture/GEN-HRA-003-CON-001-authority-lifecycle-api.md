# GEN-HRA-003-CON-001 — Canonical Authority Lifecycle API Contract

**Status:** PROPOSED / DESIGN BASELINE — not implemented  
**Version:** 0.1.0  
**Date:** 2026-12-25  
**Related ADR:** GEN-HRA-003-ADR-001  
**Data policy:** Synthetic test data only until privacy, retention, and identity controls are approved.

## 1. Contract purpose

Define the minimum versioned service-to-service contract required to bind a human decision to one exact protected action and enforce that decision at execution time.

This is an internal API design. It is not a public API, legal signature service, identity proofing service, or production deployment authorization.

## 2. Trust boundaries

- **Human interface:** displays an immutable proposal and obtains an explicit decision from an authenticated human.
- **Identity provider:** authenticates human, agent, and service identities. It is the source of principal status and authentication strength.
- **Authority lifecycle service:** sole durable owner of proposals, decisions, grants, claims, revocations, checkpoints, outcomes, and audit event sequence.
- **Policy decision point:** evaluates current policy independently of agent-supplied claims.
- **Executor:** performs the protected effect only after a valid execution capability/checkpoint.
- **Evidence reader/exporter:** separately authorized read-only role; not an execution principal.

The AI model, UI client, agent, and device-posture signal are untrusted inputs. Device posture may inform policy but never substitutes for human approval.

## 3. Transport and service authentication

Proposed transport: HTTPS only, TLS 1.2+ (prefer TLS 1.3), with authenticated workload identity (mTLS or an approved OIDC workload-token profile). Do not use a static shared bearer token as the sole production service identity.

- Human and agent credentials are never forwarded to downstream providers.
- Human approval requests require a fresh authenticated human session and step-up/MFA when policy requires it.
- Service-to-service identity is distinct from human identity and agent identity.
- Bind every request to authenticated service principal, tenant, and allowed operation.
- Enforce request-size limits, strict content types, bounded timeouts, replay protection, and rate limits.
- Never log Authorization headers, cookies, raw credentials, material action payloads, or execution tokens.
- No network listener, production hostname, certificate, or secret is provisioned by this specification.

## 4. Common envelope

All JSON objects are closed: undeclared fields are rejected. Duplicate JSON member names are rejected before model binding. UTF-8 is required. Maximum request size 64 KiB unless a narrower endpoint limit applies. Maximum nesting 24 and structural node count 8,192. Timestamps are RFC 3339 with explicit UTC offset; ambiguous local timestamps are rejected. Identifiers follow the current Genesis bounded identifier profile. The canonical digest profile must be defined once and cross-language tested.

Required correlation headers:
- `Content-Type: application/json`
- `X-Genesis-Contract-Version: 1`
- `X-Correlation-ID: <opaque bounded identifier>`
- `Idempotency-Key: <opaque bounded identifier>` for state-changing operations.

The service generates authoritative timestamps. Client-supplied timestamps are never used as the source of truth for issuance, expiry, revocation, or claim ordering.

## 5. Proposal object

Required members:
- `proposalId` — server-generated opaque identifier.
- `tenantId` — authenticated tenant context; never trusted from body alone.
- `subjectId` — human/account/resource owner on whose behalf action is proposed.
- `requesterAgentId` — authenticated requesting agent.
- `resourceType`, `resourceId` — exact protected resource.
- `target` — exact action target.
- `action` — allow-listed action identifier.
- `materialParameters` — exact parameters that materially affect the effect.
- `purpose` — required purpose identifier and human-readable explanation.
- `scope` — bounded actions/resources/targets and maximum invocation count (must equal 1 for this baseline).
- `policyVersion` — current policy version evaluated by the authority service.
- `payloadDigest` — digest of the canonical bound fields.
- `createdAt`, `expiresAt` — service-generated UTC timestamps.
- `status` — `PENDING`, `APPROVED`, `REJECTED`, `EXPIRED`, `REVOKED`, `CLAIMED`, `COMPLETED`, `FAILED`, or `OUTCOME_UNKNOWN` as a derived read model only.

The immutable digest binds subject, requester agent, tenant, resource type/id, target, action, material parameters, purpose, scope, policy version, and contract version. Correlation is separately bound to the stored proposal record. Canonicalization rules and cross-language test vectors must be frozen before implementation.

## 6. Human decision

`POST /internal/v1/authority/proposals/{proposalId}/decision`

Request:
- `decision`: `APPROVE` or `REJECT`.
- `reviewedPayloadDigest`: exact digest displayed to the human.
- `decisionNonce`: one-time server-issued challenge bound to human session, proposal, digest, and expiry.
- `reasonCode`: optional bounded structured reason; no free-form sensitive text by default.

Rules:
- Authenticated principal must be the authorized human subject or a separately policy-authorized approver.
- Requesting agent and approval service identity cannot satisfy the human approver requirement.
- The digest must match the current immutable proposal and the digest the UI displayed.
- Silence, timeout, receipt, view, acknowledgement, or default selection is not approval.
- Decision is immutable; a changed proposal requires a new proposal and new human decision.
- Approval is rejected if the proposal expired, policy is stale, resource ownership changed, or required identity/MFA assurance is absent.
- Rejection creates no executable grant.

## 7. Grant claim

`POST /internal/v1/authority/grants/{grantId}/claim`

Request:
- `proposalId`
- `payloadDigest`
- `authenticatedAgentId` is derived from the authenticated workload/agent credential, not accepted as authority from the body.
- `executorId` — registered executor identity.
- `idempotencyKey` — original key for this action attempt.

Response on first successful claim:
- `claimId`
- `executionCapability` — opaque, short-lived, audience-bound capability returned only to the authenticated executor; store only a hash server-side where feasible.
- `expiresAt`
- `checkpointRequired: true`

Rules:
- One atomic transition from `APPROVED` to `EXECUTING`; only one concurrent claimant wins.
- Same authenticated principal + same idempotency key + same fingerprint returns the original claim result without another invocation.
- Same key with different payload returns `409 IDEMPOTENCY_CONFLICT`.
- A different key after claim does not create another grant use.
- Disabled principal, stale policy, expired/revoked grant, digest mismatch, or wrong audience denies.
- A claim never itself executes the external effect.

## 8. Execution checkpoint

`POST /internal/v1/authority/executions/{claimId}/checkpoint`

Request:
- `executionCapability` in an authorization header; never in logs or query strings.
- `stepId` — stable bounded identifier for the next side-effecting step.
- `payloadDigest` — original digest.
- `idempotencyKey` — original operation key.

Response:
- `decision`: `CONTINUE` or `STOP`.
- `reasonCode`: stable non-sensitive code.
- `checkedAt`: service-generated UTC time.
- `policyVersion`.

Rules:
- Re-authenticate executor identity and validate audience, capability, claim state, digest, policy, expiry, and revocation on every checkpoint.
- Check immediately before each side effect, including after queue wait and before retry.
- Unknown state, unavailable authority, policy, or revocation store returns STOP.
- A checkpoint authorizes only the next declared step; it does not permit scope expansion.
- Execution capability is not a general bearer permission and cannot be reused for another proposal, resource, action, tenant, or executor.

## 9. Revocation

`POST /internal/v1/authority/grants/{grantId}/revoke`

Request:
- `reasonCode` — bounded enum.
- `expectedGrantVersion` — optimistic concurrency precondition.

Rules:
- Only the authorized human owner or explicitly delegated revoker may revoke.
- Revocation is durable and monotonic; no reactivation.
- A revoke/claim race is serialized by the lifecycle store. Exactly one ordering is recorded.
- Future checkpoints return STOP after revocation commits.
- Notification is best-effort; checkpoint state is authoritative.
- Revocation prevents future effects but does not imply reversal of completed effects.
- In-flight effect status is `OUTCOME_UNKNOWN` until the executor/provider is reconciled.

## 10. Outcome and reconciliation

`POST /internal/v1/authority/executions/{claimId}/outcome`

Allowed outcomes: `COMPLETED`, `FAILED_NO_EFFECT`, `OUTCOME_UNKNOWN`, `STOPPED_REVOKED`.

The executor submits a provider receipt/reference and a digest of minimal result metadata. The authority service stores the result and audit event atomically. Raw provider payloads and sensitive result data are not copied into the authority ledger by default.

`GET /internal/v1/authority/executions/{claimId}/reconcile`

Read-only, executor-scoped. Returns recorded outcome and whether provider reconciliation is required. Reconciliation uses the original provider idempotency key and never silently creates a new attempt.

## 11. Evidence

Evidence records include:
- proposal and grant opaque references;
- tenant-scoped actor/service references;
- action/resource references and digest;
- decision and policy version;
- service-generated timestamps;
- claim/checkpoint/revocation/outcome transitions;
- stable result codes;
- integrity metadata and evidence schema version.

Evidence excludes credentials, execution capabilities, raw sensitive parameters, cookies, session tokens, and model chain-of-thought. Access/export requires a separate read-only permission and produces an audited access event. A database append-only trigger is not sufficient proof against a privileged storage administrator; independent integrity protection/export must be designed.

## 12. Error contract

Stable response classes:
- `400 INVALID_REQUEST` — malformed/undeclared/duplicate member or invalid contract.
- `401 AUTHENTICATION_REQUIRED` — missing/invalid authenticated principal.
- `403 AUTHORITY_DENIED` — authenticated but not authorized, wrong subject/scope, policy denial.
- `404 NOT_FOUND` — no disclosure of foreign resource existence.
- `409 STATE_CONFLICT` — stale version, consumed/revoked grant, replay or idempotency conflict.
- `413 REQUEST_TOO_LARGE`.
- `429 RATE_LIMITED`.
- `503 AUTHORITY_UNAVAILABLE` — fail closed; no protected effect.
- `504 OUTCOME_UNKNOWN` — only where an external effect may have occurred and reconciliation is required.

Error responses contain stable codes and correlation IDs only; no SQL, stack trace, credential, policy secret, or internal exception text.

## 13. Mandatory contract test matrix

1. Canonical digest parity for Unicode, decimals, arrays, nested objects, and key order.
2. Missing, extra, duplicate, malformed, oversized, over-depth, and invalid UTF-8 payloads.
3. Subject/tenant/resource/target/action/purpose substitution.
4. Self-approval, wrong human, wrong agent, wrong executor, wrong audience.
5. Explicit reject, stale digest, stale policy, ownership change, and expired proposal.
6. Claim race with N concurrent workers: exactly one winner.
7. Idempotent replay with same key/body; conflict with same key/different body; new key after consumption.
8. Revocation before claim, claim/revoke race, after claim before dispatch, during multi-step execution, and after completion.
9. Identity, policy, database, audit, and adapter outage; every protected side effect prevented unless already externally committed.
10. Provider timeout and uncertain outcome; reconciliation with original idempotency key; no duplicate effect.
11. Cross-tenant and cross-resource access denial, including evidence reads.
12. Evidence read/export authorization and audit; redaction and retention behavior.
13. Cancellation, shutdown, worker restart, backup/restore, and key rotation.
14. Exact hosted CI on immutable candidate SHA.

## 14. Compatibility and migration constraints

- Do not change existing public `/v1/authority` routes in this design-only phase.
- The proposed `/internal/v1/authority` namespace is not implemented and must not be exposed before service authentication and network policy exist.
- Do not migrate, drop, reset, or dual-write either SQLite or PostgreSQL authority tables.
- No automatic cross-ledger import is permitted. A migration requires a separate reviewed mapping, backup, dry run, reconciliation, rollback, and owner authorization.
- Do not store the same grant lifecycle independently in Python and .NET.
- The existing document-append, reimbursement, and generic Python Gateway workflows remain separately scoped until a reviewed adapter and domain-specific contract are implemented.

## 15. Implementation gate

This contract is a proposed design baseline. It is not an OpenAPI implementation, runtime behavior, security certification, or production authorization. Implementation requires adoption of GEN-HRA-003-ADR-001, exact source baseline reconciliation, a threat-model review, and an approved isolated feature branch.
