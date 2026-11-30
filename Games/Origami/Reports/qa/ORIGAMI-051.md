# QA ORIGAMI-051 (v3 T10 Runtime) — round 3 (CI settlement)

**Result: PASS → COMPLETED.** CI run 46382134669 (head af44563, contains fix a2d76f0) is green. Details: `Reports/build/ORIGAMI-051.md`.

| Criterion item | Result | Evidence |
|---|---|---|
| unity-compile | PASS | 0 `error CS`, 0 `warning CS0618` (no shim use) in the editmode/playmode/job logs |
| unity-editmode | PASS | 1235/1235 (EditMode 1172, ArtImport 56, Render 7), 0 failed |
| unity-playmode (criteria 1 and 5: PlayMode green except known OnGUI inconclusive) | PASS | 415 total: 413 passed, 0 failed, 2 inconclusive (only the known `WorkshopSmokeTests.OnGui_*`), result Passed. EditorShotTour passed |
| BUG-051-1 | Verified fixed in CI | `WorkshopArtTests.Window_EveningBandFades_WithTheSheetsUsedToday` Passed |
| BUG-051-2 | Verified fixed in CI | `WorldPropsTests.F013_AC03_Calendar_EveryDay1To13_FromRunSetup_XFrameAndPaidCount` and the other 3 F013_AC03 calendar tests Passed |
| Windows build (not a 051 item) | success | `Build Finished, Result: Success.`; artifact `Origami-windows-build` id 15360106149 |
| Screenshots (report-only) | success | player shots all ok; editor (llvmpipe) `_rt` shots have dark-mean warnings only (report-only, not a 051 item) |

No new bugs. Tests added: none in round 3.
Untested here: visual quality beyond the report-only screenshot metrics (no human review of the images); editor-tour darkness is noted only as an observation.

---

# QA ORIGAMI-051 (v3 T10 Runtime) — round 2 (fix 1)

**Result: local PASS → AWAITING_UNITY** (unity-compile / unity-editmode / unity-playmode must be re-confirmed by a `unity` CI run containing `a2d76f0`).

Branch worktree-wf_8f885c6e-779-2, fix commit a2d76f0 (+ ced9ec0 status, review f4a5cd5 APPROVED_WITH_WARNINGS). The fix changes only the two PlayMode test files; production code is unchanged since round 1.

