# QA ORIGAMI-052: v3 T11 Runtime (story props, receipts, result/settlement screens, lamp oil) + §15.6 shim deletion

**Result (QA r4, CI): COMPLETED.** CI run 46392863716 (head `5f800b4`, which contains the fix `25004b6` and every ORIGAMI-052 commit; job `unity (Origami)` success): unity-compile pass (0 `error CS`), unity-editmode pass 1228/1228, unity-playmode pass 434/436 with 0 failed and only the 2 known `WorkshopSmokeTests.OnGui_*` inconclusive. `StoryPropsTests` 6/6 (BUG-ORIGAMI-052-1 confirmed fixed), `QaStoryScreens052Tests` 2/2. Windows build `Origami-windows-build` (artifact id 15363849837) produced; `screenshots (Origami)` success. Details: `Reports/build/ORIGAMI-052.md`.

BUG-ORIGAMI-052-1: **closed** (verified in CI).

Acceptance criteria: all PASS. The rows marked "CI pending" below (1a, 1c, 1d, 1e, 1f, 1h, 1i) are now confirmed by the PlayMode run above.

## History

**QA r3 (after the BUG-ORIGAMI-052-1 fix): AWAITING_UNITY.** All cloud checks pass and the fix is verified by reading the code. unity-compile, unity-editmode and unity-playmode are reset to pending, because Runtime code changed since run 46389429342 and all three must be re-run in CI. A `unity` run with the job `unity (Origami)` is needed on a commit that contains `25004b6`.

## QA r3: re-verification of BUG-ORIGAMI-052-1 (branch `claude/serene-fermat-4bwjlo`, HEAD `c3eeb54`)

| Command / check | Result |
|---|---|
| Local compile of Core, Runtime and PlayMode tests from the **main tree** against the CI player DLLs (`scratchpad/c052m/build.sh`, a copy of `c052/build.sh` with the csproj paths moved from the removed worktree to `/home/user/second_game`; this resolves review W-6) | core 0 errors, rt 0 errors, pm 0 errors |
| `bash studio/scripts/verify_core.sh Origami` | PASS, 1165/1165 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `grep -rn Obsolete Games/Origami/Unity/Assets/Game/Core` | 0 |
| `git diff --stat 8ed1c18 HEAD -- Games/Origami/Unity` | only `Scripts/World/StoryPropsView.cs` (+5/−3). No test files changed, so the failing test was not weakened. |
| `check_scope.py Origami ORIGAMI-052 --role qa` | OK |

Code reading, fix `25004b6`:
- `StoryPropsView.cs:246-257`: `_letter.transform.localPosition = LetterCentre` was added. StoryLetterPaper is now at `Vector3.zero`, StoryLetterFold at `(0, T/2+0.0005, −0.12·H)` and StoryLetterSeal at `(0, T/2, 0)`, all local to `_letter.transform`. This is the same pattern as `_oil`.
- `RoomKit.Part` (`Systems/RoomKit.cs:61-67`) sets `localPosition` under the given parent. So each part's world position = LetterCentre + offset, which is the same as before the fix (no visual change).
- `PartPosition("letter")` (`StoryPropsView.cs:104-109`) returns `_letter.transform.position`. In the test, the loose view root is at the origin, so the value is now (−3.0, 0.005, −2.75). This matches the expectation at `Tests/PlayMode/World/StoryPropsTests.cs:59` (`AssertAt(new Vector3(-3.0f, 0.005f, -2.75f), …)`, Tol 1e-4). The test should pass in CI.
- BUG-ORIGAMI-052-1 status: **fixed in code, confirmation pending in CI** (PlayMode).

Earlier result (QA r2, CI run 46389429342): FIX_REQUIRED. Its history follows.


**Earlier result (r2): FIX_REQUIRED.** CI run 46389429342: unity-compile pass, unity-editmode pass (1228/1228), unity-playmode FAIL (1 failed: BUG-ORIGAMI-052-1). Earlier QA pass: cloud checks PASS.

Branch `worktree-wf_8aeee9df-5eb-1`, HEAD `8c0efe4` (review r4 APPROVED_WITH_WARNINGS). Base `881051d`.

## Commands run

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS, 1165/1165 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK (including the new QA test `.meta`) |
| `grep -rn Obsolete Games/Origami/Unity/Assets/Game/Core` | 0 hits |
| `grep -rn "CS0618\|Obsolete"` over all `Assets/Game/**/*.cs` | only `ShimAssert.cs` (now unused, W-4) and the `Core_HasNoObsoleteShimLeft` guard test |
| Local compile of Core, Runtime and PlayMode tests against the CI player DLLs (`scratchpad/c052/build.sh`, Unity 6000.3 `Origami_Data/Managed` from the earlier CI artifact) | 0 errors for all three, including the new QA test. Approximation only, because Editor/TestRunner assemblies are stubbed and `Render/` is excluded. CI is authoritative. |
| Deleted-shim usage grep (`BookLayout`, `.PagePrice`, `TotalDays`, `PopularModelId`, `BuyPage(`, `OpenBook()`, `BookPages.Get(int,…)`) outside Core | 0 hits (the `Pricing.SalePrice` calls left in `PricingTests` use the non-shim overloads and compile) |
| Story text check (python): every R-024 「」 text S1·S3·S4·S5·S7·S8·S9·S10·S11 appears verbatim in `Core/Story/StoryCatalog.cs` | 9/9 match, 339 characters in total (= F-015 AC-01) |
| `check_scope.py Origami ORIGAMI-052 --role qa` | OK |

