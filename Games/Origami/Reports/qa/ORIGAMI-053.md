# QA ORIGAMI-053: v3 content: `hit`/`lamp_out` sounds, book colours, book descriptions

Result: **PASS (local)**. Status: **AWAITING_UNITY** (`unity-playmode=pending`). BUG-ORIGAMI-053-1 is fixed in the test file by QA (pass 2 below). CI still has to run it.
Commits tested: 920e466, 9c5b96d (review 8512e43) · branch claude/serene-fermat-4bwjlo · QA date 2026-11-30

## Commands run
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS, 1172/1172 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 Games/Origami/Docs/design/tools/check_content_tables.py --fresh` | 41/41 tables found, OK |
| `ffprobe` / `ffmpeg -af volumedetect` on all 31 `.ogg` | see below |
| `du -cb *.ogg` | 561,361 B |
| own CIE76 dE / BT.601 luma script on 7 book hexes | see below |

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1a | §6.9 `hit` 2 variants, `lamp_out` 1 variant | PASS | `hit_1.ogg`, `hit_2.ogg`, `lamp_out_1.ogg` present. Folder has 31 files (28 v2 + 3) |
| 1b | `lamp_out` mono (3D) | PASS | vorbis 44.1 kHz, 1 ch. All 31 files are mono. The 3D AudioSource settings are runtime work (T12) and are not tested here |
| 1c | Level and length match the existing set | PASS | mean/peak dB: hit_1 -24.2/-6.5, hit_2 -23.4/-6.2, lamp_out_1 -26.0/-10.0. Existing one-shots range from -21.7 to -31.7 mean. Durations 0.250/0.210/0.760 s fall within the 0.1-2.0 s one-shot range. No clipping (peaks are at -6 dB or lower) |
| 1d | Total ≤ 3 MB | PASS | 561,361 B |
| 1e | `Audio/CREDITS.md` records CC0 | PASS | rows 68-70 give source ids (LP, RS, RD, PF are all CC0 source rows), original file, time window, processing, bytes (these match `stat`), date. The re-check of the sources is recorded on line 10 |
| 1f | `check_meta` OK | PASS | OK; the 3 new `.ogg.meta` files are present |
| 1g | 7 distinct book colours | PASS | `#B5452E #3A7CA5 #C9952F #2F8A6E #8A5AA8 #4A5BB0 #8E2C48`: 7 unique. Closest pair B5/B6 has CIE76 dE 20.5, so they are clearly distinct |
| 1h | Owned and locked spines differ in brightness (§3.3) | PASS | locked = colour x 0.35 (`BookColors.LockedFactor`). Shelf B1..B6: owned luma min 0.375, locked luma max 0.210, so every owned spine is brighter than every locked one. BOSS is not on the shelf |
| 1i | Book descriptions equal CONTENT and `V3_TEXT`, meaning unchanged | PASS | descriptions were not changed: the diff touches only the 6 hex literals in Core. `check_content_tables --fresh` OK |
| 1j | Core tests still pass | PASS | 1172/1172 |
| 2 | check_scope OK; verify_core PASS; `.meta` present | PASS | implementer scope OK (review report). verify_core and check_meta above |
| - | `unity-playmode` | PENDING | CI not run. The test list was updated in pass 2 (BUG-ORIGAMI-053-1 fixed in the test) |

## Bugs
### BUG-ORIGAMI-053-1: PlayMode audio-set test still expects the v2 set (Medium)
- Affected feature: F-014 audio set / `unity-playmode` verification
- Severity: Medium. Gameplay is not affected. The test data is stale and blocks the CI item.
- Preconditions: branch at 9c5b96d or later.
- Steps: run the Unity PlayMode tests (`AudioSetTests`).
- Expected: the test list matches CONTENT §6.9 v3: 17 ids and 31 files, including `("hit",2)` and `("lamp_out",1)`.
- Actual: `Tests/PlayMode/AudioSet/AudioSetTests.cs` `Sounds` still lists 15 ids. `FolderHoldsExactlyTheSetWithinBudget` does `CollectionAssert.AreEqual(expected 28 names, actual 31 names)`, so it fails. `ListHas15IdsAnd28Files` keeps passing with stale counts. The new files also escape the mono/length checks in `OneShotLoadsMonoInRange` and the credits check.
- Evidence: source inspection of lines 22-27 and 147-156. The folder listing shows 31 `.ogg` files. This was also flagged in the task notes and as review W-1.
- Reproducibility: deterministic (by code reading; CI has not run it yet).
- Status: **fixed in the test file (QA pass 2)**, waiting for CI.
- Fix: add `("hit", 2), ("lamp_out", 1)` and update the counts to 17 / 2 / 29. This is a Tests/PlayMode file. QA did not edit it now because the ORIGAMI-051 CI run is in progress and Tests/PlayMode must not be touched. The Orchestrator should have it updated (by QA or T12/ORIGAMI-054) before running unity.yml for this task.

