# Frontend Critical Dependency Repair Evidence

**Date:** 2026-12-02
**Base:** `master` at `8452ad94cb7ddeb9bc122fb5f4b403f05543ac27`
**Scope:** Update only the locked `cross-spawn` package from 7.0.6 to 7.1.2.

## Finding and repair

The base lockfile resolved `cross-spawn@7.0.6`, which npm audit reported as affected by critical Windows command-injection advisory GHSA-ghv9-86vm-4v8m. The patch changes only the `node_modules/cross-spawn` lock entry. It does not change `package.json` or other dependency versions.

## Local verification

| Check | Result |
|---|---|
| `npm ci` | PASS — 467 packages installed from the patched lockfile. npm warned that the `unrs-resolver` postinstall script was not approved by the install-script policy. |
| `npm audit --audit-level=high` | PASS — exit 0; no high or critical findings. Ten moderate findings remain in the existing glob/minimatch dependency tree. |
| `npm run lint` | PASS — 0 errors; 19 existing unused-variable warnings. |
| `npm run build` | PASS — Next.js 16.4.6 production build, TypeScript check, and static route generation completed. |
| `git diff --check` | PASS. |

## Hosted verification

On code patch commit `11525593e47e0562af8d615bbd5bb57701334b57`, all five PR workflow runs completed successfully:

| Workflow | Result | Run |
|---|---|---:|
| CI — Clean-Clone Baseline | PASS | 46947551558 |
| Repository Integrity | PASS | 46947552155 |
| Security and Dependency Review | PASS | 46947551545 |
| Generate SBOM | PASS | 46947551449 |
| Gemini Dispatch | PASS | 46947551452 |

The CI workflow runs on `ubuntu-latest`; these results do not constitute Windows-specific validation. After the initial run, evidence-only update commit `0f75a888e95eba4317bb01d7ed65208b19c7143e` passed CI — Clean-Clone Baseline, Repository Integrity, Security and Dependency Review, and Generate SBOM.

## Windows verification

The hosted Windows validation job passed on code/workflow commit `55112362a1ba3f2c641b66e8c91037cb8c8d4dcc` using GitHub Actions run [47204232115](https://github.com/AcingTime420/Acing-IU-Genesis/actions/runs/47204232115). The runner was Windows Server 2025 with Node 22.23.5 and npm 10.9.9.

| Check | Result |
|---|---|
| Clean checkout | PASS — isolated hosted runner checkout |
| `npm ci` | PASS — installed 463 packages |
| `npm audit --audit-level=high` | PASS — no high or critical findings; 10 moderate findings remain |
| `npm run lint` | PASS — 0 errors and 19 existing warnings |
| `npm test --if-present` | NOT CONFIGURED — no frontend test script exists |
| `npm run build` | PASS — Next.js 16.4.6 production build and TypeScript completed |

The hosted runner completed install and build without a resource failure; an exact free-memory measurement was not logged. The original Windows checkout remained untouched.

The subsequent evidence-only commit will receive fresh PR checks.

## Review and limits

The lockfile change was self-reviewed as a one-package update. No second human or agent reviewer participated. Windows-specific validation remains outstanding. The patch has not been merged or deployed. The existing moderate audit findings remain for follow-up; the repository's `--audit-level=high` gate passes with them present.
