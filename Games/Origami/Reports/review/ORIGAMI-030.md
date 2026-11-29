# Review ORIGAMI-030: CC0 sound set (3 MB or less)

- Reviewer: code-reviewer, 2026-11-29
- Branch / commit: worktree-agent-a395e1d96b1a84919 @ 98a4c5f (base ba2d25c)
- **Result: APPROVED_WITH_WARNINGS**

## Verification run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-030` | OK |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735; asset-only change, Core untouched) |
| `du -cb Audio/Resources/Audio/*.ogg` | 544,606 B total, 28 files (budget 3,000,000) |
| `ffprobe` on all 28 files | all `vorbis, 44100 Hz, 1 ch`; loops 24.000 s / 12.000 s; one-shots 0.151 to 1.460 s |
| ffmpeg decode + numpy (seam, peak, RMS) | see below |
| `curl` on all 11 OpenGameArt source pages | every page shows "License(s): CC0", the Author field matches CREDITS, and each download file name appears on its page |

## Checklist
1. **Spec / acceptance criteria**
   - AC1: all 15 ids in CONTENT §6.9 are present, with the right variant counts (step 4, chair 2, paper_take 1, paper_fold 3, paper_crease 2, paper_flip 1, paper_unfold 2, paper_crumple 2, finish_chime 1, book 2, page_turn 2, coin 3, sleep 1, plus the 2 loops). That makes 28 files. Every source is OpenGameArt CC0. I checked all 11 pages myself (Kenney, rubberduck x2, Luckius, StarNinjas, OwlishMedia, Spring Spring, PWL, PagDev, LEGIT Audio, Bashar3A). The LEGIT Audio page says "CC0 only applies to the free sounds provided via opengameart.org". The files come from that OGA zip, and CREDITS records this.
   - AC2: names follow §14.10 and C-197. One-shots are `Audio/<id>_<n>` with n from 1 to the variant count. Loops are `Audio/amb_room` and `Audio/amb_fire`. The folder is `Assets/Game/Audio/Resources/Audio/`. These match `SoundBoard.ResourcesFolder` and the key rule in C-197 exactly. A SoundBoard that cycles variants from 1 to `Variants(id)` will find every file, and no file is unused. No other `Resources/Audio` folder exists in the project, so the keys cannot collide. Everything is mono (as required for 3D `amb_fire`) at 44.1 kHz, 0.54 MB in total. CREDITS.md has a row for every file with source, author, licence, changes and bytes.
   - AC3: the tests check that every key loads, plus channels, frequency, length range, seam, the exact folder contents, the budget and the credits. Unity CI results are for QA to judge.
2. **Conventions**: content and test paths only. The meta files are minimal (guid only for .ogg; folder and text metas use the standard form), and the GUIDs are new (check_meta OK). `Tools~/` is ignored by Unity and needs no meta, as in the `Art/Tools~` decision of 2026-11-29. The test uses namespace `Origami.Tests.PlayMode.AudioSet` and is covered by the existing PlayMode asmdef.
3. **Boundaries**: the test lists the keys itself rather than referencing `SoundIds`. This is deliberate: it avoids depending on code that a later task owns, and a typo in either list will fail a test.
4. **Loop seams** (my own analysis of the ffmpeg-decoded PCM):
   - `amb_fire`: the last-to-first sample step is 0.0991. The clip's 99.9th-percentile step is 0.0922, so the test limit (2 x p99.9 + 1e-3) is 0.185 and the seam uses about 0.54 of it. Tail/head RMS over 0.1 s is 0.84. The 10 ms envelope change at the seam is 3.2 dB, against a median of 2.5 dB and a maximum of 9.9 dB elsewhere in the clip. No click.
   - `amb_room`: the seam step is 0.0019 (0.17 of the limit). Tail/head is 1.06. The envelope change at the seam is 6.1 dB, against a median of 3.1 dB and a maximum of 12.3 dB elsewhere, so it is within the clip's normal variation.
   - The cross-fade in `build_audio.py` `loop()` is correct: `y[0] = x[n]` continues straight from `y[n-1] = x[n-1]`, and `y[c-1] = x[c-1]` runs into `y[c] = x[c]`.
