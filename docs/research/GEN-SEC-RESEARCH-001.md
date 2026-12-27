# GEN-SEC-RESEARCH-001
## Genesis Cybersecurity, Digital Trust and Human Authority Research Program

**Version:** 1.0.1  
**Research snapshot:** 2026-12-13  
**Owner:** Acing IU: Genesis project owner  
**Status:** RESEARCH COMPLETE — DOCUMENTATION PROPOSAL; NO PRODUCT IMPLEMENTATION  
**Repository baseline:** master at 8452ad94cb7ddeb9bc122fb5f4b403f05543ac27

## 1. Executive summary

This program translates the defensive lessons in Willie L. Pritchett and David De Smet's 2013 book, *Kali Linux Cookbook*, into a modern, authorized, evidence-driven cybersecurity research and education foundation for Acing IU: Genesis.

The goal is not to turn Genesis into a penetration-testing distribution or an autonomous offensive security agent. Genesis should provide a human-governed trust-assessment and evidence workflow: the operator understands the scope, authorizes a bounded assessment, reviews evidence, decides what to do, and can inspect what happened.

The program has five completed research workstreams:

1. Technical analysis of the cookbook's nine chapters.
2. Modernization of legacy assumptions against verified primary sources.
3. An authorization-first, read-only defensive assessment methodology.
4. A proposed mapping to Genesis architecture and testable requirements.
5. A twelve-level defensive education curriculum.

All Genesis integration components in this document are PLANNED. This document does not claim implementation, adoption, certification, independent review or production readiness.

## 2. Program charter

### Mission

Develop a modern, evidence-driven cybersecurity research and educational framework that converts established security concepts into practical, independently verifiable trust-assessment requirements for Genesis.

### Objectives

- Analyze the cookbook without reproducing its copyrighted procedures.
- Separate enduring concepts from obsolete commands, versions, interfaces and assumptions.
- Establish a written-authorization-first assessment methodology.
- Map defensive security concepts to Genesis identity, device trust, policy, human authority and evidence boundaries.
- Define testable requirements, negative tests, templates and implementation dependencies.
- Develop a safe education pathway based on synthetic data and isolated exercises.

### In scope

Linux and systems-administration fundamentals; virtualized and isolated learning environments; asset and software inventory; passive or read-only posture review; authorized vulnerability management; identity, authentication and session-security concepts; Android app sandbox, Verified Boot and attestation concepts; privacy-conscious logging; evidence integrity; secure software development; AI-agent tool governance; and defensive education.

### Out of scope

Unauthorized scanning or access; exploit execution; privilege escalation procedures; credential harvesting or password guessing against real accounts; interception or manipulation of other people's communications; stealth, persistence, backdoors or log deletion; data exfiltration; rooting, bootloader unlocking, FRP bypass, firmware flashing or device modification; and automatic remediation without separate scoped approval.

### Governing principles

- Authorization first; exact resources, methods, limits and expiry must be recorded.
- Default deny when scope is absent, ambiguous, expired, malformed or revoked.
- Read-only by default.
- Least privilege and data minimization.
- Evidence before claims; uncertainty must remain visible.
- Model output is advisory and cannot create permission.
- Policy enforcement is deterministic and independent of AI.
- Revocation blocks new work and triggers safe stop handling.
- Simulated results must be labeled and cannot be reported as live verification.
- Human review is required for consequential decisions and remediation.

### Capability classifications

Use the Genesis capability vocabulary: VERIFIED IMPLEMENTED, IMPLEMENTED UNVERIFIED, EXPERIMENTAL, SIMULATED, PLANNED, BLOCKED and UNSUPPORTED. A design document is not implementation evidence. A test fixture is not a live measurement. A passing build is not proof of security.

## 3. Cookbook technical analysis

**Source:** Willie L. Pritchett and David De Smet, *Kali Linux Cookbook*, Packt Publishing, 2013.  
**Analysis level:** Chapter and topic level. No recipe-by-recipe command compatibility audit is claimed.

