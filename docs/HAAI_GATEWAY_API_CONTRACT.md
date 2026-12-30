# GEN-HAAI-003 — Human Authority Gateway API Contract

**Document ID:** GEN-HAAI-003-API-001  
**Status:** DESIGN PROPOSAL — NOT IMPLEMENTED  
**Version:** 0.1.0  
**Branch:** `docs/gen-haai-003-gateway-api-contract`  
**Parent tracking issue:** #309  
**Security classification:** Internal engineering design

> This document defines a proposed service boundary. It is not an OpenAPI implementation, deployed API, security certification, or evidence that cross-process enforcement currently works. The Python Authority Gateway remains the intended sole owner of stateful grant lifecycle decisions. The .NET service must not create, consume, or revoke grants locally.

## 1. Purpose and invariants

The API connects trusted execution adapters to the Python Authority Gateway. It must preserve these invariants:

1. **Human authority is explicit and bounded.** An approval is bound to one canonical action, resource, target, payload digest, agent/workload identity, policy version, and validity window.
2. **Consent is not sufficient.** Independent policy and legality controls may deny an otherwise authenticated and approved request. The Gateway is an enforcement point, not a legal adjudicator; product policy and applicable law remain external constraints.
3. **Identity is server-derived.** The Gateway authenticates the calling workload from a mutually authenticated transport identity or equivalent trusted identity provider. It never accepts a caller-supplied `agentId`, `approverId`, role, tenant, or permission as proof of identity.
4. **The Gateway owns time.** Grant validity is checked against the Gateway's trusted clock. No request field may set or override authoritative time.
5. **The Gateway owns grant state.** Claim, revoke, checkpoint, and lifecycle transitions are atomic in the authoritative ledger.
6. **Fail closed.** Missing identity, stale policy, invalid signatures, unavailable storage, timeouts, malformed input, and ambiguous authorization results never authorize dispatch.
7. **Evidence follows enforcement.** Receipts describe decisions actually made by the Gateway. They cannot be fabricated by an agent or inferred from a client response.
8. **No exactly-once fiction.** A database transaction cannot atomically cover an arbitrary external side effect. The system must use idempotent downstream operations and durable dispatch/outcome reconciliation, and must report unknown outcomes honestly.

## 2. Trust boundaries and participants

- **Human approval interface / identity provider:** authenticates the human and captures an explicit approval over the canonical action and scope.
- **Agent workload:** requests an operation using a server-verifiable workload identity. Model-generated text and request parameters are untrusted.
- **.NET adapter:** validates contract shape and calls the Gateway. It is not an independent grant authority.
- **Python Authority Gateway:** authenticates workloads, resolves human delegation, evaluates policy, owns grant lifecycle, and produces signed decision evidence.
- **Policy decision source:** provides versioned policy. The Gateway enforces policy outside the model.
- **Trusted executor:** performs only the specific action represented by a successful claim and must call checkpoints before protected continuation.
- **Audit/receipt verifier:** verifies signatures and correlates receipts with Gateway records.

A model, agent, browser, plugin, or user-controlled request must never call a privileged executor directly around the Gateway.

## 3. Proposed transport and common rules

- Base path: `/v1/authority`.
- Transport: HTTPS only; production target is mutual TLS with workload identities (for example, SPIFFE-compatible identities) or an equivalent centrally verified workload identity mechanism.
- Authentication: the Gateway derives the authenticated principal from the validated TLS/session identity. A bearer token, if used, must be audience-bound, short-lived, scoped, and validated server-side. Never accept unsigned identity headers from a proxy or client.
- Authorization: Gateway policy is evaluated for every state transition. Authentication alone never grants permission.
- Content type: `application/json`; reject unsupported media types.
- Request size: bounded; proposed maximum 64 KiB for control-plane requests unless a documented requirement justifies less or more.
- JSON: UTF-8, duplicate object keys rejected, unknown security-critical fields rejected, canonicalization rules shared with the approved golden fixtures.
- Time: timestamps in receipts are Gateway-generated UTC. Client timestamps are informational only and never authoritative.
- Correlation: require a validated correlation identifier for tracing, but do not use it as an authorization credential.
- Idempotency: state-changing requests require an idempotency key scoped to authenticated workload + operation + grant. Same key/same request returns the recorded result; same key/different request returns `IDEMPOTENCY_CONFLICT`.
- Logging: never log credentials, private keys, raw bearer tokens, execution tokens, or unredacted sensitive payloads.

