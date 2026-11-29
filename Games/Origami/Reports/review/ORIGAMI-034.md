# Review ORIGAMI-034: IMGUI scaling by screen height, long-text wrapping, popular price-tag red

- Reviewer: code-reviewer
- Base: 1db86fb, reviewed HEAD: c92e630 (commits f6d9e79, 93a8d38, f874207 orchestrator scope, c92e630)
- Result: **APPROVED_WITH_WARNINGS**

## Verification run

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-034` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735 Core tests) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `grep RefWidth/RefHeight/SeatedBookWidth/HudWidth/ToastY` across `Assets/` (incl. tests) | only `GuiLayout.RefHeight` (new, defined) is referenced; the removed `OrigamiGui` constants are not used anywhere |
| Python re-implementation of `Scale`/`Space`/`HintBoxWidth`/`Wrap` in float32 | matches the test expectations (see below) |

Unity items (`unity-compile`, `unity-editmode`, `unity-playmode`, `unity-build`, strict screenshots) are not judged here. QA decides them from CI.

## Checklist

1. **Spec and acceptance criteria.**
   - AC-1 (W-7): the scale is `min(h/720, w/960)` and the GUI space is the whole screen in GUI units. Every rect is anchored to a space edge. I recomputed these cases myself:
     - 1024×720: scale 1, space 1024×720. The money bottom is at 704 px (720 − 16), not at 76 %.
     - 1920×1080: scale 1.5, space 1280×720. The money bottom is at 1056 px.
     - 1280×800: scale 1.111, space 1152×720.
     - 1280×1024 (5:4, limited by width): scale 1.333, space 960×768. The money bottom is at 1002.7 px of 1024.
   - Walking hint at 1024×720: x 166..858. The money block ends at 150 + 16 gap, so the hint stays clear of it.
   - Seated hint with the book open at 960 units: 960 − 16 − 260 − 16 − 448 = 220, which equals `SeatedHintMinWidth`.
   - AC-2: `PostTutorialHint` is measured at 623.2 units. At 1024×720 the box grows to 643.2, which gives one line (exact float32 tie, still ≤). At 4:3 (inner 608) it gives two lines, "…볼 수" / "있어요. 앉아서 B 또는 책장에서 E", so no lone "E". Seated with the book open (inner 235) gives 3 lines.
   - Toasts, panels, panel titles, the corner box, the cursor label, book titles and book buttons all size to their wrapped content.
   - AC-3: `PopularRed #C0301C` plus a 2 px underline.
     - The underline is at texture y 33..35. The digits run 38..66, the stars top out at 28 and the coin at 41, so it does not overlap anything.
     - The calendar and book cover keep `RedInk #661710`.
   - AC-4: `GuiLayoutTests` covers 8 resolutions (anchors, wrapping of every hint, guide, prompt and fold-error text, Wrap edge cases). The tests use the deterministic estimate, so they are batchmode-safe. The PriceTags test checks the colour and the underline rows, and that a normal price has no underline.
2. **Architecture.** `GuiLayout` is pure and internal in `Origami.Runtime.UI`. Tests reach it through the existing `InternalsVisibleTo("Origami.Tests.PlayMode")`. Core is untouched.
3. **Boundaries.** All changed files are inside the widened `file_scope`.
4. **IMGUI correctness.**
   - `GUI.matrix = TRS(0, id, (s, s, 1))` is a pure scale about the origin. IMGUI maps `Event.current.mousePosition` through the inverse matrix, so `GUI.Button` hit-testing matches the drawn rects.
   - `PointerOverGui` divides the screen position by the same `_scale` (taken at repaint) and flips y. This matches the scaled `_hits`, so FoldTable/WorldProps `OverGui` stays consistent.
   - The crosshair still draws with the identity matrix (screen pixels).
   - `CalcSize`/`CalcHeight` are called only from `DrawAll`/`BookPanel.Draw`, which both run inside `OnGUI`. Tests only use `EstimateWidth`.
   - Invalid sizes (0, NaN, Inf) fall back to scale 1 and space 960×720.
