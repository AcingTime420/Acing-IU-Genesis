# GEN-AM Requirement Reconciliation — Source and Corpus Integrity Gate

**Status:** BLOCKED — conflicting corpus descriptions and incomplete item-level source  
**Recorded:** 2026-12-13  
**Scope:** The anti-manipulation research requirements referred to in prior Genesis work.

## 1. Source records located

Two different research records describe different counts and levels of detail:

| Source | Date/version | What it establishes | What it does not establish |
|---|---|---|---|
| `SPECIFICATION.md`, GEN-RES-001 v0.1.0 | 2026-12-10 | Reports 350 previously enumerated candidate requirements across 17 provisional case groups, with case-level ID ranges 001–350 | Does not provide 350 individual requirement statements or a complete one-to-one item register |
| `Acing IU: Genesis Anti-Manipulation Audit` | 2026-12-11 | Describes a purported 410-item set; directly accessible ranges reported as 001–115 and 391–410; middle range 116–390 not directly accessible | Does not contain the missing 275 item descriptions; traceability is explicitly a sketch, not exhaustive |
| `requirements.json` v1.1.0-draft | Undated file version | Contains 50 structured governance requirements with IDs such as GOV, HUM, AIA, SEC, PRI, IND and CHD; status is `PROPOSED_NOT_ADOPTED` | Is not the GEN-AM anti-manipulation source corpus |
| `requirements.csv` | Undated | Contains the same separate governance register in tabular form | Is not a 410-item GEN-AM register |

These sources must not be silently combined. The 350 candidate count and the purported 410-item count may refer to different revisions or different counting conventions; available evidence does not resolve the relationship.

## 2. Verified accessible scope of the purported 410-item set

The December 11 audit directly accessed:

| Requirement range | Count | Access status |
|---|---:|---|
| GEN-AM-001 through GEN-AM-115 | 115 | Directly accessible as reported |
| GEN-AM-116 through GEN-AM-390 | 275 | Not directly accessible |
| GEN-AM-391 through GEN-AM-410 | 20 | Directly accessible as reported |
| **Total** | **410** | **135 accessible; 275 unavailable** |

The audit explicitly states that references to the middle range are provisional and that its traceability section is a sketch rather than an exhaustive matrix.

## 3. Separate 350-candidate research record

GEN-RES-001 v0.1.0 reports 17 provisional case groups and 350 previously enumerated candidate requirements. It gives grouped ranges (for example, 001–060, 061–075, and so on through 331–350) and anonymized case patterns.

That record is useful for case-level context and research history, but the 17 grouped ranges are not a substitute for 350 individual requirement statements. It also states that case counts are historical research bookkeeping, not a validated or representative dataset.

## 4. Identifier anomalies and unresolved mappings

The December 11 audit includes an example reference `0690`, which is outside the stated 001–410 range. Treat this as an unresolved identifier anomaly until the original source is recovered. Do not silently reinterpret it as `0069`, `069`, or another ID.

Other sample identifiers and category mappings in the audit are illustrative. They must not be treated as a complete traceability crosswalk.

## 5. Non-negotiable source integrity rule

Do not infer, reconstruct, fabricate, renumber, paraphrase from memory, or silently substitute missing requirement text.

To complete the 410-item audit, recover the original authoritative source containing all individual IDs and descriptions, together with its version/date and provenance. If the original 350-candidate source is a separate revision, preserve it as a separate corpus until a documented reconciliation establishes how it relates to the 410-item set.

## 6. Work permitted now

The accessible 135 GEN-AM entries may be indexed as a partial corpus only if their exact original text and provenance are available. GEN-RES-001 may be used for case-group context, not individual requirement-level conclusions.

The separate 50-entry governance register may be assessed under its own GOV/HUM/AIA/SEC/PRI/IND/CHD identifiers. It must not be counted toward GEN-AM coverage.

For every future mapping:
1. Preserve exact source text and ID.
2. Record source filename, version/date and location.
3. Distinguish original requirement from proposed engineering control.
4. Mark case-group inference separately from item-level evidence.
5. Record duplicate, conflict and omission decisions with rationale.
6. Map requirements to implementation and tests only where source text supports it.
7. Keep results as assessed, partially assessed, not assessed or blocked.

## 7. Required source recovery package

- Original 410-item source or a documented authoritative export.
- Original 350-candidate source if it is a distinct revision.
- Exact identifiers and complete descriptions.
- Version/date, author/source provenance and any revision history.
- Prior categories, annotations, conclusions and audit records.
- Evidence explaining how the 350 and 410 counts relate.

## 8. Current conclusion

P5 is not complete. The defensible conclusion is that the source corpus is not yet reconciled: one record reports 350 candidate requirements in grouped ranges, another describes a purported 410-item set with only 135 directly accessible IDs, and a separate 50-entry governance register uses different identifiers. The 275 middle-range GEN-AM descriptions remain unavailable. No full 410-item audit or one-to-one crosswalk is claimed.
