# Review SPIRITDEPTHS-066 — WP5 board visual overhaul (P-39..P-49)

**RESULT: CHANGES_REQUESTED**

- Base `bc94d3b`, reviewed commits `4a0b58f` and `d4c6f0e` (branch `worktree-agent-ae070cc2f273dcb43`).
- `check_scope.py SpiritDepths SPIRITDEPTHS-066` → OK.
- `verify_core.sh SpiritDepths` → PASS (3592/3592).
- `check_meta.py Games/SpiritDepths/Unity` → OK.
- `git merge-tree` against `claude/blissful-albattani-jbtdzm` (065/078: fx.json only) → no conflict. Unity CI must run on the merged commit.
- PlayMode was not run here: there is no Unity, and the developer's stand-in harness is not in the repo. The PlayMode claims are judged from code reading only.

The overall structure is sound: the layer stack, the 3×3 repaint, fog dots that match IC-21g, and pieces chosen through Core `Autotile`. Fixed-step tests end with `AssertRulesUnchanged`, and art-dependent tests use `ShippedArt.ClipLess`/`Flat`, which removes every DS-33 set, so 069 art cannot break them. Assert APIs are on the W-03 list (AreNotSame already passes CI elsewhere). There are no `?.`/`??` on UnityEngine objects and no UnityEngine name clashes.

Two high-severity visible defects remain, plus several medium behaviour and test gaps.

## Required fixes (developer, all in scope)

### R-1 [high] The attack-target marker ignores the P-49 lift
- **Where:** `Scripts/Gameplay/BoardView.cs:484` (`SetTargetMarker`: `Vector2 c = a.Pos;`).
- **Problem:** every picture is now drawn `PictureLift` higher: 3 ap, or 5–6 ap for floating species (`ApplyTransform`, BoardView.cs:405). The brackets are still centred on the unlifted `a.Pos`. For a 16 ap creature with g = 1, the top brackets sit 2 ap inside the picture and the bottom brackets 4 ap below it. For stormjelly or foxfire the offset is 5–6 ap.
- **Impact:** breaks P-57 ("그림 경계에서 바깥으로 g ap", "매 프레임 대상 **그림**의 위치를 따른다") and P-57 AC-04. `InputRuleRuntimeTests` (≈l.237) compares the marker with `SpriteCenter`, which excludes the lift, so the test misses it.
- **Fix:**
  - Set `c = (Vector2)a.Pos + new Vector2(0f, a.LiftNow)` and store that in `TargetMarkerCenter`.
  - Add or adjust a Board test: the bracket square is 1–2 ap outside the drawn picture rectangle (`CreaturePosition` and the sprite height), for a standing creature and for a floating one. Keep `SpriteCenter` unlifted (the camera contract).
  - Optional: move the creature-anchored bursts in `BoardView.Moments.cs` (≈413/432/496/568) and the EventPlayer `SpriteCenter` bursts to the lifted centre as well.

### R-2 [high] Flowing water is drawn outside the map
- **Where:** `BoardView.Layers.cs` `PrepareWater` (≈l.304: texture `(W*16+32)×(H*16+32)`) and `PlaceWater` (≈l.349: position `((mx−32)/16, (32−my)/16)`).
- **Problem:** the water sprite overhangs the map by up to 2 cells on the left and top (and on the right and bottom, depending on phase). Only the map rectangle is covered by the base terrain, and the fog sprite covers only [−0.5, W+0.5]. The camera does not clamp (P-07), so on every floor with water a band of moving water about 1.5 cells wide is visible around the board.
- **Impact:** breaks P-42 ("지도 밖은 모름(검정)과 같아 이어진다"), P-44 (water is seen only through water cells) and P-07 ("지도 밖은 검게").
- **Fix:** keep the water inside the map. Either clip it (for example an opaque black frame 2 cells wide at `BoardLayers.Water + 1`, or a black margin around the base texture), or size the texture to the map and scroll it by sprite rect or UV.
- **Test:** on the `Pond` map, `ComposeRegion(new RectInt(-16, 16, 1, 1), BoardLayers.Fog)` (1 cell left of and above the map) is opaque black at t = 0 and after 0.5 s. Do the same for a point 1 cell right of and below the map.

