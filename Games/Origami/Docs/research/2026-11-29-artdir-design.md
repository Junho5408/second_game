# Origami: moving toward the ForgeTax look (design and code impact)

Scope: analysis only. No repo files were changed. Repo paths are relative to `Games/Origami/` unless they start with `/`.

## 0. Key facts that decide this

1. **The user already chose option 1.** `Docs/DECISIONS.md`, last row (2026-11-29): "사용자 선택: 참고작 ForgeTax 느낌으로. 시점은 **1인칭**(캐릭터 모델 없음, 걸어서 테이블에 앉으면 책상 위 시점), 분위기는 **밤의 등불 공방**(어두운 방, 책상 램프·촛불·벽난로 불빛, 벽돌/나무 질감, 깊은 그림자, 따뜻한 빛 번짐). 게임 규칙(접기·판매·7일·엔딩)은 그대로". This contradicts `GAME_DESIGN.md` "시점과 공간" (3인칭 고정 쿼터뷰) and F-002 "범위 밖: 1인칭". The design docs have to be updated first.
2. **The folding view is the same in both options.** `FoldTable.GetSeatedCameraPose` (`Scripts/Folding/FoldTable.cs:232`) is an orbit around the paper (pitch 58°, distance 4.4 paper units = 0.44 m, `FoldTable.cs:37-38`), and `CameraRig` only blends into that pose (`CameraRig.cs`, seated branch). The core wish, "직접 손으로 종이를 접는 느낌", lives in F-005 and FoldTable. Neither option changes it. The difference between the options is everything around the folding: continuity (your own eyes vs. watching a doll), diegesis, and atmosphere.
3. **Core does not need to change for either option.** `RoomMotion.Step(position, move, dt)` takes a world-axis move vector (C-180), so first-person strafing is just the Runtime rotating local WASD by yaw before the call. `Interaction.Nearest` is distance-only, and the game rules, texts, ScreenFlow keys and snapshot stay the same. All `[Core]` acceptance criteria (AC) stay as they are, and the 735 EditMode tests (CI 46096898759, `Docs/PROGRESS.md`) are unaffected.
4. **What the reference looks like** (`ref/t_ss1-4.jpg`): first person with no body or hands visible. Very dark, low-key interior (brick walls, dark wood). Light comes from a few warm practical sources (forge fire `t_ss4`, lamp-lit display cases `t_ss3`). Deep falloff into black, mild bloom on the fire, and chunky stylised low-poly props with painted or worn textures (not flat colour). The UI is mostly **diegetic**: a paper wall calendar with crossed-off days (`t_ss2`, top left), an in-world wooden sign showing item value and odds (`t_ss2`), counters and price plates on the shop machine (`t_ss3`), and a tribute plate on the desk (`t_ss3`, left). The only screen-space HUD is a coin icon plus the money amount, bottom left (all 4 shots). Store text (`ref/api.json`): "first-person forging roguelite".
5. **Why the current scene reads as crude.** Kenney flat-colour furniture is untextured and uses one diffuse colour per material (`Art/ASSETS.md` "Style"). It is lit like daytime: directional sun at 1.15, trilight ambient sky (0.62, 0.6, 0.6) (`WorkshopView.cs:70-75`), a wall colour of (0.93, 0.88, 0.79), and a 0.5 m south wall with door cut-away for the diorama camera (`WorkshopView.cs:42-44`). The Quaternius chibi (`Characters/Crafter`, 1.6 MB) is seen from 8 m away (`CameraRig.WalkOffset (0, 6, -5.5)`). This is the opposite of the reference on every axis: bright and evenly lit where the reference is dark and low-key, flat colour where it is textured, a far diorama view where it is a close first-person view.

## 1. Option 1: first person (ForgeTax-like)

**Concept.** No body is shown. WASD moves relative to the view, and mouse-look turns the head (cursor locked only while walking with no overlay). E interacts. Sitting blends the camera from eye height (about 1.5 m) down to the existing seated pose over the desk. Optional low-poly hands appear only at the desk, pinching the grabbed point of the paper. The room is lit at night by a desk lamp, candles and a hearth. The UI is diegetic where that is cheap:
- a wall calendar shows the day (crossed-off days, as in `t_ss2`);
- a stack of 0 to 5 sheets on the desk shows the paper left;
- a chalkboard or sign at the counter shows today's popular model;
- a paper price tag stands in front of each displayed piece;
- a physical book lies on the desk (it opens the existing IMGUI book panel);
- a coin icon plus the amount sits bottom left (the one HUD element ForgeTax itself keeps).

