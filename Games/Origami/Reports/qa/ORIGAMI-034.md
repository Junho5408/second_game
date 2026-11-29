# QA ORIGAMI-034: IMGUI scaling by screen height, long-text wrapping, popular price-tag red

- QA: qa-engineer
- Date: 2026-11-29
- Branch: claude/serene-fermat-4bwjlo.
  - The task's merge commit is 679afe3.
  - The CI run that settles the task is at 4f0abb7, which contains 679afe3.
- Review: APPROVED_WITH_WARNINGS, including the re-review. W-1..W-3 are resolved. W-4 (the CONTENT_SPECS §6.7 colour and the CODING_CONVENTION GUI rule) is a docs follow-up for the Orchestrator, not a QA failure.
- **Result: PASS**. Status set to COMPLETED.

## Regression and environment checks

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==`, 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |
| CI run 46255147533 (head 679afe3) | `unity (Origami)` failed only on 2 ORIGAMI-031 tests (`SoundBoardTests.F014_*`, a test-setup bug fixed in 911b0bb). No Windows build, so no shots. ORIGAMI-034's own tests all passed (GuiLayout 10/10, WorldTests, Workshop) |
| CI run 46255570051 (head 4f0abb7) | success. EditMode 798/798. PlayMode 397 total, 395 passed, 0 failed, 2 known inconclusive. Windows build ok. Screenshots ok |
| `python3 studio/scripts/check_shots.py --strict <player shots, no _rt>` | exit 0, all 12 shots `ok` (walk_start 0.081, calendar 0.087, counter 0.131, seated 0.244 with paper 0.759) |

The two known inconclusive tests report "OnGUI was not called" in batchmode:
- `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`
- `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | GUI scale by screen height. At 1024×720, 1280×720, 1920×1080 and 16:10, the coin and money sit at the bottom-left and the hint panel at the bottom centre | **PASS** | See AC-1 below |
| 2 | Long one-line texts wrap or the panel fits; nothing is clipped | **PASS** | See AC-2 below |
| 3 | The popular price-tag red is distinct from ink | **PASS** | See AC-3 below |
| 4 | PlayMode layout tests, existing tests pass, strict screenshots | **PASS** | `GuiLayoutTests` 10/10 in both runs. No failure in run 46255570051. Strict shot check exit 0 |

**AC-1 evidence**
- `GuiLayoutTests.Scale_FollowsTheScreenHeight_WidthLimitedBelowFourByThree` and `Anchors_StayAtTheirScreenEdges_AtEveryResolution` passed in CI.
- They cover 8 resolutions: 1024×720, 1280×720, 1920×1080, 1280×800, 1920×1200, 1024×768, 1280×1024 and 2560×1080.
- Player shots at 1024×720:
  - `walk_start`, `calendar` and `counter`: the gold coin and money sit at the bottom-left (about y 668–700 of 720).
  - `calendar` and `counter`: the hint panel ends about 16 px above the bottom edge and is centred. It no longer floats at about 76 % height.
  - `seated`: the money is at the bottom-left, the guide is at the top, and the corner box and buttons are top-right.

**AC-2 evidence**
- `LongTexts_WrapInsideTheirBoxes_AtEveryResolution`, `PostTutorialHint_OneLineAt1024x720_WrapsOnTheNarrowest`, `Wrap_*` and `WrappedText_*` passed.
- Player `calendar.png`: the post-tutorial hint "이제부터 접는 법은 책에서만 볼 수 있어요. 앉아서 B 또는 책장에서 E" is fully visible on one line. The box spans x 190–833 of 1024, so there is no right-edge clipping.
- `seated.png`: the 3-line guide fits inside its box.

**AC-3 evidence**
- `WorldPalette.PopularRed #C0301C` plus a 2 px underline (DECISIONS). The CI test `F010_AC06_PopularPiece_TagNumberIsRed_WithThePopularPrice` checks the colour, the underline rows, and that a normal price has no underline.
- Player `counter.png`, enlarged 10×:
  - Both popular "13" tags (plane, the popular model on day 1) have red digits with a red underline. The ink samples about RGB (78,11,9) under the lamp.
  - The normal "12" is near-black ink, about (15,9,6), with no underline.
  - The tags are clearly distinguishable.

## Bugs

None found.

## Notes and untested areas

- Resolutions other than 1024×720 are verified only by the PlayMode layout calculations: `GuiLayout` rects and estimated text widths. The CI player shots are only at 1024×720. No real IMGUI rendering is captured at 1280×720, 1920×1080 or 16:10.
- The real `CalcSize` measurement at other DPIs or fonts is not exercised in batchmode. The tests use the deterministic width estimate.
- Visual vermilion is judged at 1024×720 with small tags (about 30 px wide). The colour difference is clear but the tags are small. That size is a design matter, not a defect.
- W-4 (docs still state `#661710` and 1280×720) is open for the Orchestrator as a follow-up.
- Local shot copies: `/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/ci20/run2/shots/player/`.
