# Supplemental Threat Model — Human Authority and AI-Assisted Execution

**Document status:** Proposed technical threat model; not formally adopted or independently assessed.  
**Recorded:** 2026-12-13  
**Scope:** HumanAuthority service, reviewer interface, delegated action, execution adapter, evidence storage, and connected AI/tool boundaries.

This supplements the historical Guardian/Android threat model. It does not claim that the controls below are implemented.

## 1. Security objective

An AI agent or other requester may propose an action, but must not grant itself authority. A separately trusted authorization and enforcement path must decide whether a specific action is permitted and verify that permission at the point of execution.

## 2. Assets

| Asset | Security property | Primary concern |
|---|---|---|
| Human identity/session | Authenticity and integrity | Session theft, spoofing, account takeover |
| Authority grant | Scope, validity, provenance | Forgery, expansion, replay |
| Policy configuration | Integrity and separation of duties | Agent or operator self-modification |
| Proposed action | Exact content and target binding | Substitution after review |
| Protected resource | Integrity and tenant isolation | Unauthorized mutation or disclosure |
| Revocation state | Timeliness and consistency | Race with execution |
| Idempotency record | Uniqueness and integrity | Duplicate side effects |
| Evidence record | Completeness and integrity | Tampering, omission, repudiation |
| Credentials/secrets | Confidentiality | Leakage through logs, fixtures, or model context |
| Privacy-sensitive context | Confidentiality and purpose limitation | Over-collection and secondary use |

## 3. Trust boundaries

1. Human reviewer interface ↔ identity/session service.
2. AI agent/requester ↔ proposal API.
3. Proposal API ↔ policy/authority service.
4. Authority service ↔ execution adapter.
5. Execution adapter ↔ protected resource.
6. Execution service ↔ evidence store.
7. Genesis ↔ external model provider, tool provider, or device trust provider.
8. Tenant or organization ↔ tenant or organization.

The model, its natural-language output, tool arguments, retrieved content, and external provider responses are untrusted inputs. The interface is not itself the enforcement point. Successful authentication is not authorization.

## 4. Threat actors and failure sources

- Compromised or malicious AI agent.
- Prompt-injected content or hostile retrieved documents.
- Malicious or compromised tool/provider.
- Unauthorized user or stolen session.
- Malicious insider or over-privileged operator.
- Compromised dependency, build runner, or deployment artifact.
- Network attacker or service impersonator.
- Accidental race, stale state, retry, or partial failure.
- Reviewer confusion, fatigue, or misleading presentation.

## 5. Threat analysis

