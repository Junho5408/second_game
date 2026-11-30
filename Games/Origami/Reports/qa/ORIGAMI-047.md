# QA ORIGAMI-047: v3 Core boss night, lamp oil, dragon, boss records

**Result: PASS → COMPLETED.** Cloud checks passed, and `unity-compile` passed in CI run 46376441262 (EditMode 1200/1200).

- Branch: `worktree-wf_6b061817-9ae-1`.
- Base `06af5b8`. QA started at HEAD `f7bf430` (review r4 APPROVED).

## Verification run by QA
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` (before QA tests) | PASS, 1093/1093 |
| `bash studio/scripts/verify_core.sh Origami` (with QA tests) | PASS, 1101/1101 (+8 QA). No warnings from the new file |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `grep "Completed ="` in `RunEndReason.cs` and `Scripts/` | no hits. The member is gone |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-047 --role qa` | OK |

## Acceptance criteria
QA recomputed every expected value by hand from GAME_RULES R-025/R-026, CONTENT §2/§3.1/§4.3 and FEATURE_SPECS, then compared it with the test assertions and the behaviour of the game.

| Criterion | Result | Evidence |
|---|---|---|
| F-016 AC-01 (start values and demand list) | PASS | Start: HP 12, 3 lamps, 9 sheets, demands [plane, house, envelope, hat], beats [S9]. Demand list for `{house 3, plane 3, cat 5, dog 5, tulip 1}` → [cat, dog, plane, house]. A tie is broken by catalogue order (B1 before B3). `F016BossTests.F016_AC01_StartBoss`, `BossRulesTests.F016_AC01_DemandList_Examples`. QA added a demand list built from sales actually sold on night 12 (`Qa_DemandList_FromNight12Sales_TieBrokenByCatalogueOrder`) |
| F-016 AC-02 (GOOD) | PASS | HP 12 → 9 → 6 → 3 → 0, then [S10], then a dragon ★3 win with [S11]. Ending Dawn (GOOD), no epilogue line at 150. Sheets used 5, lamps lost 0, hits 4. Money, sales, completions and failures are unchanged. QA repeated the run with the dragon folded from a QA transcription of CONTENT §2 (`Qa_Dragon_FromContentTable_IsStar3_AndWinsTheNight`) |
| F-016 AC-03 (TRUE) | PASS | 6 books and 400 money → RisingDragon (TRUE) with the epilogue line |
| F-016 AC-04 | PASS | Sequence: miss → lamps 2; plane → HP 9; house ★2 → HP 7; house ★1 against envelope → lamps 1; dragon in phase 1 is crumpled → lamps 0 → BossLost, BAD-2, lamps lost 3. QA added a phase-1 dragon test using the QA transcription |
| F-016 AC-05 | PASS | BOSS book: NotAvailable in phase 1, readable in phase 2. Plane in phase 2 → lamps 2. T-02 → dragon ★1 at 0.888 ±0.01, lamps kept. `Waste` keeps the lamps. QA reproduced T-02 with its own transcription (`Qa_Dragon_T02_TailAtMinus01_IsStar1_0888`) |
| F-016 AC-06 / AC-07 | PASS | 8 wastes do not end the run; the 9th → BossLost. Waste×5 plus 4 hits → [S10] and sheets 0 → BossLost |
| F-016 AC-08 (lamp oil) | PASS | Buying oil: money −100, oil cost 100, then AlreadyOwned; the boss starts with 11 sheets. Money 99 → NotEnoughMoney. Money 100 → allowed, leaves 0. Day 5 → WrongMode. Not at the counter → WrongMode. Rejection order RunEnded → WrongMode → AlreadyOwned → NotEnoughMoney is also checked by `WorkshopRejectionOrderQaTests` |
| F-016 AC-09 | PASS | All rejection rows match the spec (`F016_AC09_Rejections`, `BossMode_*` QA tests) |
| F-016 AC-10 and the lamp-oil restore (AC-4) | PASS | After 11 wastes, `RestoreChapter` returns to the eve: day 13, money 150, `LampOil` false, `TotalOilCost` 0, boss null, RetryCount 1. The state equals `Eve(150)` by full snapshot comparison. `R023_BossRetry_RestoresLampOilAndOilCostExactly` reaches the eve through a played night 12 and passes two retries. The exact `TotalPaperCost` (34) is asserted in `R023RestoreTests:79` |
| F-008 AC-05 | PASS | Buying B6 leaves money 50. `StartBoss` from the bookshelf → WrongMode, and `BuyBook(B2)` there → AlreadyOwned. In the boss, `BuyBook(B2)` → WrongMode; money 50 and 6 books unchanged |
| F-012 AC-01/02 at game level | PASS | GOOD with dragon ★2; the epilogue line appears at 300 and not at 299; 6 books with ★2 gives GOOD. Two lamps lost still gives TRUE with the line. The pure ending table is also checked in `WorkshopAcSpecQaTests.F012_EndingTable_AC01_AC02` |
| F-012 AC-06 (NoRetry) | PASS | After a won boss night, `RestoreChapter` → NoRetry. QA also tested a win on the last sheet followed by NoRetry |
| F-013 AC-01 (boss wording) | PASS | NoSheetsLeft in Boss mode → "종이가 더 없어요", in other modes the normal text (`BossTextsTests`, `BossFlowTests`) |
| F-015 AC-05 | PASS | Beats: [S9] on start, [S10] on the Finish that brings HP to 0, [S11] on the win |
| Boss does not change completions, sales or failures; boss sheet is not the tutorial sheet (A3-6) | PASS | `AssertRecordsUnchanged`, `A3_6_BossSheet_IsNotTheTutorialSheet`. QA also checked sales and completions after boss hits in the night-12 sales test |
| C-355 / C-350 / C-371 | PASS | Surface and key tests are green (`BossSurfaceTests`, `BossFlowTests.C371_BossModeKeys`) |
| `RunEndReason.Completed` deleted (A3-9) | PASS | Value 1 is not defined. The surface is pinned in `EconomySurfaceTests` |
| Main merge: verify_core green, B3 page 2 = rabbit cover | PASS | 1093/1093 before QA. `F007F008BookTests` B3 page 2 = rabbit, which matches CONTENT §3.1 |
| check_scope / check_meta | PASS | OK / OK |
| unity-compile | PASS (CI) | Run 46376441262 (head 3608387 contains 15bc658), job `unity (Origami)` 141705021471: 0 `error CS`; EditMode 1200/1200, with `Origami.Tests.EditMode` (Core) at 1137/1137. See `Reports/build/ORIGAMI-047-051.md` |

