# Review ORIGAMI-035 — 기획 문서 최종 동기화 (밤 공방 실제 값)

- Reviewer: code-reviewer
- Branch: worktree-agent-a6d3d83b1bc08da84, impl commit 1dcc0f6, base 1db86fb
- Result: **APPROVED_WITH_WARNINGS**

## Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-035` | OK |
| `git diff --stat 1db86fb 1dcc0f6` | only `Docs/design/{CONTENT_SPECS,FEATURE_SPECS,GAME_DESIGN}.md` + own task file |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `[Core]` lines re-extracted per design file (`grep -F "[Core]"`, sha1) 1db86fb vs 1dcc0f6 | identical in all files (FEATURE_SPECS 82 lines, GAME_DESIGN 1) |
| GAME_RULES.md, balance_check.py, tools/gen_parity.py | untouched |
| CONTENT §6.1 block (from `### 6.1` to `### 6.2`) | byte-identical |
| Diff hunks | only the header note, §6.4–§6.7 (CONTENT), header + F-003 AC-05 + F-007 AC-06 (FEATURE), header + 9/11/12 + moon wording (GAME_DESIGN); §1–§5 and §7–§9 untouched |

## Acceptance criteria
1. **CONTENT §6.4 / §6.5 real values** — met.
   - §6.4 table matches every value in `NightLights.cs`: DeskLamp (1.95, 1.22, 1.95) 1.3 / 3.0 m / 70° shadowed; LampGlow (1.95, 1.05, 1.95) 1.85 / 3.5 m shadowed; Fire (−3.85, 0.45, −1.4) 3.0 / 7.5 m, no shadow, ±15 % 0.5–2 Hz; Lantern 2.3 / 3.5 m; Candle (−3.85, 1.25, 2.7) 2.0 / 3.5 m ±8 % 1–3 Hz; Accent 0.8 / 3.0 m / 30° no shadow; colours match the `Hex` values; 6 pixel lights, 2 shadowed, strength 0.9, shadow distance 12, probe 0.8, no directional moon. Moon card opacities 0.035 / 0.05 match the README table row (W-028 W-2). Post values (+0.75 EV, bloom 1.5/1.5, vignette 0.4) match `PostVolume.cs` and ARCHITECTURE §7 (line 162, "세기 주의" line 176).
   - §6.5 texture names all present in `Art/ASSETS.md` and `Art/CREDITS.md` (painted_plaster_wall, Carpet015, rough_pine_door, rust_coarse_01, dark_brick_wall, slate_floor_03, bark_brown_02, standing_chalkboard_01, book_pattern, wooden_lantern_01, wood_table_001, Paper003); replaced names (plastered_wall_02, fabric_pattern_05) and reasons match ASSETS.md. Texel densities (230–256, 170, 1280 px/m), paper mean 0.97 (inside DECISIONS 0.95–1.0), plaster `_Color` (1.00, 0.86, 0.64), rug ≈ `#46201A` all match.
   - §6.6 / §6.7 additions match `Scripts/Gameplay/README.md` (sky 3.2 × 2.4 + 4 well planes, moon (−1.5, 1.8), teal rim omitted, surround 0.03 / firebox 0.06, flame ±15 % / ±6 %, desk props and positions, candle shelf 1.12), `NightSky.cs` (StarCount 40, DuskHeight 0.45) and `Scripts/World/README.md` (calendar (3.99, 1.50, 0.0), stack 0.20 × 0.0036 × 0.20, card brightness 0.38/0.5/0.6/0.55, price tag 0.6 → 1.0 in 0.2 s). GAME_DESIGN 12 polish values match `Scripts/UI/README.md` (0.35 s money pop, 0.6 s sleep fade, 1.0 s morning fade). Cranes marked as unbuilt optional decoration — consistent with DECISIONS 2026-11-29 (row "종이학 장식 … 선택 구현").
2. **F-007 AC-06 wording** — met. Seated close = B or the book panel close button (`OrigamiGui.cs:486`, `WorkshopTexts.Close`), bookshelf close = Esc·E·B (`ScreenFlow.cs` Bookshelf case), desk-book click close only when the panel does not cover the book — consistent with both DECISIONS rows (F-007 AC-06 / 책 닫기 정정). See W-1 on the lead phrase.
3. **F-003 AC-05 west** — met. Chair point (2.5, 0.8) (CONTENT §6.1) − 1.1 / 1.3 m in x = (1.4, 0.8) / (1.2, 0.8), as in DECISIONS 2026-11-29. Check content and numbers of the AC otherwise unchanged; it is an [Unity] AC, so the [Core] hash is unaffected.

## Findings

### W-1 (Low) — "기본 수단은 B·Esc" overstates Esc while seated
- Location: `Docs/design/FEATURE_SPECS.md` F-007 AC-06 ("닫기(`CloseBook`)의 기본 수단은 B·Esc다(앉음에서는 B 또는 …)"); `Docs/design/GAME_DESIGN.md` 표현 결정 9 ("기본 수단은 B·Esc(앉음에서는 B·닫기 버튼)").
- Problem: in `ScreenFlow.HandleKey` the Seated case has no Escape branch (Esc does nothing for the book; `KeyTableTests.cs:304`, `ScreenFlowV2SpecQaTests.cs:129`), and the FoldTable uses Esc to cancel a drag (FEATURE F-002 controls line). The parenthetical already gives the right per-mode keys, so the text is not wrong, only the lead clause reads as if Esc closes the book in every mode. It follows the task's criterion literally.
- Impact: a tester skimming the AC might expect seated Esc to close the book. Low.
- Recommendation (next design pass, not blocking): phrase it as "닫기: 앉음 = B·닫기 버튼, 책장 읽기 = Esc·E·B".

### W-2 (Low, Orchestrator-owned, outside this task's scope) — DECISIONS row says seated Esc = pause
- Location: `Docs/DECISIONS.md` (main checkout), 2026-11-29 row "책 닫기 정정 … (앉아서 Esc는 일시정지)".
- Problem: the code does not open the pause menu on seated Esc. `OpenPause` is only called from the Walking case (`ScreenFlow.cs:122-124`) and from `DebugApplyState`; seated Esc is "nothing" per the QA tests above. The design docs in this task correctly do not repeat the claim.
- Impact: misleading decision log. No effect on code or this deliverable.
- Recommendation: Orchestrator corrects the remark to "앉아서 Esc는 책에 아무 동작 없음(끌던 접기 취소)".

### N-1 (Info) — source README has stale numbers in its lead paragraph
- `Scripts/Systems/README.md:30` still says moon cards 0.06 / 0.08 while its own table row (line 47) and the code use 0.035 / 0.05. CONTENT §6.4 correctly uses 0.035 / 0.05. A developer/architect task can fix the README.

## Summary
Docs-only change in scope. Every changed number and name I checked matches the code constants and READMEs. [Core] lines, rule values (§6.1), GAME_RULES and balance_check are unchanged. Two low wording warnings, neither blocking.