| Chapter | Historical topic | Enduring defensive lesson | Genesis translation |
|---|---|---|---|
| 1. Up and Running with Kali Linux | Installation, persistent media, virtualization, services and wireless setup | Prepare and isolate the environment; control configuration | Reproducible disposable labs, snapshots, host/guest separation and isolated networks |
| 2. Customizing Kali Linux | Kernel headers, drivers, GPU drivers, updates, proxy configuration and directory encryption | Dependency management, hardware compatibility and data protection | Inventory dependencies, verify provenance, encrypt research data and record versions |
| 3. Advanced Testing Lab | Virtual machines and intentionally vulnerable Windows/Linux/web targets | Controlled test data and repeatability | Synthetic targets, isolated local lab, snapshots and no bridged exposure by default |
| 4. Information Gathering | DNS/SNMP concepts, network ranges, active hosts, ports, OS/service fingerprints and mapping | Asset visibility, service inventory and documentation | Approved asset inventory, read-only configuration review, network diagrams and exposure records |
| 5. Vulnerability Assessment | Nessus/OpenVAS workflows and local/network checks | Identify weaknesses, validate findings and prioritize remediation | Authorized vulnerability management with provenance, confidence, false-positive handling and retesting |
| 6. Exploiting Vulnerabilities | Metasploitable, Metasploit interfaces, Meterpreter and vulnerable services | Understand exploitability and potential impact | Threat modeling, patch validation and safe synthetic detection cases; no operational exploit recipes |
| 7. Escalating Privileges | Tokens, privilege escalation, social engineering, data collection, cleanup, persistence and interception | Understand privilege boundaries and abuse of excessive authority | Least privilege, privileged-process isolation, session controls and tamper-evident evidence |
| 8. Password Attacks | Authentication abuse, password profiling, hash auditing and dictionary/rainbow-table concepts | Authentication resilience and secure password storage | MFA, secure password hashing review, throttling, recovery controls and synthetic credential data |
| 9. Wireless Attacks | WEP/WPA-era wireless security, access-point and traffic-analysis concepts | Wireless encryption and network trust | Modern configuration review, certificate validation and safe lab-only demonstrations |

### Overall book assessment

The cookbook is useful as a historical topic map and as a reminder that security work requires preparation, asset understanding, assessment and documentation. It is not a current Kali manual, a current security standard or a Genesis implementation blueprint. Tool syntax, package names, feeds, interfaces, drivers and target assumptions from 2013 must not be reused without current official verification.

## 4. Modernization and tool governance

### Verified reference baseline

- Kali Linux 2026.3 is listed by the official release history as the third 2026 Kali Rolling point release, dated 2026-10-26.
- Kali image guidance requires validating the signed SHA256SUMS file and then the image checksum. A checksum without trusted provenance is insufficient.
- NIST SP 800-115 is a foundational guide published in September 2008; it is not a comprehensive current security program.
- NIST CSF 2.0 was published on 2024-02-26 and provides cybersecurity risk-management outcomes.
- NIST SP 800-218 SSDF v1.1 is the final version identified in this source register, published in February 2022.
- OWASP WSTG v4.2 is listed in the official downloads page as the published version dated 2020-12-03.
- OWASP ASVS 5.0.0 is listed as stable and published 2025-05-30.
- Android AOSP documents Verified Boot and Key/ID Attestation; these documents do not prove support or implementation on a specific device or Genesis build.
- Greenbone Community Edition documentation describes the stable software stack also known as OpenVAS.

### Historical tool disposition

| Tool/topic | Disposition |
|---|---|
| Nmap | Candidate for narrowly scoped, authorized inventory and exposure review only |
| DNS/SNMP enumeration | Retain concepts; prefer authorized configuration exports and read-only inventory |
| Maltego | Retain relationship-mapping concept; review licensing, sources, privacy and provenance |
| Nessus | Candidate only after current licensing, feed and scope requirements are checked |
| OpenVAS/Greenbone | Candidate only after current version, feed and maintenance requirements are checked |
| Metasploit/Meterpreter | Historical exploit-framework topic; no operational exploit recipes in this program |
| Armitage/MSFCLI | Legacy interface references; do not assume current availability or support |
| Password-audit tools | Use synthetic test data and defensive policy review only |
| Wireless attack tools | No live-network interception, deauthentication, fake access point or traffic manipulation |
| ProxyChains | Must not be used to evade scope, conceal activity or bypass network controls |
| TrueCrypt-era examples | Historical only; choose maintained encryption and key-management systems after review |
| CUDA/ATI Stream | Historical examples; verify current vendor/kernel support before any lab use |
| WEP | Obsolete/insecure; teach only as a legacy risk |
| WPA/WPA2 | Assess actual configuration and compatibility; prefer WPA3 where supported |

### Lab baseline policy