### R-3 [medium] The 3×3 repaint misses the top piece two rows above a wall-status change
- **Where:** `BoardView.Layers.cs` `MarkAround` (≈l.417) together with the top mask in `BasePixels` (≈l.510: `IsTop(South(p))` reads `(x, y+1)` and `(x, y+2)`).
- **Problem:** when a cell changes between wall and non-wall (revealing a secret door: `SecretDoor` → `Door`), the top piece at `(x, y−2)` gets a different S bit but is not repainted. Every other neighbour term stays inside the 3×3 (checked).
- **Impact:** `TilePieceAt` reports a stale piece and the drawn picture is wrong once 069 ships `top_<mask>` art. This breaks P-43 AC-01's invariant during play.
- **Fix:** when the wall status of a cell's old or new tile differs, also mark `(x, y−2)`. Trample and other changes stay at 9 cells, so P-39 AC-01 is unaffected.
- **Test:** reveal a secret door in a known vertical wall (both sides known), then `TilePieceAt((x, y−2))` equals the mask piece.

### R-4 [medium] A fire creature's halo stays after it leaves the board mid-step
- **Where:** `BoardView.Ambience.cs` `TickHalo` (≈l.451): `if (!_actors.TryGetValue(...)) continue;` runs before `enabled = ...`. `Release` (BoardView.cs:700) does not touch `_fireHalos`.
- **Impact:** after `EndFaint`, `FadeOut`, `EndTeleportOut` or `HideCreature`, a 1.5-cell #FFB070 glow stays at the last position until the end-of-step sync. `HaloShownFor(id)` also stays true for a creature that is no longer shown. A teleport out of sight leaves a glow on the empty cell.
- **Fix:** in `TickHalo` set `kv.Value.enabled = false` when the actor is missing, or disable the halo in `Release`/`HideShadow`.
- **Test:** a visible foxfire faints → `HaloShownFor(id)` is false on the frame after `EndFaint`.

### R-5 [medium] A thrown item that lands in water makes no ripple
- **Where:** `BoardView.Moments.cs` `EndFlight`, Throw branch (≈l.248–252).
- **Problem:** `EventPlayer.Moments.cs:203` routes only non-`Thrown` `ItemPlaced` events to `BeginDrop`, which is where 066 added `Ripple(cell, true)`. Thrown items land through `EndFlight`, which only bursts puffs. Water is a legal landing cell.
- **Impact:** P-44 ("아이템이 물 칸에 떨어질 때 … 고리 + 방울 3개") is not met for thrown items.
- **Fix:** call `Ripple(CellOf(land), true)` in the Throw branch. `Ripple` already checks for visible water.
- **Test:** throw onto a visible water cell → `RippleCount == 1` and 3 `ripple_drop` particles.

### R-6 [medium] Per-frame allocations in the new code (CODING_CONVENTION §3: "프레임마다 할당하지 않는다 … 문자열은 바뀔 때만")
- **Where:**
  - `BoardView.Ambience.cs` `PlaceShadow` → `Ellipse` (≈l.214, 229): a new `uint[w*h]`, a sqrt loop and two string concatenations (`"shadow_"+w+"x"+h`, then `"pixels:"+name` in `SpriteBank.FromPixels`) before the cache hit. This runs for every actor every frame through `ApplyTransform`.
  - `Floats` (≈l.179): `foreach` over an `IReadOnlyList<string>` boxes an enumerator. It runs twice per actor per frame.
  - `BoardView.Layers.cs` ripple update → `RingSprite` (≈l.988, 997): an array and strings every frame for every live ripple.
- **Impact:** steady GC churn proportional to the number of creatures. The IC-21l test cannot catch it, because it checks only the texture count.
- **Fix:**
  - Build the three shadow ellipses once (lazy fields per SpriteBank), and assign the sprite and order only when the boss or floating state changes.
  - Cache "floats" on the actor when `SpeciesId` is set, or use an indexed `for` loop.
  - Cache ring sprites in a `Sprite[RippleToAp + 1]` and assign only when the diameter changes.

