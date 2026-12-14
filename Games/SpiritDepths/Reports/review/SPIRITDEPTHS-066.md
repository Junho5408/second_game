# Review SPIRITDEPTHS-066 — WP5 board visual overhaul (P-39..P-49), round 2 (re-review)

**RESULT: APPROVED_WITH_WARNINGS**

- Base `bc94d3b`. Fix commits reviewed: `cee15e7` (code and tests) and `b003932` (task file). Branch `worktree-agent-ae070cc2f273dcb43`.
- `check_scope.py SpiritDepths SPIRITDEPTHS-066` → OK.
- `verify_core.sh SpiritDepths` → PASS (3592/3592).
- `check_meta.py Games/SpiritDepths/Unity` → OK.
- `git merge-tree` against `claude/blissful-albattani-jbtdzm` → clean.
- PlayMode was not run here (no Unity). The PlayMode claims are judged from code reading; Unity CI must confirm them (unity-compile/editmode/playmode/build).
- Orchestrator rulings: `cdc3d1d` (DECISIONS 2026-12-14). E-1: keep the alpha halo and amend P-48 wording later. E-2: follow-up 079. E-3: front leaves sorted per row. E-4: an unknown cell below a wall reads as a wall.

## Round 1 required items: status

| Item | Status | Evidence |
|---|---|---|
| R-1 marker ignores the lift | Resolved | `BoardView.cs` `SetTargetMarker`: `c = a.Pos + (0, a.LiftNow)`. `SpriteCenter` stays unlifted. New `P57_TheMarkerFramesTheLiftedPicture` (sparknut and stormjelly through the bob) checks that all 8 bracket gaps are 1–2 ap outside the drawn picture. F028_AC21_c2 now expects SpriteCenter + lift. |
| R-2 water outside the map | Resolved | `PlaceWaterFrame`: four black bars, 3 cells wide, at `Water + 1`. The overhang is at most 2 cells. The bars are hidden and shown with the layers. New `P44_NoWaterOutsideTheMap` checks points 10 ap outside each side for 9 s. Its premise is that water is really there under the frame. |
| R-3 top two rows up | Resolved | `PaintTerrain` marks `(x, y−2)` when `SigShapeWall` changes. That covers a secret door revealed and, with E-4, a cell becoming known. New `P43_ARevealedSecretDoorRepaintsTheTopTwoRowsUp` checks top_10 → top_14. |
| R-4 halo after release | Resolved | `Release` → `HideHalo`, and `TickHalo` disables the halo when its actor is missing. New `P48_AFireHaloGoesWithItsCreature` checks the frame of EndFaint and the 10 frames after it. |
| R-5 thrown item into water | Resolved | `EndFlight` Throw branch → `Ripple(CellOf(land), true)`, which is guarded to visible water cells. New `P44_AThrownItemLandingInWaterRipples` checks 1 ripple and 3 drops. |
| R-6 per-frame allocations | Resolved | The shadow sprites (`_shadowSprites[3]`), ring sprites (`_ringSprites[RippleToAp+1]`, with the diameter clamped) and the halo disc are built once. `Floats` is cached on the actor by species string reference. The spring set and list are reused. Sprite and order are assigned only when they change. Cached sprites rebuild through Unity `== null` if the bank is torn down. |
| R-7 tests read impl constants | Resolved | grep finds no `BoardView.{WaterFlow*, GridAlpha, ShadowCornerAlpha, Fog*, LiftAp, FloatLiftAp, FloatBobAp, *ShadowAlpha}` left in `Tests/PlayMode/Board`. The tests use the spec literals −4/+2, 0.85, 0.75, 0.55/1.0/0.60/#1A2A55, 3/5/6 and 0.45/0.30. |
| R-8 P46_AC04 not observing drawn leaves | Resolved | `LeafArt` injects distinct grass_front_0 (red), grass_front_1 (blue) and grass_tall_1 (purple). The test checks the drawn base pixel per cell and each FrontLeaves renderer's texel against that cell's variant. It also asserts one leaf picture per grass cell. |
| R-9 leaves of the row above cover head and bar | Resolved (E-3) | `LeafOrder(p) = Creature + 1 + y` at `LeafZ = −2`. New `E3_TheLeavesOfTheRowAboveCoverNoHeadAndNoBar` checks that the head rows 0–2 show their own texels where the leaves are opaque, and that the bar fill is drawn over the leaves. P37_AC01 still covers the feet in the creature's own cell. This fix causes a move-clip regression; see W2-1. |
| E-4 fog leaks map shape | Resolved | `ShapeWall` (out of bounds, unknown or wall) drives `IsFace`/`IsTop` and the P-42 face fog. New `P42_P43_E4_AnUnknownCellBelowAWallReadsAsAWall`. `P42_TheFaceWallTakesTheDarkerFog` and the `Fog` helper were adapted to the ruling; they were not weakened. |
| W-1 … W-6 | Resolved | W-1: `TickFog` guards `_floor == null`, `HideLayers` clears `_fogMoving`, and there is a test. W-2: the `BoardLayers` comment is updated. W-3: `Autotile.MossDripDecoration`/`KilnVentDecoration`. W-4: `P42_RememberedItemsAndLeavesAreNotDimmed`. W-5: `DrawnHaloRadius` checks the renderer. W-6: `IC21l_OnlyChangingCellsRewriteTheirFogDots`. |