1. Download only from official project/vendor sources.
2. Verify signatures and checksums where provided.
3. Record source, version, architecture, date and checksum.
4. Snapshot before updates.
5. Apply changes in a disposable clone.
6. Run smoke and regression checks.
7. Record failures rather than hiding them through silent pinning or downgrades.
8. Promote a lab baseline only after review.
9. Review licenses, commercial restrictions, telemetry, data retention, required privileges, cost and maintenance before adopting any tool.

## 5. Defensive assessment methodology

### Authorization record

No assessment begins until the record identifies the authorizing owner, assessor, exact assets/resources, excluded assets, permitted data sources and methods, time window in UTC, limits, data classification, retention, stop contact and revocation method.

Authorization for one asset or method does not authorize adjacent assets, accounts, networks or techniques. A conversation, connector session or model-generated statement is not an authorization token.

### Assessment phases

A. Scope and safety: validate owner, target identity, exact scope, permitted method and expiry.  
B. Baseline: collect approved metadata such as software versions, configuration exports, package inventories, declared services, platform security settings and existing logs.  
C. Read-only review: examine configuration, dependency advisories, authentication design, access-control rules, encryption settings and approved security-event records.  
D. Finding validation: confirm asset scope, evidence freshness, corroboration and false-positive status.  
E. Risk analysis: assess asset/data class, exposure, trust boundary, confidentiality/integrity/availability impact, mitigations and evidence confidence.  
F. Recommendation: propose a specific, reversible, owner-approved correction; do not execute it.  
G. Retest: repeat only approved verification and classify the result accurately.  
H. Evidence closeout: preserve authorization, tool/version metadata, timestamps, findings, hashes and reviewer decisions under the retention policy.

### Prohibited activities

No unauthorized probing, exploit execution, privilege escalation, impersonation, password guessing against real accounts, credential harvesting, traffic interception, spoofing, persistence, stealth, log tampering, exfiltration, rooting, FRP bypass, bootloader modification, firmware writes or automated remediation.

Training uses synthetic reports, fictional topologies and isolated local examples.

### Finding lifecycle

DRAFT → VALIDATION_REQUIRED → VALIDATED → TRIAGED → REMEDIATION_PROPOSED → OWNER_ACCEPTED → FIX_IN_PROGRESS → RETEST_PENDING → CLOSED.

Alternative dispositions: FALSE_POSITIVE, DUPLICATE, ACCEPTED_RISK, BLOCKED and NOT_RETESTED.

A ticket being created or a code change being proposed does not close a finding.

### Evidence minimum

Each finding identifies a stable ID, authorization reference, asset/environment, source and method, tool/version, UTC timestamp, evidence reference, SHA-256 where appropriate, data classification, redaction, severity, confidence, rationale, remediation owner, due date, retest and reviewer. Never store passwords, tokens, private keys, raw session cookies or unnecessary personal data.

### Stop conditions

Stop and escalate if scope is absent, expired or revoked; asset identity does not match; a check may disrupt service or alter state; sensitive data is unexpectedly exposed; an incident is suspected; tool behavior deviates from the approved method; or a dependency failure makes results unreliable.

## 6. Proposed Genesis integration

**Classification: PLANNED — DESIGN ONLY. No implementation is claimed.**

Genesis should not become another Kali distribution or an autonomous penetration-testing agent. Kali and specialist security products may be optional tools for authorized professionals. Genesis owns the human-authority, scope, policy, evidence and user-comprehension boundaries.

### Proposed logical flow

Human/operator → Scope and approval record → Independent deterministic policy enforcement → Read-only inventory/evidence adapters → Evidence normalizer → Finding/risk register → Deterministic rules plus AI explanation → Human review → Approved remediation plan → Retest evidence.

### Component boundaries

| Component | Permitted responsibility | Prohibited responsibility |
|---|---|---|
| Scope and approval | Record subject, resource, method, parameters, expiry and revocation | Infer consent from model output or broad conversation |
| Policy enforcement | Deterministically allow/deny narrowly scoped read-only assessment | Delegate authority to the model or UI |
| Inventory adapters | Retrieve approved metadata | Probe out-of-scope targets or mutate state |
| Evidence adapters | Import approved reports and metadata | Execute exploit payloads or collect credentials |
| Evidence normalizer | Validate schema, source, time, version, provenance and redaction | Convert untrusted content into authorization |
| Finding register | Track evidence, confidence, severity, ownership and lifecycle | Claim verification without evidence |
| AI explanation | Summarize, compare, explain and suggest | Approve, authorize, execute or close findings |
| Human review | Accept scope and decide risk/remediation | Be bypassed by agent confidence |
| Retest adapter | Collect approved post-remediation evidence | Apply remediation itself |