## 4. Endpoint proposal

### 4.1 Claim a grant

`POST /v1/authority/grants/{grantId}/claim`

Purpose: atomically consume an approved, active, unexpired grant for the exact bound action. Only an authenticated agent workload may claim.

Required headers:
- `Authorization` or mTLS workload identity, validated by the Gateway.
- `Idempotency-Key`: opaque, high-entropy request key.
- `Content-Type: application/json`.

Request body (illustrative):
```json
{
  "contractVersion": "1",
  "correlationId": "corr-synthetic-001",
  "payloadDigest": "64-character-lowercase-sha256-hex",
  "policyVersion": "policy-v1"
}
```

The authenticated workload identity is derived by the Gateway. The body does not contain authoritative `agentId`, `approverId`, `role`, or `referenceNow`. If an optional claimed agent label is retained for diagnostics, it is only compared with the authenticated identity and never trusted.

Success response (illustrative):
```json
{
  "decision": "APPROVED_FOR_EXECUTION",
  "reasonCode": "OK",
  "grantId": "grant-synthetic-001",
  "executionId": "exec-synthetic-001",
  "executionToken": "opaque-short-lived-secret",
  "checkpointRequired": true,
  "receipt": {
    "receiptId": "receipt-synthetic-claim-001",
    "decision": "APPROVED_FOR_EXECUTION",
    "issuedAt": "2026-12-30T00:00:00Z",
    "keyId": "authority-signing-key-v1",
    "signature": "base64url-signature"
  }
}
```

The execution token is a secret capability: return once, short-lived, audience-bound to the trusted executor, never log it, and store only a verifier/hash where feasible. The receipt must bind the full decision claims described in section 5, not merely the abbreviated response shown above.

A denied claim returns a stable denial response and no execution token. Duplicate claim, expired/revoked grant, invalid binding, wrong workload, stale policy, or unavailable authority must not dispatch.

### 4.2 Check an execution checkpoint

`POST /v1/authority/executions/{executionId}/checkpoint`

Purpose: revalidate the active execution before a protected continuation or consequential step.

Request body:
```json
{
  "contractVersion": "1",
  "checkpointId": "checkpoint-synthetic-002",
  "payloadDigest": "64-character-lowercase-sha256-hex"
}
```

The execution token is presented using a protected authorization mechanism and is never placed in a URL. The Gateway re-derives workload identity and verifies:
- execution token, audience, expiry, and binding;
- same authenticated workload as the claim;
- grant not revoked or expired;
- current policy still permits the exact operation;
- payload digest and execution scope remain unchanged;
- execution lifecycle is still eligible to continue.

A checkpoint response of anything other than explicit `ALLOW_EXECUTION_CONTINUE` blocks continuation. A transport timeout or unavailable Gateway is not an allow.

### 4.3 Revoke a grant

`POST /v1/authority/grants/{grantId}/revoke`

Purpose: revoke a grant through an authenticated human-authority path or separately authorized governance principal. An agent cannot revoke on behalf of a human merely by supplying an approver ID.

Request body:
```json
{
  "contractVersion": "1",
  "correlationId": "corr-synthetic-003",
  "reasonCode": "HUMAN_REVOKED"
}
```

The revoking principal is derived from the authenticated session and checked against policy. The Gateway atomically transitions the grant and records the prior lifecycle. Revocation prevents future claims and causes subsequent checkpoints to deny. Revocation cannot promise reversal of an already completed irreversible external action.

### 4.4 Record execution outcome

`POST /v1/authority/executions/{executionId}/outcome`

Purpose: record the trusted executor's observed terminal state. This endpoint records evidence; it does not grant new authority.

