# Frontend Critical Dependency Repair Evidence

**Date:** 2026-12-03
**Pull request:** [#263](https://github.com/AcingTime420/Acing-IU-Genesis/pull/263)
**Current PR head at reconciliation:** `cd99190c9e371bd0d059a63bfb075c94ec9506f2`
**Base:** `master` at `8452ad94cb7ddeb9bc122fb5f4b403f05543ac27`
**Scope:** Update only the locked `cross-spawn` package from 7.0.6 to 7.1.2, with a Windows frontend validation workflow and evidence.

## Finding and repair

The base lockfile resolved `cross-spawn@7.0.6`, which npm audit reported as affected by critical Windows command-injection advisory GHSA-ghv9-86vm-4v8m. The dependency patch changes only the `node_modules/cross-spawn` lock entry. It does not change `package.json` or other dependency versions. The PR also adds a Windows validation workflow and evidence documentation.

## Local verification

| Check | Result |
|---|---|
| `npm ci` | PASS — 467 packages installed from the patched lockfile. npm warned that the `unrs-resolver` postinstall script was not approved by the install-script policy. |
| `npm audit --audit-level=high` | PASS — exit 0; no high or critical findings. Ten moderate findings remain in the existing glob/minimatch dependency tree. |
| `npm run lint` | PASS — 0 errors; 19 existing unused-variable warnings. |
| `npm run build` | PASS — Next.js 16.4.6 production build, TypeScript check, and static route generation completed. |
| `git diff --check` | PASS. |

## Hosted verification

The latest completed PR runs for head `cd99190c9e371bd0d059a63bfb075c94ec9506f2`:

| Workflow | Result | Run |
|---|---|---:|
| Windows Frontend Validation | PASS | [47206533720](https://github.com/AcingTime420/Acing-IU-Genesis/actions/runs/47206533720) |
| Repository Integrity | PASS | [47206533639](https://github.com/AcingTime420/Acing-IU-Genesis/actions/runs/47206533639) |
| Security and Dependency Review | PASS | [47206533589](https://github.com/AcingTime420/Acing-IU-Genesis/actions/runs/47206533589) |
| Generate SBOM | PASS | [47206533640](https://github.com/AcingTime420/Acing-IU-Genesis/actions/runs/47206533640) |
| CI — Clean-Clone Baseline | IN PROGRESS at evidence update | [47206533680](https://github.com/AcingTime420/Acing-IU-Genesis/actions/runs/47206533680) |

The Windows job ran on GitHub-hosted Windows Server 2025 with Node 22.23.5 and npm 10.9.9. The workflow captured free memory and D: drive space before installation and archived its validation record as artifact `windows-validation-evidence-668f7fd2b8692ffe2f52853b1a770946b268928d` (artifact ID `15774516904`, SHA-256 `0ebd2d979348ee9337893b2532c26c14982497b7d98cf240e54bee4720fefddc`). GitHub retains it through 2027-01-02.

## Windows verification

Run [47206533720](https://github.com/AcingTime420/Acing-IU-Genesis/actions/runs/47206533720) completed successfully on the PR revision. All validation and evidence-archive steps succeeded.

| Check | Result |
|---|---|
| Clean checkout | PASS — isolated hosted runner checkout |
| Runner resource snapshot | PASS — free memory and D: drive space recorded in the archived artifact |
| `npm ci` | PASS |
| `npm audit --audit-level=high` | PASS — no high or critical findings; moderate findings remain |
| `npm run lint` | PASS — 0 errors and 19 warnings |
| Frontend tests | NOT CONFIGURED — no frontend test script exists, so no test suite ran |
| `npm run build` | PASS |
| Evidence archive | PASS — artifact uploaded successfully |

The original Windows checkout remained untouched. The earlier Windows run was also successful; this latest run adds a resource snapshot and downloadable evidence.

## Review, governance, and limits

- The lockfile change was self-reviewed as a one-package dependency update. No independent human review has been submitted; an automated SonarQube Cloud quality-gate comment is not independent reviewer approval.
- The PR remains draft and unmerged.
- Repository CODEOWNERS names only the owner. The GitHub integration could not verify branch protection; remote enforcement remains `POLICY_UNVERIFIED`.
- Ten moderate dependency audit findings remain for follow-up; the configured high-severity audit gate passes.
- The Windows build and install gates are complete. The independent review gate and repository-control verification remain open.
- No merge or deployment has occurred.
