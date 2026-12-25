# GEN-HRA-ARCH-001 — Human Authority, Privacy & Consent Architecture

**Status:** PROPOSED — architecture only; not implemented  
**Version:** 0.1.0  
**Parent:** GEN-HRA-CON-001  
**Requirements:** GEN-HRA-001

## 1. Objective
Extend the existing Human Authority Gateway with rights-aware policy inputs and auditable consent/delegation semantics without creating a competing authorization engine. The Gateway remains the canonical authorization boundary. Enforcement occurs independently at the execution boundary.

## 2. Logical flow

~~~text
Human / Interface User
        |
Consent & Action Disclosure Interface
        |
Authority Request Builder
        |
Identity / Issuer Binding ---- Revocation & Expiry State
        |                              |
        +---------------+--------------+
                        |
             Human Authority Gateway
                        |
                Policy Evaluation
                        |
             Independent Enforcement
                        |
                Authorized Executor
                        |
                 Evidence Recorder
                        |
                 User Audit / Review
~~~

This is a logical architecture, not a claim that these components currently exist or are connected.

## 3. Component responsibilities

### 3.1 Consent and action disclosure
Present exact action, target, purpose, scope, data involved, consequences, duration, reversibility, and decline path. Capture affirmative input only where required. Never infer consent from silence, navigation, receipt, or authentication.

### 3.2 Authority request builder
Create a canonical transaction-specific request. Reject missing or ambiguous required fields. Bind a unique identifier and replay-resistant nonce.

### 3.3 Identity and issuer binding
Validate issuer and subject references using the existing trust model. Do not equate account authentication, device trust, or credential possession with legal capacity or consent.

### 3.4 Human Authority Gateway
Evaluate the request against canonical authority record, policy version, scope, purpose, and contextual constraints. Avoid a parallel consent engine; consent evidence is an input to the existing authority decision.

### 3.5 Revocation and expiry
Check authoritative revocation status at execution time. Define consistency guarantees, cache invalidation, timeout behavior, race handling, and in-flight action treatment. Unknown status fails closed for protected actions.

### 3.6 Independent enforcement
Executor or enforcement service independently validates the verified decision and its binding to the exact action and resource. A requesting agent cannot mint or self-approve its own enforcement token.

### 3.7 Evidence recorder
Record minimum necessary provenance: authority/request ID, actor and issuer references, action/resource references, purpose, policy version, decision, enforcement outcome, timestamps, digest, and correlation ID. Avoid raw sensitive payloads by default. Protect evidence against unauthorized access and modification.

### 3.8 User audit and review
Provide readable history of requests, approvals, denials, revocations, and completed actions, plus correction or escalation mechanisms where applicable.

## 4. Security invariants
1. No authority record, no protected action.
2. No implicit authorization from silence or acknowledgement.
3. No scope expansion during delegation.
4. No stale or unknown revocation status accepted for protected actions.
5. No replay of consumed authorization.
6. No executor action on mismatched action/resource/purpose.
7. No requesting-agent self-approval.
8. No unnecessary sensitive payloads in logs.
9. No claim of legal acceptance or compliance based only on technical decision.
10. Dependency failure results in denial or safe deferral.

## 5. Trust boundaries and threats
Boundaries: user interface/API; client/Gateway; issuer/Gateway; Gateway/policy engine; Gateway/revocation service; enforcement/executor; evidence writer/store; tenant/tenant; agent/agent.

Threats: spoofed consent, coercion, replay, confused deputy, credential theft, compromised issuer, policy downgrade, revocation race, clock skew, tenant crossover, executor bypass, audit tampering, log exfiltration, and misleading status displays.

## 6. Integration constraints
- Reuse existing Gateway contracts where suitable; do not introduce a second source of authorization truth.
- Preserve canonical serialization, payload digest, authority binding, replay protection, fail-closed behavior, and existing error semantics where present.
- DeviceTrust is not proof of consent.
- Do not connect live financial, legal-signature, healthcare, or other consequential external actions without separate scoped approval, legal review, and independent enforcement verification.
- Do not weaken authorization for backward compatibility; version contracts where needed.

## 7. Implementation sequence
1. Locate current Gateway contracts, consent-related code, revocation, policy evaluation, executor boundary, evidence schema, and tests.
2. Map existing behavior to GEN-HRA-001; identify duplicates and conflicts.
3. Approve state transitions and authority-record schema.
4. Update threat model and abuse cases.
5. Add only missing fields/validation at canonical Gateway boundary.
6. Verify independent enforcement at executor boundary.
7. Run unit, integration, negative, replay, expiry, revocation-race, delegation, privacy, and tamper tests.
8. Produce reproducible evidence and obtain independent security/legal review.
9. Release only after separate explicit approval.

## 8. Open design decisions
Canonical consent evidence format/versioning; central storage versus digest references; revocation consistency/latency; in-flight transaction semantics; key management/issuer rotation; retention and deletion exceptions; user appeal/correction workflow; step-up authentication or dual confirmation triggers; and jurisdiction-specific legal review.

## 9. Non-goals
This architecture is not a universal legal-rights adjudicator, does not determine contractual validity, replace counsel, grant legal immunity, guarantee privacy compliance, or authorize Genesis to override lawful process.