Allowed outcomes: `COMPLETED`, `FAILED`, `CANCELLED`, `OUTCOME_UNKNOWN`.

The request must be authenticated as the same trusted executor/workload or a specifically authorized outcome reporter. It includes a stable downstream operation reference and a digest of the observed result, not arbitrary claims that the operation succeeded.

If dispatch may have occurred but its outcome cannot be established, record `OUTCOME_UNKNOWN`. Never convert an unknown outcome into success based solely on an agent assertion.

## 5. Signed receipt requirements

A verifiable receipt must bind at minimum:

- schema and contract version;
- unique receipt ID and event type;
- human approver subject reference and identity-provider issuer;
- authenticated agent/workload subject and issuer;
- delegation/grant ID and delegation chain reference;
- action, resource, target, tenant boundary where applicable;
- canonical payload digest and scope digest;
- policy ID and immutable policy version/digest;
- decision and stable reason code;
- grant lifecycle state and execution ID;
- Gateway-generated issued/expiry timestamps;
- idempotency reference (non-secret);
- previous receipt/event hash where chained evidence is supported;
- signing key ID and cryptographic signature.

Use an approved signing algorithm and managed key lifecycle. Key rotation must preserve historical verification. Do not include secrets or unnecessary personal data in receipts. Receipt signing and verification must be independently tested. A hash chain alone is not proof of signer identity; signatures and protected key custody are required.

## 6. Stable decision and error vocabulary

Initial vocabulary (subject to contract review):

- `OK`
- `INVALID_REQUEST`
- `AUTHENTICATION_REQUIRED`
- `WORKLOAD_NOT_TRUSTED`
- `HUMAN_DELEGATION_INVALID`
- `APPROVER_MISMATCH`
- `AGENT_MISMATCH`
- `POLICY_DENIED`
- `STALE_POLICY`
- `APPROVAL_REQUIRED`
- `SELF_APPROVAL_FORBIDDEN`
- `OUTSIDE_SCOPE`
- `PAYLOAD_DIGEST_MISMATCH`
- `GRANT_NOT_REGISTERED`
- `GRANT_ALREADY_CONSUMED`
- `GRANT_REVOKED`
- `GRANT_EXPIRED`
- `GRANT_NOT_YET_VALID`
- `IDEMPOTENCY_CONFLICT`
- `EXECUTION_INACTIVE`
- `AUTHORITY_UNAVAILABLE`
- `OUTCOME_UNKNOWN`

Do not expose stack traces, database errors, secret values, or internal policy details to untrusted callers. Preserve a correlation reference for operator investigation.

## 7. Concurrency, retries, and external side effects

The Gateway must serialize grant claim/revoke transitions in its authoritative storage transaction. Concurrent claim tests must prove at most one successful claim. A replay must not cause a second dispatch.

For external side effects, use a durable execution state machine/outbox or equivalent design:
1. persist a unique execution intent and claim atomically;
2. dispatch only through the trusted executor using a downstream idempotency key;
3. checkpoint before each protected continuation;
4. persist observed result and receipt;
5. reconcile interrupted dispatches without blindly retrying non-idempotent operations.

The system cannot guarantee atomic exactly-once behavior across an arbitrary remote system. It must define per-adapter idempotency and reconciliation contracts. When a remote system cannot provide idempotency or reliable outcome lookup, require a human-controlled recovery path and report ambiguity.

## 8. Mandatory negative tests

- missing, invalid, expired, wrong-audience, or spoofed workload identity;
- client-supplied `agentId` / `approverId` does not match authenticated identity;
- delegation chain missing, invalid, expired, revoked, or wrong issuer;
- self-approval;
- action/resource/target/payload/scope mismatch;
- stale or unavailable policy source;
- client clock skew or forged client timestamp cannot extend validity;
- concurrent claims: exactly one accepted state transition;
- duplicate same idempotency key/same body returns recorded result without second dispatch;
- same idempotency key/different body is denied;
- revoked/expired grant denied at claim and at every required checkpoint;
- execution token replay, wrong workload, wrong audience, expiry, and tampering;
- Gateway/database/policy dependency outage and timeout fail closed;
- cancellation before claim, after claim, during dispatch, and during outcome reporting;
- executor crash before dispatch, after dispatch, and before receipt persistence;
- altered payload between claim and checkpoint;
- invalid/rotated receipt signing key, bad signature, and tampered receipt;
- log/telemetry redaction of all secrets.