## Tests added
All in `Unity/Assets/Game/Tests/EditMode/Core/Qa/BossNightV3QaTests.cs` (+ `.meta`). Each test plays commands through `WsDriver`; the dragon steps are QA's own transcription of the CONTENT §2 table, not `ModelCatalog`.

| Test | What it checks |
|---|---|
| `Qa_Dragon_FromContentTable_IsStar3_AndWinsTheNight` | The CONTENT §2 dragon gives ★3 100% and wins GOOD |
| `Qa_Dragon_T02_TailAtMinus01_IsStar1_0888` | T-02 gives ★1 at 0.888; lamps kept |
| `Qa_Dragon_InPhaseOne_IsCrumpled_LampOut` | In phase 1 the dragon is crumpled paper and one lamp goes out |
| `Qa_DemandList_FromNight12Sales_TieBrokenByCatalogueOrder` | Night-12 sales {house 1, dog 1} give demands [house, dog, plane, envelope]; boss hits do not change sales or completions |
| `Qa_DemandsCycle_AndHpStopsAtZero` | After the 4th demand the list starts again at the 1st; a ★3 hit at HP 1 → HP 0 (not −2), 5 hits, [S10] |
| `Qa_Phase2_DragonStar1OnTheLastSheet_LosesOnSheets_LampsKept` | Defeat check after a non-winning phase-2 Finish: BossLost with 3 lamps left; dragon grade stays None |
| `Qa_Phase2_DragonStar3OnTheLastSheet_Wins` | The win is checked before the defeat check; then NoRetry |
| `Qa_Phase2_ThreeMisses_LoseOnLamps` | Phase-2 misses with an owned model and with crumpled paper → BossLost, lamps lost 3, retry chapter 5 |

## Bugs
None found.

## Untested here
- `unity-compile`: now verified in CI (see the CI section below).
- F-016 AC-11 and AC-12, and other [Unity] or playtest criteria: outside this Core task (Runtime work and the user playtest).
- The boss-mode NoSheetsLeft rejection cannot be reached by commands: R-006 checks SheetOnTable first, as FEATURE F-004 AC-07 notes. Its wording is therefore tested only through `GameTexts`.

## CI verification (run 46376441262)
- Run: https://github.com/Junho5408/second_game/actions/runs/46376441262, head 3608387. `git merge-base --is-ancestor 15bc658 3608387` is true.
- unity-compile **pass**: 0 `error CS` and 0 `warning CS0618` in every log.
- EditMode **pass**: 1200/1200, with Core 1137/1137.
- PlayMode has 2 failures: `WorkshopArtTests` dusk 5-sheet literal and `WorldPropsTests` calendar today-frame overlap. Both are in ORIGAMI-051's scope and are not caused by 047 boss code (see `Reports/build/ORIGAMI-047-051.md`). PlayMode is not a verification item of 047.
- Result: **COMPLETED**.