## Commands (round 2)
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS — 1137/1137 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-051` | OK |
| Runtime (Core + Scripts) `dotnet build --no-incremental` against the CI player UnityEngine DLLs (netstandard2.1, C# 9) | 0 warnings, 0 errors |
| PlayMode tests (all but Render/) built against that Runtime + NUnit + TestTools stub | 0 warnings, 0 errors (no CS0618 → no shim use) |
| shim grep (`BookLayout.`, `PopularModelId`, `TotalDays`, `BuyPage`, `.PagePrice`, `OpenBook()`, `Pricing.SalePrice(`) over Scripts + Tests/PlayMode | 0 hits |
| grep `0.8f` / "five sheets" sheet/dusk literals in Tests/PlayMode/{Workshop,World} | 0 hits |

## BUG-051-1 (evening band): verified fixed (by recomputation)
- `RuleConstants.DailySheets` = 6; production `WorkshopView.cs:448-449` sets dusk = 1 − used/DailySheets. One sheet used gives 1 − 1/6 = 0.83333. This matches the CI actual value 0.833333 from run 46376441262.
- `WorkshopArtTests.cs:176-179` now expects `1 − 1/DailySheets` for both `DuskAlpha` and the band material alpha, with tolerance 1e-4. That is the same strength as before. A production literal `/5` would still fail the test (0.8 vs 0.8333).

## BUG-051-2 (calendar paid area vs today frame): verified fixed (by pixel simulation)
I reimplemented `CalendarView.Render`'s today frame and paid-X strokes and `WorldCanvas` (Super = 2, `Rect` with rounding, round-cap `Line`) in a standalone script: `scratchpad/cal051.py`, kept outside the repo. Then I counted red sub-pixels inside the new `PaidArea` for quota cells 3, 6, 9 and 12:

| Cell | PaidArea (px) | Today frame only: full / partial red px | Paid X only: full / partial |
|---|---|---|---|
| 3 | 218–290 × 248–300 | 0 / 0 | 802 / 204 |
| 6 | 506–578 × 248–300 | 0 / 0 | 802 / 204 |
| 9 | 122–194 × 24–76 | 0 / 0 | 802 / 204 |
| 12 | 410–482 × 24–76 | 0 / 0 | 802 / 204 |

- On a quota night the today frame leaves 0 red pixels in the area, so the open-quota assert `AreEqual(0, red)` now holds. It was not weakened (§15.9 rule 2).
- A paid X gives about 800 full red pixels, far above the `Greater(red, 20)` threshold, so the paid check still discriminates.
- The area's top edge (amount.yMin + 60) is unchanged from round 1. The past-day X intrusion is therefore unchanged, and it only occurs in past cells, which are always paid.
- The old area (x from cell + 6, y from cell + 8) overlapped the frame's left and bottom bands by about 600 px. This is consistent with the CI value of 600, which confirms the root-cause analysis.

## Acceptance criteria (round 2)
| # | Criterion | Result |
|---|---|---|
| 1 | Spec items, 0 shim refs, PlayMode green | Static checks PASS; PlayMode green **pending CI** (the 2 failing tests are fixed by recomputation) |
| 2 | SoundBoardTests / DiagramRasterTests off shims | PASS (0 CS0618, grep 0) |
| 3 | check_scope OK, verify_core PASS, check_meta OK | PASS |
| 4 | BookPanelTests / FakeBookHost off shims | PASS (grep `BookLayout.` 0) |
| 5 | 046 PlayMode red fixed; green except the known T12/OnGUI cases | **pending CI** (round 1 CI: 411/415, and only BUG-051-1/2 failed, both now addressed) |

## Tests added
None. The fix is in the existing tests; recomputation and simulation cover them.

## Open / untested
- Unity PlayMode execution of the fixed tests needs a new `unity` run with job `unity (Origami)` whose head contains a2d76f0.
- Review W-1: `Docs/tech/ARCHITECTURE.md:212` still says "/5". This is a documentation issue outside 051's scope (architect).
- Round-1 open items remain: `BossPageAvailable` hard-wired false, and `Scripts/Audio/README.md` is stale.

---

# QA ORIGAMI-051 (v3 T10 Runtime) — round 1

**Result: FIX_REQUIRED** (CI run 46376441262: compile pass, EditMode 1200/1200 pass, PlayMode 411/415 with 2 failures: BUG-051-1 and BUG-051-2). The earlier local result was PASS → AWAITING_UNITY.

Branch worktree-wf_6b061817-9ae-4, commits 78a237d, 632192d (review fd86c1b), base 06af5b8.

## Commands
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS — 966/966 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-051` | OK |
| Runtime (Core + Scripts) built with `dotnet build --no-incremental` against the CI player UnityEngine DLLs (netstandard2.1, C# 9) | 0 errors, 0 warnings (so no CS0618 = no `[Obsolete]` shim use in Runtime) |
| PlayMode tests (all but Render/) built against that Runtime + NUnit + TestTools stub | 0 errors, 0 warnings (no CS0618) |
| `grep -rnE "BookLayout\.\|PopularModelId\|TotalDays\|BuyPage\|\.PagePrice\|OpenBook\(\)\|Pricing\.SalePrice\(" Scripts Tests/PlayMode` | 0 hits |
| Out-of-scope consumers of removed/changed Runtime members (`Editor/`, `Tests/EditMode/Render`, `Tests/PlayMode/{Render,FoldTable,ArtSet,AssetPipeline,AudioSet}`, `BootstrapTests`) | none (Editor uses only `SoundBoard.ResourcesFolder`, unchanged) |

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | C-392/C-395/C-394/C-397 + F-007 AC-08/09, F-008 AC-06, F-010 AC-07, F-011 AC-08, F-013 AC-03, F-014 AC-04 (buy), F-015 AC-06 (S1, E closes); shim refs 0; PlayMode green | PASS locally (tests exist and compile; values recomputed), PlayMode green **pending CI** | See recomputation below; shim grep 0 + 0 CS0618 |
| 2 | SoundBoardTests / DiagramRasterTests off shims (BUG-042-3) | PASS | 0 CS0618 in the PlayMode build; grep 0 |
| 3 | check_scope OK, verify_core PASS, check_meta OK | PASS | table above |
| 4 | BookPanelTests (`BookLayout.PageCount`) / FakeBookHost (`ClampToSpread`) off shims (BUG-043-1) | PASS | grep `BookLayout.` 0 hits |
| 5 | ORIGAMI-046 PlayMode red fixed: `SheetYaw` ≥ DailySheets entries; Book tests migrated | PASS locally, green **pending CI** | `PaperStackView.SheetYaw` has 11 entries = `MaxSheets` (BossSheets 9 + LampOil 2) ≥ DailySheets 6; regression assert `WorldPropsTests.cs:275` |

### Recomputed expected values (GAME_RULES / CONTENT_SPECS)
- Price tags F-010 AC-06/07, day 1 (popular B1), house base 8 (CONTENT §1), formula R-015 `floor(floor(base×GRADE×DEMAND/10000)×SAT/100)`:
  ★2 k1: floor(8·100·150/10⁴)=12 → 12; ★3 k2: 18 → floor(18·0.6)=10; ★1 k3: 7 → floor(7·0.3)=2 → **[12, 10, 2]**, faded [F, T, T], total 24.
  Day 2 (popular B2) ★3 house: 8·150·100/10⁴ = **12**, ink, not faded. Test `F010_AC07_PriceTags_AC06Example_...` asserts exactly these.
- Money: 20 − 2 + 2 sheet cost (first free) = 16 before the night, 16 + 24 = 40 after → matches test.
- Quotas (GAME_RULES QUOTA): 3/30, 6/100, 9/260, 12/610 → calendar test amounts; F-007 AC-09 day 1 "3 · 30", day 4 "6 · 100" → test `F007_AC09_...` (text `다음 빚: 3일 밤 30원` per C-392 wording; the AC's "3 · 30" is the (night, amount) pair — not a defect, see review W-4).
- B2 price 30 (CONTENT §1 `B2 (30)`), 4 silhouettes (4 models per book) → test asserts.
- Chalkboard days 1–12 = R-015 table B1 B2 B1 B3 B2 B4 B3 B5 B4 B6 B5 B6, day 13 empty → test `F011_AC08_Chalkboard_...` uses exactly this array.
- Price-tag slots: 6 (`SlotCount`), faded alpha 128 = opacity 0.5.

## Tests added
None. Every criterion item already has a named PlayMode test (BookPanelTests, WorldPropsTests, WorkshopStoryBookTests, SoundBoardTests); the shim criterion is a static check verified above.

## Bugs
The local review found none. CI found the two bugs below (see the CI section).

## Untested / pending
- Unity compile, EditMode and PlayMode run only in the `unity` CI workflow — not yet run for this commit. Expected PlayMode exceptions per §15.10: EditorShotTour counter pose (T12) and the known OnGUI inconclusive.
- Visual placement of shelf spines (review W-3, fixed constants) — check in CI screenshots.
- `BossPageAvailable` is hard-wired `false` (review W-1) — BOSS spine untestable until T6/T11 wire the boss state.
- `Scripts/Audio/README.md` stale (W-2, out of scope).

## CI verification (run 46376441262), result FIX_REQUIRED
- Run: https://github.com/Junho5408/second_game/actions/runs/46376441262, job `unity (Origami)` 141705021471, head 3608387. `git merge-base --is-ancestor 632192d 3608387` is true. Full details are in `Reports/build/ORIGAMI-047-051.md`.

| Criterion item | Result | Evidence |
|---|---|---|
| unity-compile | PASS | 0 `error CS` and 0 `warning CS0618` in the job log and the editmode, playmode and combine logs |
| unity-editmode | PASS | 1200/1200 (Core 1137, ArtImport 56, Render 7) |
| unity-playmode ("PlayMode green except EditorShotTour counter pose and OnGUI inconclusive", criteria 1 and 5) | **FAIL** | 411/415: 2 failed, 2 inconclusive (the known OnGUI cases). EditorShotTour passed. The 046 red (142 failed) is fixed except for the 2 bugs below |

### BUG-051-1: Evening-band test still expects 5 daily sheets
- Feature: F-013 / CONTENT §6.6, the window evening band. **Severity: Medium.** Production behaviour is correct, but the PlayMode gate (criterion 5) stays red.
- Preconditions: Unity PlayMode, `WorkshopRig` on day 1.
- Steps: run `Origami.Tests.PlayMode.Workshop.WorkshopArtTests.Window_EveningBandFades_WithTheSheetsUsedToday`. It does Sit → `TakeSheet()` → Idle.
- Expected: the test asserts the v3 value 1 − 1/`RuleConstants.DailySheets` = 0.8333, because CONTENT §6.6 gives 0 to 6 sheets and ARCHITECTURE §15.9 rule 3 says 5 → `DailySheets`.
- Actual: `one of five sheets used → 0.8  Expected: 0.80000001192092896d +/- 1E-04  But was: 0.83333331346511841d` at `Tests/PlayMode/Workshop/WorkshopArtTests.cs:174`. The next assert at :176, `band.color.a == 0.8`, has the same stale literal.
- Cause: the test literal was not migrated. `Scripts/Gameplay/WorkshopView.cs:449` already uses `DailySheets`. In ORIGAMI-046 this test was hidden by the PaperStackView crash. Owner: 051 (`G/Tests/PlayMode/Workshop/`). Not caused by 047, and not a shim path.
- Reproducibility: deterministic (CI run 46376441262).
- Related doc: `Docs/tech/ARCHITECTURE.md:212` still says "/5", which is out of scope for 051 (architect).

### BUG-051-2: The calendar paid-amount check counts today's red frame on quota days
- Feature: F-013 AC-03 calendar (`Scripts/World/CalendarView.cs`, new in 78a237d). **Severity: Medium.** The PlayMode gate stays red. The rendering is visually acceptable: the amount glyphs are centred and not covered.
- Preconditions: Unity PlayMode, `WorldProps` shown with `RunSetup` day 3, 6, 9 or 12, which are the quota nights.
- Steps: run `Origami.Tests.PlayMode.WorldTests.WorldPropsTests.F013_AC03_Calendar_EveryDay1To13_FromRunSetup_XFrameAndPaidCount`.
- Expected: on day 3 the night-3 amount is not crossed out, so the measured area has 0 red-ink pixels.
- Actual: `day 3: amount of night 3 open  Expected: 0  But was: 600` at `Tests/PlayMode/World/WorldPropsTests.cs:265`.
- Cause: today's frame is `Frame(r.xMin+1, r.yMin+1, r.xMax-1, r.yMax-1, TodayFrame=9, RedInk)` (`CalendarView.cs:194`), so it reaches edge + 10 px. `PaidArea` (`WorldPropsTests.cs:97-101`) = `AmountRect` (`CalendarView.cs:140`, inset 6 px), moved up by 4 px, so it starts inside the frame band on the left and bottom edges. Elimination shows the frame is the only red source:
  - `PaidQuotaCount` = 0, because the assert at :249 passed, so no strike is drawn.
  - Cell 3 has no past-day X on day 3.
  - Days 1 and 2 pass the same check for cell 3.
  - The day-4 test (:235) passes because cell 4 is not a quota cell.
  Days 6, 9 and 12 would fail in the same way.
- Fix options, both in 051's scope: (a) inset `PaidArea` by `CalendarView.TodayFrame` + 1 from the cell edges; or (b) inset `AmountRect` by more than `TodayFrame` + 1. Keep the assert at `== 0` and do not weaken it (§15.9 rule 2). Not caused by 047, and not a shim path.
- Reproducibility: deterministic (CI run 46376441262).