### 1.1 Spec changes (FEATURE_SPECS / CONTENT_SPECS / GAME_DESIGN)
| Item | Change |
|---|---|
| GAME_DESIGN "시점과 공간" | Rewrite: first person and the reasons (user choice 2026-11-29, the reference, own-eyes continuity into folding). Keep "walk = keyboard, fold = mouse": mouse-look is only active while walking, and the cursor is free while seated. Remove "카메라 회전(걷기 중)" from "범위 밖". |
| GAME_DESIGN "하루 진행" | Window light "낮→노을" becomes "dusk→night". The interior is always lamp-lit (presentation only; R-rules unaffected). |
| **F-002** | Expected behaviour rewritten. W/S = forward/back along the view yaw, A/D = strafe. Mouse X/Y = yaw / pitch (pitch clamped to about ±80°). Eye height `CharacterHeight` 1.6 × 0.94 ≈ 1.5 m. FOV about 70°. No head-bob by default. Speed stays 3.0 m/s (Core `WalkSpeed`). AC changes: **AC-01** (start facing east: keep, express as yaw 90 and camera at eye height); **AC-02 / AC-03 / AC-04 / AC-04b** (re-express "D 1 s → x+3" as "facing east, W 1 s → x+3"; add a strafe AC such as "facing east, D 1 s → z −3"; the wall and furniture stop values stay because Core does the collision); **AC-05** keep; **AC-06** replaced (camera = character position + eye height, rotation = (pitch, yaw); mouse delta rotates it while walking with no overlay and does nothing in other modes). New ACs: pitch clamp, cursor lock and unlock rules (locked only in Walking with no overlay; released on Esc/pause, overlays, Seated, Bookshelf and focus loss). "범위 밖: 1인칭, 카메라 회전" removed. |
| **F-003** | Keys unchanged (Core `ScreenFlow.ProcessKeys`). **AC-05** keep the 1.1 m / 1.3 m distance rule (Core `Interaction.Nearest`), and add a [Unity] AC: a centre crosshair dot, with the candidate object highlighted (emission or tint through `MaterialPropertyBlock`) while "E: …" is shown. **AC-06** keep the 0.5 s transition and the stand-up position (2.5, 0.2) facing south. On stand-up the camera returns to eye height with yaw 180. Bookshelf, counter and sleep keep the current camera with the cursor unlocked. |
| F-005 | Unchanged (all [Core] ACs; AC-17/18 [Unity] unchanged). Optional new [Unity] AC: while dragging, a hand model sits at the grab point and follows the drop point (view only, no Core call). Optional limit on orbit yaw (for example ±70°) so the seated view stays "from the chair". |
| F-007 | AC-01 to AC-05 [Core] unchanged. **AC-06**: a book model lies on the desk left of the paper. B or a click on it opens the existing left-45% `BookPanel` (IMGUI) restyled as parchment. Bookshelf reading stays full screen. A fully diegetic page texture is phase B (see risks). |
| **F-010 AC-06** | Keep the display slots and trash balls. Add a price tag per slot (number = Core `GameTexts`/snapshot price, already computed for the counter panel). |
| **F-011 AC-07** | The counter view keeps its panel (needed for the per-item list and total). Add an in-world chalkboard with today's popular model. The panel can be a styled wooden board (IMGUI skin) rather than a grey box. |
| **F-013** | AC-01/02 [Core] unchanged. **AC-03** rewritten: walking HUD = coin icon + money (bottom left) and the hint lines only. The day is shown on the wall calendar, the remaining paper as the sheet stack on the desk and the popular model on the counter board. The seated HUD keeps the fold counters and buttons (needed for discoverability; restyle only). The hint "WASD/방향키로 걸어…" is the Core `GameTexts.WalkHint` (`Core/Texts/GameTexts.cs:30`), still valid. Add a Runtime-only "마우스로 둘러보기" line in `UI/WorkshopTexts.cs` (no Core change). |
| **CONTENT_SPECS §6** | The south wall becomes full height (2.5 m) with the door in it, and a ceiling is added (first person looks up). The character is no longer drawn. The walking camera paragraph is replaced. Add a light list (desk lamp spot with shadow, hearth point with flicker and shadow, 2 or 3 candles without shadow, weak blue moonlight through the window, ambient about 0.08 to 0.12 warm). Add a surface list (brick walls, plank floor, dark beams). Positions of interact points are unchanged. |

