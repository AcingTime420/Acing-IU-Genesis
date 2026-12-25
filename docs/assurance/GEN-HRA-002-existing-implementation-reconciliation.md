# GEN-HRA-002 — Existing Implementation Reconciliation & Security Verification

**Status:** READ-ONLY REPOSITORY RECONCILIATION COMPLETE; runtime verification BLOCKED in this environment  
**Version:** 0.1.0  
**Assessment date:** 2026-12-25  
**Scope:** Canonical Genesis repository, default branch, and relevant open Human Authority Gateway candidates  
**Related instruments:** GEN-HRA-CON-001, GEN-HRA-001, GEN-HRA-ARCH-001  
**Authority:** Documentation and read-only source inspection only; no merge, deployment, production migration, or live action execution.

## 1. Executive determination

Genesis contains substantive Human Authority prototypes, not merely conceptual documentation. The inspected candidates include:

- A Python Human Authority Gateway with closed request contracts, SHA-256 binding, authenticated principal/policy interfaces, a single-use SQLite grant ledger, replay protection, expiry, revocation, checkpoint hooks, and correlated pseudonymized audit.
- A separate .NET 10 local HTTP/PostgreSQL prototype with human-owned documents, agent proposals, owner decisions, single-use grants, revocation, idempotency, and evidence records.
- A .NET 8 stateless cross-language contract verifier and service abstraction intended to call the Python Gateway for stateful grant claim/checkpoint operations.

These are **separate candidate workstreams**, not one verified, deployed, integrated authority service. The production HTTP adapter from the .NET service abstraction to the Python Gateway is explicitly absent. The relevant pull requests remain open drafts. No merge, deployment, real identity-provider integration, or independent human assessment is established by this inspection.

**Overall GEN-HRA-002 status: PARTIAL / IMPLEMENTATION UNVERIFIED.** Source-level protections are present in prototypes. Several requirements are partial or unsupported; runtime tests could not be executed through the read-only GitHub connector.

## 2. Repository and candidate baseline

Repository: https://github.com/AcingTime420/Acing-IU-Genesis  
Verified default branch: `master`  
Default-branch head inspected: `8452ad94cb7ddeb9bc122fb5f4b403f05543ac27`  
Visibility: public  
Working branch for this assessment: `governance/gen-hra-001-human-authority-rights`

The governance branch is three commits ahead of master and zero commits behind it. Its three draft GEN-HRA documents were read back successfully.

Relevant open pull requests observed:

