# Acing IU: Genesis — Focused Review Request
> Human-authority platform: capability != permission. Experimental.

## What Needs Review (pick ONE)
1. Boot Integrity + Vault Emulator: system/security/guardian/core/ + boot/ — Is emulator boundary realistic before real HSM? AVB enforced before GuardianService?
2. Policy Enforcement: system/security/guardian/policy/policies.json — Is deny-by-default real? Revocation immediate + auditable?
3. GuardianService Orchestration: Can compromised caller bypass checks? Is enforcement independent?
4. Threat Model: THREAT_MODEL.md — STRIDE gaps? Attack surface for planned containers?

## How To Validate
bash scripts/validate-premerge.sh
bash build.sh

## How To Submit
Include: Area, Commit, Risk (Low/Med/High), 1 Finding, 1 Fix. Tag: needs-review
Contact: t.me/Acingtime420
Repo: AcingTime420/Acing-IU-Genesis