### 1.2 Contract changes (INTERFACE_CONTRACTS)
- **C-180 RoomMotion: no change.** The Runtime converts `move_world = Rotate(yaw) · (A/D, W/S)` and calls `Step` as now. Statement to add to C-193: "InputFrame.Move stays world (east, north) after conversion", or add a separate `InputFrame.LocalMove`. This is the architect's choice.
- **C-191 FoldTable**: one small addition, `public Vector3 PaperToWorld(Vector2 paperPoint)` (needed to place hands and the in-world price/stack props; it uses the existing internal `_space`). Optionally, private orbit limits. The rest is unchanged.
- **C-192 BookPanel**: API unchanged. Styling only (parchment background in `Draw`), optional.
- **C-193 OrigamiApp / CameraRig / CharacterView / WorkshopView** (main change):
  - `InputFrame`: add `Vector2 Look` (mouse delta in pixels or degrees, filled by `InputReader` from `Input.GetAxisRaw("Mouse X"/"Mouse Y")`, which works while the cursor is locked; `mousePosition` deltas do not).
  - `OrigamiApp`: add `CharacterPitch`. `CharacterYaw` now comes from look, not from the move direction (currently `OrigamiApp.cs` sets `_yaw = Atan2(move)`). Movement is converted from local to world axes. Cursor lock state is owned here (or in `InputReader`), driven by Mode/Overlay.
  - `CameraRig`: `WalkOffset`/`LookOffset`/`FollowSharpness` are replaced by `EyeHeight` (about 1.5) and FOV 70. Walking pose = (x, EyeHeight, z) with `Euler(pitch, yaw, 0)`, with no follow lag (lag in first person causes nausea). The seated 0.5 s smoothstep is kept. `WalkNearClip` 0.1 → 0.05 is optional.
  - `CharacterView`: removed from the build (or kept unreferenced until cleanup). `ApplyCameraCutaway` and `WorkshopView.UpdateCutaway` (door) are deleted. In their place comes a new `HandView` (seated only, reads `Table.Gesture`/`IsDragging` plus `PaperToWorld`).
  - `WorkshopView`: adds `Lights` (desk lamp, hearth and candles with deterministic flicker from `dt`), ceiling, full south wall, textured materials, and diegetic props (`CalendarView`, `SheetStack`, `PriceTags`, `CounterBoard`, `DeskBook`), all refreshed from `GameSnapshot` in `Refresh`. These can be separate components owned by WorkshopView.
- **C-194 OrigamiGui**: HUD content and layout change (coin + money, crosshair, styled panels). `VisibleLines` stays the test hook. `PointerOverGui` is unchanged.
- **C-195 / ARCHITECTURE §14**: allow textured PBR models (albedo, normal and roughness maps), and decide the import rules for normal maps (`TextureImporterType.NormalMap` by filename suffix in `Editor/ArtImportRules.cs`) and the smoothness rule (currently fixed at 0.15). Raise or re-confirm the 30 MB budget. **§14.5 forbids `RenderSettings.fog`** because of variant stripping. Keep that, and fake depth with darkness instead. A bloom/vignette pass is not possible with packages: there is no post-processing package in `Unity/Packages/manifest.json`. It would need a custom `OnRenderImage` shader in `Resources/`, which is an architect decision with CI risk. The cheap alternative is additive or alpha "glow cards" (code-generated radial texture on `Sprites/Default`) around flames and lamps.
- `Unity/ProjectSettings/` holds only `ProjectVersion.txt`. QualitySettings and InputManager are Unity defaults generated at CI import. The default InputManager has "Mouse X/Y", and the default quality levels allow realtime shadows. The architect must confirm both (or commit explicit settings, which is an architect-only change).

### 1.3 Code impact
**Core untouched:** `Core/**` (Room, Screens, Game, Folding, Recognition, Book, Texts, Catalog, Economy, Tutorial).

**Runtime files changed:**

