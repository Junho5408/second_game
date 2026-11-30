# Review ORIGAMI-051 (v3 T10 Runtime) — round 1

**Result: APPROVED_WITH_WARNINGS**

Base 06af5b8, commits 78a237d, 632192d (branch worktree-wf_6b061817-9ae-4).

## Verification
| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-051` | OK |
| `verify_core.sh Origami` | PASS, 966/966 |
| `check_meta.py Games/Origami/Unity` | OK (new: BookColors.cs, ShelfView.cs, WorkshopStoryBookTests.cs + .meta) |
| Runtime (Core + Scripts) built against the CI player UnityEngine DLLs (netstandard2.1, C# 9), scratchpad rt051 | Build succeeded, 0 warnings / 0 errors |
| PlayMode tests (excl. Render/) built against that Runtime + NUnit 3.14 + a TestTools stub, `--no-incremental` | Build succeeded, 0 CS0618 |
| `grep` of §15.6 shims (`BookLayout.`, `PopularModelId`, `TotalDays`, `BuyPage`, `.PagePrice`, `OpenBook()`, `Pricing.SalePrice(`, `BookPages.Get(page, models)`) in `G/Scripts`, `G/Tests/PlayMode` | 0 hits (`.Owned`/`.Buyable` hits are `BookContents`/`BookSpine`, i.e. v3) |
| Out-of-scope consumers of changed Runtime APIs (`Editor/`, `Tests/PlayMode/Render`, `Tests/EditMode` outside Core, `FoldTable/`, `Bootstrap`) | none |

Unity compile, EditMode and PlayMode still have to be checked by the `unity` CI workflow.

## Checklist
1. **Spec/contract**
   - C-392: `IBookHost` v3 matches the contract exactly. `BookPanel` has the spine row B1 to B6, plus BOSS only when `BossPageAvailable`. It draws owned books bright and locked ones darker (×0.35) with a padlock, using `ColorHex`. Pages come from `BookPages.Get(book, page, owned)`, and the cache key is book, page, owned mask, money, boss and quota. The locked cover has name, technique, grey silhouettes, price, money, `다음 빚: N일 밤 Q원` and "사기", dimmed when money < price. The other pages of a locked book say "봉인됨 — 이 책을 사세요". B3 page 0 carries the S4 margin note with the crane mark, and the BOSS Note page has `LastPageTitle` + S10. The hooks `SpineBookIds`, `ClickSpine`, `ClickBuy` exist.
   - C-395:
     - Calendar: 13 cells (rows 1–7 and 8–13), moon in cell 13, circles and amounts taken from `RunCalendar.Quotas` (30/100/260/610) with a coin, the first `QuotasPaidCount` amounts crossed out. It redraws only on a change of day or paid count.
     - Board: popular book icon with its shelf number and ×1.5, empty when the ID is null (day 13).
     - Price tags: `DisplayedPiece.Price`, `Popular` in #C0301C with an underline. When `CopyIndex ≥ 2`, the number and underline are drawn at alpha 128, which `WorldCanvas.Blend` alpha-composites, so the fade really shows. Stars are not faded. Six slots at x = 1.75 + 0.3i, matching CONTENT §6.7.
     - Paper stack: 0..11, and `SheetYaw` has 11 entries, which fixes the ORIGAMI-046 PlayMode red.
     - `ShelfView` shows 6 spines with digit labels. `DeskBookView` uses the current book's colour.
   - C-394 (T10 minimum): a Story paper card with `StoryCatalog.Find(CurrentBeatId).Text`, the S10 title and "E / Esc: 닫기", closed by E/Esc through the Core key table or by the button (`AcknowledgeStory`). The walking HUD is unchanged (F-013 AC-03 test).
   - C-397: one `coin` per increase of `TotalBookCost`.
   - Recomputed values: quota amounts and price-tag example [12, 10, 2] with fade flags [F, T, T] match F-010 AC-06/07. Day-4 quota (6, 100) matches F-007 AC-09.
2. **Conventions**: Runtime only; no Core change; IMGUI is drawn only from the `OrigamiGui` OnGUI path; IDs use invariant culture.
3. **Boundaries**: World reads only the snapshot and the catalogue/calendar tables; its only command is still `ToggleBook`.
4. **Null and invalid input**: null/unknown book is shown as B1; null owned list means none owned (shelf: only B1); null quota prints no line; an unbound panel does nothing.
5. **Performance**: textures are cached (book/page/readable, tag key including the fade) and destroyed in `OnDestroy`/`Show`. `Prepare` returns early when nothing changed. `SpineBookIds` allocates a list, but only tests use it.
6. **Duplication/abstraction**: `BookColors` is shared by the spines, shelf, desk book and counter icon. No excess abstraction.
7. **Regressions**: the `Calendar.Show` signature change and the 6 slots are consumed only inside scope. `DebugApplyState` closes the Story/Letters overlays and clamps to `BossDay`.
8. **Tests**: test names map to the ACs:
   - F-007 AC-08/09
   - F-008 AC-06, both with `FakeBookHost` and through `ScreenFlow` + WorkshopRig, including next-frame spine and shelf brightening and one coin
   - F-010 AC-07 (AC-06 example, then 0 tags, day 2 ink)
   - F-011 AC-08 (board days 1–13)
   - F-013 AC-03 (calendar new run / day 4 / days 1–13, stack 6 → 0)
   - F-014 AC-04 (BuyBook: accepted gives 1 coin, rejected gives 0)
   - F-015 AC-06 (S1 within 1 s, cursor free, E closes and the lock returns; S3 after the night-3 settlement; door list S1 + S3)

   `WorkshopRig` and `FakeBookHost` close the start S1 letter, as §15.9 requires.

## Findings (warnings, none blocking)
- **W-1** `Scripts/Gameplay/BookHostAdapter.cs` `BossPageAvailable => false`.
  - Problem: C-392 means this to come from the boss phase-2 state. That state is not public yet (`GameSnapshot` has no boss state; ORIGAMI-047/T6). The limitation is documented in a remark.
  - Impact: the BOSS spine can never appear until it is wired.
  - Fix: the task that consumes T6 (T11/T12) maps it to the snapshot's boss phase-2 flag and adds a PlayMode test with the real flow. Orchestrator: put this into T11/T12 acceptance.
- **W-2** `Scripts/Audio/README.md` (outside this task's scope) still says coins are counted per `OwnedModelIds`.
  - Impact: the doc no longer matches the code (C-397).
  - Fix: the next Audio-scoped task (T11) updates it.
- **W-3** `Scripts/World/ShelfView.cs` fixes its constants `ShelfTop = 1.240` and `FrontZ = 2.55`. They come from ASSETS.md and the Core box, while `WorkshopView.BuildBooks` derives positions from the model bounds.
  - Impact: if the bookshelf fit changes, the spines and the decorative-book gap could drift apart. Nothing is wrong today: the values match the ASSETS.md fit.
  - Fix (optional): derive the positions from the same bounds, or check them in a test against `WorkshopView.ShelfTops[ShelfIndex]`. QA should check the shelf in the CI shots.
- **W-4** `Scripts/Book/BookTexts.cs` `NextQuota` prints `다음 빚: 3일 밤 30원`, while F-007 AC-09 says `"3 · 30"`. The code follows the C-392/C-370 wording, which is the contract.
  - Impact: none on function. QA might read the AC literally.
  - Fix: QA judges against C-392. If the designer wants the literal `3 · 30`, that is a FEATURE_SPECS wording task.
- **Info** The Letters overlay, the result buttons (`RestoreChapter`/`ConfirmNewRun`) and the door/day-13 prompts are partly T11 items, implemented here early within the UI scope. They are minimal and correct against C-371. T11 should build on them, not reimplement them.

## Status
APPROVED_WITH_WARNINGS → QA (review=pass). The unity-compile, unity-editmode and unity-playmode items are pending in CI. The expected result is green, apart from the T12 EditorShotTour counter pose and the known OnGUI inconclusive (§15.10).