| ID | Threat | Impact | Required control | Validation evidence |
|---|---|---|---|---|
| HA-01 | Agent invokes an action without human authority | Unauthorized side effect | Server-side default-deny enforcement | Negative tests at executor boundary |
| HA-02 | Approved action is changed after review | User approves one action, another executes | Bind grant to canonical action, target, content digest, resource version, and parameters | Altered payload/target/version tests |
| HA-03 | Stale approval is reused | Unexpected mutation | Expiry, version check, one-time consumption | Stale and repeated approval tests |
| HA-04 | Revocation races with execution | Action proceeds after revocation | Transactional serialization or defined linearization point | Both race orderings tested |
| HA-05 | Retry causes duplicate mutation | Duplicate external effect | Stable idempotency key bound to request and outcome | Concurrent retry tests |
| HA-06 | Agent or operator changes policy granting its own authority | Privilege escalation | Separate policy administration and execution roles; immutable policy versions | Role and policy mutation tests |
| HA-07 | UI silently substitutes a mock after service failure | False user assurance | Explicit simulation labels; fail closed; visible unavailable state | Outage and adapter-fallback tests |
| HA-08 | Evidence is missing or inconsistent with mutation | Unverifiable outcome | Transactional evidence or durable outbox with reconciliation | Forced evidence-write failure tests |
| HA-09 | Evidence is modified or deleted | Audit compromise | Append-only permissions, integrity protection, key separation, export verification | Tamper and access-control tests |
| HA-10 | Sensitive data leaks through logs or evidence | Privacy breach | Data minimization, field allowlists, redaction, retention limits | Secret/PII canary tests |
| HA-11 | Cross-tenant identifier substitution | Unauthorized access | Tenant binding at every API and data boundary | Cross-tenant negative tests |
| HA-12 | Session/token theft or replay | Unauthorized authority | Secure session handling, short-lived scoped tokens, audience/issuer validation, rotation | Replay, expiry, audience and revocation tests |
| HA-13 | Prompt injection influences proposal or policy | Unauthorized action attempt | Treat retrieved/tool content as untrusted; policy independent of model; human sees exact action | Synthetic prompt-injection corpus |
| HA-14 | External provider compromise or outage | Unsafe execution or loss of service | Provider isolation, least privilege, fail-closed behavior, explicit availability state | Provider outage and malformed-response tests |
| HA-15 | Reviewer is misled about scope or consequences | Invalid approval | Plain-language action preview, target/version display, clear deny path, no dark patterns | Usability and comprehension assessment |
| HA-16 | Excessive standing delegation accumulates | Broad latent authority | Narrow scopes, limits, expiration, review, revocation | Delegation boundary tests |
| HA-17 | Compromised dependency/build artifact alters enforcement | Systemic bypass | Pinned dependencies, SBOM, provenance, code review, build isolation | Supply-chain checks and reproducible build evidence |
| HA-18 | Admin bypass is invisible or unbounded | Accountability failure | Explicit emergency path, second-person review, bounded duration, evidence | Privileged-path tests and audit review |

## 6. Minimum authorization record

A grant should be bound to, at minimum:

- Authenticated human or organization principal.
- Requesting agent/service identity.
- Action type and version.
- Exact target resource and tenant.
- Canonicalized parameters and content digest.
- Relevant resource version or precondition.
- Policy version and decision.
- Issued-at and expiry.
- Unique grant identifier and idempotency key.
- Revocation status and consumption state.

The precise schema is an implementation decision and requires review. Do not expose secrets or unnecessary personal data in evidence records.

## 7. Required fail-closed behavior

- Unknown principal: deny.
- Missing, expired, or revoked grant: deny.
- Scope or payload mismatch: deny.
- Resource version changed: require fresh review.
- Policy service unavailable: deny consequential execution.
- Revocation state unavailable: deny until authority can be established.
- Evidence persistence unavailable: do not report successful completion; transaction behavior must prevent an unrecorded side effect or provide a durable, reconciled record.
- Mock/simulator selected: label it clearly and do not represent it as real enforcement.
- External provider returns ambiguous outcome: report unresolved state; do not blindly retry a non-idempotent operation.

## 8. Required test families

1. Positive authorized action.
2. Missing/invalid identity.
3. Unauthorized action type.
4. Wrong target or tenant.
5. Altered payload after approval.
6. Stale resource version.
7. Expired grant.
8. Revoked grant.
9. Concurrent revocation/execution in both orderings.
10. Concurrent duplicate retries.
11. Policy service outage.
12. Evidence store outage.
13. Malformed and oversized input.
14. Prompt-injected proposal content.
15. External provider outage and malformed response.
16. Cross-tenant access attempt.
17. Evidence tampering and unauthorized read/write.
18. Secret and personal-data leakage checks.

## 9. Residual risks and exclusions

This model does not establish resistance to a fully compromised host, compromised signing keys, malicious authorized human, coercion outside the system, malicious external service after an authorized request, or irreversible external side effects. These require separate controls and explicit risk treatment.

Hardware attestation, device control, firmware integrity, and production deployment are outside this model unless a specific verified integration is added.

## 10. Adoption and assurance

This document remains proposed. Adoption requires:

- Security architecture review.
- Threat-model review by an independent reviewer.
- Mapping each threat to requirements and source paths.
- Evidence from tests on exact revisions.
- Recorded risk acceptance for unresolved threats.
