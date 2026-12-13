# Genesis Integrated Execution Register — P0 through P5

**Recorded:** 2026-12-13  
**Canonical baseline inspected:** `master` at `8452ad94cb7ddeb9bc122fb5f4b403f05543ac27`  
**Scope:** Repository integrity, architecture, HumanAuthority integration, independent assessment preparation, operational recovery preparation, and anti-manipulation requirement reconciliation.  
**Status:** Active execution record. This document does not grant policy adoption, production approval, or deployment authorization.

## Operating rules

1. Preserve existing source, evidence, attribution, and branch history.
2. Distinguish canonical `master` from open prototype branches.
3. Attribute every test result to its exact commit, environment, and test scope.
4. Treat simulations and self-declared metadata as unverified.
5. Do not merge security-sensitive work without required independent review and current checks.
6. Do not perform device, firmware, production, or privileged operations as part of this work.
7. Do not publish private family history, private conversations, credentials, device identifiers, or personal operational records in public project documentation.
8. P6 commercial validation is explicitly out of scope and remains on hold pending founder authorization.

## Status vocabulary

- **Complete:** evidence supports the defined acceptance criteria.
- **In progress:** implementation or review work exists but acceptance is not met.
- **Blocked:** a required dependency, source, environment, or independent decision is unavailable.
- **Not started:** no qualifying work is recorded.
- **Not assessed:** outside the current evidence scope.

## P0 — Repository security and claim integrity

**Status: IN PROGRESS — critical claim remediation proposed; independent review and baseline dependency gates remain open.**

### Findings

- Issue #260 documents that `scripts/validate-firmware-metadata.sh` created a default compliant manifest and could report a pass based on self-declared fields.
- `acing-iu/scripts/validate_firmware_ctia.py` generated a sample manifest and treated self-declared fields as verification evidence.
- Neither path independently measured device state, authenticated firmware provenance, compared bytes against an authoritative reference, or established CTIA certification.
- PR #259 adds a separate read-only file inspector, but its own description confirms it does not repair the two legacy validators.
- PR #263 addresses the critical `cross-spawn` advisory and reports hosted checks passing at `08b967c99bfe842f3fe95c34a5c0336a71696293`; independent human review remains outstanding.
- PR #265 contains broader dependency/runtime and historical secret-scan reconciliation, including 907 historical fingerprints. Those exceptions require independent provenance review; an ignore entry is not proof that a finding was harmless.
- The first two workflow configurations ended in `startup_failure` with zero jobs and were removed. The regression test was then integrated as a step in the existing clean-clone baseline workflow. On head `e1071751cd4204f16c9453c40af55737e866d8a6`, the `Legacy firmware claim guard regression tests` step passed. The full clean-clone baseline and repository-integrity checks subsequently completed successfully, including backend build/test, frontend install/lint/test/build, pre-merge validation, container build, and the repository integrity/claim-surface checks. NuGet and Gradle dependency-submission checks also completed successfully. These are CI results for this exact candidate head; independent human review remains outstanding.

### Implemented on a draft branch

PR #278, `codex/p0-firmware-claim-remediation`, currently stacks on PR #263's branch `codex/fix-cross-spawn-critical-master`.

The proposed change:
- Disables both legacy metadata-only validators.
- Returns `STATUS: NOT_VERIFIED` with exit code 2.
- Removes synthetic manifest generation.
- Does not read or modify a supplied manifest.
- Performs no device, USB, network, flashing, or privileged operation.
- Adds regression tests for missing manifests, forged metadata, and synthetic-manifest non-creation.
- Adds a dedicated workflow at `.github/workflows/firmware-claim-guard.yml`.

### Acceptance gates

- Dedicated regression workflow passes on the exact PR head.
- Existing repository integrity and claim-surface lint pass.
- PR #263 dependency is reviewed and integrated in dependency order.
- Independent reviewer examines the change and the legacy call sites.
- Confirm no downstream script interprets exit code 2 as success.
- Review all historical secret-scan exceptions and preserve future-secret detection.
- Keep all release and branch protections intact.

**Do not close issue #260 or merge PR #278 until all gates pass.**

## P1 — Mission, architecture, capability, privacy, and governance reconciliation

**Status: IN PROGRESS — documentation baseline prepared on a separate branch; formal adoption and rights decisions remain outstanding.**

### Reconciliation decisions

- Genesis's central product identity is the human-authority platform for AI-assisted actions.
- Guardian/Android is a supporting research subsystem, not the entire Genesis product.
- DeviceTrust, AI Gateway, local AI, GTIA, education, and stewardship must each have separate maturity and evidence statements.
- The historical capability register is dated 2026-08-16 with a claim-surface update dated 2026-09-13. It is not a current December 2026 certification.
- The existing root threat model is scoped to Guardian/Android and does not cover the HumanAuthority API and execution boundary.
- The existing privacy policy does not establish data flows, retention, or deletion behavior for newer reviewer, AI-provider, and connected-service prototypes.
- The architecture and supplemental threat model must be reconciled with the capability register before public claims are updated.
- The license remains “to be determined.” Do not infer a license or contributor rights.

### Prepared documentation

- Human-authority architecture based on the reviewed documentation candidate from PR #242.
- Historical scope notice added to the capability register.
- Guardian-only scope notice added to the root threat model.
- Privacy coverage notice added to PRIVACY.md.
- README links to the supplemental HumanAuthority threat model.

### Acceptance gates

