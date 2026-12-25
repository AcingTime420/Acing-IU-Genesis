# GEN-HRA-001 — Human Rights & Authority Protection Requirements

**Status:** DRAFT — proposed; not approved for implementation  
**Version:** 0.1.0  
**Parent:** GEN-HRA-CON-001  
**Implementation status:** UNVERIFIED until code inspection, reproducible tests, and evidence establish each requirement.

## 1. Scope and normative language
Define testable requirements for human authorization, consent-state separation, privacy, delegation, revocation, enforcement, and evidence. MUST/MUST NOT are mandatory; SHOULD is recommended. This specification is not a legal determination or compliance certification.

## 2. Requirements and acceptance evidence

| ID | Requirement | Minimum acceptance evidence |
|---|---|---|
| HRA-001 | Distinguish authentication, authorization, consent, acknowledgement, contract acceptance, and execution. | Schema and negative tests prove no implicit state conversion. |
| HRA-002 | Require explicit action-specific authorization for consequential actions when policy or law requires it. | Missing, ambiguous, stale, and mismatched authorization tests deny. |
| HRA-003 | Bind authorization to subject, actor/delegate, action, resource, purpose, scope, validity interval, and policy context. | Tamper and cross-resource substitution tests deny. |
| HRA-004 | Silence, inactivity, default selection, or receipt MUST NOT create affirmative authorization. | UI/API tests verify no implicit grant. |
| HRA-005 | Present material action details before approval where practicable. | UX review and contract tests verify required disclosures. |
| HRA-006 | Support decline as a terminal non-execution outcome. | Negative-path integration tests. |
| HRA-007 | Delegated authority MUST NOT exceed verified parent authority. | Scope-escalation and unauthorized re-delegation tests deny. |
| HRA-008 | Check revocation and expiry at the enforcement boundary. | Revocation race, stale-cache, replay, and expiry tests deny. |
| HRA-009 | Define in-flight and completed-action behavior after revocation. | State machine and deterministic tests. |
| HRA-010 | Requesting agent MUST NOT be the sole evaluator/enforcer of its own authority. | Architecture review and independent enforcement tests. |
| HRA-011 | Required authority/policy verification failure MUST fail closed. | Fault-injection tests deny on unavailable/invalid dependencies. |
| HRA-012 | Evidence MUST record decision provenance and integrity metadata with data minimization. | Evidence schema, integrity verification, privacy review. |
| HRA-013 | Control and audit access to authority evidence. | Access-control and audit tests. |
| HRA-014 | Provide explanation and correction/escalation paths where applicable. | UX and service tests. |
| HRA-015 | Enforce purpose limitation for personal-data access and delegation. | Cross-purpose access tests deny. |
| HRA-016 | Govern retention, deletion, legal holds, and backups through a documented schedule. | Lifecycle policy and tests. |
| HRA-017 | Preserve authority provenance across integrations; do not broaden scope. | Inter-agent contract and integration tests. |
| HRA-018 | Do not claim legal validity, constitutional compliance, or lawful execution solely from technical authorization. | Claim-surface review and negative wording tests. |

## 3. Proposed interaction states
RECEIVED, REVIEWED, ACKNOWLEDGED, PROPOSED, AUTHORIZATION_REQUESTED, AUTHORIZED, DECLINED, DISPUTED, REVOKED, EXPIRED, EXECUTION_PENDING, EXECUTED, EXECUTION_FAILED.

Transitions MUST be explicit, validated, attributable, and recorded. RECEIVED, REVIEWED, and ACKNOWLEDGED MUST NOT automatically become AUTHORIZED or EXECUTED. AUTHORIZED is not automatically legally effective contract acceptance or signature.

## 4. Conceptual authority record
This is a design contract, not a production schema:

~~~json
{
  "schema_version": "1.0",
  "authority_id": "opaque-unique-id",
  "subject_ref": "pseudonymous-subject-reference",
  "issuer_ref": "authenticated-issuer-reference",
  "delegate_ref": null,
  "action": "specific-action",
  "resource_ref": "specific-resource",
  "purpose": "declared-purpose",
  "scope": ["explicit-permission"],
  "issued_at": "RFC3339-timestamp",
  "expires_at": "RFC3339-timestamp",
  "revocation_ref": "revocation-status-reference",
  "policy_ref": "policy-id-and-version",
  "payload_digest": "sha256:...",
  "nonce": "unique-single-use-value"
}
~~~

Production design must specify canonical serialization, cryptographic algorithm agility, key lifecycle, replay protection, issuer trust, clock assumptions, revocation consistency, and privacy controls. No field alone proves real-world identity or legal capacity.

## 5. Threat model additions
Assess consent spoofing, dark patterns, coerced approval, replay, stale revocation, confused deputy, delegation escalation, cross-tenant access, identity substitution, compromised issuer, evidence tampering, sensitive-data leakage through logs, unauthorized secondary use, UI/API policy divergence, and misleading legal-compliance claims.

## 6. Test strategy
Require unit/state-transition, schema validation, cryptographic tamper, replay, expiry, revocation race, delegation boundary, cross-tenant isolation, authorization bypass, fault injection, privacy/logging, API/UI consistency, and independent enforcement integration tests.

Passing unit tests alone does not establish production security. Production claims require reproducible integration evidence, deployment review, operational controls, and independent assessment.

## 7. Release gates
No production claim until requirements traceability is complete; threat model is updated; tests pass reproducibly; enforcement is independently verified; privacy/legal review is complete for the deployment context; operational monitoring and recovery exist; and release approval is recorded.

## 8. Traceability
Map each requirement to architecture component, threat, implementation path, test ID, evidence artifact, reviewer, and status. Use: VERIFIED, UNVERIFIED, EXPERIMENTAL, SIMULATED, PLANNED, BLOCKED, UNSUPPORTED.