5. **Tools~ safety and reproducibility**: no downloaded content is ever run. Media is only decoded by ffmpeg, and zip member paths are checked for absolute and `..` paths (on top of `extractall`'s own cleaning). The README tells users to run with `python3 -I` from a new scratch folder. The ffmpeg bitexact flags and `-map_metadata -1` make output deterministic. I did not rebuild the files myself; the build relies on the author's statement that a rebuild was byte-identical.
6. **Tests in headless CI**: the file-system checks use `Application.dataPath`. That is fine for PlayMode tests run in the editor, which is how CI runs them. The waits are bounded by frame count. The length bounds have margin (the shortest clip, `book_1`, is 0.151 s against a 0.1 s minimum). Seam thresholds are about 2x away from failing even if Unity's Vorbis re-encode at import changes samples a little, or adds a few samples of padding at the start (in that case data[0] would be about 0 and the fire seam about 0.05, still under 0.185). There is one environment risk, W-2 below.
7. **Performance / memory**: Unity's default import is DecompressOnLoad. The two loops decompress to about 2.1 MB and 1.1 MB of PCM16, which is acceptable. One-shots are tiny.
8. **Existing functionality**: nothing existing is changed apart from `Audio/README.md`, which was an empty placeholder.

## Loudness consistency (stand-in for listening)
Measured on decoded PCM. "Act" is the builder's own active RMS (10 ms frames, -35 dB gate). "Max100" is the loudest 100 ms RMS, which is closer to perceived loudness for short sounds.

| Group | Act (dBFS) | Max100 (dBFS) | Spread within id (Max100) |
|---|---|---|---|
| step_1..4 | -22.0 to -22.1 | -19.5 to -20.4 | 0.9 dB |
| chair_1/2 | -20.1 / -20.0 | -15.7 / -15.6 | 0.1 dB |
| book_1/2 | -20.0 / -20.2 | -20.0 / -18.4 | 1.6 dB |
| page_turn_1/2 | -22.7 / -25.0 | -16.7 / -19.3 | 2.6 dB |
| paper_unfold_1/2 | -23.5 / -21.3 | -17.3 / -17.4 | 0.1 dB |
| coin_1..3 | -29.3 / -26.3 / -26.0 | -26.0 / -21.1 / -22.1 | **4.9 dB** |
| paper_crumple_1/2 | -29.3 / -22.6 | -25.5 / -20.7 | **4.8 dB** |
| paper_crease_1/2 | -22.6 / -32.8 | -17.5 / -24.7 | **7.3 dB** |
| paper_fold_1..3 | -23.8 / -21.4 / -30.0 | -23.0 / -17.1 / -25.7 | **8.6 dB** |
| paper_take_1, paper_flip_1, finish_chime_1, sleep_1 | -24.0, -20.3, -24.1, -20.1 | -20.3, -17.6, -15.9, -14.6 | n/a |

Across all one-shots, Max100 ranges from -14.6 to -26.0 dBFS (median -19.7). Peaks are -0.1 to -4.9 dBFS. Nothing clips. The Vorbis encoder pushes a few peaks above the -1 dBFS cap (page_turn_2 reaches -0.12 dBFS), which is harmless.

## Findings

### W-1 (Medium): variants of one id differ in loudness by 5 to 9 dB
- Where: `Audio/Tools~/build_audio.py` `level()` and the `ONESHOTS` offsets. Affects `paper_fold_3` (8.6 dB below `paper_fold_2`), `paper_crease_2` (7.3 dB below `crease_1`), `coin_1` and `paper_crumple_1`.
- Problem: sounds with a high crest factor (25 to 31 dB) reach the -1 dBFS peak cap before the -20 dBFS RMS target. They end up 6 to 13 dB under the target, and no per-recipe offset makes up for it.
- Impact: F-014 rotates variants in turn (1, 2, 3, 1, ...), so consecutive folds or creases audibly jump in level. This is the kind of thing AC-06 (user playtest: "not annoying") will catch. It does not break any AC that can be checked automatically.
- Fix: add a short look-ahead limiter or soft clip before the cap (for example ffmpeg `alimiter`), or lower the target for the whole group. Either way, bring each id's variants within about 2 to 3 dB of each other (Max100). Can be done in an audio-tuning follow-up together with AC-06.

### W-2 (Low to Medium): the seam test relies on `AudioClip.GetData` in batch mode
- Where: `Tests/PlayMode/AudioSet/AudioSetTests.cs:81-122` (`LoopsAreSeamless`).
- Problem: game-ci runs `-batchmode -nographics` in a container with no audio device. Normally Unity falls back to a null FMOD output, and DecompressOnLoad clips still load and return data. But if audio comes up disabled, `loadState` stays `Unloaded` or `Failed`, or `GetData` returns false, and the test fails. The project has no `AudioManager.asset`, so `Disable Unity Audio` is at its default (off).
- Impact: such a failure would be a CI-environment failure, not a defect in the sound files. It fails loudly and is not hidden.
- Fix: none needed before CI. If QA sees this failure, treat it as an environment issue. Either skip the seam part when `AudioSettings.outputSampleRate == 0` or the data cannot be loaded, recording the reason with `Assert.Ignore` (the offline numpy seam check in this report is the evidence), or keep it as-is but record it in the QA report.

### W-3 (Low): `fetch_audio.py` does not check what it downloads
- Where: `Audio/Tools~/fetch_audio.py:53-63`.
- Problem: there is no check against the expected byte sizes, which are already listed in CREDITS, or against SHA-256 hashes. There is also no check that `OUT_DIR` is new and empty, even though the README requires it.
- Impact: if an OGA file is replaced upstream, the rebuild silently produces different audio. Licence evidence and reproducibility get weaker.
- Fix: add a `(name, bytes, sha256)` table and stop on mismatch, and refuse an `OUT_DIR` that is not empty.

### I-1 (Info): document drift
ARCHITECTURE §14.10 and C-197 call the sound-file task "029", but after the 2026-11-29 re-plan (DECISIONS row 66) it is 030 and the wiring task is 031. The Orchestrator or architect should fix the wording at the next documentation update. This is not part of this task's scope.

### I-2 (Info): playtest notes
- `amb_room` contains one quiet creak at 4.0 s, so it repeats every 12 s. That may be noticeable over a long session; consider a longer loop or removing the creak if the playtest says so.
- The room tone is low-passed at 300 Hz and played at volume 0.20, so it may be almost inaudible on laptop speakers.

## Summary
The sound set meets the spec. Every key the C-197 SoundBoard will look up exists with the right name, format, length, mono channel count and budget. CC0 status is independently confirmed on all 11 source pages, the credits are complete, the loops are seamless by construction and by measurement, and the tools are safe. The warnings (variant loudness, CI audio environment, download pinning) do not block this task.
