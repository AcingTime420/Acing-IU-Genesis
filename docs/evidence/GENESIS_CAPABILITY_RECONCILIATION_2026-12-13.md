# Genesis Capability and Evidence Reconciliation — 2026-12-13

**Canonical baseline inspected:** `master` at `8452ad94cb7ddeb9bc122fb5f4b403f05543ac27`.  
**Purpose:** Separate default-branch capabilities from branch-specific prototypes and intended future capabilities.

## 1. Evidence rules

- A source file proves that code or documentation exists, not that behavior is correct.
- A test file proves that a test is defined, not that it passed on the current revision.
- A CI result applies only to its recorded commit and environment.
- A PR is not a capability delivered to `master`.
- A mock or simulator is not an enforcement mechanism.
- A self-declared manifest is not an independent device measurement.
- A hardware-attestation claim requires a real, validated hardware-backed integration and trusted verifier.

## 2. Current default-branch limitations

The canonical `master` baseline contains a README that describes Genesis as a human-authority platform, but the baseline `ARCHITECTURE.md`, `THREAT_MODEL.md`, `PRIVACY.md`, and capability register retain historical Android/Guardian framing and dated status.

The current default branch should therefore not be used alone to assert that the newer HumanAuthority architecture is fully integrated.

## 3. Candidate evidence

| Area | Candidate evidence | Current disposition |
|---|---|---|
| HumanAuthority | PRs #222, #223, #245 | Open draft stack; exact-head review and integration outstanding |
| AI Gateway | PR #146 | Architectural prototype; production adapters and persistent authority verification outstanding |
| Local AI/reimbursement | PRs #250–#252 | Bounded experimental demonstrations; no real payment or production action claim |
| Firmware inspection | PR #259 | Separate read-only inspector candidate; not an authenticity verifier |
| Legacy firmware claim correction | PR #278 | Draft fail-closed remediation; CI and independent review outstanding |
| Frontend dependency repair | PR #263 | Critical cross-spawn repair candidate; independent review outstanding |
| Runtime and historical scanner reconciliation | PRs #264–#265 | Broad security candidate; independent review of runtime copies and 907 historical exceptions outstanding |
| Mission/architecture documentation | PRs #242, #266, #276 | Overlapping documentation candidates; reconcile before merge |
| Education/stewardship | PR #275, issue #273 | Proposed framework, not an operating academy |

## 4. Capability classifications

| Capability | Defensible classification as of this record |
|---|---|
| Human-authority architecture | Proposed target with Development/Test prototypes |
| Exact-scope document append | Bounded prototype; branch-specific |
| Approval and revocation | Implemented in limited prototype scope; not generalized to arbitrary tools |
| Evidence recording | Prototype evidence exists; production durability/tamper resistance not established |
| AI provider interoperability | Planned/research |
| DeviceTrust | Experimental |
| Guardian Android security | Experimental research and stubs |
| Acing Vault | Software emulator; not hardware-isolated |
| Hardware attestation | Target; not verified |
| Firmware integrity/certification | Not verified |
| GTIA anti-manipulation | Advisory prototype/research; not an accusation or intent detector |
| Genesis Academy | Proposed |
| Production deployment | Not established |
| Revenue/customer demand | Not established |

## 5. Reconciliation actions

1. Merge no candidate solely because its PR description reports passing tests.
2. Record exact branch and commit for every candidate.
3. Review the dependency order before integration.
4. Update the canonical capability register only after evidence is independently reviewed.
5. Keep proposed philosophy and future roadmap separate from operational capability.
6. Correct public claims whenever code, evidence, or limitations change.


## 6. Anti-manipulation corpus provenance

The available source records are not a single reconciled 410-item register:
- GEN-RES-001 v0.1.0 reports 350 candidate requirements in 17 provisional case groups, with grouped ranges 001–350 but no individual-item list.
- The December 11 audit describes a purported 410-item corpus and says only IDs 001–115 and 391–410 were directly accessible; IDs 116–390 were not.
- A separate 50-entry governance register uses GOV/HUM/AIA/SEC/PRI/IND/CHD IDs and is not the GEN-AM corpus.
- An out-of-range example ID `0690` remains unresolved.

See [GEN-AM source reconciliation](../research/GEN-AM-REQUIREMENT-RECONCILIATION.md). Do not claim a full 410-item audit or complete one-to-one traceability.
