# GEN-PRINCIPLE-002 — Consent, Legality, Security & Rights Protection

**Status:** APPROVED AS A GOVERNING PRINCIPLE; implementation requirements are **PLANNED / UNVERIFIED** until independently tested.
**Applies to:** Human Authority Gateway, policy decision points, enforcement points, identity and authority services, agent integrations, recovery flows, administrative interfaces, and evidence/audit systems.
**Parent context:** GENESIS-COMPLETION-001 (#284); especially GEN-COMP-05 Human Authority Gateway enforcement (#289).

## Foundational statement

> **Human consent does not override law, security, or the rights of others.**

Human consent is necessary when an action requires human authorization, but consent alone does not establish that the action is lawful, within the actor's authority, safe, or respectful of other people's rights. No approval, credential, administrative role, AI instruction, or emergency claim may by itself override applicable law, mandatory security controls, or the rights of affected parties.

## Normative requirements

The terms MUST, MUST NOT, SHOULD, and MAY are used as engineering requirements.

1. **Consent is necessary, not sufficient.** A valid approval MUST NOT be treated as proof of legality, ownership, delegated authority, safety, or third-party consent.
2. **Authority is bounded.** The system MUST verify that the requesting and approving principals have authority over the specific actor, resource, purpose, and action. A principal MUST NOT delegate rights they do not possess.
3. **Rights-aware evaluation.** Policy evaluation MUST consider affected parties and protected interests, including privacy, property, account ownership, confidentiality, and applicable contractual or organizational boundaries. A user's approval cannot waive another person's rights.
4. **Lawful-policy boundary.** Actions MUST be checked against applicable, current, jurisdiction-aware legal and regulatory constraints represented by approved policy sources. Genesis MUST NOT claim to make definitive legal determinations where facts, jurisdiction, or law are uncertain.
5. **Independent enforcement.** The component that executes an action MUST independently validate the authorization grant and all mandatory policy constraints. The requesting AI, user interface, or approval workflow MUST NOT be able to override that enforcement decision.
6. **Fail closed on uncertainty.** Missing, conflicting, stale, unverifiable, or inapplicable mandatory policy data MUST result in DENY or HOLD/ESCALATE, never permissive execution by default.
7. **Action-bound consent.** Approval MUST be bound to a canonical description of the exact action, target/resource, scope, purpose, material parameters, and validity period. Material changes require fresh approval.
8. **Revocation and changing conditions.** Revocation, expiry, identity compromise, resource ownership changes, or material policy changes MUST invalidate or re-evaluate outstanding grants before execution.
9. **No self-authorized exceptions.** No user, administrator, AI agent, service identity, or operator may unilaterally disable or bypass mandatory safeguards. Any legally required exception mechanism MUST be separately specified, narrowly scoped, independently authorized, time-bounded, and auditable.
10. **Evidence and accountability.** The system SHOULD preserve privacy-minimized, tamper-evident evidence of the request, identity/authority result, policy versions and decisions, consent artifact, enforcement result, and execution result. Evidence MUST distinguish authorization from actual execution.
11. **Human review and contestability.** Ambiguous legal or rights questions SHOULD be held for qualified human review. Denials and holds SHOULD provide a safe reason code and a review/appeal path where appropriate, without exposing sensitive policy internals.
12. **No unsupported claims.** Documentation, interfaces, demonstrations, and marketing MUST distinguish implemented controls from experimental, simulated, planned, or unsupported capabilities. A policy document alone does not prove runtime enforcement.

## Required decision sequence

1. Parse and canonicalize the requested action and material parameters.
2. Authenticate the requesting principal and establish the relevant identity binding.
3. Verify the principal's authority over the action, target, resource, and scope.
4. Identify affected parties and relevant rights/interests.
5. Evaluate applicable legal, regulatory, security, privacy, ownership, and organizational constraints using approved and versioned policy sources.
6. Obtain explicit human approval where required, bound to the exact action and scope.
7. Issue a scoped, single-use or otherwise tightly bounded grant only if every mandatory gate passes.
8. At the execution boundary, independently re-check grant integrity, scope, expiry, replay status, revocation, and mandatory policy constraints.
9. Deny or hold on any failed or uncertain gate; record the decision and distinguish it from execution.
10. Provide independently verifiable evidence and an appropriate review path.

**Decision rule:** ALLOW only when every mandatory gate is positively satisfied. DENY when a gate fails. HOLD/ESCALATE when a material fact or policy interpretation is unresolved. No affirmative human approval changes this rule.

## Minimum policy outcomes

| Condition | Required outcome |
|---|---|
| Requester identity cannot be verified | DENY |
| Actor lacks authority over target/resource/action | DENY |
| Action conflicts with applicable mandatory law or policy | DENY |
| A possible rights violation is unresolved on material facts | HOLD/ESCALATE pending qualified review; do not execute while unresolved |
| A rights violation is confirmed under the applicable approved policy | DENY |
| Applicable jurisdiction or material facts are uncertain | HOLD/ESCALATE |
| Required consent is absent, stale, or scope-mismatched | DENY |
| Grant is expired, replayed, revoked, or altered | DENY |
| Policy source is missing, conflicting, or stale | HOLD/ESCALATE; fail closed |
| All mandatory checks pass and required consent is valid | Eligible for scoped authorization; execution still requires independent enforcement |

## Architecture mapping

| Genesis component | Required responsibility |
|---|---|
| Human Authority Gateway | Canonical request, identity/authority binding, explicit action-bound consent, policy decision, scoped grant, expiry/replay/revocation semantics |
| Policy decision point | Evaluate versioned legal, security, privacy, ownership, and rights constraints; return ALLOW / DENY / HOLD with reason codes |
| Independent enforcement point | Re-validate grant and mandatory constraints immediately before execution; prevent caller/agent override |
| Identity and authority services | Establish principal identity, delegated authority, resource ownership, and lifecycle state without conflating authentication with authorization |
| Audit/evidence service | Correlate request, policy version, approval, enforcement decision, and execution result; protect integrity and minimize personal data |
| Review/appeal process | Route uncertain legal/rights questions and contested denials to an accountable human process |

## Threats this principle is intended to address

- A user approving an action that harms or infringes the rights of another person.
- An AI agent treating broad task approval as permission for materially different actions.
- An administrator or owner attempting to override mandatory security or legal controls.
- A compromised identity or delegated credential being used outside its authority.
- Stale or incomplete policy data producing an unsafe permissive result.
- A system reporting an action as authorized or completed without evidence of the corresponding enforcement or execution.

## Verification requirements

Before any capability is described as enforcing this principle, the relevant implementation MUST have reproducible positive and negative tests, including:

- valid consent but insufficient authority;
- valid identity and consent but prohibited or rights-infringing action;
- uncertain/missing/stale policy source;
- changed action parameters after approval;
- expired, replayed, revoked, or tampered grant;
- attempted administrator/AI override;
- enforcement point unavailable or unable to verify policy;
- audit/evidence failure and distinction between authorization and execution;
- review/hold path for unresolved legal or rights questions.

Tests MUST demonstrate that prohibited or unresolved actions do not execute. A mocked policy response or simulated executor is not evidence of independent production enforcement.

## Relationship to existing Genesis principles

This requirement extends, and does not replace, the existing Genesis distinctions:

- Human authority governs capability.
- Intelligence is not authority.
- Capability is not permission.
- Authentication is not authorization.
- Recommendation is not consent.
- Implementation is not verification.

It adds the constraint that **consent does not establish legitimacy and cannot override law, security, or the rights of others.**

## Limitations and governance

Genesis is not a court, regulator, or substitute for qualified legal advice. Legal and regulatory rules are jurisdiction- and fact-dependent. The platform can enforce only clearly specified, approved, versioned policy rules and must expose uncertainty rather than inventing a legal conclusion. Policy ownership, update cadence, source provenance, conflict resolution, and human escalation responsibility must be defined before production reliance.

## Current implementation classification

- **Principle:** APPROVED.
- **Repository documentation:** committed on the PR #307 branch; not present on `master` as of 2026-12-30 (merge status must be rechecked before relying on this statement).
- **Gateway support:** PARTIAL / UNVERIFIED against this principle; existing issue #289 tracks identity/authority, action-bound consent, policy decision, scoped grant, independent enforcement, denial semantics, and correlated evidence.
- **Legal/rights policy engine:** PLANNED / UNVERIFIED.
- **Production independent enforcement:** NOT ESTABLISHED by this document.
- **Compliance or legal certification:** NOT CLAIMED.

## Change control

Changes to this principle or its mandatory requirements require documented rationale, impact analysis, review, and an explicit human decision. Implementation must follow the Keystone lifecycle: discover, define requirements, architect, assess risks, implement, test, document, review, release, and improve.
