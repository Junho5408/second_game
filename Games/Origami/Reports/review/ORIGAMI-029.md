# Review ORIGAMI-029: in-world UI, coin HUD, code-built skin, juice

- Reviewer: code-reviewer
- Date: 2026-11-29
- Branch: claude/serene-fermat-4bwjlo
- Base: f1a6ebd. Implementation: afbf134, then the status commit 6449ac7. CI head: 1653d7a (orchestrator decision row only).
- **Result: CHANGES_REQUESTED**

## Summary

The production code is in good shape. Unity compiles it on the first try, all 798 EditMode tests pass, and 361 of 364 PlayMode
tests pass. The two OnGUI inconclusives are known.

**One PlayMode test fails because the test itself is wrong.** That failure blocks the Windows build and the player shot tour, so
acceptance criteria 4 ("스크린샷 strict 통과") and 5 (CI compile, EditMode, PlayMode and build) are not met yet. The fix is one line
in a test file (R-1). After that, the whole CI run, including the player shots, has to pass.

## Verification evidence

| Check | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-029` | `OK` |
| `git diff --stat f1a6ebd HEAD -- Games/Origami/Unity/Assets/Game/Core` | empty: no Core change |
| `bash studio/scripts/verify_core.sh Origami` | PASS: 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 -m pytest studio/tests -q` | 62 passed |
| CI `unity` run 46250711821 (head 1653d7a, includes afbf134), job `unity (Origami)` | **failure** |
| Unity compile | ok (the tests ran) |
| EditMode | 798/798 Passed |
| PlayMode | 364 total: 361 passed, **1 failed**, 2 inconclusive (`OnGui_DrawsTheBookWithBookPanelDraw`, `OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`: known, "OnGUI was not called") |
| Windows build | skipped (the test step failed) |
| `screenshots (Origami)` | failure: the build artifact is missing, so there are no player shots |
| Editor `_rt` shots (reference only) | 12 shots including the new `calendar_rt`, tour status ok |

The failing test:
```
Origami.Tests.PlayMode.WorldTests.WorkshopGuiSkinTests.Juice_MoneyPops_WhenItChanges_AndTheCoinSpinsWhenItGrows
  TakeSheet  Expected: True  But was: False
  at WorldRigSteps.Ref (WorldRigSteps.cs:26)
  at WorkshopGuiSkinTests.Juice_MoneyPops_WhenItChanges_AndTheCoinSpinsWhenItGrows () (WorkshopGuiSkinTests.cs:140)
```

## Required changes

### R-1: `Tests/PlayMode/World/WorkshopGuiSkinTests.cs:140`, test sequencing bug (blocks CI)
- **Problem:** line 132 takes a paid sheet with `_rig.Key(GameKeys.TakeSheet)` (money 18), and that sheet stays on the table.
  Line 140 then calls `_rig.Ref(ModelIds.Plane)`, which starts with `TakeSheet`. Core correctly refuses it with `SheetOnTable`
  (F-004 AC-03).
- **Impact:** PlayMode fails, the Windows build and the player shot tour are skipped, and acceptance criteria 4 and 5 cannot be
  verified. The rest of the test (the sale pop and the coin spin) has never run.
- **Fix:** clear the sheet before the sale. Insert this line right before line 140 (`_rig.Ref(ModelIds.Plane);`):
  ```csharp
  Assert.IsTrue(_rig.Flow.Discard().Accepted, "clear the bought sheet before the sale");
  ```
  Expected money after the fix: 18 → Discard 18 → Ref(plane) `TakeSheet` 16 → Night: plane ★3 is popular on day 1, so it sells for
  13 → 29 > 16. The pop waits under the settlement and fires in the morning with `CoinSpinning == true`. No production change is
  needed.
- After the fix, push and require a green `unity (Origami)` (EditMode 798, PlayMode with only the 2 OnGUI inconclusives, build) and
  `screenshots (Origami)`. Then run `check_shots.py --strict` on the player shots without `_rt` and check `door` (last time
  0.064, margin 0.004), `walk_start` and the new `calendar`.

## Checklist

