# Review: SPIRITDEPTHS-065: 아트 콘텐츠 B: 효과 스프라이트(fx 세트 14)

- Reviewer: code-reviewer (round 1)
- Base: bc94d3b → HEAD 4afd530 (content commit 715333d)
- **Result: APPROVED_WITH_WARNINGS**

## 검증

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-065` | OK (diff: `fx.json`, `fx.json.meta`, task file only) |
| `verify_core.sh SpiritDepths` | PASS 3557/3557. `MediaDataFiles` reads the optional `fx` file, so ArtDataTests ran with the shipped fx.json: all-or-none set rule, DS-33 shapes, palette and format |
| `check_meta.py Games/SpiritDepths/Unity` | OK (`fx.json.meta` new GUID, TextScriptImporter like the other art files) |
| Python probe (scratch `rv065/`) | 14/14 DS-33 ids, none missing or extra, no duplicates, no id collision with creatures/tiles/items/ui. Every w/h/frame count matches DS-33 and `MediaValidator.TrySetShape`: emo_z 5×5/1, emo_alert and emo_lost 8×8/1, fx_orb_* 4×4/2 ×5, icebound 16×16/1, icebound_boss 32×32/1, sparkle 3×3/3, heart 3×3/1, spike 3×5/2, illust_spring_restored 64×64/1. Every row has the right length and every glyph is in the palette. UTF-8, no BOM, no CR. Rendered sheet `sheet.png` |

Format: same as items/creatures (`version` 1, per-file `palette`, `sprites[{id,w,h,frames}]`), no `fps`/`seq`. Since the set rule is all-or-none and at least one fx id is present, the green ArtDataTests run shows `MissingInSet(fx)` is empty. AC-1 holds.

## 체크리스트

1. **Spec and AC.** AC-1 holds (above). AC-3 (no SPD-derived sprite) holds: the "!", "?" and "Z" are generic glyph shapes in the game's own palette. The ice crystals and the stone-basin spring with a rising light column are original, and P-25's "퍼지는 빛 고리" stays code-drawn, so there are no rotating rays. AC-2 colours match PRESENTATION §1.3:
   - orb rims use the light element colours #92C3F1, #F7A689, #CBF0F6, #D3B59C and #F7E792, shaded to the base element colour at the bottom right (light from the top left, §11.1), with a 2×2 #FFFFFF centre;
   - emo_alert is #FFE36A with a #1B1426 outline, emo_lost is #BFE3FF, emo_z is #F4F1E8;
   - the spike is #E8E0D0 (P-35);
   - the icebound crystals are #DDF4FF / #B8E8FF / #7FC0E8;
   - the spring glow is #FFE8B0 and #FFF4C8 (P-25).
   At game zoom the icons and orbs read clearly in the render.
2. **How the runtime draws each sprite matches what the art assumes:**
   - emo_z, emo_alert and emo_lost are drawn untinted (`FxColors.White`, BoardView.Status.cs:603-606, 671-673). The art carries its own colours. ✔
   - fx_orb_* is drawn untinted with the frame alternating at 20 fps (BoardView.Moments.cs:197, 262-265). ✔
   - fx_spike is drawn untinted at #E8E0D0 (BoardView.Terrain.cs:417). Frame 0 only, see W-2. ✔
   - illust_spring_restored is drawn at 1 up/ap around (240, 60), untinted, on a transparent background (VictoryScreen.cs:153). It does not overlap the party row at y 100-132. ✔
   - fx_status_icebound/_boss is a centred-pivot child of the creature, the same size as the body (16/32), with the glow fallback turned off. The corners leave the centre columns 5-9 and rows 5-7 empty, so the face stays visible. The draw order relative to the tint is not fixed, see W-1.
   - fx_sparkle and fx_heart are never read, see W-2.
3. **PlayMode premises.** I checked every test that composes pixels or asserts a fallback. FlightTests.P31_TheOrbFallsBackToACodeOrb and TerrainFxTests:443 use `clipLessArt`. The P35 spike tests assert only timing and counts. The P29 icebound test asserts tint strength, colour and frozen idle, all independent of the overlay. P30 asserts kind, scale and alpha, all independent of the sprite. ImpactTests.P09 uses a Hunting wild, so no "z" is drawn. P25 asserts named items and texture count; the art path only makes fewer swatch textures on the first frame. Wp3Gap.P23 has no fx content. I found no test that shipping fx.json breaks. Unity CI must still confirm this.
4. **Boundaries.** Only `fx.json` and its `.meta` changed (DS-33 file owner 065). No README was added, which follows ARCHITECTURE §14.5.

## 사전 리뷰 결과 재확인

| Pre-review id | Verdict | Note |
|---|---|---|
| contract-1 | **Kept → W-1** (medium) | Confirmed in code |
| contract-2, correctness-1, tests-unity-1 | **Merged → W-2** (medium) | Same defect. The developer note "fx_sparkle/fx_heart/fx_spike frame 1 not read" can be read as "sparkle, heart, and spike frame 1", which is accurate, so I do not count it as understating |
| contract-3, correctness-2 | **Merged → W-3** (low) | In 065's scope, but the contract does not define what sparkle frame 1 means (see 계약 갱신 필요) |
| contract-4, tests-unity-3 | **Merged → W-4** (low) | |
| tests-unity-2 | **Kept → W-5** (low) | A coverage gap in 064's tests that existed before this task, not an AC gap |
| (new) | **W-6** (low) | The "z" position is off by half an icon |

## Warnings

### W-1 (medium): The ice overlay and the status tint draw in an undefined order
- **Where:** `Scripts/Gameplay/BoardView.Status.cs:473-490` (`StatusTint` and `IceOverlay` both get `a.Renderer.sortingOrder`) and `Child()` at :554-560 (both at local z −0.001). Outside 065's scope.
- **Problem:** In the event path (`StartTint` from 0), the IceOverlay is created first and StatusTint a frame later. ComposeRegion breaks ties by hierarchy order, so the 60 % #B8E8FF tint is drawn over the overlay's #1B1426 outlines and crystals where they cover body pixels (the bottom corners, over the feet). The sync path (`SnapTint`) creates them in the reverse order. Unity leaves the order undefined when sorting order and z are equal.
- **Impact:** The same status can look two ways. The overlay's dark outlines get washed out, which goes against P-29, where the corner "덮개" is drawn on top.
- **Fix (follow-up developer task):** set `a.Ice.sortingOrder = a.Renderer.sortingOrder + 1`, or give the overlay its own z. Add a PlayMode ComposeRegion test: icebound applied as an event, an overlay `k` texel over a body pixel composes to #1B1426.

### W-2 (medium): The runtime never draws fx_sparkle, fx_heart or fx_spike frame 1
- **Where:** `Scripts/Fx/ParticlePool.cs:297-299` always uses the code patterns `cross3` and `heart3`; no file under `Scripts/` references `FxSparkle` or `FxHeart`. `BoardView.Terrain.cs:417` always uses frame 0 of the spike. The comment at `BoardView.Moments.cs:28` says the code shapes are a fallback for missing art, which is not how the code behaves.
- **Problem:** P-10 says "065가 3×3 이상 모양(반짝, 하트)을 그리면 그것을 쓴다", and the runtime does not do this. Two of the 14 sprites, plus the sparkle's 3 frames and spike frame 1, never reach the screen. No task in 066-076 covers this.
- **Impact:** P-10 is not met at runtime, and AC-2 "readable at game zoom" cannot be judged in game for these sprites. Today the screen looks almost the same, because fx_heart and sparkle frame 0 have the same shapes as the code patterns.
- **Fix (follow-up developer task, scope `Scripts/Fx/ParticlePool.cs` and BoardView.Terrain/Moments):**
  - Cross3 and Heart3 particles of size ≥ 3 use `Get(FxSparkle, frame)` / `Get(FxHeart)` when `Has(...)` is true, and keep the code patterns as the fallback.
  - Keep `r.color` = the particle colour; the art is a white base.
  - Map the CrossToDot fade stages to sparkle frames.
  - Show spike frame 1 at peak height.
  - Fix the Moments.cs:28 comment.
  - Add PlayMode tests for both paths: shipped art, and `ShippedArt.ClipLess`.

### W-3 (low): fx_sparkle frames 0-1 do not fit P-10
- **Where:** `fx.json` fx_sparkle. Frame 0 is `.g.`/`gwg`/`.g.` with g = #D8D8E0. Frame 1 is a diagonal X (`g.g`/`.w.`/`g.g`).
- **Problem:** The sparkle is a tinted particle ("정해진 색"). Once W-2 is wired, the grey arms multiply the tint: IceGlow #DDF4FF becomes about #BBCFE0, and every tint shifts toward blue. Frame 1, an X, reads as a 45° turn, but P-10 says "회전 없음" and the fade sequence is "십자 → 점 → 없음". fx_heart in the same file is pure white.
- **Impact:** None today, since the runtime does not read the sparkle (W-2). After W-2, sparkle colours will be off spec.
- **Fix:** Make the arms `w`. Make frame 1 a cross too (the same cross, or a reduced one), not an X; frame 2 stays the dot. Do this in the W-2 follow-up: give it `fx.json` in scope, or open a small content task. First record the frame → stage mapping in DS-33 (see below).

### W-4 (low): No test pins the shipped fx set as complete
- **Where:** `Tests/EditMode/Core/MediaData/ArtDataTests.cs`. P17_AC01 (line 99-110) pins creature_clips; there is no equivalent for fx.
- **Problem:** AD-76 accepts an all-absent set. If fx.json were deleted, or all 14 ids were lost in a merge, every test would still pass.
- **Fix (follow-up test):** `P29_P31_TheFxSetIsComplete`. It finds `MediaValidator.Sets(Db)` named "fx", asserts it has 14 ids, and asserts `MissingInSet(Art, fx)` is empty.

### W-5 (low): No test distinguishes the art path from the fallback for icebound and emo
- **Where:** `BoardView.Status.cs:483-509, 603-604, 671-674`, and the tests in `StatusFxTests`.
- **Problem:** No test references IceOverlay, IceGlow #DDF4FF or the emo tint. A mutation such as `iceArt = false`, or tinting the emo art #FFE36A, would go unnoticed.
- **Fix (optional follow-up):** add accessors such as `IceOverlayShown`/`EmoTint`. Test icebound with art (overlay shown, glow null) and with ClipLess (glow #DDF4FF), and "!" with art (white) and with ClipLess (#FFE36A).

### W-6 (low, new): The "z" icon is centred on the anchor instead of sitting on it
- **Where:** `BoardView.Status.cs` `DrawZ`. The position is `Start` (= `EmoAnchor`, documented as "the icon's bottom centre") plus drift. `DrawEmo` adds half the icon height (`4f * scale / CellPixels`); `DrawZ` adds nothing.
- **Problem:** P-30 places the icon 1 ap above the top of the picture. The 5×5 emo_z is centred on the anchor, so its lower 1.5 ap overlap the picture canvas at spawn. The 3×5 glyph had the same offset before this task.
- **Fix (follow-up):** in DrawZ add `2.5f / CellPixels` to y (half of the 5 ap height), or position by the sprite's bottom.

## 계약 갱신 필요
- **DS-33 / P-10, fx_sparkle frame meaning:** DS-33 requires 3 frames, but P-10 lists only two visible stages ("십자 → 점 → 없음") and `ParticleFade.CrossToDot` has two drawn stages (u < 0.5: cross, u < 0.8: dot). The mapping of frames 0/1/2 to stages is undefined. Proposal: frame 0 = cross (u < 0.5), frame 1 = a reduced or dimmer cross (0.5 ≤ u < 0.65), frame 2 = dot (u < 0.8). All white base; the renderer tints. Alternatively, reduce DS-33 to 2 frames.
- **IC-21 (BoardView status overlay):** fix the overlay draw order: ice overlay above tint and glow (W-1).
- **P-35 / IC-21, fx_spike frame 1:** state when frame 1 is used (peak height). Today no contract mentions it.
- No new public API was added by 065.

## Required follow-ups (Orchestrator)
1. A developer task for W-1, W-2 and W-6, scope `Scripts/Fx/ParticlePool.cs` and `Scripts/Gameplay/BoardView.{Status,Terrain,Moments}.cs` plus PlayMode tests. Add `fx.json` to its scope for the W-3 sparkle fix after the architect settles the DS-33 frame mapping.
2. Test tasks for W-4 (Core) and, optionally, W-5 (PlayMode).
3. Unity CI (unity-compile, editmode, playmode, build) for 065.
