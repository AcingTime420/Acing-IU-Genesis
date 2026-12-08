# Security check reconciliation — 2026-12-07

Status: proposed repair; self-reviewed; independent review and exact-head hosted validation pending.

## Observed failures

Master `8452ad94cb7ddeb9bc122fb5f4b403f05543ac27`, scheduled run
[47905542322](https://github.com/AcingTime420/Acing-IU-Genesis/actions/runs/47905542322):
npm audit rejected critical cross-spawn Windows command/argument injection advisories
GHSA-ghv9-86vm-4v8m, GHSA-m6qr-m48x-3xhh and GHSA-w3gc-668g-rf8f.
Secret Scan reported 907 historical fingerprints with Gitleaks 8.24.3.
.NET dependency audit passed. Dependency Review was skipped for the schedule event.
PR #264 run 47334980907 also failed npm audit despite its runtime-image repair.

## Repair and provenance

- Import the three-line cross-spawn lock repair and Windows workflow from PR #263 head
  `08b967c99bfe842f3fe95c34a5c0336a71696293`. Version 7.0.6 becomes 7.1.2.
- Import the digest-pinned runtime repair from PR #264 head
  `9f1a78dc02fcde0565f3454ff993d124898fe880`; additionally reconcile both
  installer payload Dockerfiles, which that PR left on the old image.
- Import exact historical scanner exceptions, sanitized triage, regression tests and
  their provenance report from PR #254 head `8a91b438314c998ebeeccada92ec2b4252cb3cab`.
  All 907 failed-run fingerprints exactly equal the 907 exception entries.
  Retain full-history scanning; pin tested Gitleaks 8.30.1 and require its binary
  before executing detection regressions. No global rule/path/commit exclusions.

## Validation executed on this candidate

- Locked install with lifecycle scripts disabled: PASS (467 packages).
- npm audit --audit-level=high: PASS, zero high/critical; ten moderate remain.
- Frontend lint: PASS, zero errors and 19 existing warnings.
- Production build including TypeScript: PASS, Next.js 16.4.6, seven static pages.
- Official Gitleaks archive SHA-256 matched published checksums before execution.
- Actual Gitleaks regression suite: two tests PASS. Full fetched master history and
  fetched PR refs have zero unexcepted findings; synthetic credentials in five
  fixture paths are detected in both Git and directory modes.
- Claim-surface guard, workflow YAML parsing and git diff --check: PASS.

Local environment: Linux, Node 24.22.3, npm 11.19.1. Exact candidate Windows
execution remains pending; inherited PR #263 Windows evidence is not a new run.
Docker is unavailable locally; container build/scan and runtime image contents
were not independently verified here. No frontend test script is configured.

## Risk and remaining gates

Highest confirmed dependency risk is Windows command injection in development
tooling; applicability depends on attacker-controlled spawning inputs. This does
not establish an exploited production endpoint. Historical secret validity is
not externally verified: exceptions rely on retained source triage and the prior
owner confirmation recorded in the imported evidence. New locations still fail.

Runtime image changes affect both services and installer copies. Require hosted
build/scan validation and service smoke tests before integration. Rollback is a
Git revert, which restores known vulnerable versions and is not a security fix.
No migrations or authorization contracts change. Moderate lint-tool dependencies
remain a separate follow-up requiring compatibility validation. This draft
consolidates selected repairs from #254/#263/#264; it does not supersede their
unrelated changes or authorize merging them. Required review and repository
controls remain in effect. No deployment or production-readiness claim.