1. **Spec / acceptance criteria.** Every item is implemented with the spec values:
   - Calendar: (3.99, 1.50, 0.0). That is inside the ±0.05 tolerance of 3.95 and recorded in the README. 0.70 × 0.55, tilt 2°, red
     header band of 0.08 with a crane. Cells 1–4 / 5–7. X on days 1..day−1, a circle on today, a star on day 7.
   - Paper stack: (2.72, 0.76, 1.6), 0.20 × 0.20, sheets 4 mm thick. Tag at z 1.47, 0.05 × 0.035, showing "N" and "0" when empty.
   - Desk book: (2.28, 0.765, 1.6), 0.15 × 0.21 × 0.03, red cloth with brass corners.
   - Price tags: slot x = 1.7 + 0.4i, y 1.0, z −2.05, 0.07 × 0.045, leaning at 60°. Coin + `Pricing.SalePrice`, the number red when
     the model is popular, 1–3 brass stars.
   - Board: `BookPages.Get(CoverPage).Cover` → `DiagramRaster.RenderShape(…, false, 256)` plus "×1.5" built from `PopularPct`.
   - Tests cover F-007 AC-06 (click opens and closes, the paper grab wins, decoration while walking, viewport position at 16:9),
     F-010 AC-06 (the F-011 AC-03 example 8/4/12 with ★2/★1/★3, popular red 13, 0 after the settlement, pop-in), F-011 AC-07
     (days 1–7 = CONTENT §5, redraw only on a new popular model), F-013 AC-03 (one money line while walking: "20" / "77"; no
     day/sheets/popular lines seated or walking; calendar on days 1–7; stack 5→4→0; viewport positions) and the `calendar` shot
     pose.
2. **Architecture.** World uses only Folding (`FoldTable` reads), Book (`DiagramRaster`), Systems and Core read APIs. Its only
   command is `ScreenFlow.ToggleBook`, and it has no Gameplay reference (ARCHITECTURE §2 line 70). Core is unchanged.
   - The ownership deviation (`WorkshopView.WorldProps` instead of `OrigamiApp.WorldProps`) and the book-click ray built from
     `PaperToWorld` instead of `PointerFrame.ScreenPosition` are recorded in DECISIONS 2026-11-29 (029 scope).
   - The ray is the same line `ScreenToPaper` intersected, so `HitTest` is equivalent.
   - Frame order is correct: `Table.ProcessFrame` (4) → `Workshop.Tick` → `WorldProps.Refresh` (7).
3. **Avoidance against C-195 / DECISIONS.**
   - `PropSlide.Target` takes the smallest outward move: the book goes −x and the stack goes +x.
   - If that move fits within the limit (`BookMinX` 1.875, `StackMaxX` 3.1), the prop is `Slid`. Otherwise it is `Hidden`, with
     its renderers off in the same frame (the tag included) and no fading.
   - The prop moves at 3 m/s and returns at the same speed. A hidden book cannot be hit.
   - Paper bounds include the animation start shape and the valid drag preview.
   - The paper grab wins: a `LeftDown` that the table turned into a drag is not a book press, and a release on the book after a
     paper drag only folds.
4. **Null / invalid state handling.** dt that is NaN, negative or infinite is guarded in `PropSlide.Step`, `PriceTags.Tick` and
   `OrigamiGui.Rebuild`. A null snapshot, flow, table or camera is handled. Price-tag slots are clamped to 5 and stars to 1–3.
5. **Performance.**
   - Card textures are redrawn only on a change: calendar on a day change, board on a popular-model change, the tag texture cached
     per N, price tags cached per (price, stars, popular). Old textures are destroyed and `OnDestroy` cleans up.
   - Each prop's `Show` is skipped while the snapshot reference is unchanged.
   - The skin is built once and is static.
   - See W-1 for a small per-frame allocation.
6. **Duplication / abstractions.** `WorldCanvas` duplicates part of `Book.PixelCanvas`. This is justified: it needs straight alpha
   for the transparent chalk card, and the reason is documented. No other duplication.
7. **Regressions.** The old HUD texts ("1일차 / 7", "돈 20원", "오늘의 인기") are replaced in the Workshop tests by calendar,
   board and HUD money asserts. Those are correct substitutes, not weaker tests. The BookPanel change is skin only. The 027 W-1
   text move (`WorkshopTexts.LookHint`) and the W-3 cursor guard (`OrigamiGui.GuardCursor`) are done and tested.
8. **Tests.** Coverage is good, apart from R-1.

## Focus items requested by the orchestrator