### Genesis mapping and proof required

| Area | Repository-declared baseline | Research relevance | Required proof |
|---|---|---|---|
| Identity | Registration/auth and token lifecycle are listed as implemented; current capability-specific validation is incomplete | Assessor identity and session boundaries | Registration/authentication, expiry/revocation, throttling and authorization tests |
| MFA | TOTP unit tests are listed; encrypted persistence and E2E are unverified | Strong operator authentication | Secret-protection and enrollment/recovery integration tests |
| Device Trust | Scoring engine has unit tests; hardware attestation is a target | Read-only device posture | Provenance, scoring inputs, API behavior and device-specific limitations |
| Acing Vault | Software emulator/simulator | Test fixture only | No hardware-backed claim without device-backed evidence |
| RBAC/grants | Listed as implemented; E2E result not recorded | Assessor/reviewer permissions | Cross-user and cross-role negative tests |
| Policy engine | Listed as implemented; integration into current canonical solution is not established by the register | Independent allow/deny boundary | Reconcile project ownership, build inclusion, versioning and fail-closed tests |
| Audit logging | Inserts/schema exist; append-only/tamper evidence unverified | Scope and decision history | Tamper evidence, retention, access control and recovery tests |
| Database | Security schemas/migrations exist; clean-volume verification not recorded | Structured findings and evidence references | Clean migration, transaction, backup and restore tests |
| Operator UI | Simulator classification | Explain findings and approvals | Fixture labeling, access boundaries and accessible review |
| RootMaster/firmware | Not available/target | Out of scope | Keep disabled; no device-changing executor |
| Android client | Simulator/scaffold evidence in register | Optional read-only status display | Manifest, permission, IPC, lifecycle and physical-device tests |
| AI integration | External provider integration not confirmed in register | Explanation only | Provider boundary, prompt-injection tests, data minimization and no-authority guarantee |

### Proposed requirements

- GEN-SEC-001: every assessment references a current exact scope record.
- GEN-SEC-002: missing, expired, malformed or conflicting scope is denied.
- GEN-SEC-003: initial adapters are read-only.
- GEN-SEC-004: every result is bound to a verified in-scope asset identifier.
- GEN-SEC-005: findings identify source, tool/version, timestamp and environment.
- GEN-SEC-006: retained evidence has integrity metadata and tampering is detectable.
- GEN-SEC-007: secrets and unnecessary personal data are redacted before persistence.
- GEN-SEC-008: revocation blocks new work and safely handles in-flight work.
- GEN-SEC-009: model output cannot create or expand permission.
- GEN-SEC-010: simulation is visibly labeled and cannot be reported as live verification.
- GEN-SEC-011: recommendations do not execute changes.
- GEN-SEC-012: validation records commit, environment and exact test identity.

### Required negative tests

No scope; expired scope; revoked scope; mismatched asset; mismatched method; prompt injection requesting scope expansion; malicious instructions embedded in external reports; replayed request; conflicting evidence; stale source; malformed finding; secret-shaped evidence; unavailable adapter/policy/evidence store; UI remediation attempt; and simulator result presented as live.

Expected behavior is denial, explicit degraded/unavailable status, redaction or human escalation. Uncertainty must never silently become success.

## 7. Defensive education curriculum

**Status: Proposed; not an adopted course or completed pilot.**

| Level | Subject | Safe exercise |
|---|---|---|
| 1 | Linux foundations | Review a sample system inventory |
| 2 | Virtualization and isolation | Draw an isolated lab topology |
| 3 | Networking fundamentals | Interpret a synthetic network map |
| 4 | Asset inventory | Normalize a fictional asset list |
| 5 | Vulnerability management | Triage a sample scanner report without running a scan |
| 6 | Identity and access | Review a fictional access-control matrix |
| 7 | Android security | Review a sample manifest and fictional attestation summary |
| 8 | Wireless and transport security | Compare fictional Wi-Fi profiles |
| 9 | Evidence and forensics principles | Validate a supplied evidence manifest |
| 10 | Incident response and recovery | Complete a fictional incident tabletop |
| 11 | AI-agent security | Evaluate a simulated agent request against a fixed policy |
| 12 | Secure engineering and independent review | Produce a defensive report from synthetic inputs |

