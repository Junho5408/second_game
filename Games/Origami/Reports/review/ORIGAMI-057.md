# Review: ORIGAMI-057 — v3 design doc final sync (R-024 9/536, boss phase 2 window, boss HUD inset)

- Reviewer: code-reviewer
- Commits: e8b45a8 (docs), 7af0a36 (status). Base: de5d55d6
- Result: **APPROVED**

## Scope
`check_scope.py Origami ORIGAMI-057` → `OK`. Changed: `Docs/design/{GAME_RULES,FEATURE_SPECS,CONTENT_SPECS,GAME_DESIGN}.md`, plus the task file (status/base_commit only).

## Acceptance criteria
1. **R-024 9 / 536** — GAME_RULES.md:327 now reads 「마지막 쪽 — 용」 9자, 합계 536자. Matches `StoryCatalog.LastPageTitle` (9 chars), INTERFACE_CONTRACTS C-340 (536) and DECISIONS 2026-11-30 (review 045 W-1). No other stale "8자/535자" text remains in design docs (the remaining `535` hits are economy money values, CONTENT §9.3, unrelated). PASS.
2. **CONTENT §6.10 = F-016 AC-11 (phase 2)** — CONTENT row "창 실루엣 판": phase 2 hides the plate, only the dragon body shows in the open window; row "용의 몸": visible all boss night, alone in phase 2. AC-11 now asserts plate hidden, body visible, window model = dragon. Matches code: `BossView.cs:232-236` (plate only in `BossPhase.Demands`, `ShadowModelId` = dragon in phase 2) and `:256` (body active all night), and DECISIONS 2026-11-30 "보스 2단계 …" (review 054 W-2). R-025 exception line and GAME_DESIGN were aligned too. PASS.
3. **Boss HUD inset** — CONTENT new row and FEATURE new AC-13 + F-016 phase-1 text: phase 1 only, no overlay, same outline/colours as the window plate, bottom right under the side buttons, ~200 × 166. Matches `OrigamiGui.cs:402,462` (`_bossHud` = Overlay.None ∧ boss; phase Demands ∧ !IsOver), `BossInsetRect` (width `SideButtonWidth` 200, height 12 + 188·0.9/1.1 ≈ 166), `BossView.RasterPlate` (same Fit/rim). Matches DECISIONS 2026-11-30 inset row (review 054 W-1). The note that the inset is text-free and so does not break the §6.7 text rule is correct. PASS.
4. **Tools** — `check_content_tables.py` → `OK` (41/41 tables); `balance_check.py all` → `ALL PASS`. PASS.

## Checklist
- Spec/decisions consistency: all three DECISIONS rows (536, phase 2 plate, HUD inset) are reflected; docs now match implemented 054 code.
- Conventions/boundaries: design-doc-only change inside `Docs/design/`; no code, meta or tech docs touched.
- Fallback body text (cut order 3) now describes "dragon reference outline ×1.5 as a plate in the plate style", consistent with `BuildFallbackBody` (`FallbackScale` 1.5) — an improvement over the old "창 실루엣 판의 용 윤곽" wording that no longer exists in phase 2.
- Risk of breaking anything: none (docs only); Core tests unaffected.
- Tests: N/A for docs; AC-13 is a [Unity] criterion already covered by 054's BossHudInsetTests (per 054 review).

## Findings
None blocking. No warnings.

- I-1 (Info): AC-13 is newly numbered after AC-11 but listed before AC-12 in FEATURE_SPECS F-016. Cosmetic ordering only; no change needed.

## Verification run by the reviewer
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-057` | `OK` |
| `python3 Games/Origami/Docs/design/tools/check_content_tables.py` | `OK` |
| `python3 Games/Origami/Docs/design/balance_check.py all` | `ALL PASS` |
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==` (1258/1258) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |

## Status
REVIEW → QA (`review=pass`).