| Item | Finding |
|---|---|
| Digits and icons only in the room | `WorldGlyphs.Supports` allows only 0–9, × and ".". No font and no Korean text in the world. |
| Core read APIs only | `git diff --stat Core/` is empty. Only `Snapshot`, `Pricing.SalePrice`, `BookPages`/`BookLayout`, `ModelCatalog.IndexOf` and `RuleConstants` are read. |
| HUD | Walking or seated with no overlay: coin + money only, bottom left, gold #F9CA20, black 75 % shadow at (2, 2). The money moves right of the book while the book is open. Seated adds only the spec's "접은 횟수 N · 자국 N" box and the buttons. No HUD under an overlay. |
| Skin colours | Walnut #2E170A at 92 %, 1 px brass #EFDDA1 border, text #E9E7E1, gold title #F9CA20, paper pages #E9E2D0 with ink #2E170A, `KoreanFont`. Matches CONTENT §6.5 and C-194. |
| Juice timings recorded | `Scripts/UI/README.md`: money pop 0.35 s at 1 + 0.25·sin(πk), the coin spins only when the money grew; night fade 0.55→1 over 0.6 s; morning fade 1→0 over 1.0 s. `Scripts/World/README.md`: tag pop 0.6→1 over 0.2 s, smoothstep. The task notes say the values go in the UI/World READMEs (Gameplay README is outside the scope). |
| Fades never darken CI shots | A fade starts only after a once-per-frame refresh has seen the settlement. `DebugApplyState` sleeps inside one call, and `Juice_TheShotHookSleepsWithoutAnyFade` passed in CI. To be confirmed on the player shots after R-1. |
| Cursor re-apply guard | `CursorDrifted(want, actual)`, then `CursorPolicy.Apply`. Covered by a test that passed in CI. |
| Texture redraw only on a change | Yes (see checklist item 5). `DrawCount` tests passed. |

## Shot metrics (this run: editor `_rt` only, reference per DECISIONS; there are no player shots)

`check_shots.py` on `Origami-editor-shots` (1280×720, llvmpipe), compared with the previous run ci16:

| shot | mean (029) | mean (ci16) | paper | note |
|---|---|---|---|---|
| calendar_rt (new) | 0.028 | - | - | `_rt` is always darker than the player shot |
| walk_start_rt | 0.028 | 0.027 | - | unchanged |
| door_rt | 0.022 | 0.021 | - | unchanged |
| counter_rt | 0.041 | 0.041 | - | unchanged |
| desk_rt | 0.030 | 0.030 | - | unchanged |
| seated_rt | 0.151 | 0.156 | 0.438 (was 0.462) | the stack and the book now fill part of the frame. The paper is still the brightest large surface. |

**The player-shot strict check (the acceptance gate) could not run.** It depends on the build. Run it in the next review or QA
pass.

## Look (editor `_rt` shots: calendar, walk_start, desk, seated, counter, contact sheet)

- **Calendar (calendar_rt, walk_start_rt):**
  - It reads from the start position. In calendar_rt, the three red X marks and the circle on 4 are clear. In walk_start_rt, the
    circle on 1 and the star on 7 are clear.
  - The cell numbers (scale 4, about 4 cm on the card) are only just legible at about 5.6 m. Counting X marks works, but the
    numbers themselves are small.
  - At unlit brightness 0.45 the card is a little brighter than the lantern-lit plaster around it, so it slightly stands out.
    It does not bloom. Acceptable for the mood (W-4, optional).
- **Desk (desk_rt):** the closed red book and the paper stack sit at the right scale beside the empty hero spot, and the "5" tag
  reads. The tag is small but it is the brightest small card on the desk, which is fitting.
- **Seated (seated_rt):**
  - The tag "4" is crisp and dark ink on paper, not glowing.
  - The stack uses the hero paper material, so it reads as a crumpled stack. That is acceptable, though a flatter
    "new sheet" look would separate it better from the hero sheet.
  - The book's cloth cover reads dark red. The brass corner caps show a smeared texture (the brass map on a very small box), which
    is a minor look issue.
  - The book and the stack frame the hero paper, which stays the brightest surface. This fits the ForgeTax-like desk mood.
- **Counter / board (counter_rt, walk_start_rt, calendar_rt):**
  - The chalk silhouette plus "×1.5" reads well at brightness 0.55 without glowing.
  - Day 1 plane is a thin triangle and does not read strongly as a "plane", but it is the book-cover picture, as the spec asks.
  - Day 4 house reads well.
  - **No shot shows a price tag**, because no tour pose has displayed pieces (W-2).
- **HUD:** not visible in `_rt` (no IMGUI). It has to be checked on the player shots after R-1.

## Warnings (non-blocking; fix with R-1 if convenient, or as a follow-up)

