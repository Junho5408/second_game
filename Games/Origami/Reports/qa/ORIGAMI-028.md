# QA — ORIGAMI-028 (whole night workshop)

**Result: PASS** → status COMPLETED

- Commit tested: CI head `f7a49dc` (contains the fix `dad34f6`). Local HEAD is `f28d9a2`. The only difference from `f7a49dc` is the
  review report and the task file (`git diff --stat f7a49dc HEAD`), so the CI evidence applies to the current code.
- CI: `unity` run 46247282877. The jobs `unity (Origami)` and `screenshots (Origami)` both succeeded. Details are in
  `Reports/build/ORIGAMI-028.md`.

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | Closed room: full south wall, ceiling, beams, a window hole with a night-sky card and a moon | PASS | `WorkshopView.BuildShell`: `Ceiling` and `Beam1..4` (BeamX −2.7/−0.9/0.9/2.7, bottom 2.3), and `WallSouthPlaster` with its brick band. The window is a gap in the north wall at x∈[−2.4,−1.2], y∈[1,2], with `MoonAt` behind it. Passing PlayMode tests: `ClosedRoom_CeilingBeamsAndFullHeightWalls_CastShadows`, `Window_IsARealHole_WithTheNightSkyBehind`, `NightSky_Texture_GradientStarsAndMoon`. `door.png` shows the window with stars, the moon and the shaft, plus the ceiling and beams. |
| 1 | Fireplace recessed into the west wall; hearth and mantel ≤ 0.15 m into the room; flickering flame cards | PASS | `Fireplace_RecessedIntoTheWestWall_HearthAndMantelAtMost15cmIntoTheRoom` passed. It asserts a firebox 0.4 m behind the wall face, the surround parts ≤ face+0.15, and the hearth and mantel = face+0.15. Also passed: `Flicker_FireAndCandleWithinTheirBands_Deterministic_SteadyLightsUnchanged`, `FrozenFlicker_…`, `ProcessFrame_DrivesTheFlicker_WithItsDt`. `fireplace.png` shows a recessed brick firebox, a mantel, a pointed flame and dark logs. |
| 1 | CONTENT §6.4: 6 lights, ≤ 2 shadowed locals, pixelLightCount 6, no fog | PASS | `NightLights.AllLights` has 6 rows: 2 spots and 4 points, with no Directional (the moon has no Light, per DECISIONS). Only DeskLamp and LampGlow have `Shadows=true` (ForcePixel). `ApplyGlobalSettings` sets pixelLightCount 6 and fog off. The test `Lights_SixRealtime_TwoShadowedLocalDeskLights_…` asserts 6 lights, no other Light in the workshop, 0 Directional, exactly {DeskLamp, LampGlow} shadowed, the fire unshadowed, fog false and pixelLightCount 6. It passed. |
| 1 | Reflection probe rendered once (fixes the black brass) | PASS | `CreateReflectionProbe`: Realtime, `ViaScripting`, `NoTimeSlicing`. `WorkshopView` calls `_probe.RenderProbe()` once after the build (line 560). `ReflectionProbe_CoversTheRoom_RenderedOnceOnly` passed. The brass lamp reads as brass in `desk.png`. |
| 2 | All Kenney models replaced; 0 Kenney keys loaded (test); ArtKeys and tests no longer reference Kenney or Crafter | PASS | grep of `"Workshop/` and `"Characters/` in `Scripts` and `Tests`: the only hits are the `RemovedSetPrefixes` list (`ArtKeys.cs:87`) and its own test. Other hits are comments only. `NoLegacyArt_OnlyNightSetKeysAreLoaded` checks every loaded key against `RemovedSetPrefixes` and checks that ArtKeys names no legacy key. Also passed: `ArtKeys_HasNoLegacyConstant` and `ArtKeys_ListsExactlyTheNightWorkshopKeys_NoLegacySet_NoDuplicates`. The `Crafter` field is absent (asserted). The remaining legacy test, `ArtImportRulesTests.LegacySets_…`, checks the import-rule path classifier on a path string and loads no asset. It is acceptable. |
| 3 | Paper material built inside FoldTable (no WorkshopView renderer-name coupling); blob shadow card | PASS | `FoldTable.cs:301-305` creates `PaperFrontMaterial` and `PaperBackMaterial` (Materials.PaperSheet). `WorkshopView` no longer looks up FoldTable renderers by name. Its own `_paperMats` are used only on its own display-slot renderers (line 551). Passed: `FoldTablePaperMaterialTests` ×3 and `Paper_TableOwnsItsPaperMaterials_DisplayUsesPaperToo_ContactShadowFollowsTheSheet`. DECISIONS row 65 is resolved. |
| 4 | Strict screenshot check passes on every player shot; desk and seated keep the 025 level | PASS | I ran it myself: `check_shots.py --strict` on the 11 non-`_rt` player PNGs (copied to scratchpad `ci16/qa_player`) → **exit 0**, every shot "ok". Means: door 0.064, walk_start 0.083, counter 0.114, bed 0.092, desk 0.083, desk_deferred 0.085, seated 0.232 (paper 0.772), fireplace 0.163, door_inside 0.156. The full player folder (with `_rt`) also exits 0. In my visual check, desk and seated look like the approved 025 desk corner: warm lamp pool, readable fibre paper, brass lamp not black. |
| 5 | Unity CI compile, EditMode, PlayMode and build pass | PASS | EditMode 798/798. PlayMode 338 total: 335 passed, 0 failed, 3 inconclusive (the known OnGui ×2 and `AudioSetTests.LoopsAreSeamless`). The Windows build succeeded and `Origami.exe` is in the artifact. The player tour exited with status ok, exitCode 0. |
| 6 | 026 notes: OldPlasterTile 2.0; bed and rug _Color; candlestick from the BrassJug maps plus wax colour; spectacles, watch and scissors placed | PASS | `ArtKeys.OldPlasterTile = 2.0f` (line 63). `BedTint` and `RugTint` are applied (lines 128/139, 884, 1081). `WaxColor` and the candle are code-assembled (line 927). Props are placed with `Prop(ArtKeys.PocketWatch/Scissors/Spectacles…)`. `DeskProps_StandOnTheDeskTop_…` passed, and the props are visible on the desk in `desk.png`. |

