# Review ORIGAMI-053 (round 1): v3 content: `hit`/`lamp_out` sounds, book colours, book descriptions

Result: **APPROVED_WITH_WARNINGS**
Base: bf530d3 · reviewed commits: 920e466, 9c5b96d · branch claude/serene-fermat-4bwjlo

## Verification run
| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-053` | OK |
| `verify_core.sh Origami` | PASS (1172/1172) |
| `check_meta.py Games/Origami/Unity` | OK |
| `Docs/design/tools/check_content_tables.py` | 41/41 tables, OK |
| `ffprobe` on all 31 .ogg | all vorbis, 44.1 kHz, **mono**; hit_1 0.250 s, hit_2 0.210 s, lamp_out_1 0.760 s |
| `ffmpeg volumedetect` (mean/peak dB) | hit_1 -24.2/-6.5, hit_2 -23.4/-6.2, lamp_out_1 -26.0/-10.0; existing one-shots -21.7..-31.7 mean, so the new files sit inside the existing spread |
| `du -cb *.ogg` | 561,361 B (budget 3 MB), matches CREDITS total |

## Checklist
1. **Spec / AC**
   - §6.9: `hit` 2 variants, `lamp_out` 1 variant, files `hit_1/hit_2/lamp_out_1.ogg` follow the `<id>_<n>.ogg` key rule. `lamp_out` is mono (3D spatialisation is a runtime AudioSource setting, T12). Short one-shots, Max100 −20 dBFS like most ids.
   - CC0 credits: rows for all three files with source id (LP, RS, RD, PF; all pre-existing CC0 sources with page, author, licence, pinned download), original file, window, processing, bytes, date. Source re-check date recorded.
   - Colours: only the hex literal in `BookN.Create()` changed (6 files, one literal each; names, prices, techniques, story ids, models untouched). 7 colours, hues 10/203/40/162/277/230/343 deg. Closest pair CIE76 dE: B5/B6 20.5 (purple vs blue; previous set's closest was also B5/B6 22.7), next B1/BOSS 32.6. All distinct.
   - Brightness rule (§3.3): Runtime draws locked = colour x 0.35 (`BookColors.LockedFactor`). Shelf books B1..B6: owned luma (BT.601) min 0.375 (B6), locked max 0.210 (B3) → every owned spine is brighter than every locked one; per-book owned/locked WCAG contrast 2.59..4.43. BOSS (luma 0.300) is never shown locked. The rule holds. (The task note says "owned luma >= 0.357"; different luma weighting, conclusion is the same.)
   - Book descriptions: not changed (CONTENT §2, `V3_TEXT` untouched), allowed by the AC ("다듬은 ... 뜻 변화 없음"); check_content_tables OK.
2. **Conventions**: Core edits are literal-only, no UnityEngine. Audio pipeline extended in `Tools~/build_audio.py` (`LAYERED`) reusing the one-shot chain; README/CREDITS updated; old 28 files reported byte-identical on rebuild.
3. **Boundaries**: scope OK; no Scripts/, Tests/, Packages, ProjectSettings touched.
4. **Null/invalid**: n/a (data). All hex strings are valid `#RRGGBB`.
5. **Performance**: +21.9 KB.
6. **Duplication**: `layered()` duplicates the decode/window lines of the plain one-shot loop (small, tool-only); acceptable.
7. **Breakage**: see W-1.
8. **Tests**: Core tests unchanged and green; no colour literal is asserted anywhere (grep for old hex values: none outside reports/tasks).

## Findings

### W-1 (warning, blocks this task's `unity-playmode` item) - PlayMode audio set test will fail
- Where: `Games/Origami/Unity/Assets/Game/Tests/PlayMode/AudioSet/AudioSetTests.cs`, `FolderHoldsExactlyTheSetWithinBudget` (line ~147) and the key list behind `ListHas15IdsAnd28Files` (line ~50).
- Problem: the test asserts the folder contains exactly the 28 v2 files; the folder now holds 31 (hit_1, hit_2, lamp_out_1). `CollectionAssert.AreEqual` will fail in CI PlayMode. The developer flagged it in the task notes; the file is outside this task's scope.
- Impact: `unity-playmode` (a required verification item of ORIGAMI-053) cannot pass; any CI run on this branch will show a red PlayMode job, which can mask ORIGAMI-051 results if run together.
- Correction: the Orchestrator should have the key list extended to 17 ids / 31 files (`(hit,2)`, `(lamp_out,1)`, rename the test to the new counts) before settling unity-playmode. The qa-engineer may edit `Tests/` and can do it during QA of this task (after the ORIGAMI-051 CI run finishes, since PlayMode must not be touched now), rather than waiting for T12/ORIGAMI-054.

### I-1 (info) - colours are not literally from the §6.5 palette
- Where: CONTENT §3.3 says colours are picked "from the §6.5 palette"; the palette has no six distinct mid-tone hues, and B1 `#B5452E` and the previous v3 colours were also off-palette. The new set keeps the warm, slightly muted look. No change needed; the designer may want to note the chosen hexes in CONTENT §3.3 later (not in this task's scope: only the §2 description column is allowed).

### I-2 (info) - lamp_out 3D behaviour is runtime-side
- The file is mono as required; min 1 m / max 8 m and spatialBlend are T12 (ORIGAMI-054) work in `Scripts/Audio/`. Nothing to verify here.
