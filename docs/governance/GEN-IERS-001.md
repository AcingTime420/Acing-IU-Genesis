# GEN-IERS-001 — Independent Engineering and Security Review Standard

**Revision:** 1.0 | **Founder adoption:** 2026-12-28, Micki Hart, GEN-IERS-EXEC-001
**Repository integration:** pending protected pull-request review and merge. Adoption is a human governance decision, not evidence of technical enforcement or independent approval.

## 1. Purpose
Establish repeatable, evidence-based independent review for engineering, cybersecurity, governance, authorization enforcement and release readiness. Capability is not permission; authentication is not authorization; implementation is not verification. Automated analysis is not independent human approval.

## 2. Scope
Security-sensitive source changes, Human Authority Gateway, DeviceTrust and recovery, transactions, revocation, permissions, supply chain, privacy, release/deployment readiness, third-party integrations and security claims. This standard supplements, not replaces, [repository governance](REPOSITORY_GOVERNANCE.md), [stabilization policy](STABILIZATION_POLICY.md), [security policy](../../SECURITY.md) and [release process](../../RELEASE_PROCESS.md).

## 3. Independence
A qualifying reviewer is a separate human individual from the change author, able to reach conclusions free of author control. Alternate/shared accounts, impersonation, automated agents presented as people, predetermined reciprocal approval, undisclosed material conflicts and pressure to approve do not qualify. Disclose conflicts and assess them before formal assignment; a conflict that compromises independent judgment disqualifies the review. Verify platform eligibility separately; feedback from a public reader need not satisfy a protected branch's approval rule.

## 4. Access and authorization
Public read-only review is the default. Any additional access requires separate explicit founder approval; document purpose, least privilege, expiration, revocation and evidence. No production credentials, private keys, customer information or unrestricted administration under standard onboarding. Do not grant access merely because a candidate is qualified. No paid usage or new financial commitments without separate authorization.

## 5. Review workflow
1. Recruit and qualify the candidate using [qualification checklist](REVIEWER_QUALIFICATION.md).
2. Agree scope, independence and limitations using [agreement](REVIEWER_AGREEMENT.md) and [declaration](INDEPENDENCE_DECLARATION.md).
3. Record authorization and exact repository/PR/head SHA; provision only separately authorized access if necessary.
4. Examine implementation, negative tests, threat boundaries, audit evidence and relevant requirements; document methods, limitations and reproducible evidence using [review template](REVIEW_EVIDENCE_TEMPLATE.md).
5. Record findings, severity, disposition, remediation, and re-review any material change. Reviewer may reject or withdraw.
6. Confirm current revision, eligible independent approval, mandatory checks, blocking findings resolved, relevant release gates and explicit human authorization. Missing, stale, withdrawn or ineligible approval blocks a gate requiring it.
7. Close assignment, revoke temporary access, retain historical evidence and record limitations.

## 6. Evidence and revocation
Preserve original findings, review discussions, test evidence, decisions and later corrections. A resolved thread is not an approval. Store only sanitized public records in this repository; handle restricted evidence according to [data classification](../../DATA_CLASSIFICATION.md) and [privacy](../../PRIVACY.md). Suspected vulnerabilities must use the private route in SECURITY.md. Revoke on assignment completion, compromise, exceeded scope, conflicts, safeguard violations or reviewer withdrawal. Revocation must not erase historical review evidence.

## 7. Release enforcement and claims
Existing protection rules and required checks remain authoritative; this policy does not alter them or authorize bypasses, merges, branch deletions, permission expansion, paid services or account changes. Independent review does not establish certification, regulatory compliance, hardware attestation, production readiness or absence of vulnerabilities. Distinguish VERIFIED, UNVERIFIED, EXPERIMENTAL, SIMULATED, PLANNED, BLOCKED and UNSUPPORTED; support each claim with scope-specific evidence. A production-ready claim needs separate approved release evidence.

## 8. Roles and change control
Proposed roles: engineering, security, evidence/QA, database/concurrency, governance, integration. All start unassigned; specialization does not confer authority. Founder authorizes scope and release subject to independent gates; reviewer conclusions remain autonomous. Revision-control changes and obtain founder approval, including explicit authorization and independent assessment for material security-policy changes.

**Initial assignment:** GEN-IERS-REV-001, [PR #283](https://github.com/AcingTime420/Acing-IU-Genesis/pull/283). Review must establish current head before work. No reviewer or approval is recorded by this standard.