| PR | Candidate | State at inspection | Relevance |
|---|---|---|---|
| [#280](https://github.com/AcingTime420/Acing-IU-Genesis/pull/280) | P2-01 Python Human Authority Gateway MVP | Open, draft | Python gateway, SQLite ledger, Gate-04 evidence |
| [#245](https://github.com/AcingTime420/Acing-IU-Genesis/pull/245) | Human Authority local workflow stabilization | Open, draft | .NET 10 HTTP/PostgreSQL prototype, native Windows workflow |
| [#282](https://github.com/AcingTime420/Acing-IU-Genesis/pull/282) | Cross-language contract parity | Open, draft | .NET 8 stateless verifier, Python Gateway client interface, golden fixtures |
| [#279](https://github.com/AcingTime420/Acing-IU-Genesis/pull/279) | Architecture/assurance reconciliation | Open, draft | Describes candidate baseline and release gaps |

The inspected master README still describes the earlier Guardian/Android feature set as its primary feature-status inventory. The inspected root `ARCHITECTURE.md` likewise describes an older Android security-platform architecture and lists the auth service as a stub. This conflicts with the later Human Authority candidate work and should be reconciled through the existing documentation candidate rather than by silently overwriting master.

## 3. Evidence inspected

Read-only source inspection included:

- Python `acing_iu/authority_contract.py`, `acing_iu/authority_gateway.py`, and `acing_iu/authority_storage.py` from PR #280's head.
- `tests/test_authority_gateway_gate04.py` from PR #280's head.
- `docs/human-authority-gateway-p2-01.md` from PR #280's head.
- .NET 10 `backend/HumanAuthority/Program.cs`, `LocalAuthorityListener.cs`, `AuthorityDatabase.cs`, `AuthorityEndpoints.cs`, and `database/migrations/001_human_authority.sql` from the PR #245 candidate branch.
- .NET 8 `HumanAuthorityService.cs`, `HumanAuthorityContractVerifier.cs`, `AuthorityCanonicalizer.cs`, and `.github/workflows/authority-parity.yml` from PR #282's head.
- `tests/HumanAuthority.IntegrationTests/AuthorityFixture.cs` from the PR #245 candidate branch.
- Current master `README.md` and `ARCHITECTURE.md`.

No local checkout, build, database, emulator, or execution endpoint was available through this GitHub-only inspection. Therefore no fresh test execution is claimed.

## 4. Requirement traceability matrix

Status meanings: **PARTIAL** = relevant implementation exists but material acceptance criteria remain unmet; **IMPLEMENTED UNVERIFIED** = source implementation exists but this assessment did not execute or independently validate it; **UNSUPPORTED** = no supporting implementation was found in inspected scope.

| Requirement | Finding | Status | Remaining acceptance evidence |
|---|---|---|---|
| HRA-001 Separate authentication, authorization, consent, acknowledgement, acceptance, execution | Python Gateway separates authenticated human approval, agent execution, and policy operations. .NET API separates proposal, decision, grant, and attempt. A universal consent/acknowledgement/contract-acceptance state model is not implemented. | PARTIAL | Unified state contract and negative transition tests; UI/API parity. |
| HRA-002 Explicit action-specific authorization | Python approval is bound to canonical action fields. .NET prototype limits action to document append and owner decision. | IMPLEMENTED UNVERIFIED | Runtime verification on exact candidate; expand only for explicitly supported action classes. |
| HRA-003 Bind subject, actor/delegate, action, resource, purpose, scope, validity, policy | Python binds subject, agent, resource, target, action, material parameters, scope, policy version, digest, correlation, expiry. Purpose and explicit delegate chain are absent. .NET binds proposal/document/agent/owner/version/expiry for its narrow append action. | PARTIAL | Add purpose where required; formalize delegate semantics; contract parity and substitution tests. |
| HRA-004 No implicit approval from silence, inactivity, receipt, defaults | API requires explicit `approved` or `rejected` decision; no user-interface behavior was inspected. | PARTIAL | UX review and tests for silence, defaults, preselection, navigation, and decline. |
| HRA-005 Material action disclosure before approval | .NET proposal contains operation, text, expected version, and expiry; audit captures action tuple. User-facing disclosure and reversibility are not verified. | PARTIAL | Interface review, content completeness tests, accessibility and comprehension review. |
| HRA-006 Decline is a supported non-execution outcome | .NET decision API accepts rejected; Python rejects non-approved grant decisions. | IMPLEMENTED UNVERIFIED | Execute rejection-path integration test and verify no side effect. |
| HRA-007 Delegation cannot exceed parent authority | Agent identity and narrow scope are bound, but no parent-child delegation chain or re-delegation policy was found. | UNSUPPORTED | Delegation schema, issuer authority, attenuation rules, and escalation tests. |
| HRA-008 Revocation and expiry checked at execution boundary | Python ledger checks expiry at claim/checkpoint and persists revocation; .NET prototype checks grant state/expiry in transactional execution path. | IMPLEMENTED UNVERIFIED | Fresh race/expiry tests on exact integrated candidate; verify stale cache and outage behavior. |
| HRA-009 In-flight and completed-action semantics | Python exposes adapter checkpoints and documents downstream cancellation/fencing limits. .NET append executes within its own database transaction. External side-effect semantics are not proven. | PARTIAL | Concrete executor adapter, checkpoint-before-each-side-effect tests, timeout/uncertain outcome reconciliation. |
| HRA-010 Requesting agent cannot solely evaluate/enforce own authority | Python uses a separate human principal for approval and a policy provider; the Gateway is the same logical authority boundary as the caller's execution flow. .NET 8 service delegates claim/checkpoint to a Python client interface, but the production adapter is expressly absent. | PARTIAL | Independently deployed enforcement boundary or demonstrably isolated executor enforcement; production adapter and trust-boundary assessment. |
| HRA-011 Required verification failure fails closed | Python maps malformed/unavailable ledger, bad audit key, policy denial, stale policy, replay, and revoked grant to denial. .NET API middleware maps unavailable service/dependencies to 503. | IMPLEMENTED UNVERIFIED | Fault-injection tests across integrated deployment and exact candidate. |
| HRA-012 Evidence provenance, integrity, minimization | Python audit uses pseudonymous HMAC references and excludes payload/credentials; SQLite ledger has transactionally written audit. PostgreSQL prototype uses append-only triggers and evidence rows. Neither inspected design proves administrator-resistant/WORM or cryptographically chained audit storage. | PARTIAL | Threat model for privileged DB operator; integrity-protected export, key lifecycle, retention, independent verification. |
| HRA-013 Evidence access controlled and audited | .NET evidence read is scoped to document owner. Read-access audit itself was not demonstrated. Python ledger reader is described as privileged adapter access, not a complete audited access-control service. | PARTIAL | Evidence-reader authorization, access audit, tenant tests, export controls. |
| HRA-014 Explanation, correction, escalation/appeal | Stable denial codes and API error shapes exist; end-user explanation, dispute, correction, and appeal workflows were not found. | PARTIAL | UX/service workflow and auditable case lifecycle. |
| HRA-015 Purpose limitation | Resource/owner scope exists; no purpose field or purpose-based policy decision found in inspected wire contract. | UNSUPPORTED | Purpose field, policy semantics, cross-purpose denial tests. |
| HRA-016 Retention, deletion, legal holds, backups | Recovery and backup procedures are documented, but a complete implemented retention/deletion/legal-hold lifecycle was not found. | PARTIAL | Approved schedule, data inventory, legal-hold design, deletion and backup-expiry tests. |
| HRA-017 Integration preserves provenance and cannot broaden scope | Shared digest/canonicalization and .NET client abstraction/golden fixtures exist. Production HTTP adapter is absent and parity PR is draft. | PARTIAL | Implement adapter, hosted parity CI, contract tests against live isolated services, scope non-expansion tests. |
| HRA-018 Technical authorization is not legal validity/compliance | Draft governance and candidate documentation distinguish technical evidence from legal conclusions. Current master architecture/README are stale and inconsistent with later capability status. | PARTIAL | Claim-surface reconciliation across public docs, UI, API responses, demo and release material. |

## 5. Positive technical findings

### 5.1 Python Gateway candidate

Source indicates:

- Closed JSON envelopes and strict size/depth/node limits.
- Canonical serialization and SHA-256 digest over bound action fields.
- Distinct HUMAN and AGENT principal kinds.
- Approval bound to the exact authenticated human principal.
- Agent identity bound to the proposal.
- Single-use grant claim with transactional SQLite state.
- Expiry checked at approval, claim, and execution checkpoint.
- Replay prevention across ledger reopen and concurrent worker processes in the test suite.
- Revocation persisted in the ledger, with checkpoint-based cancellation semantics.
- Policy re-evaluation and stale-policy denial.
- Fail-closed behavior for unavailable/corrupt ledger and audit-key mismatch.
- Pseudonymized audit references; raw payloads, credentials, and exception text are excluded from the audit path.

Limitations:
- This is a Python component using a same-host SQLite ledger, not a demonstrated multi-host production authority service.
- Identity and policy are supplied through an abstract provider; the inspected tests use synthetic test principals and a test policy.
- The executor receives a callback/checkpoint contract. This does not by itself prove independent enforcement by an external executor.
- Adapter correctness is security-critical: each side effect must checkpoint and use provider idempotency/fencing; external side effects and database transactions cannot be treated as one atomic transaction.
- The Python approval envelope does not establish legal identity, legal capacity, or contract acceptance.

### 5.2 .NET 10 local HTTP/PostgreSQL candidate

Source indicates:
- Development/Test-only startup restriction.
- Literal loopback HTTP listener validation.
- Bearer credential hash lookup and enabled principal checks.
- Human owner must decide an agent proposal for an owned document.
- Proposal includes operation, text, expected document version, and bounded expiry.
- Grant is single-use and tied to proposal/document/agent/expiry.
- Execution path validates agent, owner decision, grant, expiry, expected version, and idempotency before appending document content.
- Revocation and evidence records are transactionally written.
- Database triggers enforce append-only behavior for selected records and restrict grant transitions.

Limitations:
- This is a local prototype, not a production identity or deployment architecture.
- HTTP bearer credential storage/rotation/recovery and real OIDC/WebAuthn integration are not demonstrated.
- Database triggers do not protect against a privileged database administrator who can alter schema or storage.
- Its current action model is a controlled document append, not a general-purpose external executor.
- No legal-signature or universal consent validity is established.

### 5.3 .NET 8 cross-language contract candidate

Source indicates:
- Stateless canonicalizer/verifier with duplicate-member, UTF-8, depth, size, numeric, digest, scope, expiry, and self-approval checks.
- A service abstraction calls an `IPythonAuthorityGatewayClient` for stateful claim and checkpoint operations.
- Source comments explicitly state the production HTTP adapter is not included until the Python API contract exists.
- Tests use shared synthetic fixtures; the PR description reports local test runs, but these were not rerun in this environment.
- The workflow shown pins Python 3.14 and .NET 8, while the separate local HTTP service is .NET 10. Runtime matrix ownership and compatibility must be reconciled before treating these as one supported deployment.

## 6. Priority security and architecture gaps

**P0 — Candidate integration and source-of-truth conflict**
1. Select the canonical authority implementation path: Python Gateway + production .NET adapter, or a separately justified single implementation. Do not promote multiple competing grant ledgers.
2. Define one versioned API contract for proposal, decision, grant claim, checkpoint, revocation, outcome, and evidence.
3. Resolve target runtime matrix: Python 3.14, .NET 8 verifier, and .NET 10 local prototype are currently distinct candidates.
4. Require hosted CI on the exact stacked candidate heads, not historical CI from earlier commits.

**P1 — Trust and authorization completeness**
5. Replace synthetic identity/policy providers with a real supported identity integration and enforce MFA/step-up for high-impact actions as applicable.
6. Define purpose and delegation attenuation, including issuer authority and re-delegation rules.
7. Verify executor independence, adapter checkpoints, provider idempotency/fencing, and uncertain outcome reconciliation.
8. Define in-flight revocation semantics and measurable propagation guarantees.

**P1 — Evidence and privacy**
9. Threat-model privileged database/storage operators and implement verifiable evidence export or independently protected integrity controls.
10. Audit evidence reads/exports; define access review and tenant boundaries.
11. Approve retention, deletion, legal-hold, backup, and recovery rules before real personal data is used.

**P2 — User interaction and accountability**
12. Verify the approval UI presents exact action, target, content/data, purpose, consequences, duration, and reversibility.
13. Implement understandable denial explanations, dispute/correction, and human escalation where appropriate.
14. Reconcile public README/architecture claims against the latest candidate and capability register.

## 7. Verification record

| Check | Result | Basis |
|---|---|---|
| Repository metadata and default branch | PASS | GitHub repository metadata read; default branch `master`. |
| Governance branch ancestry | PASS | Compare reports 3 commits ahead, 0 behind master. |
| GEN-HRA documents | PASS | Three documents read back from the governance branch. |
| Relevant PR state | PASS | PR #280, #245, #282, #279 observed open and draft. |
| Source inspection | PASS | Python, .NET, migration, test, and architecture files fetched. |
| Fresh Python test execution | NOT EXECUTED | GitHub connector is read-only for this task; no local checkout/runtime. |
| Fresh .NET test execution | NOT EXECUTED | No local SDK/database runtime available in this environment. |
| Hosted CI on exact integrated candidate | NOT VERIFIED | Candidate PRs remain draft; no exact integrated candidate identified. |
| Production identity / MFA | BLOCKED | No verified live identity-provider wiring in inspected evidence. |
| Independent human review | BLOCKED | No attributable independent review evidence inspected. |
| Production deployment | NOT AUTHORIZED / NOT PERFORMED | Out of scope. |

Historical PR descriptions report Python Gate-04 and .NET local test results. Those are preserved as reported candidate evidence, not represented as tests executed during this assessment.

## 8. Recommended next execution slice

Proceed with **GEN-HRA-003 — Canonical Authority Contract & Integration Decision**:

1. Compare Python Gateway, .NET 10 local API, and .NET 8 parity implementation at exact immutable SHAs.
2. Select one canonical grant lifecycle owner; do not duplicate state.
3. Specify a versioned, authenticated internal API for claim/checkpoint/revoke and safe outcome reconciliation.
4. Add purpose and delegation only after owner-approved requirements and threat analysis.
5. Implement the production adapter in an isolated feature branch only after the API contract and identity trust boundary are agreed.
6. Run the complete Python/.NET golden parity suite, PostgreSQL concurrency/revocation tests, adapter failure tests, and hosted CI on the exact candidate.
7. Keep all candidates draft until independent human security review and owner release decision.

## 9. Decision boundary

No runtime code was modified by this assessment. No tests were claimed as freshly executed. No PR was merged, no branch protection changed, no deployment occurred, and no production data was accessed.

GEN-HRA-CON-001, GEN-HRA-001, and GEN-HRA-ARCH-001 remain DRAFT / PROPOSED and are not adopted governance.

**Conclusion:** Genesis has a credible prototype foundation for scoped human approval, single-use grants, revocation, expiry, and audit. It has not yet demonstrated one integrated, independently enforced, production-operated human-authority service. The highest-value next step is to reconcile the competing prototypes into one canonical authority contract and verify its real enforcement boundary before adding broader consent or rights features.
