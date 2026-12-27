# Acing IU: Genesis

> **A human-authority and digital sovereignty platform in development, integrating cybersecurity, trusted computing, AI governance and anti-manipulation research to protect human dignity, privacy, independent judgment and intergenerational freedom.**

**Security by Foundation. Personal by Choice. Engineered for Trust.**

Genesis seeks to preserve legitimate human authority over AI-assisted actions through explicit permission, narrowly scoped authority, independent enforcement, revocation and verifiable evidence. Its long-term mission is to develop a sustainable, independently assessable technological foundation that serves humanity without superseding its authority.

The expanded mission includes research into digital deception and coercion, privacy-preserving communication analysis, education and intergenerational stewardship. Wabi-sabi-inspired humility, acceptance of human imperfection and continuous improvement are proposed philosophical principles, not adopted policy or operational features. Acceptance of imperfection does not excuse preventable security failures.

Genesis remains in development; this describes its purpose, not a production-readiness, compliance, hardware-attestation or societal-impact claim. Capabilities require revision-specific validation. Anti-manipulation intelligence is proposed, not a verified operational capability.

## Development status — 2026-12-09

- The default branch retains the existing experimental Android/Guardian research foundation.
- [PR #265](https://github.com/AcingTime420/Acing-IU-Genesis/pull/265) is an unmerged security reconciliation candidate. At head `2abf957afbc44b9d6affc8078d61be9d906a92d2`, 28 returned check runs had successful conclusions when reviewed on 2026-12-09. This is scoped candidate evidence, not deployment or independent certification.
- Ten moderate npm findings, 19 lint warnings, missing frontend functional tests and broader authenticated integration coverage remain documented limitations.
- Independent review, licensing resolution and production release evidence remain outstanding. Existing review and release controls must remain intact.

---

## Feature status

> ✅ Implemented · 🧪 Experimental · 📋 Planned

| Capability | Status |
|---|---|
| Boot integrity verification (AVB) | 🧪 Experimental |
| Acing Vault (hardware key store) | 🧪 Experimental (emulated) |
| IU Security initialisation | 🧪 Experimental |
| GuardianService orchestration | 🧪 Experimental |
| Real-time threat engine (malware, anomaly, network) | 🧪 Experimental |
| Security policy enforcement (`policies.json`) | 🧪 Experimental |
| Admin Dashboard security card | 🧪 Experimental |
| Container deployment | 📋 Planned |
| HTTP health endpoints | 📋 Planned |
| Structured audit logging | 📋 Planned |
| Integration / E2E tests | 📋 Planned |

---

## Quick start

### Prerequisites

| Tool | Minimum version |
|---|---|
| JDK | 17 |
| Kotlin compiler (`kotlinc`) | 1.9+ |
| GNU Make | 3.81+ |
| Git | 2.39+ |
| Bash | 5.0+ |

### Clone and validate

```bash
git clone https://github.com/AcingTime420/Acing-IU-Genesis.git
cd Acing-IU-Genesis
bash scripts/validate-premerge.sh
```

A clean run exits 0 and reports the status of each validation step.

### Build the Guardian platform

```bash
cd system/security/guardian/build
make
# Output: build/out/guardian.jar and associated scripts
```

Or use the top-level script:

```bash
bash build.sh
# Output: out/security/guardian/
```

### Run baseline validation

```bash
# Full validation (skips Compose/health checks when not available)
bash scripts/validate-premerge.sh

# Skip build (only check repo integrity + env)
bash scripts/validate-premerge.sh --skip-build

# Windows / PowerShell
pwsh scripts/validate-premerge.ps1
pwsh scripts/validate-premerge.ps1 -SkipBuild
```

---

## Repository layout

```
Acing-IU-Genesis/
├── .github/workflows/        # CI: ci.yml, repo-integrity.yml
├── docs/
│   ├── adr/                  # Architecture Decision Records
│   └── evidence/             # Baseline validation evidence reports
├── scripts/
│   ├── validate-premerge.sh  # Linux/macOS clean-clone validator
│   └── validate-premerge.ps1 # Windows/PowerShell variant
├── system/security/guardian/ # Guardian Security Platform source
│   ├── auth/                 # Auth service stub
│   ├── boot/                 # Boot-time init scripts
│   ├── build/                # Makefile (output in build/out/ — gitignored)
│   ├── core/                 # GuardianService, AcingVaultEmulator
│   ├── dashboard/            # Admin UI security card
│   ├── iu_security/          # IU security init
│   ├── policy/               # policies.json
│   └── threat/               # Threat engine stubs
├── build.sh                  # Top-level build entry point
├── ARCHITECTURE.md           # Component map and design decisions
├── CONTRIBUTING.md           # Development workflow and PR checklist
├── SECURITY.md               # Vulnerability reporting process
├── THREAT_MODEL.md           # STRIDE threat analysis
└── ...                       # Other governance docs
```

---

## CI checks

| Workflow | Trigger | Checks |
|---|---|---|
| `ci.yml` | push / PR | Repo integrity + clean-clone build |
| `repo-integrity.yml` | push / PR | No tracked generated artifacts |

---

## Documentation

| Document | Purpose |
|---|---|
| [ARCHITECTURE.md](ARCHITECTURE.md) | Component map, build system, known gaps |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Development workflow, PR checklist |
| [SECURITY.md](SECURITY.md) | Vulnerability reporting, security design |
| [THREAT_MODEL.md](THREAT_MODEL.md) | STRIDE analysis, attack surface |
| [RELEASE_PROCESS.md](RELEASE_PROCESS.md) | Release stages and checklist |
| [DEPRECATION_POLICY.md](DEPRECATION_POLICY.md) | Deprecation lifecycle |
| [DATA_CLASSIFICATION.md](DATA_CLASSIFICATION.md) | Data sensitivity levels |
| [PRIVACY.md](PRIVACY.md) | Privacy commitments |
| [docs/adr/](docs/adr/README.md) | Architecture Decision Records |
| [docs/evidence/](docs/evidence/repository-integrity-baseline.md) | Baseline validation evidence |

---

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).  
Security issues: see [SECURITY.md](SECURITY.md) — **do not open a public issue**.

---

## License

*License to be determined — see project maintainer.*

## Repository Governance

The canonical source repository is AcingTime420/Acing-IU-Genesis. The public logical identifier for the maintainer's Windows worktree is `canonical-windows-worktree`; its machine-specific location remains private. Repository controls, authorized recovery paths, and the archive-only legacy remote policy are defined in [docs/governance/REPOSITORY_GOVERNANCE.md](docs/governance/REPOSITORY_GOVERNANCE.md).
