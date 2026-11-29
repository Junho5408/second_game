# QA ORIGAMI-027: first person movement, look and interaction (character removed)

- QA: qa-engineer, 2026-11-29
- Code under test: merge 338465d (implementation e39255c, base ba2d25c), branch `claude/serene-fermat-4bwjlo`
- Unity CI judged from run 46240206344 (head c343c2f, which contains 338465d and the ORIGAMI-026 Spectacles fix). See `Reports/build/ORIGAMI-027.md`.
- **Result: PASS → COMPLETED**

## Verification run

| Command / source | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS, 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `git diff ba2d25c 338465d -- Unity/Assets/Game/Core` | 0 lines (Core unchanged) |
| `git diff --stat ba2d25c 338465d -- Unity/Packages Unity/ProjectSettings` | empty |
| grep `CharacterView\|CharacterClips\|UpdateCutaway\|\.Character\b\|WalkOffset\|LookOffset` in `Unity/Assets/**/*.cs` | one hit only, a comment in `WorkshopArtTests.cs:17` that records the deletion |
| CI run 46240206344 `unity (Origami)` | 0 `error CS`; EditMode 798/798; PlayMode 305 total, 302 passed, 0 failed, 3 inconclusive; Windows build succeeded |
| CI run 46240206344 `screenshots (Origami)` | tour `status=ok exitCode=0 shots=9`, including the new `walk_start` |
| CI run 46239601161 (head 6c50b1e, before the 026 fix) | the same 027 test results. Its only failure was `RoomArtTests.Model_Loads_WithRenderers_AndNativeSize(PropsSmall/Spectacles)`, which belongs to ORIGAMI-026. That failure skipped the build and the screenshots |

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | C-193: view-relative WASD into unchanged `RoomMotion.Step`, mouse look (pitch ±80, one sensitivity), eye 1.55, FOV 60/50, no bob, 0.6 s smoothstep sit/stand, look ignored during the blend | PASS | `WorkshopMovementTests` 22/22 in CI: AC-02 (W 1 s +3.0 ±0.15; D = south 1.5 ±0.1; yaw 45 → +1.06 ±0.1 on each axis; pitch ±60 keeps 3.0 ±0.15), AC-03 (W+D = 1.5 ±0.1 at yaw 0/90/225), AC-06 (every frame of a 1 s walk: y 1.55 ±0.001, horizontal lag ±0.01, roll ±0.01°, FOV 60 ±0.1), AC-07 (+30 → 120; pitch clamped at +80 and −80; 350+20 → 10), `ViewToWorld`. `WorkshopModeTests` F003_AC06 sit/stand (FOV 50, 0.3 s mid-point more than 0.05 m from both ends, arrival ≤ 0.7 s, input during the blend ignored). Core diff is empty |
| 2 | `CursorPolicy.Locked` is a pure function with a 30-cell table test; computed in the same frame after keys and mode sync; focus loss via `InputFrame.Unfocused` | PASS | `WorkshopCursorTests` 4/4. The 30 cells (6 modes × 5 overlays) contain the 12 design cells of F-002 AC-08: the design's "덮개 열림" column is split into 4 overlay values, and all of them are false. Exactly 1 cell is locked (Walking + None), and undefined enum values are false. Real play: pause, continue, sit, Q (locked in the accepting frame, look (30, 20) ignored for the blend, counted afterwards: yaw 210, pitch 20), bookshelf, counter, sleep confirm, settlement, result, new run. AC-09: unlocked in the same frame, no movement or look for 1 s with W held, relocked when focus returns, keys still processed while unfocused |
| 3 | Centre dot (4 px #E9E7E1) + `Bounds.IntersectRay` gold 8 px; target chosen by distance (R-004); AC-05 test points west of the chair | PASS | `WorkshopModeTests` 18/18: 1.1 m west (1.4, 0.8) at yaw 0/90/180/270 → "E: 앉기", `Highlighted == table`, E sits; 1.3 m west → no prompt or highlight, E does nothing (DECISIONS 2026-11-29). Dot rect 4 px and 8 px at 1080p, scales with height, colours and opacity 0.8 asserted. Gold only while the centre ray hits the box: level → no, −30° → yes, turned west → no, while the table stays the candidate. Target boxes match CONTENT §6.1 (table ∪ chair (1.8, 0, 0.55)–(3.2, 0.75, 2.05); bookshelf (−0.8, 0, 2.55)–(0.8, 2.0, 2.95)), which I recomputed independently. The OnGUI test is Inconclusive in batch mode (expected, review W-4), but the player screenshots show the drawn dot (see below) |
| 4 | `CharacterView`/`CharacterClips` deleted, `OrigamiApp.Character` removed, ShotTour/ShotPoses first person | PASS | The files are deleted and grep is clean. AC-01 test: the app's children are exactly {Workshop, FoldTable, BookPanel, CameraRig}, with 0 `SkinnedMeshRenderer`. `ShotTour_StandingShotsPlaceTheBodyUnderTheEye_WalkStartIsTheStartView` passes. The CI tour ran all 9 shots including `walk_start` |
| 5 | PlayMode tests for F-002 AC-01..09 and F-003 AC-05..07 (no frame timing, 16:9); old tests updated (F-013 AC-03 → AC-04); Core unchanged | PASS | Every test drives `ProcessFrame` with dt 0.02. `WorkshopRig.Aspect = 16/9`, and the sit test asserts `cam.aspect`. Blends are counted in frames (31 frames = 0.62 s, or a guarded loop bounded by 0.7 s). `F013_AC04_WalkHintOnlyBeforeTheFirstSit_WithTheMouseLookLine` is present. Core diff is empty |
| 6 | Unity CI compile, EditMode, PlayMode and build pass; screenshot tour OK | PASS | Run 46240206344: see the build report |

### Spec cross-check notes (no defect)
- F-002 AC-05: the test covers seated, bookshelf, counter, sleep confirm and walking behind the pause menu. It holds move (1, 1) and look (30, 20) for 50 frames. The tolerances (±0.01 and ±0.01°) match the AC.
- F-002 AC-08 says the design table has 12 cells. The implementation's 30 cells are a strict superset: each design "overlay open" cell maps to the four overlay values, and every one of them gives false.
- F-003 AC-06 sit: tested at t = 0.62 s, within 0.6 + 0.1. The paper centre is at viewport (0.5, 0.5) ±0.15 on the 16:9 camera.
- F-003 AC-07: the morning pose (−1.6, 0), yaw 90, pitch 0, the camera at the eye, and no blend are all asserted.

## Inconclusive tests in CI (none counted as a pass)

| Test | Reason (CI message) | Covered instead by |
|---|---|---|
| `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` | "OnGUI was not called in this environment (batch mode without repaint)" (expected, review W-4) | State tests (`CrosshairShown/Gold/Rect`, colours) and the player screenshots: in `walk_start.png` the centre pixel is (196, 189, 181), the #E9E7E1 dot at 0.8 over the dark wall, and `walk_start_rt.png`, which has no OnGUI, lacks it. In `desk.png` the centre pixel is (249, 202, 32), exactly #F9CA20, so the gold dot shows while aiming at the in-range desk |
| `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` | the same batch-mode OnGUI reason (existing test, not 027) | n/a |
| `AudioSetTests.LoopsAreSeamless` | ORIGAMI-030, headless-safe test | n/a (not 027) |

## Screenshots (run 46240206344, artifact `Origami-screenshots`)

- `walk_start.png`: a first-person view from the start position, looking east and level. The work table with the lamp and the paper is at the front left, the counter shelves are on the right, and the plaster/brick east wall is ahead. No body, hands or body shadow are visible. The small off-white centre dot is in the middle. The HUD shows 1일차 / 돈 20 / 남은 종이 4/5. There is no ceiling, so the area above the walls is dark void, and on the right edge the view opens over the low south wall. Both are expected until ORIGAMI-028 (review W-2) and are not counted as 027 defects. `check_shots` gives the report-only warning "mean 0.050 outside 0.06–0.35" (the image is dark). That is a lighting/mood matter for 028/029, not a 027 failure.
- `seated.png`: the fold view at FOV 50. The sheet is centred with the tutorial guide (dashed crease, grab/target markers), the buttons are on the right, and the HUD is in the top-right corner. The centre dot is not drawn while seated. A tiny dark mark at the sheet centre is present in `seated_rt.png` as well, so it is 3D geometry and not the OnGUI dot. A similar mark is present in the pre-027 shot from run 46236803971, so it is not a 027 regression.

## Bugs

None found.

## Tests added by QA

None. The developer's tests cover every AC that can be checked in Unity, and I re-derived the expected values from FEATURE_SPECS and CONTENT §6.1.

## Untested areas

- F-002 AC-10 (5-minute motion-sickness playtest) is a user playtest and was not run.
- Real mouse and focus input through `InputReader` (Mouse X/Y axes, `Application.isFocused`) is not exercised in CI, because the tests inject `InputFrame`. The possible mouse jump on the lock frame (review W-5) and the outside unlock not being re-applied (review W-3) need the playtest.
- The OnGUI drawing path in batch mode is Inconclusive. It is covered only by the player screenshots.
