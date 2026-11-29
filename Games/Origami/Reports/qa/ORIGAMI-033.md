# QA ORIGAMI-033 — tech doc sync + audio loop import rule

- QA: qa-engineer. Branch `claude/serene-fermat-4bwjlo`, merge 34056e2 (commits e63c1c3, e39693b, 5269cc1). Review: APPROVED_WITH_WARNINGS (W-1, N-1 open, non-blocking).
- **Result: PASS** → COMPLETED.

## Commands
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` on a clean worktree of 34056e2 | OK (the shared working tree shows missing metas only for the developer's uncommitted ORIGAMI-029 files `Scripts/World/`, `Tests/PlayMode/World` — not this task) |
| `git diff --stat f1a6ebd 34056e2 -- Games/Origami/Unity` | only `Editor/AudioImportRules.cs` (+ `.meta`) |
| Unity CI run 46249633800 (head 34056e2) | success — see `Reports/build/ORIGAMI-033.md` |

## Independent doc spot-checks (against code at 34056e2)
1. ARCHITECTURE §7 light table vs `Systems/NightLights.cs`: DeskLamp (1.95,1.22,1.95) 1.3/3.0/70° shadowed; LampGlow (1.95,1.05,1.95) 1.85/3.5 shadowed; Fireplace (−3.85,0.45,−1.4) 3.0/7.5 unshadowed ±0.15 0.5–2 Hz seed 6; Lantern (3.3,2.0,−2.3) 2.3/3.5; Candle (−3.85,1.25,2.7) 2.0/3.5 ±0.08 1–3 Hz seed 4; Teal (2.5,2.45,−1.9)→(2.5,1.0,−2.3) 0.8/3.0/30°; colours #FFB36B/#FF8A3D/#FFC27A/#FFA552/#6FB7C8; pixel lights 6, max shadowed 2, shadow distance 12, strength 0.9, reflection 0.1, ambient #0A0806, probe (0,1.25,0) 8×2.5×6 128 px intensity 0.8 — **match**.
2. ARCHITECTURE §7 post table vs `Systems/PostVolume.cs`: exposure 0.75, temperature 5, saturation −10, bloom 1.5/1.5/0.5, vignette 0.4/0.4 #090604, AO 0.3/0.25, priority 10, layer 0 — **match**.
3. §5 "0.6초" vs `CameraRig.BlendDuration = 0.6f` — **match**.
4. C-198 pose table (11 rows) vs `ShotPoses.All`: names, order and coordinates (door, desk, seated, counter, bed day 2, desk_nopost, desk_deferred, seated_deferred, walk_start, fireplace, door_inside; TableTop (2.5,0.8,1.6)) — **match**.
5. C-193: `WorkshopView.Tick(float dt)` public, `CursorPolicy.Locked(mode, overlay)`/`Apply(bool)` public static, `OrigamiApp.WalkedLastFrame` internal — **match**.
6. C-197 index row "031 (파일 030, 가져오기 규칙 033)", §14.10/A2-31 describe `AudioImportRules` as implemented — **match**.

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | §7 / C-190 real light & post values, 0.5→0.6 s, shadow allocation recorded | PASS | spot-checks 1–3; §7 "그림자 배분 결정" + A2-30 |
| 2 | Public API differences from 025/027/028 reflected | PASS | spot-checks 4–5; review list of C-190/C-191/C-193 members |
| 3 | No code change (except Editor import rule) | PASS | diff stat: only `Editor/AudioImportRules.cs` + meta under `Unity/` |
| 4 | amb_* imported DecompressOnLoad so the seam test really runs in Unity; §14.10/C-197 task numbers fixed | PASS | CI: `AudioSetTests.LoopsAreSeamless` **Passed** (was Inconclusive "loadType CompressedInMemory"); the test requires loadType DecompressOnLoad + GetData + seam check for amb_room/amb_fire. Task numbers: spot-check 6 |

## Regression
EditMode 798/798 (unchanged). PlayMode 338: 336 passed, 0 failed, 2 inconclusive (only the known OnGUI batch-mode cases; 1 fewer inconclusive than run 53). Windows build OK.

## Bugs
None.

## Tests added
None. W-1 (`AudioImportRules.IsLoopPath` unit cases) deliberately not added here: it would need another CI run; recommended for a later task (`Tests/EditMode/ArtImport/`, cases loop / one-shot / subfolder / wrong case / backslash / null).

## Untested areas
- `IsLoopPath` edge cases (subfolder, case, backslash) are covered only by code reading, not by a test (W-1).
- Runtime memory of the decompressed loops (≈3.2 MB per review estimate) not measured.
- N-1: the stated reason Unity defaults to CompressedInMemory remains an inference.
