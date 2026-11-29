# Review ORIGAMI-028: whole night workshop (closed room, fireplace, 6 lights, reflection probe, CC0 props)

**Result: CHANGES_REQUESTED** (status → FIX_REQUIRED)

The code is clean and in scope. Unity CI is green: compile, EditMode, PlayMode and the Windows build all pass. The desk corner
still matches the approved look. But **acceptance criterion 4 is not met**: 4 of the 6 player shots (door, walk_start, counter, bed)
fail the strict screenshot check because their mean brightness is under 0.06. The fix is mostly light tuning (values below), plus making
the screenshot flicker deterministic.

Reviewed: commits ce7ddcd, fd1dacf, 3ecbe1f (plus the status commit 6717c5a), diffed against base d513a1a. Branch `claude/serene-fermat-4bwjlo`.

## CI evidence (head 3ecbe1f)

- `unity` run **46243426515** (push, headSha 3ecbe1f691ea…): detect ✓, `unity (Origami)` ✓, `screenshots (Origami)` ✓ (job success; the strict check fails when I run it locally, see below).
- EditMode: 798 total, 798 passed, 0 failed.
- PlayMode: 336 total, 333 passed, 0 failed, 3 inconclusive. All 3 are the known ones: `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`,
  `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` and `AudioSetTests.LoopsAreSeamless`.
- New/changed suites all pass: WorkshopRoomTests 9/9, FoldTablePaperMaterialTests 3/3, WorkshopNightTests 11/11, WorkshopArtTests 8/8,
  WorkshopAssetsTests 47/47, AssetPipelineTests 3/3. The first-person suites (WorkshopMovementTests, WorkshopModeTests, WorkshopCursorTests) have no failures.
- Logs: `error CS` / `warning CS` = 0 in editmode/playmode/combine logs. `player.log` (48 lines) has no exception, no missing shader
  and no template warning.
- `NoLegacyArt_OnlyNightSetKeysAreLoaded` output: `loaded: Props/Desk, Props/Stool, Props/Bookshelf, Props/Counter, Props/Bed,
  Props/OilLamp, PropsSmall/BrassJug, PropsSmall/PocketWatch, PropsSmall/Scissors, PropsSmall/Spectacles, Props/Lantern, Props/Crate, Props/Crate`.
  No Kenney or Crafter key is loaded.
- Artifacts are in the scratchpad `ci13/` folder (Origami-test-results, Origami-screenshots/{player,editor}, contact_sheet.png, Origami-editor-shots).

Local:
- `bash studio/scripts/verify_core.sh Origami`: PASS (735/735).
- `python3 studio/scripts/check_meta.py Games/Origami/Unity`: OK.
- `python3 -m pytest studio/tests -q`: 62 passed.
- `python3 studio/scripts/check_scope.py Origami ORIGAMI-028`: OK. The scope was widened to the Gameplay README and the single
  `_workshop.Tick(dt)` line in OrigamiApp.cs. The diff of OrigamiApp.cs is exactly that one line.
- Core diff (`Assets/Game/Core`, `Core*`): empty, so the Core boxes are unchanged.

## Shot metrics: `check_shots.py --strict` on player/ → exit 1

| shot | mean | vignette | paper | magenta | strict | 025 QA (approved) |
|---|---|---|---|---|---|---|
| door | **0.037** | 0.20 | - | 0.0 % | **FAIL** mean < 0.06 | 0.041 |
| walk_start | **0.049** | 0.30 | - | 0.0 % | **FAIL** | - |
| desk | 0.079 | 0.17 | - | 0.0 % | ok (≈ 0.08 ✓) | 0.084 |
| seated | 0.231 | 0.09 | **0.771** | 0.0 % | ok (paper ≥ 0.6 ✓) | 0.201 / 0.725 |
| counter | **0.046** | 0.35 | - | 0.0 % | **FAIL** | 0.059 |
| bed | **0.038** | 0.78 | - | 0.0 % | **FAIL** (vignette 0.78 just under 0.8) | 0.023 |
| desk_nopost | 0.158 | 0.54 | - | 0.0 % | ok (post visible: vignette 0.17/0.54) | |
| desk_deferred / seated_deferred | 0.081 / 0.231 | | 0.772 | | ok (= forward) | |

The `_rt` variants give the same verdicts: door_rt 0.033, walk_start_rt 0.049, counter_rt 0.045 and bed_rt 0.030 fail.

I also measured each shot with PIL: share of pixels with L < 20/255, and share with L > 200/255. The ForgeTax reference is 36–72 % dark.
- door: 86 % dark, 0.16 % bright
- bed: 86 % dark
- walk_start: 77 % dark
- counter: 76 % dark
- desk: 65 % dark (inside the reference)
- seated: 14 % dark, 4.5 % bright (the paper)

So the room shots are darker than the reference, not only than our threshold.

## Look assessment (I opened door, walk_start, desk, seated, counter, bed and the contact sheet)