Other checks:
- `git diff d513a1a..HEAD -- Core Packages ProjectSettings` is empty. The Core boxes are unchanged.
- First-person tests pass: WorkshopMovementTests ×4, ModeTests, CursorTests, and `ShotTour_StandingShotsPlaceTheBodyUnderTheEye_WalkStartIsTheStartView`.
- `player.log` has a single error line: the D3D11 video-decoder fallback on the WARP runner. It is environmental and harmless.

## Local verification

- `bash studio/scripts/verify_core.sh Origami` → PASS (735/735)
- `python3 studio/scripts/check_meta.py Games/Origami/Unity` → OK
- `python3 -m pytest studio/tests -q` → 62 passed

## Tests added

None. The criteria are covered by the task's own PlayMode tests, and I confirmed each of them in the CI XML.

## Bugs

None found at High or above.

Known follow-ups (not defects of this task; they come from the review):
- W-6: the fire palette is very orange. This is a palette decision for the game-designer.
- door is 0.064 against the 0.06 strict floor. That is a small margin, and future lighting changes could push it under.

## Untested areas

- Real GPU hardware. Only WARP (Microsoft Basic Render Driver) was used, so the look on real GPUs is not verified.
- Flicker over time in the player. The shots freeze the flicker, and flicker is verified by unit test only.
- Performance and frame time of 6 pixel lights plus a real-time probe were not measured.
- The 3 inconclusive PlayMode tests (OnGui ×2, audio loop seam) are the same known batchmode limits as before.