### R-7 [medium] Several AC tests read the implementation's own constants instead of the spec values
- **Where:**
  - `BoardLayerTests.cs`:
    - P44_AC01, l.681–685: `WaterFlowXAp`/`YAp`.
    - P40_AC03, l.226/228: `1 − GridAlpha`.
    - P41_AC03, l.281–282: `ShadowCornerAlpha`.
    - P42_AC01/03/04 and the helper (l.319–328, 372, 392–393, 410, 432, 652–659): `FogRemembered`, `FogUnknown`, `FogMapOnly`, `FogMapColour`.
  - `AmbienceTests.cs` l.334–351: `LiftAp`, `FloatLiftAp`, `FloatBobAp`, `CreatureShadowAlpha`, `FloatShadowAlpha`.
- **Impact:** changing a spec value in the code (for example `WaterFlowXAp = -3`, `GridAlpha = 0.3`, `FogRemembered = 0.5`) leaves every test green. These ACs are not guarded ("a test that fails without it"). P41_AC01/02 and P48_AC01/02 already use literals correctly.
- **Fix:** use the spec literals: −4/+2 ap; 0.85; 0.55/1.0/0.60/#1A2A55; 0.75 (corner); 3, 5, 6 ap; 0.45/0.30.

### R-8 [medium] P46_AC04 never observes the drawn front leaves
- **Where:** `BoardLayerTests.cs:840` (`P46_AC04_GrassVariantsAndTheirLeaves`) asserts `rig.Board.FrontLeafVariant(p)`. That is a public helper that recomputes `Autotile.GrassVariant(CellHash)`.
- **Problem:** with ClipLess art, `grass_front_*` and `grass_tall_1` are removed, so both variants draw the same fallback. Putting the old 064 XOR hash back into `LeafSprite` would keep the test green.
- **Fix:** inject art with distinct `tile_moss_grass_front_0`/`_1` (and `grass_tall_1`) through the `ClipLess` edit callback. Then compare each FrontLeaves renderer's sprite, or the composed bottom 8 ap, with the picture of the cell's base variant. Alternatively, record the variant `LeafSprite` actually used and assert that.

### R-9 [medium] The lifted head and HP bar are hidden by the front leaves of the row above
- **Where:** the P-49 lift (BoardView.cs:405), FrontLeaves at a single order `BoardLayers.Front` = 600 (Terrain.cs ≈574), and creatures at 501–599.
- **Problem:** with the 3 ap lift, the top 3 rows of a creature at `(x, y)` lie inside `(x, y−1)`. If `(x, y−1)` is tall grass, its leaves (the bottom 8 ap of that cell; the fallback is opaque) are drawn over the head of the creature standing in front of it. The P-14 HP bar (orders 597–599, 4–6 ap into the upper cell) is hidden completely. The bar part was already partly true before 066 (with 5 rows); the head part is new in 066.
- **Impact:** breaks P-37 AC-01 ("이웃 바닥 칸의 생물은 가리지 않는다") and the intent of P-49. Tall grass is common on moss floors.
- **Fix:** the cover of row y should hide only row-y creatures. For example, put the leaves (and eaves and lintels) of row y in the creature band just in front of row y's creatures: the same order `Creature + 1 + y` with a nearer z, or interleaved orders. HP bars and status pips could also go above the cover.
- **Ruling needed:** this changes how P-39 AC-02 reads §1.4 step 7 ("앞 덮개" as one band), so the Orchestrator should get a quick game-designer/architect ruling first (see E-3). Then add a test: a creature directly south of tall grass shows its head rows and HP bar in `ComposeRegion(..., BoardLayers.Effect)`.

## Warnings (low; fix in the same round if cheap)

