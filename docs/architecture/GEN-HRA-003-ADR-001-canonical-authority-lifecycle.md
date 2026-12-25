# GEN-HRA-003-ADR-001 — Canonical Authority Lifecycle Ownership

**Status:** PROPOSED — decision gate open; not adopted  
**Version:** 0.1.0  
**Date:** 2026-12-25  
**Owners:** Project Owner / Genesis Engineering  
**Related:** GEN-HRA-001, GEN-HRA-002, GEN-HRA-CON-001, GEN-HRA-ARCH-001  
**Scope:** Human Authority Gateway and connected authority prototypes only

## 1. Decision to be made

Select exactly one service as the durable owner of each grant lifecycle: registration, approval, claim, consumption, revocation, expiry evaluation, checkpoint state, terminal outcome, and authoritative audit event sequence.

A client, UI, model, agent, verifier, or downstream adapter MUST NOT maintain a competing authoritative grant state.

This ADR does not adopt a production architecture or authorize deployment. It records the evidence-based candidate and the gates needed before implementation.

## 2. Verified repository facts

The GEN-HRA-002 inspection identified three relevant candidates:

1. **Python P2-01 Gateway (PR #280, head c12678b98714749bc523cbdec5837971b139ecee):** a Python library with canonical payload validation, identity/policy provider interfaces, a same-host SQLite lifecycle ledger, transactional single-use claims, expiry, revocation, checkpoints, and executor callback. It has no inspected HTTP server/API surface. PR #280 reports 47 Gate-04 tests passed on its stated Windows candidate; this assessment did not rerun them.
2. **.NET 10 local HTTP/PostgreSQL prototype (PR #245, head a432e1c512201b8704214c525768d4e816ea9259):** a Development/Test-only HTTP service with authenticated human/agent principals, owner-bound proposal/decision/grant/revoke/execute endpoints, transactional PostgreSQL lifecycle, idempotency, and evidence. It implements a constrained document-append action, not a general external action executor. PR #245 reports historical hosted/local validation; this assessment did not rerun it.
3. **.NET 8 parity/client candidate (PR #282, head 3923ec14007611332073b183e32eeba0659f8ab4):** stateless canonical contract verification and an `IPythonAuthorityGatewayClient` abstraction for stateful claim/checkpoint operations. Its own source states that the production HTTP adapter is not included. PR #282 reports 50 Python and 7 .NET local tests; this assessment did not rerun them.

PR #250 introduces a separate narrow internal reimbursement approval workflow with its own PostgreSQL records and UI. Its description expressly keeps document append separate. It is another domain-specific workflow candidate, not evidence that a single cross-domain authority lifecycle has already been established.

The PRs are draft/open candidates and have not been treated as merged or deployed by this ADR. Any apparent merge SHA metadata is not proof of merged state; the PR state and base/head relationship must be checked directly before promotion.

## 3. Options

### Option A — Python Gateway owns lifecycle; .NET is a stateless authenticated adapter

**Advantages**
- Retains the richer generic action contract, canonical digest, and Python claim/checkpoint/revocation semantics.
- The .NET parity verifier can validate the shared wire profile.
- Avoids porting the Python state machine immediately.

**Risks / work**
- Requires a versioned Python service/API and production-grade transport, workload identity, service authentication, rate limits, timeouts, and observability.
- Requires a supported durable shared-state topology. The existing same-host SQLite ledger cannot be silently treated as a multi-host database.
- Existing .NET PostgreSQL proposal/grant/execute lifecycle must be removed from the integrated path or explicitly isolated as a legacy/demo-only implementation; it cannot remain a second authority.
- A service boundary and an executor boundary must be independently threat-modelled. The adapter cannot claim independent enforcement merely because it calls another process.

### Option B — .NET 10 HTTP/PostgreSQL service owns lifecycle; Python is reference/test tooling

**Advantages**
- Starts from the existing authenticated HTTP and PostgreSQL transactional boundary.
- Avoids introducing a new Python network service and separate SQLite availability/recovery problem.
- Fits existing ASP.NET Core, PostgreSQL, and integration-test infrastructure.

**Risks / work**
- The inspected .NET service currently implements a narrow document-append workflow and does not yet implement the complete generic Python grant/checkpoint contract.
- Must port or equivalently implement canonical payload validation, digest parity, revocation checkpoint semantics, terminal outcomes, and safe uncertain-outcome behavior.
- Must avoid turning the Python implementation into a second runtime grant authority.
- The existing .NET 8 verifier and .NET 10 host need one supported runtime strategy.

### Option C — Keep both as independent authority systems

**Rejected for integrated product use.** This duplicates state, policy decisions, revocation truth, recovery procedures, evidence lineage, and incident response. It makes contradictory authorization outcomes possible and violates the single-authority-owner requirement.

## 4. Provisional direction

**Preferred candidate for the next integration proof: Option B (.NET 10/PostgreSQL lifecycle owner), subject to a parity-and-enforcement spike.**

Rationale: the inspected .NET 10 candidate is the only inspected path already exposing an authenticated HTTP API and transactional PostgreSQL workflow. This is an evidence-based implementation starting point, not proof that it is more secure or production-ready than the Python Gateway.

The Python P2-01 implementation remains a reference implementation and contract test oracle during the spike. It MUST NOT be wired as a second production grant ledger. Before any final adoption, demonstrate exact parity for approved contract vectors and lifecycle cases, or document any deliberate and owner-approved semantic differences.

If the .NET candidate cannot satisfy the generic contract without weakening its current controls, reopen the ADR and evaluate Option A rather than forcing the design.

## 5. Canonical ownership invariants

Regardless of the selected option:

1. One durable service owns grant state transitions.
2. Human approval is a distinct authenticated event; the requesting agent cannot approve itself.
3. The approval binds exact subject, agent, resource, target, action, material parameters, purpose (once adopted), scope, policy version, correlation, and validity.
4. Claim is atomic and single-use; idempotent retry returns the original result and cannot create a second effect.
5. Revocation and expiry are checked at the execution boundary and before each subsequent side effect.
6. Unknown authority state, unavailable storage, failed audit persistence, identity uncertainty, stale policy, or unverifiable checkpoint fails closed for new protected effects.
7. A timeout after a downstream call is an uncertain outcome, not proof of failure. Reconcile with the original idempotency key and provider before retry.
8. The downstream executor receives only the immutable, approved payload and a narrowly scoped execution context.
9. UI state, local cache, model output, device posture, and client-supplied grant state are never authoritative.
10. Evidence is minimized, access-controlled, and independently verifiable; append-only database triggers alone are not cryptographic tamper evidence.

## 6. Mandatory proof before implementation promotion

- Same golden proposal/grant vectors produce identical digest and accept/deny decisions in Python and .NET.
- Exact negative cases: missing/unknown/duplicate fields, altered action/resource/target/parameters/scope, self-approval, wrong actor, wrong correlation, stale policy, invalid timestamps, expiry boundaries, replay, and idempotency-key conflict.
- Concurrent claim race proves exactly one successful claim.
- Revocation before claim, after claim but before dispatch, during execution, and after completion has documented outcomes.
- Executor checkpoints before each side effect; failure at any checkpoint prevents subsequent side effects.
- Unavailable identity, policy, ledger/database, audit, or adapter produces no protected effect.
- External effect timeout is reconciled without duplicate execution.
- Tenant/resource ownership tests prevent cross-principal and cross-organization access.
- Evidence read/export access is separately authorized and audited.
- Exact candidate CI and local evidence include commit SHA, runtime, dependency lock state, commands, exit codes, and sanitized outputs.
- Independent human security review and explicit owner approval precede adoption or release.

## 7. Consequences

No production API, migration, deployment, or permission change is authorized by this ADR. The next implementation slice is a disposable, synthetic-data-only parity proof in an isolated feature branch. Existing owner worktrees and candidate branches must remain untouched.

## 8. Approval

- Architecture owner: PENDING
- Security reviewer: PENDING
- Independent human reviewer: PENDING
- Founder / Project Owner adoption: PENDING

Until these decisions are recorded, this ADR remains PROPOSED.
