# Review ORIGAMI-047 — v3 Core: 보스 밤·등불 기름·용·보스 기록 (round 1)

**Result: CHANGES_REQUESTED**

Base `06af5b8`, commits `6e85ea2` (implementation), `9c6b006` (task notes). Reviewer worktree branch `worktree-wf_6b061817-9ae-1`.

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-047` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS — 1039/1039 (net8.0 tests against the netstandard2.1 / C# 9 Core.Build) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `grep -rn "RunEndReason.Completed" Unity/Assets/Game` | no hits (Runtime does not use it) |

Task state when I picked it up: `IN_PROGRESS` (not REVIEW). The developer stopped on AC-3 and asked for a scope extension in the task notes.

## Acceptance criteria
| AC | Status | Evidence |
|---|---|---|
| AC-1: C-355 / C-350 boss commands / C-371 boss keys, dragon, BOSS book, F-016 AC-01~AC-10, F-008 AC-05, F-012 AC-01·02·06, F-013 AC-01 boss wording, F-015 AC-05, records unchanged, A3-6 | **met** | See "Checked" below |
| AC-2: scope OK, verify_core PASS, .meta OK | **met** | table above |
| AC-3: delete `RunEndReason.Completed` (A3-9) and its use in `GT/Endings/EndingRulesTests.cs` | **NOT met** | `Core/Economy/RunEndReason.cs:15` still declares `Completed = 1` (B-1) |
| AC-4: R-023 restore with lamp oil, TotalOilCost / LampOil restored exactly, TotalPaperCost exact | **met** | `R023RestoreTests.R023_BossRetry_RestoresLampOilAndOilCostExactly` (oil 100 → 0, LampOil → false, money = eve money, reflection compare = replayed eve, twice); `TotalPaperCost == 34` at line 79 |

## Findings

### B-1 (blocking, AC-3) — `RunEndReason.Completed` still declared
- **Where:** `Games/Origami/Unity/Assets/Game/Core/Economy/RunEndReason.cs:10-16`. The last reference is `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Economy/EconomySurfaceTests.cs:92` (`"Completed=1"` surface pin).
- **Problem:** AC-3 (A3-9, ORIGAMI-046 review W-1) is not met. The developer did the `EndingRulesTests` part (now `(RunEndReason)1`) but could not delete the member. Doing so would break the surface pin in `EconomySurfaceTests.cs`, which is outside `file_scope`. Stopping there was correct: it did not edit outside scope.
- **Impact:** the v2 value is still public. A3-9 says value 1 must be left empty so old tests cannot pass by accident. INTERFACE_CONTRACTS C-330 marks it `[T5 삭제]`, so the contract and the code disagree.
- **Fix:** the Orchestrator adds `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Economy/EconomySurfaceTests.cs` to the ORIGAMI-047 `file_scope`. The developer then deletes `Completed = 1` and removes `"Completed=1"` from `RunEndReason_Values` in one commit, and updates the comment above the test. Optionally add `Assert.IsFalse(Enum.IsDefined(typeof(RunEndReason), 1))`. Nothing else needs to change.

### N-1 (minor) — boss-eve hint flag is set even when StartBoss is rejected
- **Where:** `Core/Screens/ScreenFlow.cs` `StartBoss()`. `_bossEveTableUsed = true` is set before `_game.StartBoss()` is called, whether or not Core accepts it.
- **Problem:** C-371 defines `BossEveHintVisible` as "이 아침에 아직 테이블 E를 안 함". If the Runtime calls `ScreenFlow.StartBoss()` on day 13 outside Walking (e.g. Counter), Core rejects it with WrongMode, but the flag is already set. The hint then stays hidden after returning to Walking. Through `ProcessKeys` the call only happens in Walking, where it is always accepted, so there is no current impact.
- **Fix (optional):** set the flag only when `r.Accepted`, or drop it, since `Snapshot.Boss == null` already covers the accepted case.

### N-2 (info) — ScreenFlow opens Result directly when an accepted command ends the run with nothing queued
- **Where:** `ScreenFlow.Track`: `if (Overlay == Overlay.None && !ShowNextStory() && Snapshot.IsEnded) Overlay = Overlay.Result;`
- This is a new behaviour, needed for BossLost, which has no story beat and no settlement. Sleep is unaffected because Sleep sets Settlement before calling `Track`. It matches the C-371 key-table row "Overlay Result (또는 Mode Ended)" and is documented in the class remarks. The Runtime (T10/T11) should expect Result to open straight after the losing Finish/Discard. No change requested.

## Checked (no issue)
- **C-355 `BossRules`:**
  - `DemandList` sorts by count descending, ties in catalogue order, takes the top 4, and fills with plane/house/envelope/hat skipping IDs already listed; null sales → ArgumentNullException.
  - `Start`: HP 12, lamps 3, 9 sheets (+2 with oil).
  - `TakeSheet` guards: ArgumentNullException, InvalidOperationException when the night is over or no sheet is left.
  - `Finish`:
    - Hit lowers HP by the grade (floored at 0) and advances the demand modulo 4.
    - HP 0 → Dragon phase with EnteredDragonPhase.
    - Miss puts out one lamp and keeps the same demand.
    - Dragon ★2+ wins; dragon ★1 is TooWeak with no change.
    - The loss check runs only when not won, so a win on the last sheet is a win (tested).
  - `Discard` changes nothing but the sheet, then runs the loss check. `CurrentDemandId` is null in phase 2. The surface matches the contract (`BossSurfaceTests`).
- **C-350 boss commands:**
  - `BuyLampOil`: RunEnded → WrongMode (≠ Counter or day ≠ 13) → AlreadyOwned → NotEnoughMoney (money = 100 allowed); money −100, TotalOilCost +100.
  - `StartBoss`: RunEnded → WrongMode (≠ Walking, day ≠ 13, or already started); fires [S9].
  - In Boss mode, TakeSheet, folds, Finish/Discard, OpenBook/CloseBook/TurnPage are accepted. StandUp, SkipGuide, Interact and BuyBook are WrongMode. OpenBook(BOSS) is NotAvailable except in phase 2 while the night is on.
  - `BossFinish` candidates: phase 1 = owned books, phase 2 = owned books + BOSS (dragon last). S10 fires on entering phase 2, then S11 and BossWon on a win, BossLost on a loss.
  - `End` passes `DragonGrade` and `LampsLost` to `EndingRules.Evaluate`.
  - Display, completions, sales, failures, money and paper cost are unchanged (`AssertRecordsUnchanged` in AC-02/04/06).
- **A3-6:** a boss sheet sets `_sheetIsTutorial = false`, the free sheet stays unused, and `TakeSheetHintVisible` is Seated-only (`A3_6_BossSheet_IsNotTheTutorialSheet`).
- **Dragon (CONTENT §1 row 25 and §2), recomputed against `balance_check.py` `REF["dragon"]`:**
  - Model: name 미완의 종이 용, price 0, difficulty 4 (§4.4 ★★★★), 8 actions (7 folds + 1 crease), 2 mountain folds, 0 위 N겹, techniques text identical.
  - Steps: Kite, then (1,2t−1)→(1−2t,1−2t) and (2t−1,1)→(1−2t,1−2t), then the mountain fold (t,−t)→(−t,t), then the mountain fold C→(−0.1,−0.1) (= `_fl` reflection literal), then the valley fold TR→(0.1,0.1). The 8 book texts are identical to §2.
  - BOSS book: 12 pages; 0 = Note, 1 = Symbols, 2 = Cover, 3..10 = steps, 11 = Complete.
  - T-02 (tail misplaced) gives dragon ★1 at 0.888 ±0.01. The exact reference is crumpled paper for shelf candidates and ★3 with BOSS.
- **F-016 AC-01~AC-10:** each one has a game-level test in `F016BossTests` with the spec's literal numbers:
  - AC-02: HP 12→9→6→3→0, 5 sheets used, 0 lamps lost, 4 hits.
  - AC-04: lamps 2 → HP 9 → ★2 hit to HP 7 → ★1 house is a miss → lamps 1 → dragon in phase 1 is crumpled → BAD-2 with 3 lamps lost.
  - AC-06: 8 and 9 Wastes. AC-07: S10, then immediately BossLost.
  - AC-08: the oil cases 150/99/100/day 5/walking.
  - AC-09: the rejections. AC-10: restore after oil.
- **F-012 AC-06:** NoRetry after BossWon. **F-013 AC-01:** Boss NoSheetsLeft shows "종이가 더 없어요"; ScreenFlow passes `Snapshot.Mode` at rejection time.
- **C-370 texts:** the HUD boss line "보스 종이 n · 등불 l · 손님 hp" and the `HudData` boss values. The counter oil line has 100원 and 있음 variants. The result boss line reads "용 ★n / 없음". `BossEveHint` and `DragonTooWeak` constants are present.
- **C-371:**
  - Walking E on the day-13 table calls StartBoss.
  - Boss key row: Esc = pause, Enter = Finish, the seated folding keys, Book = ToggleBook, PageLeft/PageRight only with the book open; SkipGuide and StandUp do nothing.
  - OpenPause works in Walking or Boss. Dragon ★1 gives an Info `DragonTooWeak` message. Restore and NewRun reset the hint flag.
- **Unity compile risk (CI is the only compiler):**
  - Only additions to public types (enum value `Boss = 7`, new members, a new `RejectMessage` overload); the 2-argument overload is kept.
  - Changed constructors (`GameSnapshot`, `HudData`, `BossState`) are `internal`. No `InternalsVisibleTo` exists for Core, and Scripts/PlayMode construct none of them.
  - No `UnityEngine` in Core. Tuple syntax and named tuple elements are valid C# 9.
- **Tests:** about 70 new tests (BossRules, surface, BossBook, F016 game level, BossFlow, BossTexts, R-023 boss retry). The reflection snapshot compare covers `Boss` and `BossPageAvailable`. QaDriver and the rejection-order QA tests cover the new commands.

## Required for re-review
1. Orchestrator: extend `file_scope` with `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Economy/EconomySurfaceTests.cs`.
2. Developer: delete `RunEndReason.Completed` and the `"Completed=1"` pin in one `ORIGAMI-047:` commit, then rerun `verify_core.sh`.
3. N-1 is optional.