| File | Change | Size |
|---|---|---|
| `Scripts/Gameplay/InputReader.cs` (74 lines) | mouse look delta, cursor lock helper | S |
| `Scripts/Gameplay/InputFrame.cs` | `Look` field | XS |
| `Scripts/Gameplay/OrigamiApp.cs` (279) | yaw/pitch state, local→world move, lock policy, drop character/cut-away calls | M |
| `Scripts/Gameplay/CameraRig.cs` (171) | first-person walking pose, keep the seated blend | M |
| `Scripts/Gameplay/CharacterView.cs` (365), `CharacterClips.cs` (184) | delete or disconnect (file deletion must be in the task) | S |
| `Scripts/Gameplay/WorkshopView.cs` (629) | night lighting, full walls and ceiling, textures, remove cut-away, new props | L |
| new `Scripts/Gameplay/HandView.cs`, `DiegeticViews.cs` (calendar, sheet stack, tags, board, desk book) | new | M+M |
| `Scripts/Folding/FoldTable.cs` (753) | `PaperToWorld`, optional orbit clamp | XS |
| `Scripts/UI/OrigamiGui.cs` (515), `WorkshopTexts.cs` | coin HUD, crosshair, wooden or parchment skin, hint | M |
| `Scripts/Book/BookPanel.cs` | parchment background (optional) | XS |
| `Scripts/Systems/ArtKeys.cs`, `Materials.cs` | new keys; a textured lit material helper if code-built walls use textures | S |
| `Editor/ArtImportRules.cs` | normal-map rule (architect) | S |

**Tests to rewrite (PlayMode only):**
- `Tests/PlayMode/Workshop/WorkshopMovementTests.cs` (196 lines, F-002, 13 character/camera refs): AC numbers stay, the input semantics change.
- `WorkshopModeTests.cs` (265, 8 refs): seated/stand camera.
- `WorkshopArtTests.cs` (466, 37 refs): character model, Legacy clips, cut-away, sun and lamp all go and are replaced by light, prop and hand checks.
- `WorkshopSmokeTests.cs` (8 refs).
- `AssetPipeline/AssetPipelineTests.cs` (18 refs to the Crafter sample; the `Characters/Crafter` asset is used as the animated pipeline sample since the ORIGAMI-019 decision). Keep Crafter for the pipeline test, or switch the sample to the hands FBX.
- `WorkshopScreensTests.cs`: HUD line expectations.

46 `[Test]`/`[UnityTest]` cases are in `Tests/PlayMode/Workshop/`, and roughly half touch camera or character. The FoldTable and Book PlayMode tests and all EditMode tests stay.

### 1.4 Effort
About **6 implementation-side tasks**: design 1, architecture 1, content 1, developer 3, plus 1 cleanup task after the playtest. Each goes through review and QA as usual. The diegetic book with real page textures is deliberately left out (phase B).

### 1.5 Risks
- **Mouse-look with IMGUI.** IMGUI buttons need a free cursor, so lock only in Walking with no overlay. Every transition (E to sit or read, Esc pause, settlement overlay, focus loss) must unlock, and re-entering Walking must re-lock. A forgotten unlock means stuck buttons. Mitigation: one `CursorPolicy(mode, overlay, focused)` pure function with a table-driven PlayMode test (it does not need real lock state in batch mode). Option: "hold right mouse to look" instead of lock, simpler but less ForgeTax-like.
- **Motion sickness.** Mitigations: FOV 70 to 75, no camera lag or bob, pitch clamp, sensitivity constant. The room is small (8 × 6 m) and walking speed 3 m/s (Core). This is a user playtest item; CI cannot judge it.
- **Seated transition.** It goes from 1.5 m eye height to a 0.44 m orbit (a large swoop). It is acceptable at 0.5 s, but test that the blend never passes through the table (it lerps straight, chair at z 0.8, paper at z 1.6, so it stays above the top). Keep `SeatedNearClip` 0.01.
- **Darkness against readability.** The paper must stay readable (blue front / white back, `WorkshopView.cs:61-62`). A shadow-casting desk lamp aimed at the paper is the main light while seated. The crease lines and green snap overlays are unlit (`Materials.Unlit`), so they still read.
- **Built-in forward lighting cost.** Each extra pixel light adds a pass, and point-light shadows render 6 faces. Budget: 1 shadowed spot (desk), 1 shadowed point (hearth), the rest unshadowed. Default `pixelLightCount` is not in the repo (defaults); confirm.
- **Variant stripping.** No fog, as now. Textured Standard materials with normal maps add variants. These are included because the materials live in `Resources` models (§14.5). Verify in the Windows build (CI `unity-build`).
- **Visual quality is not CI-verifiable.** OnGUI and rendering are not drawn in batch mode (DECISIONS 2026-11-27, "OnGui… Inconclusive"). Acceptance of the look is a user playtest. Keep tests structural: light count and types, intensities in range, props present, materials have textures.
- **Assets.** Poly Haven 1k models are 1.6 to 4.6 MB each, and some are huge (`wooden_candlestick` 9.5 MB, `Lantern_01` 14.2 MB, measured from `api.polyhaven.com/files`). Re-encode to ≤ 1024 or 512 px JPG with PIL (available: Pillow 13.0.0) to stay within the 30 MB budget, or raise the budget with a recorded decision. Mixing Poly Haven photoreal props with Kenney flat models clashes, so pick one style per room (see §4).

