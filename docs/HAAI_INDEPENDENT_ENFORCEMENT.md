# GEN-HAAI-006 — Independent enforcement and trusted execution

Status: PLANNED. Design proposal under issue #309. No operational enforcement is claimed.

## Security objective
An agent with valid workload credentials but without a valid action-specific grant cannot cause a protected resource mutation. A valid grant cannot override independent policy, applicable law or the rights of others.

## Proposed boundary
Agent -> authenticated Gateway -> policy decision and atomic grant ledger -> trusted executor -> isolated synthetic resource.
The executor is a separate security principal. The agent has no resource credentials, executor administration rights or access to signing keys. Network isolation and resource-side authorization must enforce this separation, not merely application conventions. The Gateway is not a legal adjudicator; unsupported or uncertain policy decisions deny or escalate to authorized human review.

## Execution protocol
1. Authenticate workload and validate signed grant, human entitlement, exact canonical action, tenant and current policy.
2. Atomically consume grant and persist unique execution intent. No dispatch before durable intent.
3. Deliver intent over authenticated service channel to the designated executor. Bind permit to executor audience, execution ID, action digest and short expiry. Reject duplicate dispatch.
4. Executor verifies permit and obtains a fresh authoritative checkpoint before each protected effect. Resource-side controls enforce the same scope. Never accept agent-provided commands as executable code.
5. Persist observed outcome and signed evidence. Unknown outcomes require reconciliation; never blindly retry a non-idempotent effect.
6. Revocation blocks subsequent authorization decisions. Define maximum permit lifetime and in-flight effect boundary; do not promise reversal or instantaneous cancellation.

## Failure semantics
Deny on missing identity, unavailable policy or ledger, invalid grant, stale policy, ambiguous response, timeout or failed checkpoint. No cached allow fallback. A crash after dispatch is OUTCOME_UNKNOWN until independently reconciled. Audit failure before dispatch blocks dispatch; post-effect audit failure triggers reconciliation and incident handling.

## Initial validation scope
Use only isolated synthetic resources and dedicated nonprivileged test identities. No production credentials, real customer data, external exposure or paid infrastructure. Select an inert test resource with a deterministic mutation counter and independent observation path.

## Acceptance matrix
E01 valid grant produces one authorized synthetic mutation.
E02 missing grant produces zero mutations.
E03 wrong workload, tenant, resource or digest produces zero mutations.
E04 direct agent access to resource denied by resource-side authorization.
E05 direct executor invocation without permit denied.
E06 concurrent claim/replay produces at most one mutation.
E07 revoke before claim or checkpoint denies subsequent mutation.
E08 unavailable policy, ledger or Gateway denies dispatch.
E09 stale or altered permit denied.
E10 executor crash and ambiguous outcome reconciled without duplicate mutation.
E11 agent cannot change policy, issue grants or read executor credentials.
E12 independent observer confirms resource state and correlates receipt.
E13 audit failure before dispatch blocks mutation.
E14 policy change between claim and checkpoint denies continuation.
E15 cancellation and expiry boundary tested with controlled clock.
All tests are specified, NOT EXECUTED.

## Review and release gates
Reconcile with PR #280 and #282, review threat model and API contract, select resource-side enforcement mechanism and define trust assumptions. Verify isolated integration tests, negative tests, dependency failures, recovery and independent security review before production promotion. No merge or deployment authorization implied.
