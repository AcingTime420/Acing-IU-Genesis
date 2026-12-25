# GEN-HRA-003-TM-001 — Canonical Authority Integration Threat Model

**Status:** PROPOSED — design review required  
**Version:** 0.1.0  
**Date:** 2026-12-25  
**Scope:** GEN-HRA-003 internal authority lifecycle API and candidate integration  
**Data classification:** Internal security design; use synthetic fixtures during validation  
**Related:** GEN-HRA-002, GEN-HRA-003-ADR-001, GEN-HRA-003-CON-001

## 1. Security objective

Ensure a protected action occurs only when one current, authenticated, independently evaluated human authorization binds the exact subject, agent, tenant, resource, target, action, material parameters, purpose, scope, policy version, and validity window—and only when the executor passes an authoritative checkpoint immediately before the effect.

The system must deny or safely defer protected actions when authority, identity, policy, revocation, audit, or execution outcome cannot be verified.

## 2. Assets and security properties

| Asset | Required property |
|---|---|
| Human identity/session | Authenticated, current, assurance level known; no credential reuse by agent |
| Agent identity | Distinct, scoped, revocable; cannot self-approve |
| Proposal/action payload | Immutable, canonical, integrity-bound |
| Human decision | Explicit, informed, attributable, non-repudiation claims appropriately bounded |
| Grant lifecycle | One authoritative store; atomic, single-use, monotonic transitions |
| Revocation state | Durable, current, checked at every execution checkpoint |
| Policy | Versioned, current, independently evaluated |
| Execution capability | Short-lived, audience-bound, least privilege, secret |
| External effect | Exactly-once intent where provider supports it; otherwise idempotent reconciliation and honest uncertainty |
| Evidence | Minimized, access-controlled, integrity-verifiable, attributable |
| Tenant/resource data | Isolated; no foreign existence or evidence disclosure |
| Recovery material | Encrypted/restricted, consistent, tested; keys recoverable only by authorized custodians |

## 3. Actors and trust assumptions

### Legitimate actors
- Human owner/approver.
- Requesting agent.
- Authority service workload.
- Policy decision workload.
- Executor workload.
- Evidence reader/auditor.
- Operations/recovery administrator.

### Adversarial or failure actors
- Compromised or prompt-injected agent.
- Malicious or compromised client/UI.
- Stolen/replayed human or agent credential.
- Unauthorized tenant user.
- Compromised executor or adapter.
- Malicious insider or over-privileged database operator.
- Compromised dependency/build runner.
- Network attacker or unavailable dependency.
- Faulty clock, queue, cache, or provider.
- Malicious content in resource, document, tool output, or model response.

Trust assumptions requiring validation:
- Identity provider accurately authenticates principal and emits bounded claims.
- Workload identity is cryptographically bound to the calling service.
- Policy source is not controlled by the requesting agent.
- Database isolation and locking match the documented concurrency model.
- Executor obeys checkpoints and does not expose alternate bypass paths.
- Provider idempotency semantics are understood and tested.
- Time source is monitored and UTC behavior is consistent.
- Independent reviewer is not the author of the implementation under review.

## 4. Trust boundaries

1. User device/browser ↔ public or local interface.
2. Interface ↔ identity provider.
3. Agent/model/tool runtime ↔ authority API.
4. Authority API ↔ policy decision point.
5. Authority API ↔ lifecycle database and audit storage.
6. Authority API ↔ executor workload.
7. Executor ↔ external provider or protected resource.
8. Evidence reader ↔ evidence store/export.
9. CI/build system ↔ source/dependencies/artifacts.
10. Backup/recovery environment ↔ production authority state.

Every boundary requires authenticated identity, explicit authorization, bounded input, protected transport, redacted telemetry, and failure behavior appropriate to the operation.

## 5. Threat register