- **W-1: NRE when the board is hidden during a fog change.** `BoardView.Layers.cs` `TickFog` (≈l.945) together with `HideAll` (BoardView.cs ≈825). `HideAll` sets `_floor = null` but leaves `_fogMoving`. `TickFog` then calls `_floor.Grid.PosOf` and throws every frame, which skips the rest of frame step 6, until a new floor is prepared. This happens when `SyncFromWorld(null)` runs within 0.15 s of a fog change. It is latent, because the UI paths fade first. Fix: clear `_fogMoving` in `HideLayers` and add `|| _floor == null` to the early return.
- **W-2: stale boss comment.** The `BoardLayers.cs:5` doc comment still says bosses are "at the front of the [creature] band". 066 draws bosses at `Item − 5` (295) and their shadow at 294. The behaviour is correct per §1.4/P-49 and P-49 AC-03; update the comment, and the contract (see the contract section).
- **W-3: unnamed wall-decoration indices.** `BoardView.Ambience.cs:292` hard-codes moss `wall_deco_1` = drip root and kiln `wall_deco_0` = vent. DS-33 does not say what the indices mean, so 069 could swap them. Name the constants in `Autotile` (for example `DripDecoration = 1`, `VentDecoration = 0`) and report them for DS-33.
- **W-4: no guard for "remembered items and leaves are not dimmed".** Nothing tests it (P-36/P-42, part of this task). Add a test: an item, and a tall-grass leaf, on a cell going from visible to remembered keeps renderer colour white, and its composed pixel through `BoardLayers.Effect` equals the visible-state pixel.
- **W-5: halo size test does not look at the drawn halo.** P48_AC01 reads only `HaloRadiusCells`. Also assert the HeroHalo renderer's `bounds.extents.x ≈ HaloRadiusCells` (±0.05).
- **W-6: IC-21l ④ is tested only with no change.** Add a case: n cells change state and `FogDotsWritten` grows by 4 × n per transition frame, never 4 × W × H.

## Orchestrator decisions / escalations (not the developer's to fix alone)

- **E-1 (medium, flagged item 1): additive halo.** P-48 says "더하는 빛". The halos use the default alpha-blended sprite material, which pulls the pixel toward the halo colour. At the centre over #808080 under Normal light this gives r = 151 instead of 174, and it darkens pixels brighter than the halo colour. There is no DECISIONS entry. Either:
  - (a) open an architect task for an additive sprite material: the shader must be in the build (ProjectSettings/Always Included, which is architect-owned), and `ComposeRegion` must learn additive blending; or
  - (b) have the game-designer amend P-48 to alpha-blended light and record it in DECISIONS.

  It must be settled before 066 is COMPLETED.
- **E-2 (medium, flagged item 3): P-40 AC-01 has no owner.** P-40 AC-01 [Core] (no walkable tile in tiles.json has a baked darkest right column or bottom row) has no test. 069's scope is only `tiles.json` and `Art/README.md`. Either add the check to MediaValidator (a 076-style task) or plan a test task after 069 that runs `Autotile.HasBakedEdge` over every walkable DS-31/DS-33 tile and frame. The other deferred data ACs are covered:
  - P-43 AC-04 is covered by the IC-20b set rule once 069 completes the sets.
  - P-44 AC-04 and P-45 AC-01 are covered by IC-20b rule 3 (region isomorphism, already in MediaValidator).
- **E-3: ruling on §1.4 step 7** for R-9 (front cover per row, and HP bars above the cover or the fog).
- **E-4 (low): fog leaks map shape.** Wall pieces and the P-42 face rule read the real tile of an unknown cell below. A known wall row then shows black faces exactly above unexplored floor and dark tops above unexplored walls, which leaks map shape (§1.6). The code follows the literal P-42/P-43 wording. Suggested rule: treat an unknown cell below as a wall until it is known.

## Developer-flagged items: verdicts

1. **Alpha-blended halo:** not acceptable without a decision; see E-1.
2. **Removal of `ShowNumber`, `FloorVariants`, `FloorVariantCount`, `RememberedPercent` (and `DimItem`):** allowed. IC-21a and the INTERFACE_CONTRACTS table at ≈l.3805 say "066이 걷음", and grep finds no remaining callers.
3. **Data ACs left to 069:** acceptable for P-43 AC-04, P-44 AC-04 and P-45 AC-01 (MediaValidator covers them). P-40 AC-01 is unowned (E-2).
4. **P-47 AC-02 setup (water + tall grass, ≥100 sources, cap reached):** accepted. Tall grass blocks sight, and the cap property is what the test asserts.
5. **Adjusted Board tests (lift, `ComposeRegion(..., BoardLayers.Fog)`):** not weakened. The lift is added explicitly, and the Fog cut only excludes the halo, vignette and cursor above the fog. `FrontLeafRows` 5 → 8 matches 064 W-7, with a premise assert.
6. **Out-of-scope test failures fixed by code guards:** the diff touches no out-of-scope file. Teardown is fine:
   - `ReleaseAmbience` destroys the vignette that is parented to the camera, and the guards use Unity's `!= null`.
   - Layer textures are released in `Destroy`.
   - Shadows belong to pooled actors.
