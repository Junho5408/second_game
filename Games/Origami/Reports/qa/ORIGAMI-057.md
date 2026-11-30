# QA: ORIGAMI-057 — v3 design doc final sync (R-024 9/536, boss phase 2 window, boss HUD inset)

- QA: qa-engineer · Commits under test: e8b45a8 (docs), 7af0a36 (status); review cb636e2 APPROVED
- Type: docs only (`Docs/design/`), verification items: `review` (pass). No `unity-*` items.
- **Result: PASS → COMPLETED**

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | R-024 states LastPageTitle 9 chars, total 536 | PASS | GAME_RULES.md:327 「마지막 쪽 — 용」 9자, 합계 536자. Code: `StoryCatalog.LastPageTitle = "마지막 쪽 — 용"` (Core/Story/StoryCatalog.cs:14); `python3 -c "print(len('마지막 쪽 — 용'))"` → 9. StoryCatalogTests: beats sum 339, test asserts 9 chars, 339+188+9 = 536. Matches DECISIONS line 109. `grep "8자\|535자" Docs/design/*.md` → no stale hits. |
| 2 | CONTENT §6.10 and F-016 AC-11 agree: phase 2 hides plate, dragon body in open window | PASS | CONTENT_SPECS.md:768 (plate hidden in phase 2), :772 (body visible all boss night, alone in phase 2); FEATURE_SPECS.md AC-11 (plate visible = false, body visible = true, window model = dragon). Code BossView.cs:232-236 (`plate` only in `BossPhase.Demands`; `ShadowModelId` = `ModelIds.Dragon` in phase 2) and :256 (`_body.SetActive(night)`). R-025 exception line and GAME_DESIGN also aligned. Matches DECISIONS line 117. |
| 3 | FEATURE/CONTENT describe the boss HUD inset (phase 1 only, same outline as plate) | PASS | CONTENT §6.10 new row "보스 HUD 인셋" (bottom right under side buttons, ~200 × 166, phase 1 only, hidden under overlays/phase 2/walk/seat, same colours); FEATURE F-016 phase-1 text + AC-13. Code OrigamiGui.cs:402 (`_bossHud` = Overlay.None ∧ Boss), :462 (`BossInsetModelId` only in `BossPhase.Demands` ∧ !IsOver), `BossInsetRect` w = SideButtonWidth (200), h = 12 + 188·0.9/1.1 ≈ 165.8. Matches DECISIONS line 116. |
| 4 | check_content_tables.py OK; balance_check.py all ALL PASS | PASS | `python3 Games/Origami/Docs/design/tools/check_content_tables.py` → `표 41개 중 문서에 있음 41개 / OK`; `python3 Games/Origami/Docs/design/balance_check.py all` → `ALL PASS` (boss-median-win 86.8%). |

## Bugs
None.

## Observations (not defects)
- AC-13 is listed between AC-11 and AC-12 in F-016 (review I-1, cosmetic).
- The inset is also hidden once the boss is over (`!IsOver`); docs cover this implicitly (result screen overlay / not phase 1). No action.

## Tests added
None (docs-only task; AC-13 Unity behaviour is covered by ORIGAMI-054's BossHudInsetTests, not re-verified here).

## Untested areas
- Unity runtime behaviour of the plate/body/inset was checked by code reading only; Unity CI verification belongs to ORIGAMI-054/055.