## Acceptance criteria

| # | Criterion | Verdict | Evidence |
|---|---|---|---|
| 1a | C-393/C-394/C-395 story props unchanged from spec | PASS (logic), CI pending (Unity) | `StoryPropsView` positions and sizes equal CONTENT §6.10 exactly: letter (−3.0, 0.005, −2.75) 0.18×0.12 + seal #661710; receipt (1.75, 1.005, −2.1) 0.10×0.14; scale (2.5, 1.005, −2.5) 0.05; oil (3.35, 1.0, −2.35) ⌀0.08×0.12 + "100" card. Visibility: letter = StoryLog ∋ S1, scale = StoryLog ∋ S6, receipt = morning after a paid quota (`QuotaOn(Day−1)` ∧ paid), oil = day 13, price card until bought. Covered by `StoryPropsTests` (6 tests). |
| 1b | Story texts = R-024 word for word | PASS | Runtime never hard-codes the sentences: it reads `StoryCatalog.Find(id).Text`, and the python check shows 9/9 identical to GAME_RULES R-024. CONTENT_SPECS repeats only S4 and S10 in §3.4, and both match. |
| 1c | Overlay order A3-16 (settlement → receipt → result; ConfirmNewRun → S1) | PASS (Core), CI pending (PlayMode) | Core `A3_16_PaidThenBankrupt_SettlementReceiptThenResult`, `BossFlowTests.A3_16_A3_17_…`. PlayMode: `F011_AC09_F015_AC06_…` (settlement → S3), `F012_ResultFromTheStartButton_…` (→ S1). QA added the integrated paid-then-bankrupt path (see below). |
| 1d | Result Enter = first button (A3-17) | PASS (Core), CI pending (PlayMode) | Core `A3_17_ResultEnter_RestoresWhenPossible`, `BossFlowTests` (GOOD → new run). PlayMode `WorkshopScreensTests.F012_QuotaFailed_…EnterRestoresChapter1` plus the new QA test (BAD-1 after a bankruptcy → Enter → day 1, retry 1, start pose). |
| 1e | F-003 AC-09 door prompt within 1.1 m, E → letters, no rule change | PASS (Core), CI pending | `RoomLayout.InteractRange = 1.2` (≥ 1.1). Core `C380_Door_IsACandidate_…` (1.1 and 1.2 inside). PlayMode door at 1.05 m and 0.5 m with `AreSame(before, Snap)`. QA added the out-of-range check (1.35 m → no prompt, E opens nothing) and the exact 1.1 m check. |
| 1f | Day-13 prompts: table "E: 마지막 밤", bed none, hint | PASS (Core texts), CI pending | `Day13_BossEveHint_TablePromptLastNight_BedNoPrompt_CounterOilButtonOneCoin` (12-day scripted run). E → boss mode is T12 (excluded by the AC). |
| 1g | Receipt amounts | PASS | `StoryTitle`: S3 30 / S5 100 / S7 260 / S8 610 from `RunCalendar.Quotas` (test `StoryTitles_PerBeat`). Receipt prop number = paid quota amount (`Receipt_OnTheMorningAfterAPaidQuota_WithItsAmount`). Counter screen shows "영수증 · Q원" + sentence on a quota morning only. |
| 1h | Oil button (F-016 AC-08) | PASS (Core), CI pending | Button "기름 사기(100)" (= CONTENT §6.10/§6.8) only on day 13 while `!LampOil`, and it calls `ScreenFlow.BuyLampOil`. Core decides the rejections (F-016 AC-08 Core tests). The PlayMode test checks accept → money −100, one coin, button gone, AlreadyOwned → no coin. |
| 1i | Sounds per C-397 | PASS (code review + tests), CI pending | coin: `TotalOilCost` grew (1), quota Paid (1, apart from sale coins). paper_unfold: overlay Story with new beat, `SelectedLetterId` change, boot/new-run S1 (W-1 fix), debug Rebaseline silent. Tests: `F014_AC04_F001AC08_Night3_QuotaCoinOnce_ThenTheS3ReceiptUnfoldsOnce`, `F014_SalesAndAPaidQuota_SaleCoinsPlusOne`, `F014_Letters_…`, `F014_W1_BootS1Letter_UnfoldsOnce`, `F014_NewRunAndDebugState_…`. |
| 1j | §15.6 shims deleted, `grep -rn Obsolete G/Core` = 0 | PASS | 0 hits. `GameSurfaceTests.Core_HasNoObsoleteShimLeft` guards it by reflection. |
| 2 | check_scope OK; verify_core PASS; new files have .meta | PASS | See the commands table. Implementer scope check was OK in review r4; the QA scope check is OK. |

