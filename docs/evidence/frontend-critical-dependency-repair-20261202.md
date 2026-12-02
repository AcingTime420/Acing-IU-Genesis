# Frontend Critical Dependency Repair Evidence

**Date:** 2026-12-02
**Base:** `master` at `8452ad94cb7ddeb9bc122fb5f4b403f05543ac27`
**Scope:** Update only the locked `cross-spawn` package from 7.0.6 to 7.1.2.

## Finding and repair

The base lockfile resolved `cross-spawn@7.0.6`, which npm audit reported as affected by the critical Windows command-injection advisory GHSA-ghv9-86vm-4v8m. The patch changes only the `node_modules/cross-spawn` lock entry. It does not change `package.json` or other dependency versions.

## Local verification

| Check | Result |
|---|---|
| `npm ci` | PASS — 467 packages installed from the patched lockfile. npm warned that the `unrs-resolver` postinstall script was not approved by its script policy. |
| `npm audit --audit-level=high` | PASS — exit 0; no high or critical findings. Ten moderate findings remain in the existing glob/minimatch dependency tree. |
| `npm run lint` | PASS — 0 errors; 19 existing unused-variable warnings. |
| `npm run build` | PASS — Next.js 16.4.6 production build, TypeScript check, and static route generation completed. |
| `git diff --check` | PASS. |

## Review and limits

The lockfile change was checked against the advisory-repaired dependency entry already validated on a separate draft branch, then reproduced from the `master` lockfile as a one-package change. This was a self-review; no second human or agent reviewer participated.

Hosted CI and Windows-specific validation have not run on this candidate. The patch has not been merged or deployed. The existing moderate audit findings are recorded for follow-up; the repository's `--audit-level=high` gate passes with them present.
