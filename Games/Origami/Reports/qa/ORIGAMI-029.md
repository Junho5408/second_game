# QA ORIGAMI-029: in-world UI (calendar, paper stack, desk book, price tags, chalkboard), coin HUD, skin, juice

- QA: qa-engineer
- Date: 2026-11-29
- Branch: claude/serene-fermat-4bwjlo, HEAD 89dbde1. The CI head is 6d4b3f9. 6d4b3f9..HEAD changes only the review report and
  task files (ORIGAMI-029/034/035), with no Unity file.
- Base commit: f1a6ebd
- Review: APPROVED_WITH_WARNINGS (fix pass 1). W-3, W-5, W-7 and W-8 are follow-up tasks ORIGAMI-034/035.
- **Result: PASS**. Status set to COMPLETED.

## Regression and environment checks (run by QA)

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==`, 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |
| `python3 -m pytest studio/tests -q` | 62 passed |
| `git diff --stat f1a6ebd HEAD -- Games/Origami/Unity/Assets/Game/Core` | empty: Core is unchanged |
| `python3 studio/scripts/check_shots.py --strict <player shots, no _rt>` | exit 0. All 12 shots are `ok`. Tour status ok on D3D11/WARP, Linear, 1024×720 |
| CI `unity` run 46251786865 (head 6d4b3f9), job `unity (Origami)` | success. EditMode 798/798. PlayMode 365 total: 363 passed, 0 failed, 2 inconclusive (known OnGUI ones). Windows build ok. `screenshots (Origami)` ok |

Strict shot metrics for the player screen shots (`_rt` excluded, per DECISIONS 2026-11-29):

| shot | mean | paper | note |
|---|---|---|---|
| door | 0.064 | - | ok, unchanged from the review |
| walk_start | 0.081 | - | ok |
| calendar (new) | 0.085 | - | ok. Taken on day 4 after a settlement and not darkened, so no fade leaks into shots |
| counter | 0.126 | - | ok, with 3 displayed pieces and 3 price tags |
| seated / seated_deferred | 0.252 / 0.257 | 0.759 / 0.772 | ok. The paper is still the brightest surface |
| others (bed, desk, desk_deferred, desk_nopost, door_inside, fireplace) | 0.085–0.163 | - | ok |

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | C-195 room objects: calendar, paper stack, desk book, price tags, chalkboard, prop avoidance | **PASS** | See the per-spec table below. The CI tests `WorldPropsTests` (15) and `WorldAvoidanceTests` (6) all passed. `calendar.png`: X on 1–3, a circle on 4 and a star on 7. `counter.png`: tags "13/12/13" with coins and stars, and the chalkboard shows the plane silhouette and "×1.5" |
| 2 | Walking HUD = coin + money only; code-built GUISkin (walnut, brass, KoreanFont) | **PASS** | `F013_AC03_WalkingHud_IsOnlyTheMoneyLine…`: `{"20"}`, then `{"77"}` after F-011 AC-01. `Skin_WalnutPanels_BrassBorder_OffWhiteText_GoldTitle` and `HudCoin_IsGold…` passed. The shots show the gold coin and money at the bottom left, and Korean text renders in the panels |
| 3 | Juice: sleep fade, sale/coin animation, values recorded | **PASS** | `Juice_Settlement_FadesToBlack_ThenTheMorningFadesIn`, `Juice_MoneyPops_…CoinSpinsWhenItGrows` and `Juice_TheShotHookSleepsWithoutAnyFade` passed. Values are in `Scripts/UI/README.md` (0.35 s pop, 0.6 s night, 1.0 s morning) and `Scripts/World/README.md` (tag pop 0.6→1, 0.2 s). The criterion names the Gameplay README, but the task notes and DECISIONS 2026-11-29 (029 scope) place the values in the UI/World READMEs instead. Accepted |
| 4 | F-007 AC-06, F-010 AC-06, F-011 AC-07, F-013 AC-03/05 tests (16:9), `calendar` ShotPoses row, strict shots | **PASS** (F-013 AC-05 is a user playtest, see below) | All named tests passed in CI. The camera aspect is asserted 16/9. `ShotPoses_HaveTheCalendarWallRow…` passed. My strict run exited 0 |
| 5 | Unity CI compile, EditMode, PlayMode, build | **PASS** | Run 46251786865, see `Reports/build/ORIGAMI-029.md` |
| 6 | Review 027 notes: W-1 text moved to WorkshopTexts, W-3 cursor re-apply | **PASS** | `W1_LookHint_LivesInWorkshopTexts` and `W3_CursorGuard_ReappliesTheLock…` passed. The doc wording is deferred to 033 as the criterion says |

### Spec values checked against the tests (independent read of FEATURE_SPECS and CONTENT §5/§6.7)

| Spec | Required | Test assertion | Result |
|---|---|---|---|
| F-013 AC-03 calendar | Day 1 has 0 X and a circle on 1. Day 4 has X on 1–3 and a circle on 4. Changes in the frame the new day starts. Star on day 7 | `F013_AC03_Calendar_EachDay1To7…` loops days 1..7. It checks CrossCount = day−1, CircledCell = day and the star, plus pixels: an X colour #661710 in past cells, paper in today/future cells, and a red ring on today. It also checks that the calendar is redrawn once per day in the frame of `Night`. The position (3.99, 1.50, 0.0) is within ±0.05 of 3.95 | PASS |
| F-013 AC-03 paper stack | 5 → 4 the frame after `TakeSheet`, 0 sheets and tag "0" | `…PaperStack_FiveToZero…`: the tag text equals the exact N at each of the 5 steps, ends at "0", and stays "0" after the refused `TakeSheet` | PASS |
| F-013 AC-03 HUD | Walking: one money line, "20" on a new run and "77" after F-011 AC-01. No "일차", "남은 종이" or "인기" lines walking or seated | `…WalkingHud…` and `…SeatedHud_HasNoDaySheetsPopularLines…`: the forbidden words are checked on every visible line, walking, seated with and without a sheet, and paused. There is no HUD under an overlay | PASS |
| F-013 AC-03 / F-007 AC-06 viewport (16:9) | Calendar centre from the start view (yaw 90°). Stack tag and desk book centres in the fold view inside [0.02, 0.98], with no sheet and with a new sheet | `F013_AC03_F007_AC06_ViewportPositions_16x9`: aspect = 16/9, all 5 checks, and the props stay `Home` with a new sheet. x fixed at 2.28 / 2.72, tag z 1.47 | PASS |
| F-007 AC-06 desk book | Click opens and closes like B. The book shows on the left. The paper grab wins. Decoration while walking | `F007_AC06_ClickOnTheDeskBook…` (open, close, B, over-GUI ignored, the press must start on the book), `…PaperGrabBeatsTheBookClick…` (a drag from the paper released on the book only folds, 0 book clicks), `…WhileWalking_TheDeskBookIsDecoration` | PASS |
| F-010 AC-06 price tags | The F-011 AC-03 example "8"(★2), "4"(★1), "12"(★3). A tag the frame after `Finish`. 0 after the settlement. Popular price in red | `F010_AC06_PriceTags_F011AC03_Example…`: texts {8, 4, 12}, stars {2, 1, 3}, slot x = 1.7 + 0.4i, z −2.05, slots 4–5 hidden, pop-in scale < 1 then 1, sum 24 = the counter screen, 0 tags on day 2, money 40. `…PopularPiece_TagNumberIsRed…`: plane day 1 = "13" in red #661710, and a normal price has no red | PASS |
| F-011 AC-07 chalkboard | Days 1–7 = CONTENT §5 (plane, house, tulip, house, dog, tulip, cicada), "×1.5", no letters, owned or not | The `PopularByDay` array in the test matches the CONTENT_SPECS.md:234 table exactly. Each day has a silhouette and "×1.5" pixels. The board is redrawn only on a change | PASS |
| CONTENT §6.7 digits/icons only in the room | Only 0–9, "×" and "." | `WorldGlyphs.Supports` allows exactly `0-9`, `×` and `.`, and `DrawText` skips any other glyph (`Glyph(ch) == null → continue`). There is no `TextMesh`, `Font` or Korean string literal in `Scripts/World/*.cs` (grep) | PASS |
| DECISIONS prop avoidance | Slide outward up to the desk edge, else hide at once. The hidden book cannot be hit | `WorldAvoidanceTests`: slides at 3 m/s and returns at the same speed, smallest outward offset, the tag moves with the stack, `Hidden` turns the renderers off in the same frame, `HitTest` is false while hidden, and a new sheet leaves both props home | PASS |
| Juice and shots | Fades never darken CI shots | `Juice_TheShotHookSleepsWithoutAnyFade` passed. The player `calendar` and `bed` shots taken after a settlement have normal brightness (0.085 / 0.090) | PASS |

## Bugs

None found that block this task.

Known look items that are already tracked, so they are not new bugs:
- In `calendar.png`, the one-time hint panel cuts off the text at its right edge ("… 책장에서 E"). This is review W-7 (GUI
  scaling/clipping), tracked as ORIGAMI-034.
- On the player `counter.png` the popular "13" reads only slightly redder than the ink "12" at 1024×720. This is review W-8,
  tracked as a follow-up. The red colour itself is verified by a pixel test.

## Tests added

None. The developer's 21 new World PlayMode tests already cover every value I checked, each with exact asserts against the spec.
I found no gap that a new test would close without the Unity Editor.

## Untested areas

- F-013 AC-05, F-007 AC-07 and the "Korean not broken" part of F-013 AC-04 are user playtests. No automated verdict is possible.
- 16:10 aspect: the spec says only "배치" (designed to fit). The tests and AC fix 16:9. 16:10 is not tested.
- The look on real GPUs. The player shots come from WARP (Microsoft Basic Render Driver).
- Juice smoothness in real time. Only the timer values and their start/stop conditions are tested.
