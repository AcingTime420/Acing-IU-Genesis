# HumanAuthority Independent Review Packet

**Project:** Acing IU: Genesis  
**Review scope:** HumanAuthority and bounded AI-assisted action execution  
**Status:** Prepared for an independent reviewer; no review is implied or completed by this packet.

## 1. Purpose

Please independently assess whether the HumanAuthority prototype actually enforces narrowly scoped human permission before consequential execution, and whether its claims are supported by reproducible evidence.

The review should challenge the design and implementation. It is not a request for endorsement.

## 2. Review order and exact candidates

The current dependency sequence is:

1. PR #222 — stale first-approval denial; head `9d0876aa7d9794f9547d57fe42a2a7e980cd8cda`.
2. PR #223 — connected reviewer and PostgreSQL validation; head `e200b031b59126f5034b556022614eaa55f04080`, based on #222.
3. PR #245 — Windows hardening and connected workflow; head `a432e1c512201b8704214c525768d4e816ea9259`, based on #223.

All three were observed as open draft PRs with no requested independent reviewers. Recheck their live status before reviewing. Do not assume the listed heads remain current.

## 3. Questions to answer

### Authority and identity
- Is the human principal authenticated independently of the model?
- Is the requesting agent/service identified and bound to the request?
- Can the model create, expand, approve, or alter its own authority?
- Are tenant, actor, target, and operation checks enforced server-side?

### Exact-action binding
- Does approval bind the exact action, content, destination, resource version, and parameters?
- Can the request be changed after the reviewer sees it?
- Are canonicalization and digest calculations unambiguous?

### Execution and revocation
- Is authorization rechecked at the execution boundary?
- Is the revocation/execution race serialized?
- Are expiry and one-time use enforced?
- Can retries duplicate a side effect?
- Does a failed or partial operation leave inconsistent evidence?

### Evidence and privacy
- Are approvals, denials, execution results, and failures recorded accurately?
- Can evidence be altered or omitted by the requester?
- Are secrets and unnecessary personal data excluded?
- Are retention and deletion behaviors documented and tested?

### Windows and local boundaries
- Are listener binding, credential-file ACLs, reparse points, hard links, ownership, and recovery handled safely?
- Can a local process bypass the intended reviewer boundary?
- Are test ports and processes isolated from unrelated owner services?

### Failure handling
- Does any outage cause a silent mock fallback or fail-open path?
- Are unknown outcomes represented as unresolved rather than success?
- Are external actions idempotent or otherwise protected against blind retry?

## 4. Minimum reproduction matrix

Use only an isolated disposable environment with synthetic data.

- Authorized exact action succeeds once.
- Missing or invalid approval is denied.
- Wrong actor, target, tenant, operation, or payload is denied.
- Changed resource version requires fresh approval.
- Expired approval is denied.
- Revoked approval is denied.
- Concurrent revocation and execution are tested in both orderings.
- Duplicate concurrent retries do not duplicate mutation.
- Evidence-write failure does not produce a falsely successful outcome.
- Service/provider outage does not fall back silently to simulation.
- Credential-file and local process boundary tests pass.
- Audit evidence matches the actual resulting state.

Record exact commands, environment, commit SHA, outputs, and skipped tests. Do not test against personal files, live accounts, production databases, or physical devices.

## 5. Evidence to inspect

- PR descriptions and exact diffs for #222, #223, and #245.
- Authority service and execution adapter.
- Database schema, migrations, transaction boundaries, and constraints.
- Reviewer interface and connected browser workflow.
- Windows credential protection implementation.
- Threat model and capability register.
- CI workflow runs and downloadable artifacts.
- Known limitations and rollback plan.

PR-reported tests must be distinguished from tests personally rerun by the reviewer.

## 6. Finding format

For each finding record:

- Identifier.
- Severity: Critical / High / Medium / Low / Informational.
- Affected commit and file/line.
- Preconditions.
- Reproduction steps in the authorized environment.
- Expected result.
- Actual result.
- Impact and scope.
- Evidence.
- Recommended correction.
- Retest result.

## 7. Required reviewer deliverable

Provide a written assessment that includes:

1. Reviewer qualifications or relevant experience, if comfortable disclosing.
2. Exact revisions and artifacts examined.
3. Tests personally executed and environment.
4. Findings and evidence.
5. Untested areas and limitations.
6. Conflicts of interest.
7. Overall conclusion limited to the reviewed scope.

Possible conclusions:
- No blocking findings in the reviewed scope.
- Changes required; list concrete blockers.
- Review incomplete; identify missing evidence.

A review does not itself authorize merge, deployment, production use, or a pilot. Suspected vulnerabilities must be reported privately under SECURITY.md, even before exploitability is confirmed.