7. **Frame budget:** IC-21l allows a structural check only (time is logged), so this is OK. The structural test misses per-frame allocations (R-6).
8. **`ComposeRegion(RectInt, int throughOrder)`:** a fine add-only overload. The z tie-break and bilinear sampling match what the camera draws. List it for the contract.

Pre-review findings dropped or merged:
- contract-02 and correctness-4 → E-1.
- contract-07 and tests-unity-4 → R-8.
- contract-10, correctness-6 and tests-unity-3 → R-6.
- contract-11 and tests-unity-5 → W-6.
- contract-03 → W-2: the behaviour follows the spec, only the comment and contract are stale.
- contract-12: the `Mix(hash) % 100` claim is dropped. IC-20a's "0..99 →" describes the distribution and does not require `hash % 100`. Kept only as a contract-listing item.

## 계약 갱신 필요 (for the architect's next contract sync)

- **IC-20a `Autotile` additions:**
  - constants `North`/`East`/`South`/`West`, `DecorationPercent`, `WallDecorationPercent`, `FloorDecorations`, `WallDecorations`;
  - functions `FloorDecoration`, `Alt`, `GrassVariant`, `WallDecoration`, `HasBakedEdge`, `WithoutBakedEdges` (image processing, beyond "piece choice only");
  - note that `FloorVariant` = `Mix(hash) % 100` (murmur fmix).
- **IC-21g/IC-21n `BoardView` additions:**
  - textures and counters: `FrontTexture`, `ShoreTexture`, `FogTexture`, `FogDotsWritten`;
  - water: `WaterOffsetAp`, `WaterShown`, `RippleCount`, `Ripple(Pos, bool)`;
  - fog and map: `FogColourAt`, `OnMapRevealed()`;
  - light and halos: `SetLightBand(LightBand)`, `LightBandShown`, `HaloRadiusCells`, `HaloAlpha`, `HaloColour`, `EdgeDarkAlpha`, `EdgeDarkAt`, `HaloShownFor`, `SpringHaloAt`;
  - ambience, shadows and lift: `AmbientSourceCount`, `ShadowCentre`, `CreatureShadowCount`, `LiftOf`;
  - grass and composition: `FrontLeafVariant`, `ComposeRegion(RectInt, int)`;
  - constants: `GridAlpha`, `ShadowCornerAlpha`, `Fog*`, `FogDotAp`, `FogMapColour`, `FaceTopAp`, `EaveAp`, `LintelAp`, `FaceFrontPercent`, `FaceEdgePercent`, `TopPercent`, `WaterSheetAp`, `WaterFlowXAp`/`YAp`, `RippleSeconds`, `RippleAlpha`, `RippleFromAp`, `RippleToAp`, `RippleDrops`, `LiftAp`, `FloatLiftAp`, `FloatBobAp`, `FloatBobSeconds`, `ShadowCentreAp`, `CreatureShadowAlpha`, `FloatShadowAlpha`, `FloatingSpecies`, `SporeEvery`…`AmbientFadeSeconds`, `LightChangeSeconds`, `FlickerEvery`, `EdgeStart`, `SmallHaloCells`, `FireHaloAlpha`, `SpringHaloAlpha`, `GlowingPhase2Boss`;
  - `FrontLeafRows` is now 8.
- **IC-21g new EventPlayer → BoardView calls:** `OnMapRevealed` on MapRevealed, and `SetLightBand` on LightChanged.
- **IC-18/IC-21g `FloorVariant(Pos)` semantics:** it now returns the P-46 0..3 value for floor cells and 0 for non-floor cells. Previously it was the DS-31 Below(2).
- **IC-21g creature band:** the boss is drawn at `BoardLayers.Item − 5`, with its shadow at `Item − 6` (behind items, per §1.4/P-49). This replaces "보스는 띠 앞쪽". Overlays copy that order.
- **IC-21g `SpriteCenter` wording:** "들어올림 제외" means the hop, cast lift and P-49 lift for the camera. The attack-target marker follows the lifted picture (R-1).
- **DS-33:** `wall_deco_0` = moss glowing mushroom cluster / kiln vent; `wall_deco_1` = moss dripping root / kiln iron ring (W-3).
- **BoardPoses scenes** `floor3` and `floor7` (IC-21j list).