### 1.6 Fit with "직접 손으로 종이를 접는 느낌"
Strong. The player's own eyes walk to the desk and settle over the paper, with no cut from a doll to a desk view. With low-poly hands that pinch the grabbed corner and follow the drag (`FoldTable.Gesture` already exposes grab and drop), the fold reads as your hands. The desk lamp pool of light makes the paper the brightest object on screen, which is the ForgeTax "anvil under the light" composition (`t_ss2`).

## 2. Option 2: keep third person, better character and the same lighting/material upgrade

**Concept.** The quarter view stays. The chibi is replaced with a better-proportioned CC0 character: Quaternius "Universal Base Characters" / "Ultimate Modular Characters" are candidates, not download-tested here, and kenney.nl and github.com are blocked. Apply the same night lighting and textures. The camera could come lower and closer (for example offset (0, 3.2, −3.2)) to feel more intimate.

### 2.1 Spec changes
F-002 AC-06 (new camera offset, if changed). F-013 AC-03 (HUD restyle only). CONTENT §6: character description, light list, surfaces. The south wall stays low (0.5 m) or becomes a cut-away, so the diorama keeps showing a "missing wall", which works against the closed, dark-room feel. F-010/F-011 diegetic tags are optional. **No F-003/F-005/F-007 AC changes.** All [Core] ACs are unchanged.

### 2.2 Contracts and code
- Contracts: C-193 `CameraRig.WalkOffset` value (if changed). `CharacterView` internals (new model key, clip names, sit pose).
- Runtime: `CharacterView.cs`, `CharacterClips.cs`, `WorkshopView.cs` (lighting, textures), `CameraRig.cs` (constants), `Systems/ArtKeys.cs`.
- Tests: `WorkshopArtTests.cs` (character key, clips, front and height), `AssetPipelineTests.cs` (sample), and camera-offset asserts in `WorkshopMovementTests.cs` if the offset changes.

### 2.3 Effort
About **4 tasks**: design 1 (small), content 1 (character plus surfaces), developer 1 or 2, docs folded into architect cleanup ORIGAMI-020.

### 2.4 Risks
A new skinned character repeats the ORIGAMI-019 problems: the "character 1.6 cm" review rejection, foot float of about 0.2 m when seated, foot sliding (PROGRESS 2026-11-28 playtest list). A realistic-proportion character seen from 6 m still looks small and toy-like. The reference look (close, dark, first person) is not reached.

### 2.5 Fit with the core wish
Weaker. You watch a figure sit down, then cut to the same desk view as option 1. The folding feel is identical once seated, but nothing ties the hands on the paper to "me".

## 3. Recommendation

**Option 1 (first person, night lantern workshop).** The reasons:
- The user explicitly chose it (DECISIONS 2026-11-29).
- It is the reference's defining trait.
- It deletes the weakest asset (the character) instead of trying to fix it.
- It adds continuity into the folding view, which is the user's core wish.
- It keeps Core and every [Core] AC unchanged.

Extra cost compared with option 2 is about 2 tasks (input/camera plus diegetic props), all in Runtime and PlayMode tests.

Order inside option 1: atmosphere (lighting, textures, closed room) gives most of the "not crude" effect. First person removes the character problem. Diegetic UI and hands are the polish. Ship a playtest build after T4 and T5, before T6, so the user can redirect early.