**Desk (0.079): keeps the approved look.** It has the same warm near-black frame, the same bloomed lamp flame, readable brick and the
dark floor and under-desk area. The brass lamp body and the jug now show highlights from the room probe instead of black, so the 025
W-1 problem is fixed. Watch, scissors and spectacles sit on the back edge. None float, none are oversized, and they do not clutter
the desk. The side of the CC0 bookshelf at the left edge reads as a dark ladder, which is acceptable.

**Seated (0.231, paper 0.771): ok.** The paper is the clear hero, with fibre texture and the normal map visible (the FoldTable-owned
Paper template material works). The frame is 15 % brighter than in the approved 025 QA (0.201). It is still inside 0.08–0.35, but
the room probe now adds reflections to the glossy red-orange desk. Optional: `NightLights.ProbeIntensity` 1.0 → 0.8 (W-3).

**Whole room (door, walk_start): right mood, too dark, reads as a closed room.**
- The closed room works. The ceiling and dark beams frame the top of door and walk_start, and the south wall is full height.
  There are no leaks or holes, and no sky shows anywhere except through the window.
- The window works well: night-blue gradient sky, stars, a moon disc with soft bloom, a cross mullion and a real hole in the wall.
- The moon shaft and floor pool are faint (pool L ≈ 0.068). In door, though, the pool is the most noticeable thing in the lower half,
  and it reads a little like a stage spotlight. In bed, the camera is only 0.4 m from the shaft's plane (x = −1.8), so the shaft turns
  into a wide diagonal band across the right half of the frame. This is the ugliest element in the set (W-2).
- **The fireplace is not visible in any shot.** Every pose looks north, east or at the bed, and the firebox is on the west wall
  behind them. Its glow shows only as an orange wash on the plaster near the north-west corner in door. Criterion 1 (fireplace,
  flickering flame cards) is therefore only verified by tests, not visually (W-1).
- Furniture fit and scale look right. The stool and desk are in proportion, the chest-of-drawers counter is grounded, the lantern
  hangs from a rod to the ceiling, and the crate sits on top of the bookshelf. I saw no floating or clipping prop.
- The bookshelf books are almost invisible. They are black in door, because the shelf is lit only by the far lamp glow.
- Texture: the plaster shows a visibly repeating row of small dark blotches at about y 1.8 (2 m tile) along the east and north walls
  in walk_start and door. This is minor (N-1). I saw no stretching on walls, beams or the door frame (world-UV boxes are correct).
- N-1 (orange cast on DarkWood/PineDoor): ceiling and beams read dark brown to near black with only a faint warm sheen on the beam
  undersides, so no orange cast. The **PineDoor is not in any shot** (the door pose looks away from the door), so it cannot be judged.
- **Bed (0.038): the weakest shot.** The day bed reads as a black sofa, with the quilt at L ≈ 0.027. The candle shelf and flame
  are nice and are no longer hidden by the backrest (the candle-raise decision works), but the candle lights only the wall corner.
- **Counter (0.046):** the drawer fronts face away from the lantern's direct light. The lantern hangs at z −2.3, only 0.1 m in front
  of the drawer fronts and 1 m above the top, so they get grazing light only. The top and chalkboard read fine, but the lower half is black.

## Code review (checklist)