- **W-1 `Scripts/Folding/FoldTable.cs` `TryGetPaperWorldBounds`, `foreach (var p in f.World)`:**
  - **Problem:** `Facet.World` is an `IReadOnlyList<Vec2>` (a `ReadOnlyCollection`), so the `foreach` boxes an enumerator for every
    facet. The method runs every frame from `WorldProps.Refresh` whenever a sheet is on the table, walking or seated.
  - **Impact:** a small per-frame GC allocation, which grows with the facet count.
  - **Fix:** use an index loop: `var w = f.World; for (int k = 0; k < w.Count; k++) { var p = w[k]; ... }`.
- **W-2 (ShotPoses / ShotTour):**
  - **Problem:** no shot pose has displayed pieces, so the price tags are never seen in CI.
  - **Impact:** the price-tag look is unverified (F-010 AC-06 is covered by tests).
  - **Fix:** a follow-up task to give `DebugApplyState` and ShotPoses a "display N pieces" option. This is outside 029's scope
    (`OrigamiApp.cs`).
- **W-3 (spec, F-007 AC-06 "책이 펴진 상태에서 … 책 모델 클릭 → 닫힘"):**
  - **Problem:** at 16:9 the desk book (viewport x ≈ 0.155) lies under the left book panel (0–45 %). There, `OverGui` is true and
    the model is hidden behind the panel, so in real play only B (or the panel's own button) closes the book. The test passes
    because it injects `OverGui = false`.
  - **Fix:** the orchestrator or game-designer should reword the AC ("B 또는 책 화면의 닫기"), or accept the current behaviour.
    This is not a developer fault.
- **W-4 (look, optional):**
  - **Calendar:** brightness 0.45 → about 0.35–0.4, and larger cell numbers (scale 4 → 6) for legibility from the start position.
  - **Desk book:** the brass corner caps would look cleaner with plain brass `MetalGloss` without the albedo map, or with
    correct UV scaling.
- **W-5 (docs):** C-191, C-193 and C-195 still describe `OrigamiApp.WorldProps` and `PointerFrame.ScreenPosition`. The
  DECISIONS row defers this to the next doc sync. Keep that on the doc task list.
- **W-6 (minor):** the book-click ray uses the camera pose after `_rig.Tick`, while `PaperPoint` was computed with the camera pose
  from before the tick. The two differ only while the seated camera orbits (right drag) during a left click, so this is
  negligible.

## Status

FIX_REQUIRED (`review=fail`): R-1 blocks CI. W-1 and W-4 can go in the same fix pass.

## Re-review (fix pass 1)

- Date: 2026-11-29. Commits: e4611a1 (fix) and 6d4b3f9 (ShotTour passes `Pose.Display`). The orchestrator widened the scope in 12e46b3 and 5e22221 to cover the `OrigamiApp.cs` debug hook and `ShotTour.cs`.
- CI: run **46251786865**, head 6d4b3f9.
- **Result: APPROVED_WITH_WARNINGS**

### Fix check

| Item | Change | Verdict |
|---|---|---|
| R-1 | `WorkshopGuiSkinTests.cs`: `Discard` before `Ref(plane)`, plus asserts for money 16 → 29 | fixed; the test passes in CI |
| W-1 | `FoldTable.TryGetPaperWorldBounds`: index loop over `f.World` | fixed |
| W-2 | `OrigamiApp.DebugApplyState(…, displayPieces)` → `DebugFillDisplay` uses only public `ScreenFlow` commands (`Interact`, `CloseBook`, `Discard`, `TakeSheet`, `Fold`/`Crease`/`Flip` by catalogue steps, `Finish`). Too many pieces → new run first. Guard loop of 10. `Pose.Display`; the `counter` row asks for 3. `ShotTour` passes it on and records `display` in shots.json. Tests: `DebugApplyState_DisplayPieces_…` and the counter check in `EditorShotTourTests` | fixed. Trace: `counter … finish:plane=ok … display 3` |
| W-4 | Calendar brightness 0.38, cell digit scale 6, desk-book brass caps in plain brass without maps (README updated) | fixed; visible in the shots |

Other checks:
- `check_scope.py Origami ORIGAMI-029` → OK (scope includes `OrigamiApp.cs` and `ShotTour.cs`).
- Core diff since f1a6ebd is still empty.
- `verify_core.sh` → PASS 735/735. `check_meta.py` → OK. `pytest studio/tests` → 62 passed.

### CI (run 46251786865)

| Job / step | Result |
|---|---|
| `unity (Origami)`: compile + EditMode | 798/798 Passed |
| PlayMode | 365 total: 363 passed, 0 failed, 2 inconclusive (only the known `OnGui_DrawsTheBookWithBookPanelDraw` and `OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`) |
| Windows build | success |
| `screenshots (Origami)` | success. Player tour status ok on D3D11 / WARP at 1024×720, 12 shots |

### `check_shots.py --strict` on the player screen shots (no `_rt`), exit 0

| shot | mean | before (ci16) | vignette | paper | verdict |
|---|---|---|---|---|---|
| door | **0.064** | 0.064 | 0.11 | - | ok. Unchanged, so the props did not darken it (margin 0.004 to 0.06) |
| walk_start | 0.081 | 0.083 | 0.08 | - | ok |
| calendar (new) | 0.085 | - | 0.08 | - | ok |
| desk | 0.085 | 0.083 | 0.09 | - | ok |
| desk_deferred | 0.088 | 0.085 | 0.09 | - | ok |
| desk_nopost | 0.159 | 0.153 | 0.55 | - | ok |
| seated | 0.252 | 0.232 | 0.11 | 0.759 | ok. The paper is still the brightest large surface |
| seated_deferred | 0.257 | 0.232 | 0.11 | 0.772 | ok |
| counter | 0.126 | 0.114 | 0.23 | - | ok |
| bed | 0.090 | 0.092 | 0.12 | - | ok |
| fireplace | 0.163 | 0.163 | 0.14 | - | ok |
| door_inside | 0.156 | 0.156 | 0.24 | - | ok |

Magenta is 0 % in every shot. Post vs no-post vignette on the desk: 0.09 vs 0.55, so the vignette is visible.

### Look (player shots I opened: walk_start, calendar, desk, seated, counter, door, plus a 4× crop of the counter tags)

- **HUD:**
  - Every walking shot shows only the coin and the gold money with its shadow ("20"; "14" in counter after buying 3 sheets).
  - Walk hints, "E: …" prompts and the post-tutorial or result toast appear only in the walnut/brass panel, which F-013 allows.
  - Seated adds only "접은 횟수 0 · 자국 0" and the walnut/brass buttons. No day, sheets or popular lines anywhere (compare the ci16 seated shot with its 5-line HUD).
  - The skin reads warm and matches the room.
- **Calendar (calendar = day 4, walk_start and door = day 1):**
  - X X X and a circle on 4 read clearly from the start eye.
  - The cell numbers are now legible.
  - At 0.38 the card sits in the lantern-lit wall without glowing. It is still a little brighter than the plaster, which is fine for an information object.
- **Desk:** the closed red book and the paper stack with the "5" tag are at the right scale. The brass caps are now clean plain brass, with no smeared texture.
- **Seated:**
  - The "4" tag is crisp and inked.
  - The book and stack frame the hero sheet at 1024×720. The book is partly cut at the left edge on this wider-than-4:3 screen, which is expected because CONTENT guarantees only 16:9 and 16:10.
  - The paper stays the brightest surface.
- **Counter:**
  - Three price tags stand in front of the pieces. The 4× crop shows "13" and "13" in dark red (plane, popular on day 1) and "12" in ink (house), each with a coin and ★★★ in brass.
  - The tags are legible at 1.5 m and do not glow.
  - The board's chalk plane silhouette and "×1.5" read well. That fits the ForgeTax-like mood.

### Remaining warnings (non-blocking)

- **W-3 (spec, open):** clicking the desk book to close an open book is impossible at 16:9, because the book panel covers the model. The orchestrator or game-designer should reword F-007 AC-06 or accept this.
- **W-5 (docs, open):** sync C-191, C-193, C-195 and C-198 (ownership, `PaperToWorld` ray, `DebugApplyState(displayPieces)`, `Pose.Display`) in the next doc task.
- **W-7 (new, minor, existing behaviour):** on non-16:9 screens (the CI player runs at 1024×720), the GUI is scaled by width, so the "bottom-left" coin/money and the hint panel sit at about 76 % of the screen height instead of the bottom.
  - Long single-line texts are clipped at the right: the post-tutorial hint "…책장에서 E" in the calendar shot, and the guide line in the seated shot (the guide line was already clipped in ci16).
  - Fix in a follow-up UI task: anchor the HUD to the real screen bottom (`Screen.height / scale`), and give long hint/guide lines word-wrap or a wider box.
- **W-8 (look, optional):** the popular red `#661710` on the price tags is close to the ink colour at viewing distance. A brighter red, or underlining the number, would make "popular" stand out more.

### Status

QA (`review=pass`).
