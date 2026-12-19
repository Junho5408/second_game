# Review SPIRITDEPTHS-070: UI skin (DS-33 ui_chrome, 37 ids) and title art (DS-33 title, 6 ids)

**RESULT: CHANGES_REQUESTED**

- Base `42b9f14`, reviewed commits `dab0ef4` (content) and `c7e940a` (task file). Branch `worktree-agent-ac7ab25cfdbd74e07`.
- `check_scope.py SpiritDepths SPIRITDEPTHS-070` → OK.
- `verify_core.sh SpiritDepths` → PASS (3614/3614).
- `check_meta.py Games/SpiritDepths/Unity` → OK.
- Changed: `Art/Resources/Art/ui.json` (+37 sprites, palette letters added, old letters unchanged), new `Art/Resources/Art/title.json` (+ `.meta`), `Art/README.md`, and the task file. `items.json` was not touched.
- PlayMode was not run here because there is no Unity. The PlayMode verdicts below come from reading the code and from probe scripts over the JSON (the scripts are not committed).

## What is correct

| Check | Result |
|---|---|
| Ids, sizes, frames (DS-33 / DATA_STRUCTURE §ui_chrome, title) | All 37 `ui_chrome` ids are present at the listed sizes. `ui_busy` is 8×8 with 4 frames. The cursors are 12/11/12/12. `title_layer_0..3` are 480×90 (90 divides 360). `title_logo` is 220×56. `title_seed` is 16×16 with 4 frames at `fps` 8. No row has the wrong width and no palette key is unknown. |
| The 23 DS-31 sprites | They render pixel-identical to the base. No old palette letter changed colour. |
| P-51 colours | Button: #3A3350 / #6E6290 / #221E30. Pressed fill #463D60 (= ×1.2). Toast border #B5A47E. Window inner line #2F2940. Window fill #1F1B2A. Tag pieces are greys only, so the tint multiply works. |
| (4) P-51 AC-03 with the art loaded | `ui_frame_window` (2,2) = (13,2) = (2,13) = (13,13) = #FFF4C8 and the 9-slice centre (rows/cols 5..10) is all #1F1B2A. `PixelWindowTests.P51_AC03` (which now boots with the shipped art) still sees 1F1B2AFF and FFF4C8FF at (2U,2U). |
| P-59 hotspots | `cursor_point` (1,1) is the bright tip, `cursor_aim` (5,5) is the centre light line, `cursor_attack` (5,5) is the middle claw, and `cursor_grab` (6,6) is the palm. |
| P-61 art | The `ui_busy` frames are a 0°/45°/90°/135° seed lens, 180° symmetric as PRESENTATION §11 says. |
| P-63 title | Layer 0 is fully opaque. Layers 1–3 are 94–96 % transparent. The logo's top row (0) is the sprout, so the drop lands at screen y 56. The logo spans x 130..350 and y 56..109, which leaves the subtitle at y 124 clear. The seed is animated through `FrameAt(t)`. |
| (3) Title seam at 640 / 512 up width | `cols = 2` and `x0 = -160` / `-224` put a tile join at screen centre. The wrap column pair 479→0 differs in 3/11/18/0 of 90 rows for layers 0..3. The mean for interior column pairs is 2.6/3.5/4.6/2.4, with a maximum of 11/17/41/18. The differing rows are crystal and root outlines that continue across the join (I inspected them), not breaks. The vertical wrap (row 89→0) is also within the interior range. So there is no visible seam. |
| (5) Originality | Shapes: strata, crystals, roots, Korean pixel logo "스피릿 뎁스", acorn hourglass, seed lens, paw cursor. None of these is an SPD motif (SPD has arcs, a wooden chrome and an English banner). Palette: compared with every colour in SPD `interfaces/*.png` (4885 colours), the only shared values are #FFFFFF, #D6D6D6 and #9A9A9A, which are generic greys. #D6D6D6 and #FFFFFF were already the pre-070 code tag greys. |
| AD-76 set rule | Both sets are complete and committed in one commit. |

## Findings