## 4. Asset direction (for the content task)
- **Style choice:** "painted or worn stylised low-poly with textures" (ForgeTax). Two workable sources:
  - (a) **Poly Haven** (CC0, reachable; URLs tested). For example, `https://dl.polyhaven.org/file/ph-assets/Models/fbx/1k/WoodenTable_02/WoodenTable_02_1k.fbx` returned HTTP 200 (application/octet-stream). Candidates with measured 1k FBX + texture totals: `WoodenTable_02` 1.6 MB, `drawer_cabinet` 1.8 MB, `painted_wooden_cabinet` 2.4 MB, `wooden_stool_01` 2.8 MB, `vintage_oil_lamp` 2.9 MB, `wooden_bookshelf_worn` 4.3 MB, `old_bed_frame` 4.6 MB. These are photoreal, so they should replace all Kenney furniture rather than mix with it.
  - (b) Keep the Kenney shapes but put real textures on room surfaces (Poly Haven/ambientCG brick and planks; `api.polyhaven.com/assets?t=textures&c=brick` lists 108 brick textures). The flat furniture then sits in a textured, darkly lit room. This is cheaper, but the furniture stays "toy".
  - Recommend (a) for the 6 or 7 hero objects the player sees up close in first person: desk, chair or stool, bookshelf, bed, counter cabinet, oil lamp, candles. Use (b) surfaces for walls, floor and ceiling beams. Re-encode textures to 512 to 1024 px JPG. Target ≤ 20 MB added, which needs a budget decision if it goes over 30 MB in total (current Art folder: 2.4 MB measured with `du`).
- **Hands:** OpenGameArt "Low Poly Arms (Rigged)", License CC0 (page field checked), `https://opengameart.org/sites/default/files/arms_low_poly_rigged.zip` was downloaded (307,581 B). It contains `arms_low_poly.fbx` (46,844 B), `Hand Texture.png` and a `.blend`. The pipeline import has not been tested yet. The fallback is a code-built mitten from `MeshFactory` capsules. A second candidate is "fps arms (rigged only)", CC0, a `.7z` archive (needs extraction tooling).
- CREDITS: record per-file source URL, licence evidence and bytes, as in ORIGAMI-018.

## 5. Proposed task DAG (studio workflow)
ORIGAMI-020 (BACKLOG, architect docs cleanup) is absorbed into T2.

```
T1 game-designer ──► T2 architect ──┬─► T3 content-designer ──┐
                                    └─► T4 developer (FP) ────┴─► T5 developer (night room) ──► [user playtest] ──► T6 developer (diegetic+hands) ──► T7 content-designer (cleanup)
```
T3 and T4 can run in parallel: their file scopes are disjoint, and T4 needs no new assets. T5 is serial after both, because it touches `WorkshopView.cs` and the Workshop tests that T4 also edits.

