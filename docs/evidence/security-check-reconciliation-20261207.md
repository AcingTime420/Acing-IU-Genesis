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

## Hosted reconciliation and validation-gap correction

At published head `992cb3a192c51d11d62a28ac072b34be7bda52c3`, Windows frontend
validation, all four Security and Dependency Review jobs, clean-clone CI,
repository integrity, SBOM, CodeQL and SonarCloud passed. See runs 47994813618,
47994813539 and 47994813649. The green Container Build job built Gateway and
frontend only; it did not scan or build the changed Identity/DeviceTrust images.
Their separate Containers workflow previously ran only on master/manual dispatch.

The next revision enables that existing digest-verified Trivy high/critical gate
on PRs and adds disposable service-image checks for liveness, database/cache
readiness and missing/invalid-token 401 responses. It uses fresh generated test
keys, loopback-only host ports and cleanup on exit. No schema, valid-login,
authenticated business-flow, revocation or cross-user isolation coverage is
claimed by this smoke check. Local Docker/.NET are unavailable; hosted execution
is required. Shell syntax, workflow YAML and whitespace are checked locally.

The frontend image previously copied only package.json and ran npm install; its
CI log resolved Next.js 16.5.1 while locked validation used 16.4.6. Copying the
lockfile and using npm ci binds container installation to the audited graph.

Remote master-stabilization ruleset 23200339 is active on master: one approving
review, stale approval dismissal, last-push approval, resolved review threads,
three required CI checks and strict up-to-date status; deletion and force pushes
are restricted. A repository-role PR bypass exists. No bypass was used. PR #265
has zero review submissions at inspection; independent approval remains absent.
The earlier POLICY_UNVERIFIED statements elsewhere are historical and need
separate reconciliation; this evidence establishes only the inspected ruleset.

### Container scan result and remediation

Containers run 47997409042 built both service images successfully. Trivy then
rejected Identity with seven HIGH Alpine findings (zero runtime .NET findings):
BusyBox CVE-2026-140044 and OpenSSL CVE-2026-107494/CVE-2026-124709, with fixes
reported at BusyBox 1.37.0-r32 and OpenSSL 3.5.10-r0. DeviceTrust scan and smoke
were skipped after that failure. Both services and installer copies now apply
apk upgrade --no-cache after the pinned runtime base. This deliberately consumes
current Alpine repository fixes; the base digest alone no longer identifies the
complete installed OS package set. Hosted scans must validate the resulting
images; immutable release-image/SBOM capture remains a release requirement.
No severity reduction, ignore-unfixed option or vulnerability exception added.