## Tests added
None in pass 1 (Tests/PlayMode was frozen during the ORIGAMI-051 CI run). See pass 2.

## Pass 2 (2026-11-30): BUG-ORIGAMI-053-1 test update
Changed only `Unity/Assets/Game/Tests/PlayMode/AudioSet/AudioSetTests.cs`. No other Tests/PlayMode file was touched (ORIGAMI-052 owns Workshop/World/Audio/Book).
- `Sounds` gets `("hit", 2), ("lamp_out", 1)`, which matches CONTENT §6.9 rows 753-754 (variant counts 2 / 1).
- `ListHas15IdsAnd28Files` is renamed to `ListHas17IdsAnd31Files`. It asserts 17 ids, 2 loops and 29 one-shots. It also gets two new checks: `AllKeys` = 31, and no duplicate key. No assertion was removed or loosened.
- The new keys `hit_1`, `hit_2` and `lamp_out_1` now go through these checks:
  - `OneShotLoadsMonoInRange` (TestCaseSource): mono, 44.1 kHz, 0.1-2.0 s. The channel message now says lamp_out is 3D and must be mono.
  - `FolderHoldsExactlyTheSetWithinBudget`: exact 31-name set, ≤ 3 MB.
  - `EveryFileIsCreditedAsCc0`.
- Every expectation was checked against the real files with a script that parses the edited `Sounds` list:
  - Key list: 17 ids / 2 loops / 29 one-shots / 31 keys.
  - The expected file set equals the 31 `.ogg` files in `Audio/Resources/Audio/` (exact match), 561,361 B in total.
  - All 31 keys appear in `Audio/CREDITS.md` as `` `<key>.ogg` ``.
  - `ffprobe`: all 29 one-shots are 44,100 Hz, 1 ch, 0.151-1.460 s (hit_1 0.250, hit_2 0.210, lamp_out_1 0.760). The loops are 12.0 s and 24.0 s, mono, which is in 10-30 s.
  - The importer `.meta` of the new files matches the existing ones apart from the GUID.
- Local compile: the file was compiled alone against the CI player DLLs (`ci12` Origami-windows-build `Managed/`) + NUnit 3.14 + the UnityTest stub, netstandard2.1 / C# 9 → 0 warnings, 0 errors. This compile is not a Unity run. `unity-playmode` stays pending until CI runs it.

## Untested areas
- Subjective sound character ("종이 찢어지듯", "불꽃이 훅 꺼지는"). Only the metrics and processing notes were checked.
- Runtime 3D settings for `lamp_out` (min 1 m / max 8 m, 0.70 volume) are T12 work.
- Colours as rendered in Unity (lighting) need CI or a manual look.

## Pass 3 (2026-11-30): Unity CI verification
- Run 46384796176 (head `0b65bbc`, it contains all ORIGAMI-053 commits). Job `unity (Origami)` succeeded.
- PlayMode 418 total / 416 passed / 0 failed / 2 inconclusive (only the known `WorkshopSmokeTests.OnGui_*`). EditMode 1235/1235 passed.
- AudioSetTests 35/35 passed: `ListHas17IdsAnd31Files`, `FolderHoldsExactlyTheSetWithinBudget`, mono/length checks (including `hit_1`, `hit_2`, `lamp_out_1`), and `EveryFileIsCreditedAsCc0`.
- BUG-ORIGAMI-053-1: **verified fixed**.
- Windows build artifact `Origami-windows-build` (id 15360059842).
- Details: `Reports/build/ORIGAMI-053.md`. **Final: COMPLETED** (unity-playmode = pass).
