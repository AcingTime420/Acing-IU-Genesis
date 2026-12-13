# Genesis Operational Recovery Runbook

**Status:** Proposed runbook; not yet executed as a fresh end-to-end recovery exercise.  
**Recorded:** 2026-12-13  
**Purpose:** Verify that a selected Genesis revision and its required data can be restored in an isolated, disposable environment.

## 1. Safety rules

- Never restore over a personal or production database.
- Never copy production secrets into a test environment.
- Use test-only credentials and a private isolated network.
- Do not expose restored services publicly.
- Preserve the original backup and record its provenance.
- Stop on checksum mismatch, unknown backup origin, unexpected schema, or unexplained data.
- Do not treat archive readability as proof of a successful application recovery.

## 2. Required inputs

Record before execution:

- Source repository and exact commit SHA.
- Backup identifier, creation time, source system, and operator.
- Backup file size and cryptographic checksum.
- PostgreSQL version and extension requirements.
- Application runtime and dependency versions.
- Migration source and expected schema version.
- Required non-secret configuration keys.
- Test-only secrets generated for this exercise.
- Network boundaries and resource limits.
- Responsible operator and reviewer.

If any required provenance is missing, classify the exercise as blocked.

## 3. Recovery sequence

### A. Source integrity
1. Obtain a clean source archive or clone at the recorded commit.
2. Verify the commit and repository identity.
3. Verify backup checksums against independently recorded values.
4. Record tool versions and validation output.

### B. Database restoration
1. Provision a new disposable PostgreSQL instance.
2. Confirm it has no existing project data.
3. Restore the actual project backup using a documented command appropriate to its archive format.
4. Record restore output and exit status.
5. Verify database names, schemas, extensions, table counts, migration version, constraints, and indexes.
6. Compare expected row counts or approved integrity summaries where available.
7. Do not use a synthetic archive as evidence of real recovery.

### C. Application recovery
1. Load test-only configuration.
2. Restore or recreate only the secrets needed for the test environment.
3. Start the required services on loopback or an isolated test network.
4. Confirm readiness endpoints and dependency health.
5. Verify authentication and role boundaries.
6. Run bounded authorization, denial, revocation, retry, and evidence tests.
7. Confirm no test operation reached a real external service.

### D. Evidence and cleanup
1. Export sanitized logs and test results.
2. Record any skipped checks and deviations.
3. Verify evidence integrity.
4. Destroy test credentials and temporary resources.
5. Confirm no sensitive data or generated artifacts were committed.
6. Obtain a second-person review of the recovery record.

## 4. Recovery measurements

The project has discussed a proposed recovery-point objective of 24 hours and recovery within one business day. These are targets only.

Measure:
- Actual backup age at restore.
- Actual time from restore start to application readiness.
- Data loss or missing records.
- Services that could not be recovered.
- Manual interventions required.
- Evidence and integrity gaps.

Do not report target attainment unless measured.

## 5. Acceptance criteria

- Backup provenance and checksum verified.
- Restore completed into a new disposable database.
- Schema and migrations verified.
- Application services start with test-only configuration.
- Authentication and authorization checks pass.
- Revocation and retry behavior pass.
- Evidence matches actual state.
- Cleanup is confirmed.
- Independent reviewer signs the exercise record.

## 6. Current known limitations

Prior project records report successful source-integrity checks and archive readability. A historical database restoration was also reported, but a fresh live PostgreSQL restore was blocked by environment capability. Account/signing-key recovery and complete application-level recovery remain unverified.

This runbook does not claim that recovery has been performed.