1. **Spec / AC:**
   - Criteria 1 (room, fireplace, 6 lights, ≤ 2 shadowed, probe once), 2 (no Kenney/Crafter keys; ArtKeys and tests moved),
     3 (paper material in FoldTable, renderer-name coupling removed; contact-shadow card) and 6 (OldPlasterTile 2.0, bed/rug
     `_Color`, code-built candle with BrassJug maps + wax #E9E2D0, watch/scissors/spectacles placed) are implemented and tested.
   - Criterion 5 (CI) passes.
   - **Criterion 4 fails (F-1).**
2. **Architecture:**
   - No `UnityEngine` in Core, and Core is unchanged.
   - Lights stay in a data table (`NightLights.Lights`): 6 lights, 2 shadowed, both local at the desk; the fireplace is unshadowed and the moon has no Light (DECISIONS 2026-11-29).
   - Globals are written only when they differ. Fog is off.
   - The probe is ViaScripting, has no time slicing and is rendered once (`ReflectionRenderCount`, tested).
   - No new `Shader.Find`: models use template clones (`Materials.Textured` / `PaperSheet`). The only `Shader.Find` calls are the
     existing `Lit`/`Unlit` fallbacks in Materials.cs.
   - No physics and no primitives (MeshFactory/RoomKit only).
3. **Boundaries:**
   - FoldTable owns and destroys its paper materials (`Track`).
   - WorkshopView no longer touches FoldTable renderers.
   - `RoomKit` owns all generated meshes, materials and textures and disposes them in `OnDestroy`. `CombinedBoxes` destroys its temp meshes.
4. **Null / invalid input:**
   - `Tick` clamps NaN, negative and infinite dt.
   - `Flicker.Sample` handles non-finite time and swapped bands.
   - Missing models fall back to code meshes, and missing maps are skipped.
5. **Performance:**
   - Books are one combined mesh per material (4 draws). The probe renders once at 128 px.
   - The flicker writes 2 light intensities and 4 transforms per frame, which is negligible.
6. **Duplication:** WorkshopView's `Next` xorshift duplicates `Flicker.Next`. It is a trivial private helper (N-2).
7. **Regressions:**
   - The first-person, mode and cursor suites pass.
   - AssetPipelineTests lost 4 Crafter animation tests (skinned mesh, legacy clips, clip names, bone sampling). This is justified:
     the game has had no animated model since 027 (first person), ARCHITECTURE §14.2 / critique E1 require retargeting before the
     Crafter is deleted, and the remaining character test is rewritten for a night-set model. I accept this as not weakening the
     tests: the behaviour no longer exists.
   - `Tests/EditMode/ArtImport/ArtImportRulesTests.cs` (out of scope) still names `Art/Workshop/…` and `Art/Characters/…` paths, but only
     as strings fed to the path-rule function. These tests keep passing after ORIGAMI-032 deletes the files, so no blocker.
8. **Tests:** sufficient for the code. The visual criteria depend on CI shots (F-1, W-1).

## Findings

### F-1 (High, blocks criterion 4): door, walk_start, counter and bed fail the strict mean threshold
- **Where:** `Scripts/Systems/NightLights.cs` (FireIntensity, LanternIntensity, CandleIntensity) and `Scripts/Gameplay/WorkshopView.cs` (`BedTint`).
- **Problem:** the means are door 0.037, walk_start 0.049, counter 0.046 and bed 0.038; all must be ≥ 0.06. `check_shots.py --strict`
  exits 1. Dark-pixel shares are 76–86 %, against 36–72 % in the ForgeTax reference.
- **Impact:** criterion 4 is not met, and the room outside the desk reads as almost black.
- **Fix:** use only lights whose range does not reach the desk, so desk (0.079) and seated (0.231) stay as they are. Intensity is
  gamma here, so light ∝ intensity^2.2.
  1. `NightLights.FireIntensity` **1.8 → 2.4** (fire light ×1.9). Keep `FireRange` 6.0: the paper is 7 m from the fire.
     This fixes door and walk_start.
  2. `NightLights.LanternIntensity` **1.5 → 2.0** (×1.9). The lantern is 4.2 m from the paper centre, outside its 3.5 m range.
     This fixes counter and helps walk_start.
  3. `NightLights.CandleIntensity` **1.4 → 1.8** (×1.7), and `WorkshopView.BedTint` **(0.62, 0.55, 0.48) → (0.75, 0.67, 0.58)**,
     the ASSETS.md upper suggestion (×1.2). This fixes bed. Keep the bed vignette ≤ 0.8: it is 0.78 now, and a brighter bed centre lowers it.
  4. Aim for ≥ 0.07 so there is margin against flicker (F-2).
  5. If door or bed are still < 0.06 after one CI round, choose one of:
     - `FloorTint` (0.95, 0.78, 0.62) → (1.0, 0.86, 0.72). The floor is the largest black area. Re-check that desk stays ≈ 0.08.
     - `PostVolume.PostExposure` +0.25 EV **together with** `LampGlowIntensity` 2.0 → 1.85, so the desk stays ≈ 0.08.
     Do not raise the ambient (#0A0806): that lifts the desk and seated shots too.

### F-2 (Medium): shot brightness depends on frame timing because of the flicker
- **Where:** `OrigamiApp.ProcessFrame` → `WorkshopView.Tick(Time.deltaTime)`, and `Scripts/Systems/ShotTour.cs`.
- **Problem:** the flicker clock follows real `dt`. On WARP the frames take 300–700 ms (`meanFrameMs`), so at capture time the fire
  and candle can be anywhere in ±15 % / ±8 % of intensity. That is about ±35 % / ±18 % of the light (gamma).
- **Impact:** door, walk_start and bed metrics can change between CI runs with no code change, so a strict threshold can flip at random.
- **Fix:** let ShotTour put the flicker at a fixed time before each capture, so fire and candle are at base intensity in every shot.
  Two ways:
  - an internal `WorkshopView.SetFlickerTime(float t)` that sets `_flickerTime` and calls `ApplyFlicker`, with ShotTour picking a
    t where `Flicker.Sample` ≈ 0 for both seeds;
  - an internal flag that makes `Tick` ignore dt during the tour.
  Add a PlayMode test that two captures with different dt histories get the same light intensities.

### W-1 (Medium, verification gap): the fireplace and the door are in no screenshot
- **Where:** `Scripts/Systems/ShotPoses.cs`.
- **Problem:** no pose sees the west-wall fireplace (criterion 1's main new feature) or the PineDoor (026 N-1 tint).
- **Fix:** add a `fireplace` pose, e.g. eye at (−1.6, 1.55, −1.4) looking at (−4.0, 0.7, −1.4). Then either aim the door pose's
  return view at the door, or add `door_inside` from (−2.0, 1.55, −0.8) to (−3.0, 1.0, −3.0). Both must pass strict. With fire 2.4
  the fireplace shot will be bright; check that the flame cards are not clipped white. Bloom threshold is 1.5, and the cards are HDR up to 3.6.

### W-2 (Low, look): the moon shaft card turns into a wide band when seen edge-on near its plane
- **Where:** `WorkshopView.BuildWindow`, `MoonShaft` (one vertical quad at x = −1.8).
- **Problem:** the bed pose stands 0.4 m from the plane, and the shaft covers the right half of the frame as a flat diagonal band.
  In door, the floor pool is the brightest thing in the lower half.
- **Fix:** make the shaft two narrow crossed cards (0.6 × the current width each) or lower `MoonShaftAlpha` 0.06 → 0.035. Lower
  `MoonPoolAlpha` 0.08 → 0.05.

### W-3 (Low): seated is 15 % brighter than the approved 025 value
- **Where:** `NightLights.ProbeIntensity` 1.0.
- **Problem:** seated is 0.231 now and was 0.201 in 025 QA (the paper went 0.725 → 0.771). This comes from the probe reflection on
  the glossy desk. It is still in band, but the task asks for "≈ 0.20".
- **Fix (optional, if the orchestrator wants 025 exactly):** `ProbeIntensity` **0.8**. Brass stays reflective.

### N-1 (Low): plaster blotch repetition
- **Problem:** a row of identical dark marks repeats every 2 m at about y 1.8 on the long walls (walk_start, door).
- **Fix:** later, offset `mainTextureOffset` per wall (e.g. +0.37 u on the east wall, +0.61 u on the north wall). Not a blocker.

### N-2 (Low): duplicate xorshift helper
- **Problem:** `WorkshopView.Next` duplicates `Flicker.Next`.
- **Fix:** make one `internal static` in Systems and reuse it. Optional.

## Checks requested by the orchestrator

| check | result |
|---|---|
| Core boxes unchanged | yes (empty Core diff) |
| first-person tests | pass (0 failures in Workshop Movement/Mode/Cursor) |
| no Kenney/Crafter key loaded or in ArtKeys/tests | yes: loaded list above; ArtKeys `RemovedSetPrefixes` tested; only path-rule strings in out-of-scope EditMode ArtImport tests |
| ≤ 6 lights / ≤ 2 shadowed local | 6 / 2 (desk spot + lamp glow), tested |
| probe rendered once | yes (`ReflectionRenderCount` == 1, tested) |
| no Shader.Find for model shaders | yes |
| no fog | yes (`ApplyGlobalSettings`) |
| test counts | EditMode 798/798; PlayMode 333 + 3 known inconclusive / 336 |

## Re-review (fix pass 1)

**Result: CHANGES_REQUESTED** (status → FIX_REQUIRED). Almost everything is fixed, and the fireplace and door now look good. One
player shot still fails, so criterion 4 is still open: **door 0.049**. `door_rt` (0.052) and `bed_rt` (0.056) also fail the strict
check on the player folder.

Reviewed: commit 3c5d19e (fix) and a647bd9 (status) at head a647bd9. Scope: `check_scope.py Origami ORIGAMI-028` → OK.

### What was fixed
| finding | fix | verdict |
|---|---|---|
| F-1 | Fire 1.8 → 3.0, Lantern 1.5 → 2.3, Candle 1.4 → 2.0, BedTint (0.75, 0.67, 0.58), FloorTint (1.0, 0.86, 0.72) | walk_start, counter and bed now pass; door still fails |
| F-2 | `WorkshopView.FlickerFrozen`, set by ShotTour for the whole tour and cleared at the end; test `FrozenFlicker_SameLightForDifferentDtHistories_AtTheBaseValues` (different dt histories, base intensities, clock stopped and resumed) | fixed |
| W-1 | poses `fireplace` (−1.6, eye, −1.4) → (−4.0, 0.7, −1.4) and `door_inside` (−2.0, eye, −0.8) → (−3.0, 1.0, −3.0); asserted in the test | fixed |
| W-2 | MoonShaftAlpha 0.035, MoonPoolAlpha 0.05 | fixed: the band in bed is now a faint haze, and the door pool is subtle |
| W-3 | ProbeIntensity 0.8 | harmless, but **seated stays 0.231**, identical to the previous run. My guess that the probe caused it was wrong; see W-3' |
| N-1 | four plaster materials with their own offsets, tested | fixed: no repeated blotch row in walk_start or door |
| N-2 | `Flicker.Next` is internal and shared by WorkshopView and NightSky | fixed |

The code is clean.
- `FlickerFrozen` calls `Build()` and applies the change at once.
- `Tick` leaves the clock alone while frozen.
- ShotTour guards with `_app.Workshop != null`.
- The 4 plaster materials are owned by RoomKit, so there is no leak.

### CI evidence: `unity` run 46245345149 (push, headSha a647bd9f9a6a…)
- detect ✓, `unity (Origami)` ✓, `screenshots (Origami)` ✓.
- EditMode: 798 of 798 passed.
- PlayMode: 335 of 338 passed, 0 failed, 3 inconclusive. These are the known three: OnGui ×2 and `AudioSetTests.LoopsAreSeamless`.
- The two new tests (`FrozenFlicker_…`, `Plaster_EachWallHasItsOwnTextureOffset`) pass.
- `error CS` / `warning CS` = 0. No exception in `player.log`.
- Artifacts are in the scratchpad `ci14/` folder.

### Shot metrics: `check_shots.py --strict` on player/ → **exit 1**

| shot | mean | vignette | paper | dark < 20/255 | strict | before (ci13) |
|---|---|---|---|---|---|---|
| door | **0.049** | 0.24 | - | 83 % | **FAIL** | 0.037 |
| door_rt | **0.052** | 0.10 | - | 81 % | **FAIL** | 0.033 |
| walk_start | 0.072 | 0.23 | - | 73 % | ok | 0.049 |
| desk | 0.079 | 0.18 | - | - | ok (≈ 0.08 ✓) | 0.079 |
| seated | 0.231 | 0.09 | 0.771 | - | ok (paper ≥ 0.6 ✓) | 0.231 |
| counter | 0.093 | 0.25 | - | 62 % | ok | 0.046 |
| bed | 0.066 | 0.33 | - | 74 % | ok (just above 0.06) | 0.038 |
| bed_rt | **0.056** | 0.14 | - | 81 % | **FAIL** | 0.030 |
| fireplace | 0.127 | 0.17 | - | 31 % | ok | new |
| door_inside | 0.111 | 0.30 | - | 33 % | ok | new |

All other shots pass: walk_start_rt 0.072, counter_rt 0.097, fireplace_rt 0.117, door_inside_rt 0.112, the desk and seated variants,
and desk_nopost (vignette post/nopost 0.18 / 0.56). Magenta is 0 % everywhere.

### Look (I opened all player shots: door, walk_start, desk, seated, counter, bed, fireplace, door_inside, plus the contact sheet)
- **Desk / seated: unchanged and approved.** Desk is the same frame at 0.079. Seated is the same at 0.231 with paper 0.771.
- **Fireplace: good, the best new view.**
  - The red-brick surround with its recessed sooty opening, the stone hearth and the dark mantel read clearly.
  - The bloomed fire sits on the logs and fire dogs, and a warm pool spreads over the floor planks with readable grain. Nothing floats or clips.
  - Weak points: the flame reads as one round glow, not tongues of flame. The three flame cards merge under bloom 1.5. The logs look
    pale or bleached, because the fire light hits them from the front. Both are acceptable for now (N-3).
- **door_inside: the pine leaf, dark frame, hinge straps and fireplace corner read well**, and the closed room is convincing.
  - **N-1 orange cast: present.** I measured the door leaf at RGB (0.27, 0.07, 0.03) and the plaster beside it at (0.41, 0.15, 0.05).
    The door and the wall are nearly the same saturated red-orange, so the door separates from the wall mostly by brightness.
    The cause: with `lightsUseLinearIntensity = false` the fire colour #FF8A3D becomes about (1, 0.25, 0.05) in linear, whatever the
    intensity. Raising the intensity made the area brighter, not redder.
  - The brass knob shows as a pale cream lump (bright specular from the fire) rather than brass.
  - The ceiling and beams (DarkWood) are dark brown, with no orange cast.
- **walk_start / counter / bed: they now read.**
  - walk_start: the lantern pool on the east wall and the ceiling beams are visible.
  - counter: the top and chalkboard are lit; the drawer fronts are still dark (grazing light), which is acceptable.
  - bed: the quilt, pillow and frame are visible under the raised candle. The moon shaft is now a soft haze.
- **door (still 0.049):** this pose looks north-east, away from the fireplace, the candle and the door. The bottom third (floor, L 0.018)
  and top quarter (ceiling, L 0.034) are black. The floor there is about 2.4 m from the fire. Built-in point attenuation is about
  1/(1 + 25·(d/r)²), so at range 6 that floor gets only about 0.2 of the fire, versus about 0.6 at the 0.9 m floor in the fireplace shot.

### Findings

#### F-1' (High, blocks criterion 4): door 0.049 / door_rt 0.052 / bed_rt 0.056 < 0.06
- **Fix:** raise **range** rather than intensity. Range lifts the far floor and the north wall, and does not add to the orange of the
  near walls. Intensity is gamma, so a bigger value makes the near area brighter still.
  1. `NightLights.FireRange` **6.0 → 8.0**. Keep FireIntensity 3.0.
     - Floor at 2.4 m: attenuation about 0.20 → 0.31.
     - North wall at about 4.5 m: about 0.07 → 0.11.
     - The paper centre is 7.0 m from the fire (d/r 0.875, attenuation about 0.04 and fading to 0). **Re-check that desk stays
       0.075–0.09 and seated 0.20–0.25.** If desk goes above 0.09, use 7.5.
  2. `NightLights.CandleRange` **3.0 → 3.5** for bed_rt. The candle is 6.4 m from the paper, so the desk is safe.
  3. If door is still below 0.06 after that round, use one of:
     - `PostVolume.PostExposure` +0.25 EV together with `LampGlowIntensity` 2.0 → 1.85, so the desk stays about 0.08.
     - An orchestrator decision to aim the `door` pose slightly left, e.g. lookAt (0.0, 0.9, 1.6), so the fire-lit north-west corner
       is in frame. This changes the CI pose, not the game, and should be recorded in DECISIONS.
- Target ≥ 0.065 so there is a margin.

#### W-4 (Low, look, N-1 follow-up): door and wall are the same saturated orange near the fire
- **Where:** `WorkshopView.DoorTint` (0.92, 0.86, 0.84).
- **Fix:** move it toward neutral-cool, (0.80, 0.80, 0.88). The pine then reads browner against the orange plaster.
- Optional design change (not for this task, since the palette belongs to the game-designer): give the fire light colour a little
  more green, e.g. #FF9A50. In this RP's gamma light mode, #FF8A3D gives a linear R/B of about 21.

#### W-3' (Info): seated 0.231 is not caused by the probe
- **Evidence:** seated was identical with ProbeIntensity 1.0 and 0.8, so my earlier guess was wrong.
- **Verdict:** it is inside the band, paper 0.771 ≥ 0.6, and the frame looks like the approved one. I accept it. ProbeIntensity 0.8 can stay.

#### N-3 (Low, look): fire flame and logs
- **Problem:** the flame reads as one round glow, and the logs look bleached.
- **Fix later (polish):** narrower, taller flame cards with a pointed texture instead of `_softRound`, and a darker LogBark tint, about (0.6, 0.55, 0.5).

#### N-4 (Low): the door knob reads as a pale lump
- **Fix:** lower the brass smoothness for the knob, or give it a darker brass tint, about (0.7, 0.6, 0.45).

### Local checks (re-run)
- `verify_core.sh Origami`: PASS.
- `check_meta.py`: OK.
- `pytest studio/tests`: 62 passed.

## Re-review (fix pass 2)

**Result: CHANGES_REQUESTED** (status → FIX_REQUIRED). This blocks on CI, not on the look. One new PlayMode assertion fails, so the
Windows build and the player shot tour were **skipped**. There are no player screen shots, so I could not run the strict check or
judge the player look for this pass.

Reviewed: commit cc2d836 (fix) and ea722b4 (status) at head ea722b4. Scope check → OK. The applied DECISIONS row says strict applies
only to player screen shots (no `_rt` in the name); `_rt` shots are reference.

### CI evidence: `unity` run 46246579084 (push, headSha ea722b4da9c3…), conclusion **failure**
- `unity (Origami)`: the step "Unity tests (EditMode + PlayMode)" failed, and "Windows build" was **skipped**.
- `screenshots (Origami)`: "download-artifact" (the player build) failed, "Player shot tour" was **skipped**, and "Check shots" failed because there were no PNGs.
- EditMode: 798 of 798 passed.
- **PlayMode: 338 total, 334 passed, 1 FAILED, 3 inconclusive** (the inconclusives are the known OnGui ×2 and AudioSet seam).
- Failed test: `WorkshopRoomTests.Fireplace_RecessedIntoTheWestWall_HearthAndMantelAtMost15cmIntoTheRoom`, at
  `WorkshopRoomTests.cs:190`:
  `UnityException: Texture 'Flame' is not readable, the texture memory can not be accessed from scripts.`
- Artifacts are in the scratchpad `ci15/` folder: Origami-test-results and Origami-editor-shots. There are no player shots and no build.

### F-5 (High, blocks unity-playmode / unity-build / criterion 4): the flame-texture test reads a non-readable texture
- **Where:** `Scripts/Gameplay/WorkshopView.cs` `FlameTexture()` ends with `tex.Apply(false, true)`. The second argument,
  `makeNoLongerReadable = true`, frees the CPU copy. `Tests/PlayMode/Workshop/WorkshopRoomTests.cs:190` then calls `flame.GetPixel(...)`.
- **Problem:** the production code is correct (a GPU-only texture is right for runtime). The test cannot read that texture back.
- **Impact:** PlayMode fails. Because the build and the player tour depend on the tests, there are no player shots, so criterion 4
  cannot be verified at all.
- **Fix (one change, no look change):** give the generator a readable option for the test only:
  `internal static Texture2D FlameTexture(bool keepReadable = false)` with `tex.Apply(false, !keepReadable);`,
  and in the test `var flame = WorkshopView.FlameTexture(true);`.
  Alternatively, move the alpha formula into a pure `internal static float FlameAlpha(float u, float v)`, test that, and have `FlameTexture` call it.
  Do not change any light, tint or exposure value in that commit, so the next CI run measures exactly this pass's look.

### Code review of the pass-2 changes (otherwise fine)
- The light values match the request:
  - FireRange 7.5. The paper is 7.03 m from the fire, at the edge of the attenuation.
  - CandleRange 3.5.
  - `PostVolume.PostExposure` 0.5 → 0.75, compensated by LampGlow 2.0 → 1.85 and DeskLamp 1.4 → 1.3.
- DoorTint (0.80, 0.80, 0.88), LogTint (0.6, 0.55, 0.5), knob material (MetalGloss template, KnobTint (0.7, 0.6, 0.45), smoothness
  0.35, `_GlossMapScale` set only if the property exists). The knob material is owned by RoomKit.
- Pointed flame cards: taller and narrower sizes, plus a generated teardrop alpha texture tracked by the kit.
- Tests were added for the tints, the knob smoothness and the flame proportions. Only the `GetPixel` part is broken.
- Minor: `"_GlossMapScale"` is a string literal, where the other property names are constants in `Materials`. Not a blocker.

### Reference only: editor `_rt` shots (Gamma editor; not the player look, not judged by strict)
I compared the editor shots of this run with the previous pass's editor shots (ci14) to estimate the direction of change:

| editor shot | ci14 | ci15 | ratio |
|---|---|---|---|
| door_rt | 0.015 | 0.021 | ×1.40 |
| desk_rt | 0.027 | 0.030 | ×1.11 |
| seated_rt | 0.152 (paper 0.456) | 0.156 (paper 0.462) | ×1.03 |
| walk_start_rt | 0.022 | 0.027 | ×1.23 |
| counter_rt | 0.033 | 0.041 | ×1.24 |
| bed_rt | 0.019 | 0.031 | ×1.63 |
| fireplace_rt | 0.051 | 0.073 | ×1.43 |
| door_inside_rt | 0.034 | 0.057 | ×1.68 |

If the player shots scale similarly (this is unverified; the editor uses Gamma colour space and a different exposure response):
- door: about 0.049 × 1.4 ≈ 0.069, passing.
- desk: about 0.079 × 1.11 ≈ 0.088, still roughly the approved level but at the upper edge.
- seated: about 0.24.

**If after the test fix door misses narrowly** (0.055–0.06), the single change is `NightLights.FireIntensity` **3.0 → 3.3**
(fire light ×1.23; no effect on the desk, which is at the edge of the 7.5 m range).
**If desk lands above 0.09**, the single change is `NightLights.LampGlowIntensity` 1.85 → 1.75.

Visually, in the editor reference:
- `fireplace_rt` shows a proper pointed flame tongue rising from the logs, and the logs now read as dark bark rather than bleached (N-3 fixed).
- `door_inside_rt` shows a browner door against the plaster and a small dark brass knob instead of the pale lump (W-4 and N-4 look fixed).

All of this must be confirmed on the player screen shots.

### Local checks
- `verify_core.sh Origami`: PASS.
- `check_meta.py`: OK.
- `pytest studio/tests`: 62 passed.

## Re-review (fix pass 3, architect)

**Result: APPROVED_WITH_WARNINGS** (status → QA)

Reviewed: commit dad34f6 (architect, after the reassignment in DECISIONS) at head f7a49dc. Scope check → OK. The fix contains only:
- `FlameTexture(bool keepReadable = false)` → `tex.Apply(false, !keepReadable)`; the game keeps the GPU-only default.
- The test calls `FlameTexture(keepReadable: true)` and asserts `isReadable`.
- `Materials.GlossMapScaleProperty` constant.

No light, tint or exposure values changed, so this run measures the look of fix pass 2 as it was. F-5 is resolved.

### CI evidence: `unity` run 46247282877 (push, headSha f7a49dc1641d…), conclusion **success**
- detect ✓, `unity (Origami)` ✓ (tests and **Windows build**), `screenshots (Origami)` ✓ (player tour ran on D3D11 WARP, Linear).
- EditMode: 798 of 798 passed.
- **PlayMode: 338 total, 335 passed, 0 failed, 3 inconclusive.** These are the known three only:
  `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`, `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` and
  `AudioSetTests.LoopsAreSeamless`.
- `error CS` / `warning CS` = 0. `player.log` has 0 exceptions.
- Artifacts are in the scratchpad `ci16/` folder: test results, editor shots, player screenshots and contact sheet, Windows build.

### Shot metrics: `check_shots.py --strict` on player/ → **exit 0**
Strict applies to the player screen shots, the names without `_rt` (DECISIONS 2026-11-29). The `_rt` copies are listed as
reference, and they pass too.

| player screen shot | mean | vignette | paper | dark < 20/255 | strict | ci14 | approved ci10 |
|---|---|---|---|---|---|---|---|
| door | **0.064** | 0.27 | - | 72 % | ok | 0.049 | 0.041 (deferred then) |
| walk_start | 0.083 | 0.23 | - | 71 % | ok | 0.072 | - |
| desk | **0.083** | 0.18 | - | 62 % | ok (≈ 0.08 ✓) | 0.079 | **0.084** |
| seated | **0.232** | 0.09 | **0.772** | 14 % | ok (paper ≥ 0.6 ✓) | 0.231 | 0.201 / 0.725 |
| counter | 0.114 | 0.25 | - | 55 % | ok | 0.093 | - |
| bed | 0.092 | 0.27 | - | 60 % | ok | 0.066 | - |
| fireplace | 0.163 | 0.18 | - | 21 % | ok | 0.127 | - |
| door_inside | 0.156 | 0.29 | - | 20 % | ok | 0.111 | - |
| desk_nopost / desk_deferred / seated_deferred | 0.153 / 0.085 / 0.232 (paper 0.773) | | | | ok | | |

Reference `_rt` shots: door_rt 0.071, walk_start_rt 0.084, desk_rt 0.072, seated_rt 0.202 (paper 0.720), counter_rt 0.120,
bed_rt 0.082, fireplace_rt 0.154, door_inside_rt 0.157. All are in band.

Post is visible: vignette post/nopost is 0.18 / 0.58. Magenta is 0 % everywhere.

The dark shares are now 55–72 % in the room shots, inside the ForgeTax 36–72 % range. In ci13 they were 76–86 %.

### Look (I opened all 8 player screen shots and the contact sheet, and compared desk and seated with ci10's approved ones)
- **desk vs approved ci10: the same look.** Same framing, the same warm pool on the desk and brick, the same bloomed lamp flame, and
  the same black floor and under-desk area. Mean is 0.083 against 0.084.
  - The differences are the intended 028 ones: the cream Kenney bookshelf on the left is now the dark CC0 shelf side (better), the
    plaster above is a neutral warm wall without the board seams, and watch, scissors and spectacles sit on the back edge.
  - The PostExposure +0.25 compensation at the desk worked exactly.
- **seated vs approved ci10: the same mood.** The paper is the clear hero, with fibre and normal detail and a warm glossy desk around it.
  - The mean is 0.232 against 0.201. It is in band. The difference was already there at the start of 028 (0.231 in ci13, before any
    028 tuning): the ci10 seated camera sat a little higher and further back (the paper is smaller in ci10). It is not from the room lights.
  - I accept it; paper 0.772 ≥ 0.6.
- **door: now reads as the room seen from the entrance.** You see the window with the moon and stars and a soft shaft, the CC0
  bookshelf with books now visible, the desk with its lamp in the distance, the rug, the beams and the ceiling, and the lantern-lit east
  side. The floor in the front third is still dark, which is fine for the mood.
- **fireplace: good.** There is a real pointed flame tongue from the cards and teardrop texture (N-3 fixed), dark bark logs on the
  fire dogs, the sooty opening, the hearth slab and a warm pool across the floor planks with readable grain. The surround and mantel
  are proportionate. Nothing floats or clips.
- **door_inside: good.** The pine leaf has vertical boards, a cross rail, iron hinge straps and a dark frame, between the brick band
  and the plaster. The knob is smaller and darker, no longer a pale lump; N-4 is mostly fixed.
  - The **orange cast** (N-1 / W-4) is reduced but still clear. Door leaf RGB is (0.34, 0.11, 0.04), R/B 8.6 (was 10). The plaster
    next to it is (0.57, 0.23, 0.08). The door now separates from the wall by being browner and darker, which is acceptable.
  - The rest of the cast comes from the palette's fire colour in this RP's gamma light mode (W-6 below).
- **bed: readable.** You see the quilt and pillows, the green-painted frame under the warm candle and the shelf candle. The moon
  shaft is a soft haze on the right, no longer a band.
- **walk_start / counter: good.** The beams, lantern and chalkboard read. The counter top and drawer pulls are lit; the drawer
  fronts are still darker, which is fine.
- I found no floating or clipping props, no texture stretching and no repeated plaster blotch rows.

### Warnings carried into QA (non-blocking)
- **W-6 (Low, design): the west half is a strongly saturated orange.** The fire colour #FF8A3D in gamma light mode becomes a linear
  R/B of about 21.
  - Owner: game-designer (palette, CONTENT §6.4). If the user finds the fireplace side too orange, a slightly greener fire colour
    (e.g. #FF9A50) is the fix, not a lower intensity.
  - Not a defect of this task.
- **W-7 (Info):** desk 0.083 sits slightly above the approved 0.08 band centre. If a later task adds light near the desk, the first
  value to trim is `NightLights.LampGlowIntensity` 1.85 → 1.75.
- The 3 known PlayMode inconclusives remain (OnGui ×2, AudioSet seam). They are not from this task.

### Local checks
- `verify_core.sh Origami`: PASS.
- `check_meta.py`: OK.
- `pytest studio/tests`: 62 passed.