### R-1 (medium, in 070 scope, required): `ui_frame_bar` art makes the danger frame almost invisible
- **Location**: `ui.json` `ui_frame_bar` (`.kkkk.` / `kWWWWk`×4 / `.kkkk.`, k #1B1426, W #0A0D16). It is drawn by `UiSkin.cs:309` (`BarFrameDanger` = piece × #FF6B5A).
- **Problem**: The danger frame is the normal piece multiplied by #FF6B5A. The art has no light pixel for the multiply to colour: k becomes #1B080D and W becomes #0A0507. `UiRoot.DrawBar` insets the fill by only 2 px, so at U ≥ 2 the only frame pixels left visible are ring 0 (k). Before this change the fallback ring 0 #463B2C became #46180F, which is a visible brown-to-red shift. This art removes that shift.
- **Impact**: The P-28 phase-2 frame blink (`BossBarLayer.cs:344`, 0.2 s on/off ×3) and the light gauge's "Out" danger frame (`HudTexts.LightFrameStyle`) can no longer be seen. That defeats the IC "BarFrameDanger (빛 0 — 빨간 바탕)" intent. The tests check only the style id (`InfoTests.cs:542`, `BossMomentTests.P28_AC02`), so CI stays green.
- **Fix (choose one, then record it)**: (a) In 070, give `ui_frame_bar` a light neutral ring 0 that the multiply can colour, e.g. #B5A47E (the toast border) or a light grey like the tag piece. × #FF6B5A, #B5A47E gives #B5452C. Keep `k` at the 4 corner pixels; `ArtDataTests` needs more than 3 outline pixels, so 4 is enough. Keep the #0A0D16 track. Or (b) as a developer follow-up, make `BarFrameDanger` replace the ring with #E8402E (P-28's literal colour) instead of multiplying. In that case 070 needs no change for R-1. Either way, a PlayMode pixel check on the art path that the danger frame differs from the normal one should follow.

### R-2 (low, in 070 scope, required): the README describes `ui_icon_focus` wrongly
- **Location**: `Art/README.md` (the 8×8 icon row and the second note under the ui.json table).
- **Problem**: The README says the shape was left as "a plain red plate" because of the 5×5 up scale. The art has a 1 ap `k` ring, a red body and a 2×2 white centre (`..kkkk..` / `.krrrrk.` / `.krwwrk.` …). At 8→5 nearest sampling (source rows/cols 0,2,4,5,7) the ring disappears and an off-centre 3×3 r/w blob is left.
- **Fix**: Make the README match the art and what it becomes at 5U. Or simplify the art to what the README says. The real fix is R-5.

### R-3 (high, outside 070 scope, merge-blocking): with 070's art the P-61 busy indicator stops turning
- **Location**: `Scripts/UI/Hud/HudLayer.Dynamic.cs:704-710`, `Systems/UiRoot.cs:137-144` (`IconOf`), `UI/Kit/IconResolver.cs:35` (`_bank.Get(key)` = frame 0).
- **Problem**: When `ui_busy` exists, `Busy()` creates `NewIcon(HudBusy, icon, SpriteKeys.Busy)` with no `Sprite`. `IconOf` then resolves the key to frame 0 every frame. `BusyStep` is only written into `it.Text`, which `DrawIcon` never draws. Before this change the code fallback (four dots at `BusyStep*45°`) turned. With this art the player sees a still vertical seed, while P-61 asks for 45° steps at 12 steps/s.
- **Impact**: Shipping 070 alone regresses P-61. `PixelHudTests.P61_AC03` checks only `.Text`, so CI stays green.
- **Fix (developer task; do not merge 070 to main without it)**: in `Busy()`, set `it.Sprite = _s.Sprites.Get(SpriteKeys.Busy, BusyStep % 4)`, or take the frame count from the library. Add a PlayMode assertion that `IconOf(hud-busy)` is the frame-`BusyStep % 4` sprite at two times with different steps.

### R-4 (medium, outside scope, needs a decision): P-51 fill alpha is lost on the art path
- **Location**: `ui.json` `ui_frame_slot` fill R #15121D and `ui_frame_toast` fill G #1F1B2A, drawn by `UiChrome.DrawnPixels`/`ArtPixels` (`UiChrome.cs:101-152`). `Look()` tints RGB only.
- **Problem**: P-51 asks for a slot fill of #000000 at alpha 0.35 and a toast/tooltip fill of #1F1B2A at alpha 0.95. DS-30 colours are #RRGGBB, so the art is opaque, and the Runtime never restores `UiPalette.SlotFill`/`ToastFill`, which only the code fallback uses.
- **Impact**: Inside windows there is no visible difference (0.35 black over #1F1B2A ≈ #14121B). Elsewhere the change is visible. The three 48×48 starter picks (`StarterScreen.cs:289`, `SlotButton`) become flat near-black boxes over the P-64 element gradient. Tooltips, guide toasts and info panels become fully opaque, a small difference. `PixelKitTests.P51_ButtonToastSlotHoverAndTagColours` reads only `UiChrome.Pixels` (the fallback), so nothing tests the shipped look. The README discloses the deviation, but there is no DECISIONS or design sign-off.
- **Fix (Orchestrator chooses)**: (a) Developer: in `DrawnPixels`, for Slot and Toast, set the art's fill pixels (the colour equal to the piece centre) to alpha 89 / 242, or to `SlotFill`. Add a PlayMode test on the art path (centre alpha 89 / 242). Or (b) game-designer: accept opaque fills in P-51 and record it in DECISIONS.md. 070's art needs no change in either case. The bar-track part of the pre-review finding is dropped: P-51 gives no alpha for the bar frame.

### R-5 (medium, outside scope): `ui_icon_focus` is drawn at a non-integer scale
- **Location**: `HudLayer.cs:197` (`new Rect(mode.x + 5*u, mode.y, 5*u, 5*u)` for the 8×8 art).
- **Problem**: The scale is 0.625 up per ap, which breaks P-50 ("그림 아이콘은 1 ap = 1 up 또는 2 up로만"). Nearest sampling drops rows and columns unevenly (see R-2). This is pre-existing code; the problem only shows now that the art exists.
- **Fix**: Developer, bundled with R-3: draw the icon at 8U×8U positioned at the mode icon's top-right (e.g. `mode.x + 3u, mode.y - 1u`, within P-60), and add a size assertion. The alternative is for the architect to define a 5×5 id, which 070 would then redraw.

### W-1 (low, in scope, optional): the slot inner line is a two-tone bevel
`ui_frame_slot` uses #221E30 on the top/left and #2F2940 on the bottom/right. P-51 gives "안쪽 선 #2F2940". The README describes the colours but does not flag this as a deviation. Either use `H` for the whole ring, or note it as an accepted deviation. Cosmetic.

### W-2 (medium, outside scope, follow-up test): no completeness test for `ui_chrome` / `title`
AD-76 accepts a set that is entirely absent, so deleting all of ui_chrome, or the optional title.json, passes every test and silently falls back. Follow the precedent of 073/077/079 and add `DS33_TheUiChromeAndTitleSetsAreComplete` (`MediaValidator.MissingInSet` empty for `ui_chrome` (37) and `title` (6)). Also add a PlayMode assertion that the title layer tile's sprite is the art (not `title_fallback_layer_*`) and that the five `-icon` items exist. AD-76 / ARCH §14.5 assign the completeness check to this review, and it passes today, so this is not an acceptance failure.

### W-3 (low, outside scope): stale doc comment
`PixelWindowTests.P51_AC03_TheBagFrameComposesToTheWindowFillAndSeed` says "(the code-drawn fallback, no art)". It now checks the shipped `ui_frame_window`, and it passes. The real-bag fallback path is still covered at skin level by `PixelKitTests.P51_AC03`. Fix the comment, or add a case with the art stripped.

## Pre-review findings: disposition
- contract-01, correctness-2, tests-unity-01 → merged into **R-4** (medium). I dropped the bar-track alpha part because P-51 does not specify it.
- contract-02, correctness-3 → **R-5**, plus **R-2** for the README mismatch.
- contract-03 → **R-1**. Kept at medium; it is in 070's scope, or it moves to the developer task if route (b) is chosen.
- contract-04 → **W-1** (low; the README does describe the colours).
- correctness-1 → **R-3** (high, confirmed).
- tests-unity-02 → **W-2**. tests-unity-03 → **W-3**.

## Why CHANGES_REQUESTED
On its own, this content gives the shipped game a high-severity behaviour regression: R-3, the busy indicator no longer turns. It also gives a medium one: R-1, the P-28 / light-gauge danger frame can no longer be seen. CI cannot catch either. R-1 and R-2 can be fixed inside 070. R-3 and R-5, and R-4 if route (a) is chosen, need a developer task (or a widened file_scope). That task has to land together with, or before, the merge of 070. Re-review once R-1 and R-2 are fixed or routed, and the R-3 task exists.

## 계약 갱신 필요
없음. This task adds data only and no public API. If R-4 route (a) or R-1 route (b) is chosen, the architect should record the art-path alpha and danger-frame rule under IC-21h `UiChrome`.
