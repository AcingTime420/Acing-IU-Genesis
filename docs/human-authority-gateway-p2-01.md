# Human Authority Gateway MVP core

P2-01 implements a Python enforcement boundary with a transactional, same-host SQLite ledger. It is ready for isolated validation under AIU-GEN-ALPHA-0001 Articles IX, XI, XIII, XIV, and XXXIII. Its evidence applies to this Python component and the tested adapters. The deployed .NET gateway, real identity and policy providers, commercial actions, multi-host storage, and operational recovery need separate integration evidence.

## Composition and operation

- Instantiate `AuthorityLedger` using a dedicated local database in an OS-restricted directory, a stable secret HMAC key from the deployment's secret store, and the host UTC clock. Call `initialize()` before serving requests. All workers require the same database and key. A key mismatch denies access. Back up the ledger using a consistent SQLite backup and maintain controlled key recovery. It uses an independent schema and requires a reviewed cutover for any existing grant ledger.
- Supply a trusted `AuthorityProvider` and a trusted, fixed executor to `AuthorityGateway`. Authenticate credentials at each boundary and on every checkpoint. Identity, human approval, revoker roles, tenant boundaries, and resource authority come from the provider. Require fresh policy for each operation and use disjoint principal identities. Use a separate ledger and key per independently administered trust scope before supporting multiple tenants.
- An authorized human reviews the canonical proposal and submits its approved grant through `approve`. A distinct authenticated agent identified in the proposal calls `execute` with that proposal, its registered grant, and an idempotency key. Only the transaction winner can dispatch. Feed the executor's immutable canonical payload directly into the action adapter, with exact numeric handling and no unbound additions to the action. Only the executor's authenticated integration may use `execution_id` as its stable downstream idempotency key.
- The gateway calls a checkpoint immediately before dispatch. The adapter calls the same checkpoint before every subsequent side-effecting step, including after any queue wait and before sending a retry. The ledger provides durable revocation; the optional wake-up is best-effort and must be bounded by the adapter. A checkpoint and an external side effect have separate commit boundaries. Use provider idempotency or fencing for that interval and treat irreversible effects as potentially completed until confirmed.
- Handle `OUTCOME_UNKNOWN` by reconciling the provider and authority ledger. The original grant remains consumed. Preserve the ledger and correlated audit, including the original lifecycle on revocation. If storage or auditing fails, disable protected dispatch and pause affected queues until the operator verifies recovery. Preserve all later consumption and revocation records when restoring a backup. A cancelled or failed adapter call can leave prior external steps in place.

## Wire contract and digest profile

The bounded UTF-8 request is a JSON object. These envelope and scope fields are closed.

| Object | Required members | Optional members |
|---|---|---|
| Action proposal | `correlationId`, `subjectId`, `agentId`, `resource`, `target`, `action`, `materialParameters`, `scope`, `policyVersion` | `deviceContext` |
| Approval grant | `grantId`, `correlationId`, `approverId`, `payloadDigest`, `policyVersion`, `scope`, `decision`, `revocationState`, `issuedAt`, `expiresAt` | |
| Scope | `allowedActions`, `allowedResources`, `allowedTargets`, `maxInvocations` | |

Material parameters and device context are JSON objects. Device context is discarded before policy and dispatch. Approval scope equals the bound scope, which must include the exact action, resource, and target and permit a single invocation. Validity is issuance-inclusive and expiry-exclusive. Genesis v1 hashes UTF-8 JSON for the eight bound fields, excluding correlation and device metadata. Correlation binds independently through the registered grant. Canonicalization sorts object keys by Unicode code point, preserves array order and Unicode code points, and serializes exact decimal numbers without exponent notation and without redundant digits. Decimal exponents are bounded to −128 through +128. Duplicate members, unsupported Unicode, malformed JSON, and oversized or over-deep input fail validation. This profile is Genesis-specific. Use the shared digest implementation or verify client compatibility with profile test vectors.

## Audit and review

Grant and correlation references and actor identifiers are domain-separated HMACs. Fixed outcome codes, UTC time, and prior lifecycle go to the SQLite audit table. The audit contains no material parameters, credentials, worker tokens, idempotency keys, device metadata, or exception text. Raw payloads and grant identifiers are still inputs and must stay out of adapter logs. Export only through a privileged, scoped reader. Access to change the SQLite file is a trusted operator boundary. Retention, tamper-evident export, provider redaction, and the production rollback drill need operational verification.

```powershell
python -m pytest -v tests/test_authority_gateway_gate04.py
```

| Case family | Test coverage |
|---|---|
| TC-RPL-01 and TC-RPL-02 | Reopened-ledger replay, alternate retry keys, and four spawned worker processes racing a single grant |
| TC-DRF-01 and TC-DRF-02 | Each digest-bound field, nested parameters, canonical key order, decimals, array order, and non-authorizing device context |
| TC-EXP-01 through TC-EXP-03 | Issuance and expiry boundaries, and expiry between initial evaluation and transactional claim |
| TC-REV-01 through TC-REV-04 | Before claim, between claim and dispatch, during execution with wake-up failure, and after successful or failed dispatch |
| Additional cases | Closed schemas, distinct authenticated human approval, policy refresh, forged or changed grants, misconfigured audit key, corrupt or missing storage, audit rollback, and redaction |

Collect Git SHA and branch, Python and pytest versions, stdout/stderr, outcomes, and manifest checksums as E4 for the exact checkout. E5 review, E6 independent review, and Founder sign-off remain pending until attributable decisions are recorded. Operate under the deployment's approved controls.
