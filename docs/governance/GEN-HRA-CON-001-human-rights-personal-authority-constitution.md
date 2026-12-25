# GEN-HRA-CON-001 — Human Rights, Personal Authority & Technological Accountability Constitution

**Status:** DRAFT — proposed; not adopted  
**Version:** 0.1.0  
**Applies to:** Acing IU: Genesis and integrations relying on Genesis authority decisions.  
**Legal posture:** Internal governance standard, not legal advice, legal immunity, or a substitute for applicable law.

## 1. Purpose
Establish rights-respecting governance for systems that request, receive, delegate, enforce, or record authority to act in ways affecting people, their accounts, information, property, or legal interests.

## 2. Foundational principles
1. **Human dignity:** Treat people with dignity; prohibit deceptive, coercive, and manipulative interaction patterns.
2. **Bounded authority:** Capability, identity, authentication, recommendation, or technical connectivity does not itself create permission.
3. **Specific authorization:** Where human authorization is required, bind approval to actor, action, resource, purpose, scope, and relevant context.
4. **Informed interaction:** Disclose material action details before approval; distinguish review, acknowledgement, approval, acceptance, and execution.
5. **Purpose limitation:** Permission for one purpose does not imply permission for another.
6. **Data minimization:** Collect, disclose, retain, and process only what is necessary and authorized or otherwise legally permitted.
7. **Revocation and expiry:** Enforce expiry and support revocation of revocable delegations; disclose limits where actions cannot be reversed.
8. **Independent enforcement:** A requesting agent must not approve or enforce its own authority claim.
9. **Evidence and accountability:** Preserve proportionate, tamper-evident evidence of requests, decisions, enforcement outcomes, and responsible system identities.
10. **Lawful operation:** Respect applicable law, valid legal process, contractual duties, and jurisdiction-specific requirements. Genesis grants no immunity from lawful obligations.
11. **Contestability:** Where feasible, provide notice, explanation, correction, appeal, and human review for consequential decisions.
12. **Fail closed:** If required authority, policy, identity binding, revocation state, or enforcement evidence cannot be verified, deny or safely defer protected actions.

## 3. Required distinctions
Genesis MUST NOT conflate authentication with authorization; identity evidence with legal identity adjudication; receipt or acknowledgement with consent; consent to data processing with consent to a separate transaction; technical authorization with legally effective contract acceptance or signature; recommendation with approval; delegation with ownership; device trust with human consent; technical validity with legal permissibility; or a logged decision with proof that an action was lawful.

## 4. Protected interaction
For consequential actions, disclose the proposed action, target resource, purpose, material consequences, scope, duration, and reversibility before requesting approval where applicable. Silence, inactivity, ambiguous input, preselected optional controls, or mere presence MUST NOT be interpreted as affirmative authorization. Provide a meaningful decline path.

## 5. Privacy and information governance
Define data categories, purpose, applicable lawful basis or other authority, access boundaries, retention, deletion exceptions, and disclosure conditions. Evidence SHOULD use references, digests, and minimal metadata rather than copying sensitive payloads into logs. Evidence access must itself be controlled and audited.

## 6. Delegation
Delegated authority MUST NOT exceed the delegator's verified authority. Each delegation identifies issuer, delegate, permitted actions, resources, purpose, constraints, validity interval, revocation reference, and provenance. Downstream agents MUST NOT widen scope or re-delegate unless expressly permitted by the original delegation and applicable policy.

## 7. Revocation and in-flight actions
Define revocation semantics, propagation expectations, cache invalidation, race handling, and in-flight action behavior. Unknown authority status fails closed for protected actions. Distinguish revocation of future permission from reversal of a completed action.

## 8. Enforcement and evidence
Enforce authorization at the execution boundary, not merely in the interface. Enforcement independently validates the authority record and policy result. Evidence identifies decision, policy/version, actor or service identity, resource/action, time, outcome, and integrity protection while minimizing personal data.

## 9. Legal interpretation boundary
This is an internal governance instrument. It does not create private legal status, exempt anyone from law, adjudicate constitutional rights, replace legal advice, or make an otherwise invalid consent or contract valid. Consequential legal questions require jurisdiction- and fact-specific review by qualified counsel.

## 10. Adoption and change control
This document remains DRAFT until reviewed and formally adopted through Genesis governance. Changes require version history, rationale, impact analysis, review evidence, and authorized approval. Publication, deployment, and compliance claims require separate authorization.

## 11. Core rule
**No AI should become the authority over the human whose authority it was designed to serve.** Human authority must be explicit where required, bounded, revocable where appropriate, independently enforced, and verifiable without overstating what evidence proves.