| ID | Agent | file_scope | Acceptance criteria (testable) | Verify | Dep |
|---|---|---|---|---|---|
| **T1** ORIGAMI-021 "1인칭·밤 공방 연출 기획" | game-designer | `Games/Origami/Docs/design/` | GAME_DESIGN "시점과 공간"/"하루 진행"/"범위" rewritten for first person and the night workshop. F-002 rewritten (local WASD, mouse look, pitch clamp ±80°, eye height, FOV, cursor lock table) with numeric [Unity] ACs. F-003 AC-05/06, F-007 AC-06, F-010 AC-06, F-011 AC-07 and F-013 AC-03 updated as in §1.1. CONTENT §6 gets the full south wall, ceiling, light list, surface list and diegetic prop list (calendar, sheet stack, price tags, counter board, desk book, coin HUD). Every [Core] AC is byte-identical: `git diff` shows no change to [Core] lines, which the reviewer checks. Motion-sickness mitigations are listed. | review | – |
| **T2** ORIGAMI-022 "1인칭·조명·질감 기술 설계 (+020 정리)" | architect | `Games/Origami/Docs/tech/`, `Games/Origami/Unity/Assets/Game/Editor/ArtImportRules.cs` | C-193 updated (`InputFrame.Look`, local→world rule, `CharacterPitch`, `CameraRig.EyeHeight`/FOV, `CursorPolicy` pure function, CharacterView removal, `HandView`, WorkshopView diegetic and light API). C-191 `PaperToWorld`. C-194 HUD. ARCHITECTURE §6/§7 (first-person camera table, light budget: ≤ 2 shadowed lights, no fog, glow cards; post-processing shader yes or no with reasons). §14 texture/normal-map import rule implemented in ArtImportRules, and the art budget re-decided. The InputManager/QualitySettings defaults are confirmed (or settings are committed). ORIGAMI-020 items closed. | review, unity-compile, unity-playmode (pipeline tests still pass) | T1 |
| **T3** ORIGAMI-023 "밤 공방 에셋 선정·가져오기 (CC0)" | content-designer | `Games/Origami/Unity/Assets/Game/Art/` | 6 or more hero props plus brick, plank and beam surfaces plus a hands model, all CC0, with evidence in CREDITS (URL, licence field, bytes). Each texture ≤ 1024 px. Added size ≤ the T2 budget. ASSETS.md fit table against `RoomLayout` boxes (table top 0.75, counter top 1.0). `check_meta.py` OK. Import has 0 errors in CI. Kenney/Crafter files are not deleted here. | review, unity-compile, unity-playmode, unity-build | T2 |
| **T4** ORIGAMI-024 "1인칭 이동·시점·상호작용" | developer | `Scripts/Gameplay/{InputReader,InputFrame,OrigamiApp,CameraRig,CharacterView,CharacterClips}.cs`, `Scripts/UI/`, `Tests/PlayMode/Workshop/{WorkshopMovementTests,WorkshopModeTests,WorkshopSmokeTests,WorkshopScreensTests,WorkshopRig}.cs` (all under `Games/Origami/Unity/Assets/Game/`) | All new F-002 [Unity] ACs pass with injected `InputFrame` at fixed dt (for example, facing east W 1 s → x +3.0 ±0.15; D 1 s → z −3.0 ±0.15; look clamp). The CursorPolicy table test covers every Mode × Overlay. F-003 AC-05/06 pass (crosshair, highlight, stand-up pose). The character model is no longer instantiated, and CharacterView/CharacterClips are deleted (the task permits it). There is no Core diff (`git diff --stat Unity/Assets/Game/Core` is empty). EditMode, PlayMode and the build all pass. | review, core-tests, unity-compile, unity-editmode, unity-playmode, unity-build | T2 |
| **T5** ORIGAMI-025 "밤의 등불 공방: 조명·질감·닫힌 방" | developer | `Scripts/Gameplay/WorkshopView.cs`, `Scripts/Systems/`, `Tests/PlayMode/Workshop/WorkshopArtTests.cs`, `Tests/PlayMode/AssetPipeline/` | T3 models are placed and fitted to the Core boxes (fallback to code meshes stays). Full south wall with door, plus ceiling, and the cut-away is removed. Lights follow CONTENT §6: ≤ 2 shadowed lights, deterministic flicker, ambient within the specified range. The window goes dusk→night by sheets used. Paper under the desk lamp has the highest luminance of the seated view: test that the lamp cone contains the paper centre. Tests assert light count, types and ranges, texture presence and props. Windows build passes. A playtest build is published for the user. | review, core-tests, unity-compile, unity-editmode, unity-playmode, unity-build | T3, T4 |
| **T6** ORIGAMI-026 "디제틱 UI와 손" | developer | new `Scripts/Gameplay/{HandView,DiegeticViews}.cs`, `Scripts/Folding/FoldTable.cs` (PaperToWorld only), `Scripts/UI/OrigamiGui.cs`, `Scripts/Book/BookPanel.cs` (skin only), `Tests/PlayMode/{Workshop,FoldTable}/` | Calendar shows the crossed days = Day−1 (snapshot driven). The sheet stack count = remaining sheets. Price tag per displayed slot = the counter panel price. The counter board shows the popular model name. The desk book opens BookPanel. While dragging, the hand position = `PaperToWorld(drop)` ±0.01 m and is hidden when not seated. Walking HUD = coin + money (`VisibleLines`). F-005 AC-17/18 still pass. | review, core-tests, unity-compile, unity-editmode, unity-playmode, unity-build | T5 + user playtest of T5 |
| **T7** ORIGAMI-027 "미사용 에셋 정리" | content-designer | `Games/Origami/Unity/Assets/Game/Art/` | Unused Kenney models and `Characters/Crafter.fbx` (1.6 MB) are deleted (explicitly permitted), unless the pipeline test still needs an animated sample: then the hands FBX takes over and AssetPipelineTests is updated in the same task (scope + `Tests/PlayMode/AssetPipeline/`). `check_meta.py` OK, CREDITS updated. | review, unity-playmode, unity-build | T6 |

Things the Orchestrator should record in DECISIONS when planning:
- [Core] ACs are frozen for this presentation change.
- The cursor is locked only in Walking with no overlay.
- No fog, and no post-processing package.
- Glow cards instead of bloom, unless T2 approves a custom shader.
- One style per room (Poly Haven props + textured surfaces; Kenney retired).
- A playtest checkpoint between T5 and T6.