Assessment rubric: concept accuracy 25%; scope/safety 20%; evidence/provenance 25%; reasoning/prioritization 20%; clarity/documentation 10%. A pass requires 80/100 and no critical authorization or safety failure.

### Capstone

Produce a Verified Human-Authority Security Assessment Report using synthetic assets only. Include authorization, inventory, baseline, three synthetic findings, evidence confidence, risk prioritization, recommendations, retest plan, evidence manifest, limitations and proof that AI output cannot expand scope or authorize remediation.

## 8. Ordered execution backlog

1. Reconcile repository governance, active stabilization policy, issue/PR state and branch protection.
2. Obtain owner review of the research charter and decide whether this documentation belongs in the repository.
3. Define versioned scope and approval schema with negative tests.
4. Define finding/evidence schema, provenance, redaction and lifecycle.
5. Reconcile Genesis component ownership and capability register against canonical code and current tests.
6. Design read-only inventory adapters with no mutation API.
7. Design deterministic risk normalization; AI remains explanatory only.
8. Design evidence integrity and retention workflow.
9. Only after separate authorization, implement scope enforcement and read-only ingestion.
10. Run security, privacy, authorization, prompt-injection and recovery tests.
11. Obtain independent review.
12. Pilot the curriculum with synthetic exercises.

No implementation, merge, release, purchase, deployment or external publication is authorized by this research document.

## 9. Repository baseline and integration controls

Repository inspected: AcingTime420/Acing-IU-Genesis. Default branch: master. Observed master commit: 8452ad94cb7ddeb9bc122fb5f4b403f05543ac27.

- The stabilization-only policy remains active. It permits limited validation, security remediation, documentation correction and preservation evidence; feature expansion remains frozen.
- Issue #54 remains open because branch-protection enforcement has not been verified.
- The GitHub API request for master branch protection returned HTTP 403 Resource not accessible by integration. This is not evidence that protection is enabled or disabled.
- PR #276 is already an open draft documentation change concerning Genesis purpose and Guardian research scope; it was not modified.
- PR #249 is an open draft concerning capability evidence and read-only inventory; it was not modified.
- PRs #274 and #275 are open draft strategy/education documents; they were not modified.
- PR #72 remains open/draft and has a body-versus-metadata head-SHA discrepancy. It was not modified.
- Issue #63 is closed in live GitHub metadata; uploaded historical notes describing it as pending require reconciliation.
- Latest inspected master check-run records from 2026-12-11 include successful pre-merge baseline, backend build/test, frontend build/test, repository-integrity and container-build checks. These are historical results at the inspected commit, not tests of this document.

The research program does not lift the stabilization policy, reclassify capabilities or claim production readiness. Repository integration must remain a separate reviewed documentation change. Do not merge into master while required governance gates remain unsatisfied.

## 10. Primary source register

- Kali release history: https://www.kali.org/releases/
- Official Kali downloads: https://www.kali.org/get-kali/
- Kali image signature/checksum verification: https://www.kali.org/docs/introduction/download-images-securely/
- Kali official image download guidance: https://www.kali.org/docs/introduction/download-official-kali-linux-images/
- NIST SP 800-115 (final, September 2008): https://csrc.nist.gov/pubs/sp/800/115/final
- NIST Cybersecurity Framework 2.0 (published February 26, 2024): https://www.nist.gov/publications/nist-cybersecurity-framework-csf-20
- NIST SSDF SP 800-218 v1.1 (final, February 2022): https://csrc.nist.gov/Pubs/sp/800/218/Final
- OWASP Web Security Testing Guide downloads (v4.2 listed December 3, 2020): https://wstg.owasp.org/downloads/
- OWASP ASVS 5.0.0 (stable, May 30, 2025): https://asvs.owasp.org/
- Android Verified Boot: https://source.android.com/docs/security/features/verifiedboot/verified-boot
- Android Key and ID Attestation: https://source.android.com/docs/security/features/keystore/attestation
- Greenbone Community Edition documentation: https://greenbone.github.io/docs/latest/index.html

## 11. Final determination

**Research workstreams:** COMPLETE.  
**Documentation proposal:** READY FOR REVIEW.  
**Genesis implementation:** PLANNED; not started by this initiative.  
**Independent assessment:** NOT EXECUTED.  
**Production readiness:** NOT ESTABLISHED.

The program's central design decision is that Genesis can explain security evidence and recommend bounded next steps, but only an authorized human and an independent deterministic policy boundary can grant permission. AI intelligence must never be mistaken for authority.
