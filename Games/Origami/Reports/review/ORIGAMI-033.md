# Review ORIGAMI-033: tech doc sync + audio loop import rule

- Reviewer: code-reviewer. Branch `worktree-agent-a7f00305cb4c907c8`, commits e63c1c3 and e39693b, base f1a6ebd.
- **Result: CHANGES_REQUESTED**. One factual inconsistency (F-1) leaves acceptance criterion 4 (C-197 renumbering) only partly met.
  Everything else is correct. The fix is a small edit to one table.

## Commands
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-033` | OK |
| `git diff --stat f1a6ebd HEAD` | Changes are limited to 4 `Docs/tech/*.md` files, the task file (status/result/notes only), and the new `Editor/AudioImportRules.cs` plus its `.meta`. No gameplay, Core, Scripts or Tests code changed |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |

## Doc statements checked against the code
- **ARCHITECTURE §7 lights**: every row of the table matches the `NightLights` constants and the `AllLights` table exactly. I checked positions, colours, intensities, ranges, spot angles, shadow flags, flicker amplitude, Hz and seed values. DeskLamp 1.3/3.0/70, LampGlow 1.85/3.5, Fire 3.0/7.5 unshadowed ±0.15 0.5–2 seed 6, Lantern 2.3/3.5, Candle 2.0/3.5 at y 1.25 ±0.08 1–3 seed 4, Teal 0.8/3.0/30. The shadow parameters (bias 0.02, normal bias 0.2, near 0.05, ForcePixel/Auto, strength 0.9) also match. So do the global settings (pixel lights 6, All/High/12/1 cascade, reflection intensity 0.1, ambient #0A0806, fog off) and the probe (8×2.5×6 at (0,1.25,0), 128 px, HDR, intensity 0.8, rendered once by script).
- **ARCHITECTURE §7 post values**: they equal the `PostVolume` constants: HighDefinitionRange + ACES, exposure 0.75, temperature 5, saturation −10, Bloom 1.5/1.5/0.5, Classic vignette 0.4/0.4 #090604, Scalable AO 0.3 with radius 0.25 at Medium quality, priority 10, layer 0. They also agree with the `Scripts/Systems/README.md` value table.
- **Other numbers**: the highlight gain (1.25, 1.145, 1.02), moon shaft and pool alpha 0.035/0.05, sky card 3.2×2.4 at 0.6 m and the NightSky constants all match `WorkshopView` and `NightSky`.
- **Shadow allocation**: the decision is recorded in §7 and A2-30 and is consistent with DECISIONS row 69.
- **0.5 s → 0.6 s fix** (§5): done, and it matches `CameraRig.BlendDuration = 0.6f`. No "0.5초" remains in the docs.
- **C-190 members**: all listed members exist with the listed signatures. These are `Materials.TemplateKey`, the property-name constants, `PaperSmoothness`, `Textured`, `PaperSheet`, `MeshFactory.Cylinder(r, h, metresPerTile, segments)`, the `RoomKit` members, `Flicker.Sample/Scale`, the `NightSky` constants and `Create*`, the `NightLights` constants, `Spec`, `Lights`, `Find`, `Create`, `CreateReflectionProbe` and `ApplyGlobalSettings`, and the `PostVolume` constants, properties and `Create`. `ArtKeys` has 14 models, 31 textures and `RemovedSetPrefixes`, as stated. (`Spec`'s public constructor is not listed; that is acceptable because the doc says values and rows are tuning knobs, not contract.)
- **C-191**: `PaperFrontMaterial`, `PaperBackMaterial` and `SheetRendererStatic/Flap` exist. The members marked "pending" really are absent from `Scripts/`: `PaperToWorld`, `TryGetPaperWorldBounds`, `AnimationEndSerial/Kind` and `PointerFrame.ScreenPosition`.
- **C-193**: `WorkshopView.Tick(dt)` exists (NaN, negative and infinite dt are treated as 0, as described). `CursorPolicy.Locked/Apply` and internal `WalkedLastFrame` exist. `WorldProps` and `Sound` are absent as stated, and so is `OrigamiGui.HudMoneyText` (C-194 says "아직 없음"). `OrigamiGui.LookHint` is an internal const, as stated.
- **C-198**: the pose table has exactly the 11 rows of `ShotPoses.All`, in tour order and with the same coordinates (`TableTop` = (2.5, 0.8, 1.6)). `RenderTextureSuffix` and `CaptureFormat` exist.
- **Renumbering**: "025 → 027" for the CharacterView removal is fixed in ARCHITECTURE §4 and C-193/C-198 (review 027 N-3). §14.10 and the C-197 section header and body now say 030 for the files and 031 for the wiring (review 030 I-1). The §13.1 mapping table matches DECISIONS row 66.

## Editor/AudioImportRules.cs (Unity 6000.3)
- `AssetPostprocessor`, `private void OnPreprocessAudio()` and `public override uint GetVersion()` are the correct message and override names.
- `AudioImporter.defaultSampleSettings` is a struct property. The code copies it, changes `loadType` and assigns it back, which is the correct pattern. It returns early when the load type is already right.
- `assetImporter as AudioImporter` with a null check is correct.
- **Path matching**: Unity's `assetPath` always uses `/` and starts with `Assets/`. The backslash normalisation is harmless. The match is ordinal and case-sensitive: the folder `Assets/Game/Audio/Resources/Audio/` exists with that exact case, and both loop files are lowercase `amb_room.ogg` and `amb_fire.ogg`. Files in subfolders are excluded. No one-shot name starts with `amb_`, so only the 2 loops are affected.
- **No conflict with ArtImportRules**: `ArtImportRules` implements no audio callback (it handles model, animation, material description and texture only). Because the audio rule is a separate class with its own version, the new rule does not change `ArtImportRules.Version` (3), so models and textures are not re-imported. Same namespace `Origami.EditorTools`, inside the Editor-only asmdef. The `cref`s resolve and there is no `Path` ambiguity with UnityEngine.
- The `amb_*.ogg.meta` files are minimal (guid only), so nothing in the `.meta` files conflicts with the rule.

## Findings

### F-1 (Medium): the contract index table still uses the planned task numbers
- **Where**: `Docs/tech/INTERFACE_CONTRACTS.md` lines 31–39, the overview table of C-190…C-198, "구현 작업" column.
- **Problem**: this table was not synced, so it now contradicts the section headers this task rewrote:
  - C-190 "026a 구현" should read 025 (and 028).
  - C-191 "`PaperToWorld`·종이 경계: 027, 애니메이션 끝: 030" should read 029 and 031.
  - C-193 "014 → 025" should read 027 → 028.
  - C-194 "014 → 025·027" should read 027·029.
  - C-195 "027" should read 029.
  - C-197 "030 (파일 029)" should read 031 (파일 030).
  - C-198 "포즈 표: 025·026·027" should read 025·027·028.
- **Impact**: acceptance criterion 4 names C-197's task numbers explicitly, and C-197's index row still says 030/029. Developers of 029 and 031 who use the index to find their contract get the wrong task IDs, which is the confusion this task exists to remove.
- **Fix**: update those 7 cells to the actual IDs, or add a note under the table that they are planned names mapped in ARCHITECTURE §13.1. Updating the cells is preferred.

### W-1 (Low): there is no unit test for `AudioImportRules.IsLoopPath`
- **Where**: `Editor/AudioImportRules.cs`.
- **Problem**: the path rule is a pure function, but nothing tests it. The only planned evidence is that CI's `AudioSet.LoopsAreSeamless` changes from Inconclusive to Pass. The task notes and §14.9 say this openly.
- **Impact**: a regression in the prefix or folder check would only show up as Inconclusive again, which is not a failure.
- **Fix** (not needed for this task): QA or a later task adds `IsLoopPath` cases (loop, one-shot, subfolder, wrong case, backslashes, null) to `Tests/EditMode/ArtImport/`. QA should confirm in the CI log that no "loadType CompressedInMemory" remains. If `GetData` still returns false in batch mode, this shows up as a different Inconclusive reason. That would be an environment problem, not an error in this rule.

### N-1 (Note): the explanation of the default load type is inferred
- The doc and code comments say Unity's default "picks CompressedInMemory for long clips". The CI log does confirm the load type that was observed (QA 030). The stated reason for it is an inference. This needs no change.

## Checklist
1. Spec/AC: criteria 1–3 are met. Criterion 4 is met except for F-1.
2. Conventions: met. Editor code is in the Editor asmdef, nothing outside scope was changed, and the new file has a `.meta`.
3. Boundaries: met.
4. Null and invalid input: the path check handles null and empty paths and the importer null check is present.
5. Performance and memory: the 2 loops use about 3.2 MB of PCM, which is acceptable. Only audio files are re-imported.
6. No duplication: met.
7. Breakage risk: none. Runtime is unaffected and `SoundBoard` does not depend on the load type.
8. Tests: see W-1.

## Re-review (fix pass 1)

- Commits checked: 8b10886 (Orchestrator, task file only) and 5269cc1 (architect).
- **Result: APPROVED_WITH_WARNINGS**. F-1 is resolved. W-1 (no `IsLoopPath` unit test) and N-1 stay open; neither blocks the task.

### Commands
| Command | Result |
|---|---|
| `git diff --stat c4620ea HEAD` | Only `Docs/tech/ARCHITECTURE.md`, `Docs/tech/INTERFACE_CONTRACTS.md` and the task file changed. The task file edits touch only status, notes and retry_count (retry_count was set by the Orchestrator in 8b10886). No code changed |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-033` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |

### F-1: overview table in INTERFACE_CONTRACTS.md (lines 31–39), fixed
- C-190 → 025/028: correct. The `MeshFactory.Quad` and `Box(size, metresPerTile)` changes came in commit 664f8bc (ORIGAMI-025). `RoomKit`, `Flicker` and `NightSky` came from 028. The type list now also names the Systems types added in 025/028.
- C-191 → 012 → 028 (paper materials), then 029 for `PaperToWorld` and paper bounds, and 031 for the animation end: correct, and matches the section text and the code.
- C-193 → 014 → 025 → 027·028: correct. 025 built the desk-corner view in `WorkshopView`, 027 the first-person change, 028 the highlight look and `Tick`.
- C-194 → 027·029, C-195 → 029, C-197 → 031 (files 030, import rule 033), C-198 poses → 025·027·028: all correct. The poses were added by 027 (`walk_start`) and 028 (`fireplace`, `door_inside`).
- No planned names (024a, 024b, 026a, 026b) remain anywhere in INTERFACE_CONTRACTS.md.

### Other leftover fixes
- **C-190 code comments**: "구현 026a" now reads "구현 ORIGAMI-025" / "구현 025", which is correct per 664f8bc.
- **C-192**: the BookPanel skin task is now 029. This matches C-194 and §13.1 (planned 027 = actual 029).
- **ARCHITECTURE §13 (ORIGAMI-014 row)**: the walking-screen HUD task is now 027·029, which is correct.
- **ARCHITECTURE §14.8**:
  - 024a/024b → 024·026: correct.
  - "계획 이름 024~030 = 실제 ORIGAMI-024~032": correct. The planned names 024a through 030, plus 028, map onto actual tasks 024 through 032 (§13.1).
- **ARCHITECTURE §14.9**: the shots task is now 025, approved, which matches DECISIONS row 67.

### Checklist
- Docs only: yes.
- Accuracy: every changed cell agrees with the §13.1 mapping, the DECISIONS rows and the git history.
- No regressions found.
