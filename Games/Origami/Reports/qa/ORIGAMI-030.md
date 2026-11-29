# QA ORIGAMI-030: CC0 sound set (3 MB or less)

- QA: qa-engineer, 2026-11-29
- Commit under test: 7eb7396 (merge of ORIGAMI-030 into `claude/serene-fermat-4bwjlo`). Unity CI judged from run 46239601161
  (head 6c50b1e, a descendant of 7eb7396; see `Reports/build/ORIGAMI-030.md`).
- Review: APPROVED (re-review of fix pass 1, `Reports/review/ORIGAMI-030.md`).
- **Result: PASS**. All 3 acceptance criteria hold. No Critical, High or Medium bugs. One Low observation (O-1).

## Verification run (independent)
| Command | Result |
|---|---|
| Key list vs CONTENT §6.9 / C-197 (python: 15 ids x variant count -> expected file set vs `Resources/Audio/*.ogg`) | 15 ids, 28 expected, 28 present, **missing none, extra none**. Loops `amb_room.ogg`, `amb_fire.ogg`; one-shots `<id>_<n>.ogg`, n = 1..Variants. Folder `Assets/Game/Audio/Resources/Audio/` = `SoundBoard.ResourcesFolder` "Audio/". No other `Resources/Audio` folder in the project |
| `du -cb Audio/Resources/Audio/*.ogg \| tail -1` | **539,464 B** (with metas 541,144 B); budget 3,000,000 |
| `ffprobe` on all 28 files | 28/28 `vorbis, 44100 Hz, 1 ch`; loops 24.000 s / 12.000 s (>= 10 s); one-shots 0.151 s (book_1) to 1.460 s (sleep_1) |
| CREDITS.md byte column vs file sizes (python) | 28 rows, 0 mismatches; every row has source id, original file, changes; 11 sources each with title, author, page, licence, pinned download |
| `curl` on 4 OpenGameArt pages (fireplace-sound-loop, various-paper-sound-effects, 50-rpg-sound-effects, the-shop) | each shows "License(s): CC0"; Author = PagDev, Luckius, Kenney, LEGIT Audio, matching CREDITS |
| ffmpeg decode + numpy, Max100 (loudest 100 ms RMS) for 3 ids | step -22.11/-21.99/-22.06/-22.07 (spread 0.12 dB); paper_fold -20.38/-20.29/-20.14 (0.24 dB); coin -23.70/-23.36/-23.78 (0.42 dB). Peaks <= -1.39 dBFS, no clipping. Matches the re-review |
| Loop seam, amb_fire (decoded PCM) | last->first step 0.0991, clip p99.9 step 0.0922, test limit 0.1855 (seam uses 0.53); tail/head RMS (0.1 s) 0.84; peak -3.09 dBFS. amb_room: step 0.0016 vs limit 0.0164, tail/head 1.05. No click |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| Unity CI run 46239601161, job `unity (Origami)` | compile OK (0 `error CS`), EditMode 798/798, PlayMode AudioSet 31 passed + 1 inconclusive (see below), no audio import warnings |

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | 15 sounds of CONTENT §6.9, CC0, licence checked per page | **PASS** | 15 ids / 28 files exactly; all 11 sources OpenGameArt CC0 (reviewer checked all 11, QA re-checked 4 independently) |
| 2 | §14.10 rules (format, folder, keys, size), total <= 3 MB, CREDITS, loops seamless | **PASS** | mono 44.1 kHz Vorbis, keys per C-197, 0.54 MB, CREDITS complete and byte-exact, seams measured offline (above) |
| 3 | Tests/PlayMode/AudioSet: all keys load, length, channel range; Unity CI passes | **PASS** | CI: `AudioSetTests` 32 tests, 31 passed, 0 failed, 1 inconclusive (`LoopsAreSeamless`). All 26 `OneShotLoadsMonoInRange`, both `LoopLoadsMonoAtLeast10Seconds`, `ListHas15IdsAnd28Files`, `FolderHoldsExactlyTheSetWithinBudget`, `EveryFileIsCreditedAsCc0` passed |

### Seam test inconclusive in Unity
`LoopsAreSeamless` was Inconclusive with the message:
"Loop seam not checked, clip sample data unavailable in this environment: amb_room: loadType CompressedInMemory, GetData needs
DecompressOnLoad; amb_fire: loadType CompressedInMemory, GetData needs DecompressOnLoad".
Recorded as **seam not verified in Unity**. The seam is verified offline (QA and reviewer numpy measurements above). Inconclusive
does not fail the job, and no seam assertion failed.

## Observations
### O-1 (Low, not a product defect): the Unity seam check never runs under the default import
- The reason given is not a missing audio device. Unity's default AudioImporter picked `CompressedInMemory` for the two loops
  (24 s / 12 s). The review assumed `DecompressOnLoad` (review §6–7). So `LoopsAreSeamless` is Inconclusive on every machine,
  not only in headless CI. It will not catch a later seam regression in Unity.
- Impact: none for players. CompressedInMemory is a fine runtime choice for long loops and uses less memory than the review's
  estimate of about 3.2 MB decoded PCM. Vorbis looping is not affected.
- Possible follow-up (optional): an architect `OnPreprocessAudio` rule (§14.10) forcing DecompressOnLoad for the loops, or move
  the seam check into a Tools~ offline script. Not required for this task.

## Unrelated failure in the same CI run
`Origami.Tests.PlayMode.ArtSet.RoomArtTests.Model_Loads_WithRenderers_AndNativeSize(PropsSmall/Spectacles)` failed
("bottom should rest on y = 0", min y -0.0231). This test and asset belong to **ORIGAMI-026**, not 030 (no 030 file is involved).
It made the test step exit with code 2, so the Windows build and the screenshots job were skipped / failed (artifact not found).
ORIGAMI-030's verify items are review, unity-compile, unity-editmode and unity-playmode; **unity-build is not one of them**.
Following the Orchestrator's instruction, this run is accepted as evidence for 030: compile, EditMode, AudioSet tests and audio
imports are all clean. A fix for the Spectacles lift is already on the branch (28a4c58, ORIGAMI-026 fix 1).

## Tests added
None. The existing `Tests/PlayMode/AudioSet/AudioSetTests.cs` covers the testable criteria; QA did the loudness and seam checks offline.

## Not tested
- How it sounds to a player (F-014 AC-06 playtest), including the 12 s creak repeat in `amb_room`.
- The loop seam inside Unity (O-1); only offline.
- Playback through SoundBoard (wiring is ORIGAMI-031).
- Windows player build containing the audio (build skipped in this run because of the 026 test; not a 030 verify item).