5. **Performance.** See W-2.
6. **Duplication.** The old layout constants were removed from `OrigamiGui` and replaced by `GuiLayout`. `SeatedBookFraction` is the single alias of the old constant.
7. **Regressions.** The `WorkshopModeTests` change only replaces the removed constants with the equivalent assertion (45 % of the width). The corner box got narrower (330 → 200..260), so the seated hint gets wider. That change is intended.
8. **Tests.** Sufficient for the layout rule. A test for the balanced-wrap word-split case is missing (W-1).

## Findings

### W-1 (minor, looks bad): balancing in `Wrap` can split words that plain greedy wrapping would keep whole
- **Where:** `Scripts/UI/GuiLayout.cs`, `Wrap` (the binary search with `lo = maxWidth / count * 0.5`).
- **Problem:**
  - The search accepts any narrower width that keeps the same line count. The `Greedy` it calls is allowed to break a word between characters whenever the word is wider than the trial width.
  - So balancing can move a break *inside* a word that fits the real width. Example with 1 unit per char: `Wrap("AAAAAAAA B", 8)` returns `["AAAAA", "AAA B"]`, while greedy returns `["AAAAAAAA", "B"]`.
  - With the real texts and the estimate (simulated in Python over 81 Korean literals of Core/UI, widths 150..900), there are 21 width/text cases. One of them is the 1024×720 seated guide area (inner ≈ 235): the long petal step text wraps as `"(−0.3,−0.3)(꼭짓" / "점 C에서 …"`. The same happens around inner ≈ 192..199 for `"…2개(대각선·세로" / "), 위 …"`.
- **Impact:** No text is clipped and no character is lost (AC-2 still holds), but some lines break inside words and tokens. Hangul breaks between syllables are tolerable; tokens like coordinates are not.
- **Fix:** Don't let the search go narrower than the widest single word that fits. Set `lo = max(lo, max over words w with measure(w) <= maxWidth of measure(w))`. Alternatively, reject a candidate when it splits more words than the greedy result. Add a test like `Wrap("AAAAAAAA B", 8, one)` → `["AAAAAAAA", "B"]`.

### W-2 (minor, performance): every OnGUI event re-wraps all texts with `CalcSize`
- **Where:** `Scripts/UI/OrigamiGui.cs` `DrawAll` (corner, hint, toast and panel `Wrap`/`WrapAll` calls, and the `measure` over every line), and `GuiLayout.MeasureWith`.
- **Problem:**
  - `Wrap` runs `Greedy` up to 11 times. Each candidate allocates a concatenated string and a `new GUIContent`, then calls `CalcSize`.
  - This repeats for every IMGUI event (Layout, Repaint, mouse events), so at least twice per frame.
  - A long guide text at the narrow seated width needs several hundred measurements per event.
- **Impact:** Steady GC garbage and some CPU each frame while hints or panels are visible. It does not affect correctness.
- **Fix:** Cache the wrapped lines per (text list, inner width, style font size). Recompute them only when `Refresh`/`Rebuild` changes the strings or the screen size changes.

### W-3 (nit, latent): side buttons are placed using the unwrapped corner line count
- **Where:** `Scripts/UI/OrigamiGui.cs`, `GuiLayout.SideButton(space, seated, _cornerLines.Count, i)`. The corner box itself is drawn with the wrapped `corner.Count`.
- **Problem:** If a corner line ever wraps, the box grows but the buttons don't move down, so they overlap.
- **Impact:** None today. The only corner line is "접은 횟수 N · 자국 N", about 240 of the 260 allowed even with 3-digit numbers, so it never wraps.
- **Fix:** Pass the wrapped count (keep `corner.Count` in a local and use it for the buttons).

### W-4 (docs, for the Orchestrator): design and tech docs still describe the old values
- **Where:**
  - `Docs/design/CONTENT_SPECS.md` §6.7, price-tag row: "숫자를 빨강 `#661710`".
  - `Docs/tech/CODING_CONVENTION.md`: "기준 해상도 1280×720".