| ID | Threat | Impact | Required controls | Required verification |
|---|---|---|---|---|
| HRA-T01 | Agent fabricates or alters approval | Unauthorized effect | Canonical digest over exact bound fields; closed schema; server-side grant record | Mutate each bound field and nested value; all must deny |
| HRA-T02 | Agent self-approves or substitutes approver | Unauthorized effect | Distinct authenticated human principal; ownership/approver policy | Self-approval, wrong approver, disabled approver negative tests |
| HRA-T03 | Replay or concurrent duplicate claim | Duplicate/unauthorized effect | Atomic claim, unique idempotency record, single-use grant | High-concurrency race; exactly one successful claim/effect |
| HRA-T04 | Revocation races execution | Effect after revocation | Serialized lifecycle transitions; per-effect checkpoints; cancellation is best-effort only | Test revoke before claim, claim/revoke lock race, between steps, after completion |
| HRA-T05 | Stale or bypassed policy | Out-of-policy action | Current policy/version at approval and execution; policy failure denies | Policy version change and PDP outage tests |
| HRA-T06 | Cross-tenant or resource substitution | Data disclosure/action on foreign resource | Tenant context from authenticated identity; object-level authorization; composite constraints | Cross-tenant and same-tenant wrong-owner tests |
| HRA-T07 | UI deception or ambiguous consent | Invalid human decision | Display exact immutable payload, purpose, consequences, scope, duration, reversibility; explicit approve/reject | UI test vectors, stale-tab, clickjacking/CSRF/Origin, keyboard/accessibility review |
| HRA-T08 | Compromised adapter skips checkpoint | Unauthorized side effect | Executor isolation; no direct provider credentials to agent; checkpoint before every side effect; egress allow-list | Attempt direct provider path and skipped-checkpoint tests |
| HRA-T09 | Capability theft/reuse | Unauthorized execution | Short TTL, audience binding, executor binding, secret storage, rotation, no logs | Wrong audience/executor, expiry, token replay and leakage scans |
| HRA-T10 | External timeout misclassified as failure | Duplicate effect on retry | Outcome unknown state; provider idempotency; original key reconciliation | Simulate lost response after provider commit; prove no duplicate |
| HRA-T11 | Database/audit outage | Unverifiable action/evidence | Atomic state+audit write; fail-closed dispatch; durable backup/recovery | Inject DB/audit failure at each transition; no effect |
| HRA-T12 | Privileged storage tampering | False or altered evidence | Independent integrity key/service, signed export/checkpoint, access audit, separation of duties | Alter/delete/reorder exported events; independent verifier must detect |
| HRA-T13 | Evidence-reader abuse | Privacy breach | Separate read role, tenant scope, audited export, minimization and retention | Unauthorized and cross-tenant reads; audit reader activity |
| HRA-T14 | Credential theft or principal offboarding race | Unauthorized approval/execution | MFA/step-up, short sessions, credential revocation, principal locks/status check | Disable principal during approval/claim/execution |
| HRA-T15 | Prompt injection or malicious resource content | Agent manipulates approval request | Treat content/model output as untrusted data; human sees action details; allow-listed operation | Inject instructions in content and tool results; no scope or policy change |
| HRA-T16 | Dependency/build compromise | Supply-chain compromise | Lockfiles, pinned actions, SBOM, signature/provenance, secret/dependency scans | Reproducible build and artifact provenance review |
| HRA-T17 | Clock skew or timestamp ambiguity | Premature/late authorization | Server clock only, explicit offsets, monitored time sync, expiry-exclusive semantics | Boundary and skew tests; malformed timestamp cases |
| HRA-T18 | Recovery rollback re-enables revoked grant | Revoked permission resurrected | Consistent backup plus post-backup event reconciliation; key/ledger recovery runbook | Restore drill with later revoke/consume events; no authority resurrection |
| HRA-T19 | API abuse / resource exhaustion | Denial of service or race pressure | Rate limits, bounded payloads, DB timeouts, concurrency caps, queue bounds | Load/abuse tests and dependency saturation |
| HRA-T20 | Public claim overstates prototype capability | Trust/legal/reputational harm | Capability register, claim-surface checks, clear prototype labels | Docs/UI/demo scan against actual verified evidence |