## 9. Deployment and operational prerequisites

Before any production integration:
- reviewed OpenAPI 3.x document and JSON Schemas;
- authenticated service-to-service transport and workload identity issuance/rotation/revocation;
- separate human identity and delegation verification;
- policy source with immutable versioning and fail-closed availability semantics;
- hardened Gateway host, database isolation, backups, restore test, and least-privilege service identity;
- secret/key manager and signing-key rotation/recovery runbook;
- rate limits, request-size limits, replay/idempotency storage, audit integrity, monitoring, alerting;
- threat model and data classification updates;
- integration, authorization, concurrency, resilience, security, and recovery test evidence;
- independent security review and owner release approval.

No production credentials, paid services, public endpoint, or external enrollment are authorized by this design document.

## 10. Decisions still requiring review

1. Workload identity mechanism and issuer trust roots.
2. Human identity provider and proof-of-approval format.
3. Delegation chain representation and maximum delegation depth.
4. Policy engine integration and stale-policy semantics.
5. Receipt signature format and managed key provider.
6. Execution token format, audience, lifetime, and revocation mechanism.
7. Downstream idempotency/outbox strategy for each executor adapter.
8. Data retention, privacy, and evidence access rules.

## 11. Capability classification

| Capability | Classification | Evidence / limitation |
|---|---|---|
| Python Gateway in repository | IMPLEMENTED UNVERIFIED | Source exists; production service deployment and independent enforcement are not established here. |
| .NET stateless contract verifier | IMPLEMENTED UNVERIFIED | Source exists in PR #282; exact-head CI and quality gates remain unresolved. |
| .NET Gateway client abstraction | IMPLEMENTED UNVERIFIED | Interface exists; production HTTP adapter is explicitly absent. |
| Cross-process Gateway API | PLANNED | This document is a proposal only. |
| Workload identity federation for this path | PLANNED | Mechanism not selected or integrated. |
| Signed decision receipts for this path | PLANNED | Schema, key custody, and verifier not implemented. |
| Production agent enforcement | BLOCKED | Requires approved contract, implementation, tests, independent review, and release authorization. |

## 12. Change control

This proposal must be reviewed against the existing Python Gateway, .NET contracts, threat model, identity service, policy service, audit design, and repository governance before implementation. Any incompatible contract change requires a version increment and migration plan. The model or agent cannot alter this contract, grant itself permissions, or approve its own access.


## 13. Explicit migration delta against the current .NET adapter interface

Repository inspection of the current PR #282 source found that `GrantClaimRequest` currently contains `AgentId` and `ReferenceNow`, and `GrantCheckpointRequest` contains `ReferenceNow`. These fields are not acceptable as authoritative API inputs:

- `AgentId` is currently read from proposal JSON. Proposal content is untrusted and must not establish workload identity. The Gateway must derive the workload subject from authenticated transport credentials and compare any diagnostic claim rather than trust it.
- `ReferenceNow` is caller-controlled. It must be removed from the network contract and from authoritative .NET-to-Gateway requests. The Gateway's trusted clock determines issued-at, expiry, and revocation decisions.
- The .NET adapter may retain a local observation timestamp for diagnostics only, clearly marked non-authoritative and excluded from authorization decisions and signed authority receipts.

Before an HTTP adapter is implemented, revise the internal request DTOs and tests so that no caller-supplied agent identity or time value is serialized as an authority fact. This change must be made on a separately reviewed implementation branch, not silently folded into this documentation-only PR.

The current Python Gateway source also exposes Python methods rather than a reviewed HTTP API. Endpoint names in this document are proposed resource semantics; the eventual adapter must map them to existing Gateway operations without duplicating grant state or bypassing the Gateway's policy, identity, ledger, and executor boundaries.