- **Problem:** The code now uses `#C0301C` plus an underline, and the 1/720-height rule (`GuiLayout`). The decision is recorded in DECISIONS (main), but the specs are not updated yet.
- **Impact:** Future reviews and QA could flag the code against stale docs.
- **Fix:** In the next design/tech doc sync task, update the price-tag row to `#C0301C` plus a 2 px underline, and add the GUI rule (1/720 of height, width-limited below 4:3) to CODING_CONVENTION / C-194. Both files are outside this task's scope.

## Notes

- No world lighting or brightness values changed. Only the price-tag texture colour changed, plus the new underline.
- None of the findings block the acceptance criteria. W-1 and W-2 are worth a small follow-up in the next `Scripts/UI/` task.

## Status

QA (`review=pass`).

## Re-review (fix pass)

- Reviewed: `git diff a426e27 HEAD` (cb9eb62 fix, 87258d1 status). Changes are in `Scripts/UI/{GuiLayout,OrigamiGui}.cs`, the README and `Tests/PlayMode/World/GuiLayoutTests.cs`.
- Result: **APPROVED_WITH_WARNINGS**. W-1, W-2 and W-3 are resolved. W-4 (docs) is still open for the Orchestrator.

| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-034` | OK |
| `verify_core.sh Origami` | PASS |
| `check_meta.py Games/Origami/Unity` | OK |

### W-1: resolved
- `Wrap` now starts the balancing search at `lo = max(maxWidth / count / 2, WidestFittingWord(...))` and stops once `lo >= hi`.
- `Greedy` only breaks a word that is wider than the trial width. Every trial width is at least `lo`, so a word that fits the real width can no longer be split.
- I re-ran my Python model with the new rule:
  - `Wrap("AAAAAAAA B", 8)` → `["AAAAAAAA", "B"]`.
  - Earlier cases are unchanged: `["ab cd", "ef"]`, `["abc", "def", "g"]`, `["x", "abc", "de"]`.
  - `PostTutorialHint` at 4:3 (inner 608) → "…볼 수" / "있어요. 앉아서 B 또는 책장에서 E".
  - Sweep over the 81 Korean literals of Core/UI at widths 150..900: 0 fitting words split (the first pass had 21 cases, including "(−0.3,−0.3)(꼭짓"/"점"). The line count is always the same as plain greedy, and no new lone last word appears.
- Tests cover this:
  - `Wrap_Balancing_NeverSplitsAWordThatFits_Review034W1`: the review case, a Korean long word, a too-wide word still broken, and `WidestFittingWord`.
  - `Wrap_EveryLineIsMadeOfWholeWords_ForTheRealTexts`: all hint texts plus the review's coordinate text, at 8 resolutions and 3 box widths.

### W-2: resolved
- One `WrappedText` cache per box (corner, hint, toast, panel, title, cursor).
  - On an unchanged frame, `SetTexts` only does an ordinal string compare against its copy. No measuring, no allocation.
  - `Wrap` returns the same cached list while the width is unchanged.
  - The cache is reset by:
    - a change of the texts (count or content);
    - a change of style identity (`EnsureStyles` rebuilds `_label`/`_small`/`_title` together with their measure functions, so key and function stay in sync);
    - a change of the wrap width (screen size, corner width).
- `MeasureWith` reuses one `GUIContent` per style. The measure functions are built once in `EnsureStyles`, and `CalcSize` is still only reached from inside `OnGUI`.
- `WrappedText_RecomputesOnlyWhenTextStyleOrWidthChange_Review034W2` covers cache hits with equal but new strings, a width change, a text change, a style change, and empty text.

### W-3: resolved
- The side buttons now use `cornerRows`, the wrapped row count of the corner box. With no corner box the count is 0, the same as before.

### Remaining nits (no action needed for this task)
- **N-1:** `OrigamiGui.HintWrapCount` is not used by any test yet. Its cache behaviour is tested directly on `WrappedText`. A PlayMode check through `OrigamiGui` could use it later.
- **N-2:** `BookPanel` still calls `CalcHeight(new GUIContent(...))` per event for page titles, buttons and lines (lines are older code). Small; it can be cached in a later Book task.

### Status
QA (`review=pass`).