## 6. Critical design constraints

- Do not expose the proposed `/internal/v1/authority` endpoints until workload authentication, authorization, network restrictions, TLS, rate limits, and logging controls exist.
- Do not accept caller-provided approver identity, tenant identity, timestamps, policy decision, revocation state, or execution outcome as authoritative.
- Do not allow the model or agent to alter approved payload after the human decision.
- Do not equate a valid digest with a valid human decision.
- Do not equate an append-only database trigger with tamper-proof evidence.
- Do not equate cancellation notification with revocation enforcement.
- Do not claim exactly-once external effects unless provider semantics and reconciliation prove it.
- Do not let test fakes or synthetic identities be mistaken for production identity integrations.
- Do not dual-write Python SQLite and PostgreSQL grant lifecycle records.
- Do not migrate or reset existing authority data during this milestone.

## 7. Abuse cases and required safe outcomes

| Failure | Safe outcome |
|---|---|
| Human session absent/expired or step-up unavailable | No approval |
| Agent identity unavailable/disabled | No proposal claim or execution |
| Policy service unavailable/stale | Deny protected operation |
| Grant store unavailable/corrupt | No new protected effect |
| Audit write fails | Roll back authority transition and prevent dispatch |
| Revocation status unknown | Stop next protected effect |
| Checkpoint cannot be reached | Stop next protected effect |
| Executor reports timeout after possible provider commit | OUTCOME_UNKNOWN; reconcile original idempotency key |
| Evidence reader unauthorized | Deny without disclosing foreign resource existence |
| Restore omits revocation events after backup | Recovery gate fails; service remains disabled |
| Model output suggests a broader scope | Treat as untrusted proposal; require a new human decision |

## 8. Risk ranking

**Critical before any external pilot**
- HRA-T02 self-approval/approver substitution.
- HRA-T03 replay and duplicate effect.
- HRA-T04 revocation race.
- HRA-T06 cross-tenant/resource isolation.
- HRA-T08 executor bypass.
- HRA-T10 uncertain external outcome.
- HRA-T11 state/audit failure behavior.
- HRA-T12 privileged evidence tampering.
- HRA-T14 credential compromise/offboarding.
- HRA-T18 recovery rollback.

**High before broader use**
- HRA-T01 payload substitution.
- HRA-T05 stale policy.
- HRA-T07 UI deception.
- HRA-T09 capability theft.
- HRA-T13 evidence-reader abuse.
- HRA-T15 prompt injection.
- HRA-T16 supply chain.
- HRA-T17 clock behavior.
- HRA-T19 availability abuse.
- HRA-T20 claim-surface overstatement.

No numerical likelihood or residual-risk acceptance is assigned without an environment-specific assessment.

## 9. Required implementation and test evidence

For each threat, record:
- source commit SHA and exact component;
- test identifier and command;
- environment/runtime/dependency versions;
- actual result and exit code;
- sanitized logs and evidence digest;
- reviewer and review date;
- residual risk and approved exception, if any.

Mandatory test families are defined in GEN-HRA-003-CON-001 §13. Tests must execute against the integrated candidate, not only mocks or isolated reference code.

## 10. Residual risks and current status

- Production identity provider and MFA: not verified.
- Generic production HTTP adapter: not implemented.
- Canonical lifecycle owner: proposed, not adopted.
- Independent executor enforcement: not proven for arbitrary external side effects.
- Multi-host state/revocation topology: not verified for the Python SQLite ledger.
- Privileged-storage-resistant evidence: not established.
- Retention/deletion/legal hold: incomplete.
- Production deployment, recovery, and operational readiness: not approved.

**Threat-model status: PROPOSED.** This model must be reviewed against the exact selected architecture and deployment environment before implementation promotion.