## Independent checker findings: verdicts

- **X-1 (move clip vs per-row leaves): confirmed → W2-1.**
  - Creature `sortingOrder` is assigned only in `SyncCreatures` (`BoardView.cs:635`). That runs at the end-of-step sync, which also sets `a.Moving = false`.
  - `ApplyTransform` and `BeginMove` never change the order.
  - So for the whole move clip, a creature walking north (or diagonally north) from row y+1 into tall grass at row y keeps the order `502+y`. The row-y leaves (`501+y`, z −2) are drawn under it.
  - At the sync the creature drops to `501+y`, and the leaves cover its feet all at once.
  - Before R-9, the leaves at 600 covered the creature gradually.
  - South and same-row moves are correct.

## Warnings (non-blocking; recommend a small follow-up task or 077)

### W2-1 [low–medium] Leaves pop over the feet at the end of a north move into tall grass
- **Where:**
  - `Scripts/Gameplay/BoardView.Terrain.cs:604–612` (`LeafOrder`, `LeafZ`);
  - `Scripts/Gameplay/BoardView.cs:635` (the creature order is set only in the sync);
  - `ApplyTransform` (≈l.400), which does not touch the order.
- **Problem:** see X-1. The creature's order follows its resting row, not the row its picture's feet are in during the clip.
- **Impact:** the hero walks north into grass often. For the length of the move clip its feet show over the leaves, then the bottom 8 ap are covered at once. This is a visible snap in a feel-focused WP that round 1 introduced. No AC is broken: P-37 AC-01 and P-49 AC-0x check creatures at rest. The same rest-row rule already applies to creature-vs-creature overlap in a move, so this is consistent with P-49, but it is now visible on leaves.
- **Fix:**
  - In `ApplyTransform`, for a moving non-boss actor, set `Renderer.sortingOrder = Creature + 1 + clamp(row of the picture's ground point a.Pos − 0.5 cell)`. Copy the same order to the overlays that mirror it (Effects/Moments/Status). Assign only when the value changes (R-6 rule).
  - Or, at `BeginMove`, switch to `min(source row, destination row)` order when the destination row is smaller.
- **Test:** PlayMode. A creature walks north into a visible tall-grass cell. In the last frames of the clip, before the sync, `ComposeRegion(..., BoardLayers.Effect)` shows the leaf colour where opaque leaf texels overlap the creature's rows 0–4. It must fail without the fix.

### W2-2 [low] The black water frame is a fixed 3 cells wide
- **Where:** `BoardView.Layers.cs` `WaterFrameCells = 3`.
- **Problem:** this is correct for the current 32 ap sheet (overhang ≤ 2 cells). If 069 or a later task enlarges `WaterSheetAp`, the frame must grow with it.
- **Fix:** derive it as `WaterSheetAp / CellPixels + 1`, or add an assert next to the constant. Optional.

## Still open (Orchestrator, already tracked)

- **E-1:** P-48 wording → "알파 합성 빛" in the next design sync (DECISIONS cdc3d1d).
- **E-2:** P-40 AC-01 → follow-up 079 after 069.
- **E-3:** §1.4 step 7 wording (per-row front cover) → next design sync.

## Round 1 history (summary)

- **Round 1, `4a0b58f`/`d4c6f0e` → CHANGES_REQUESTED.** Required R-1..R-9:
  - R-1: marker unlifted.
  - R-2: water outside the map.
  - R-3: 3×3 repaint missing the top two rows up.
  - R-4: fire halo after release.
  - R-5: thrown item gave no ripple.
  - R-6: per-frame allocations.
  - R-7: AC tests reading impl constants.
  - R-8: P46_AC04 not observing the drawn leaves.
  - R-9: row-above leaves covering head and HP bar.