## Tests added by QA

`Unity/Assets/Game/Tests/PlayMode/Workshop/QaStoryScreens052Tests.cs` (+ `.meta`). The local compile with CI DLLs has 0 errors. It has not been run in Unity yet; CI will run it.
- `A3_16_F001_AC09_PaidThenBankrupt_SettlementThenReceiptCardThenResult`: covers F-001 AC-09 in the integrated app. Steps: settlement with the gold "빚 30원 냄" line, one quota coin, then Enter, then the S3 receipt card ("영수증 · 30원", one paper_unfold), then E, then Result BAD-1 titled with the ending name, then Enter, then RestoreChapter to day 1 at the start pose.
- `F003_AC09_DoorOutsideTheRange_NoPrompt_EOpensNoLetters`: at 1.35 m there is no door prompt and E does not open the letters; at exactly 1.1 m the prompt shows and E lists [S1].

## Bugs

### BUG-ORIGAMI-052-1: door letter container sits at the origin, so `PartPosition("letter")` returns (0,0,0)
- Feature: C-395 story props / CONTENT §6.10, door letter (`Scripts/World/StoryPropsView.cs`).
- Severity: **Medium**. A required CI test (unity-playmode) fails. From reading the code, the rendered paper, fold and seal meshes should still be at the right world position, because their positions are absolute and the view root is at the origin. Screenshots have not confirmed this.
- Owner: **052 code** (`StoryPropsView.Build`). The test is correct: it matches the `PartPosition` doc comment "World centre of a part", and the other parts (receipt, scale, oil) pass the same check.
- Preconditions / steps: PlayMode test `StoryPropsTests.NewRun_TheDoorLetterLiesInFrontOfTheDoor_NothingElse`. A stand-alone `StoryPropsView` runs `Show(new OrigamiGame().Snapshot)`, then the test reads `PartPosition("letter")`.
- Expected: (−3.0, 0.005, −2.75). Actual: x = 0.0 (the whole vector is (0,0,0)).
- Evidence: CI run 46389429342, job 141747933501, playmode-results.xml: `door letter (−3.0, 0.005, −2.75) x Expected: -3.0d +/- 1E-04 But was: 0.0d` at `Tests/PlayMode/World/StoryPropsTests.cs:59` (AssertAt :47). Cause: `StoryPropsView.cs:246-255` creates `_letter` with `SetParent(transform,false)` and no localPosition, and places its children at `LetterCentre + offset`. `PartPosition` returns `_letter.transform.position` (`StoryPropsView.cs:108`). For comparison, `_oil` sets `localPosition = OilBottom` and builds its children at `Vector3.zero`.
- Reproducibility: always (deterministic).
- Fix hint: follow the oil pattern. Set `_letter.transform.localPosition = LetterCentre`, and build StoryLetterPaper at `Vector3.zero`, StoryLetterFold at `(0, LetterThickness*0.5+0.0005, -LetterSize.y*0.12)` and StoryLetterSeal at `(0, LetterThickness*0.5, 0)`. This assumes `Box`/`Cylinder` positions are local to the given parent, as they are for the oil. Do not change the test.

## Untested / notes

- `BuyLampOil` rejected with NotEnoughMoney gives 0 coins at Runtime. This is not exercised in PlayMode: the only scripted way to reach day 13 ends with 788 money, and buying B2–B5 still leaves 398 (checked with a dotnet script against Core). The code gives a coin only when `TotalOilCost` grows, and a rejected command does not change state (R-019). AlreadyOwned → 0 coins is tested. Core covers NotEnoughMoney (F-016 AC-08).
- Visual look of the story card mark, seal, gold line and props (colours on screen): screenshot/user check only.
- Open review warnings W-2..W-5 (Core GameTexts quota-line prefix coupling, Runtime-only labels "편지"/"밤손님"/"영수증 · Q원", unused `ShimAssert.cs`, stale `BookPage.cs` comment and INTERFACE_CONTRACTS shim rows, `Scripts/Audio/README.md` line 11) remain Orchestrator follow-ups. They are not defects in this task's behaviour.
- Spec inconsistency (documentation only): F-015 expected behaviour says door "1.2m 안", while F-003 AC-09 and F-015 AC-06 say 1.1 m. The implementation (1.2 range) satisfies both.
- CI run 46389429342 (head 8ed1c18, see `Reports/build/ORIGAMI-052.md`): unity-compile pass (0 `error CS`), unity-editmode pass 1228/1228, unity-playmode **fail** 433/436 (1 failed = BUG-ORIGAMI-052-1, plus the 2 known OnGui inconclusive). No Windows build was produced, because the test step failed.