- Reconcile overlapping documentation candidates #242, #266, and #276; do not merge them blindly.
- Confirm links, source paths, capability labels, and revision references.
- Inventory authorship, contributions, dependencies, and licenses.
- Obtain appropriate legal guidance before selecting or publishing a license.
- Record founder approval separately from formal governance adoption.

## P2 — HumanAuthority release-candidate integration

**Status: IN PROGRESS — substantial candidate evidence exists; dependency chain and independent validation are incomplete.**

### Dependency chain

`#222 → #223 → #245`

- PR #222: stale first-approval denial.
- PR #223: connected reviewer and PostgreSQL validation; based on #222.
- PR #245: Windows hardening and connected workflow; based on #223.

All three were observed as open draft pull requests with no requested independent reviewers.

PR #245 describes validation on exact candidate `a432e1c512201b8704214c525768d4e816ea9259`, including authority integration tests, native Windows ACL tests, frontend tests/build/typecheck, and connected Windows browser/backend/PostgreSQL workflow. These are PR-reported, revision-specific results, not a fresh rerun in this assessment.

### Required review

- Actor, target, action, exact payload, and relevant resource version are bound to approval.
- Approval is single-use or has a formally bounded reuse model.
- Expiry and revocation are checked at the execution boundary.
- Concurrent revocation and execution have a defined transactional ordering.
- Retries are idempotent and cannot duplicate mutation.
- Evidence is committed consistently with the operation.
- Credential-file protections cover ACL, reparse point, hard-link, ownership, and recovery cases.
- Service failure is fail-closed; no silent mock fallback.
- Tests run only in disposable Development/Test environments.
- Device executors and hardware attestation remain disabled/unclaimed.

### Acceptance gates

- Review and reconcile the complete #222/#223/#245 stack.
- Reproduce the critical test matrix on exact current heads.
- Reconcile all migrations, dependencies, and test instructions.
- Obtain independent human security review.
- Produce a scoped release-candidate evidence pack and rollback plan.
- No production deployment until separate release authorization.

## P3 — Independent assessment preparation

**Status: BLOCKED for completion — review packet can be prepared, but no qualifying completed independent human review is established.**

### Required reviewer outputs

1. Reviewer identity or professional identifier, if voluntarily disclosed.
2. Relevant experience and declared scope.
3. Exact commit and PR heads examined.
4. Files, architecture, and threat model reviewed.
5. Commands and tests personally executed, with environment.
6. Findings with severity, reproducible evidence, and affected revision.
7. Limitations and untested areas.
8. Conflict-of-interest disclosure.
9. Remediation recommendations.
10. Final conclusion limited to the reviewed scope.

AI code review, CI, SonarQube, CodeQL, and founder self-review are supporting evidence, not substitutes for independent human assessment.

See `docs/review/HUMAN_AUTHORITY_INDEPENDENT_REVIEW_PACKET.md`.

## P4 — Operational recovery and resilience

**Status: BLOCKED for operational acceptance — runbook prepared; fresh isolated restore not executed.**

Recorded evidence distinguishes:
- Source archive and tracked Git integrity checks reported successful.
- A synthetic PostgreSQL archive was readable.
- A historical database restore was reported successful.
- A fresh live PostgreSQL restore was blocked by environment capability.
- Account/signing-key recovery and full application-level recovery remain unverified.

### Acceptance gates

- Use an isolated disposable environment with no production or personal database.
- Record source commit, backup provenance, checksums, tool versions, and restore operator.
- Restore PostgreSQL from an actual project backup, not a synthetic archive.
- Apply the correct migration set and verify schema version.
- Start services with test-only credentials and network boundaries.
- Run health, authentication, authorization, revocation, audit, and application-level smoke tests.
- Verify evidence integrity and privacy boundaries.
- Record actual RPO/RTO; proposed targets are not achieved targets.
- Destroy test secrets and document cleanup.

See `docs/recovery/GENESIS_RECOVERY_RUNBOOK.md`.

## P5 — Anti-manipulation requirement reconciliation

**Status: BLOCKED at source recovery — coverage gap documented; full audit intentionally not claimed.**

The previous audit directly accessed:
- GEN-AM-001 through GEN-AM-115: 115 requirements.
- GEN-AM-391 through GEN-AM-410: 20 requirements.
- Total directly accessible: 135 of 410.
- Missing: GEN-AM-116 through GEN-AM-390: 275 requirements.

The exact source descriptions for the missing 275 requirements were not found in the retrieved files or prior conversation records. The previous audit also reported an erroneous identifier `GEN-AM-0690` and inconsistent control IDs.

**Hard constraint:** Do not infer, reconstruct, fabricate, renumber, or silently substitute the missing 275 requirements. Obtain the original authoritative source before one-to-one traceability, deduplication, or conclusions can be completed.

The accessible 135 requirements may be indexed and assessed separately, with each finding tied to the source text and ID. That partial work must not be represented as a complete 410-requirement audit.

See `docs/research/GEN-AM-REQUIREMENT-RECONCILIATION.md`.

## P6 — Commercial validation

**Status: NOT STARTED — expressly on hold.**

No customer discovery, pricing validation, paid pilot, Shopify publication, payment acceptance, or revenue work is authorized by this execution register. Wait for explicit founder authorization after P5.

## Current stop condition

Work through the available P0–P5 evidence and preparation. Stop at P5. Do not begin P6, and do not represent P0–P5 as complete while independent review, environment-dependent testing, or missing source material remains outstanding.