- **Warnings W-1..W-6:** hidden-board fog NRE, stale boss comment, unnamed wall_deco indices, remembered-not-dimmed test, drawn halo size, IC-21l with a change.
- **Escalations E-1..E-4:** additive halo, P-40 AC-01 owner, §1.4 step 7 ruling, fog map-shape leak.
- **Accepted in round 1 (unchanged):**
  - removal of ShowNumber/FloorVariants/FloorVariantCount/RememberedPercent;
  - data ACs left to 069 and MediaValidator;
  - the P-47 AC-02 setup;
  - the adjusted Board tests;
  - the `ComposeRegion(RectInt, int)` overload.

## 계약 갱신 필요 (for the architect's next contract sync)

- **IC-20a `Autotile` additions:**
  - constants `North`/`East`/`South`/`West`, `DecorationPercent`, `WallDecorationPercent`, `FloorDecorations`, `WallDecorations`, and (round 2) `MossDripDecoration`/`KilnVentDecoration`;
  - functions `FloorDecoration`, `Alt`, `GrassVariant`, `WallDecoration`, `HasBakedEdge`, `WithoutBakedEdges` (image processing, beyond "piece choice only");
  - note that `FloorVariant` = `Mix(hash) % 100` (murmur fmix).
- **IC-21g/IC-21n `BoardView` additions:**
  - textures and counters: `FrontTexture`, `ShoreTexture`, `FogTexture`, `FogDotsWritten`;
  - water: `WaterOffsetAp`, `WaterShown`, `RippleCount`, `Ripple(Pos, bool)`, and (round 2) `WaterFrameCells`;
  - fog and map: `FogColourAt`, `OnMapRevealed()`;
  - light and halos: `SetLightBand(LightBand)`, `LightBandShown`, `HaloRadiusCells`, `HaloAlpha`, `HaloColour`, `EdgeDarkAlpha`, `EdgeDarkAt`, `HaloShownFor`, `SpringHaloAt`;
  - ambience, shadows and lift: `AmbientSourceCount`, `ShadowCentre`, `CreatureShadowCount`, `LiftOf`;
  - grass and composition: `FrontLeafVariant`, `ComposeRegion(RectInt, int)`;
  - constants: `GridAlpha`, `ShadowCornerAlpha`, `Fog*`, `FogDotAp`, `FogMapColour`, `FaceTopAp`, `EaveAp`, `LintelAp`, `FaceFrontPercent`, `FaceEdgePercent`, `TopPercent`, `WaterSheetAp`, `WaterFlowXAp`/`YAp`, `RippleSeconds`, `RippleAlpha`, `RippleFromAp`, `RippleToAp`, `RippleDrops`, `LiftAp`, `FloatLiftAp`, `FloatBobAp`, `FloatBobSeconds`, `ShadowCentreAp`, `CreatureShadowAlpha`, `FloatShadowAlpha`, `FloatingSpecies`, `SporeEvery`…`AmbientFadeSeconds`, `LightChangeSeconds`, `FlickerEvery`, `EdgeStart`, `SmallHaloCells`, `FireHaloAlpha`, `SpringHaloAlpha`, `GlowingPhase2Boss`;
  - `FrontLeafRows` is now 8.
- **IC-21g new EventPlayer → BoardView calls:** `OnMapRevealed` on MapRevealed, and `SetLightBand` on LightChanged.
- **IC-18/IC-21g `FloorVariant(Pos)` semantics:** it now returns the P-46 0..3 value for floor cells and 0 for non-floor cells. Previously it was the DS-31 Below(2).
- **IC-21g creature band:**
  - The boss is drawn at `BoardLayers.Item − 5`, with its shadow at `Item − 6` (behind items, per §1.4/P-49). This replaces "보스는 띠 앞쪽". Overlays copy that order.
  - (Round 2, E-3) The tall-grass front leaves of row y are drawn at `Creature + 1 + y` with z −2, not in the Front band. Eaves and lintels stay at `Front`. HP bars stay at `Front − 3..−1`.
- **IC-21g `SpriteCenter` wording:** "들어올림 제외" means the hop, cast lift and P-49 lift for the camera. `TargetMarkerCenter` = `SpriteCenter` + the P-49 lift (R-1).
- **P-42/P-43 (E-4):** an unknown cell below a wall counts as a wall for face/top pieces and the face fog rule, until it is known.
- **DS-33:** `wall_deco_0` = moss glowing mushroom cluster / kiln vent; `wall_deco_1` = moss dripping root / kiln iron ring (W-3, now `Autotile` constants).
- **BoardPoses scenes** `floor3` and `floor7` (IC-21j list).
