# Review — SPIRITDEPTHS-061 (사운드 콘텐츠: 효과음 카탈로그·타이틀·지역 곡·보스·징글)

- Reviewer: code-reviewer
- Branch: worktree-agent-a0f8ff193a58ec80d, base 0e98103 (diff 0e98103..HEAD; 061 commit 4158839)
- Reviewed files: `Unity/Assets/Game/Audio/Resources/Audio/sfx.json`, `music.json`, `Audio/README.md`
  (Tests/EditMode/Core/MediaData/AudioDataTests.cs belongs to SPIRITDEPTHS-072 and is reviewed separately)

## RESULT: CHANGES_REQUESTED

One sound in the catalogue (`sfx_alarm`) breaks the §9.3 table row and the §9.3 "no short beeps, decaying tail" rule.
The task description repeats that rule ("longer decaying sounds (not beepy)"). Only 061 owns `Audio/`, so no later
task would fix it. The fix is a small data change. Everything else in the data meets the spec (details below).

## Verification run

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-061` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS: 3513 passed / 0 failed (includes the 072 AudioDataTests and MediaValidatorTests DS31_MediaValidatorReportsNoErrors) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK (no new files; the existing sfx.json/music.json/README.md .meta are unchanged) |
| Table comparison script (§9.3 rows vs sfx.json) | 78/78 ids, same order as the table, no extras (sfx_move/sfx_item removed). Length (latest layer end + echo delay×taps), pitch range and volume match every row exactly. Exceptions are by design: hurt_warn/critical volume "계산" → 1.0, faint pitch boss 0.70 (Runtime cue pitch) |
| Core probe (AudioLibrary.Parse + Synth.Render/RenderLoop, two renders each) | All 78 sounds and 8 tracks parse and are deterministic (equal renders). No clipping (peaks 0.14–0.53). Track renders take 49–262 ms |
| UTF-8 BOM check | sfx.json and music.json have no BOM; `file` reports plain JSON text |
| Runtime-requested ids (grep of `"sfx_*"`/`"bgm_*"` literals in Scripts/ and Core/) | Every requested id exists. `"sfx_cast_" + ElementId` → fire/water/ice/earth/electric exist; `plain` only occurs on the melee move `bump`, which plays `sfx_swing`. Only the legacy fallback targets `sfx_move`/`sfx_item` are missing, which is correct (DS-34 allows removing them once the catalogue is complete) |

## What meets the spec

- **AC-1 / P-38 AC-04 / DS-34**: all 78 `SfxCatalogue` ids are present and MediaValidator reports nothing. The longest sound is 3.00 s (`sfx_boss_slain`), within the 3.5 s limit.
- **AC-2 / P-66 AC-01 / AC-02**: 8 tracks. `bgm_title` 84 bpm 85.7 s; moss_a/b 90 bpm 74.7 s; kiln_a/b 98 bpm 68.6 s; `bgm_boss` 140 bpm 54.9 s;
  `bgm_boss_finale` 150 bpm 51.2 s (bgm_boss material +2 semitones, E→F#); `bgm_victory` 76 bpm 25.3 s. Every length is inside its table range.
  Volumes are 0.40–0.42 (the mix rule allows 0.35–0.45). Playlists `bgm_moss` = [moss_a, moss_b] and `bgm_kiln` = [kiln_a, kiln_b], and the old `bgm_moss`/`bgm_kiln` tracks are deleted (DS-34).
- **Voices and character**: title has a vibrato triangle melody, sine pads, a noise shaker and a high sine music box. Its melody uses only C-major-pentatonic pitches (A C D E G) in A-B-A-C form, and the full motif opens it.
  moss uses a plucked triangle, sine drops and a sine pad in A dorian; moss_b starts in E aeolian and quotes the motif in its B section (bar 13).
  kiln uses a sine bell with an inharmonic partial (D4 + G#5 ≈ ×2.83), a noise hammer and a square bass in D minor; kiln_b has a minor motif fragment (bars 5–6) and a short F major passage.
  No melody uses the UI click's square timbre; square appears only in the basses.
- **Motif**: `bgm_victory` and `sfx_boss_slain` close the motif's last D5 with C5. `sfx_run_lost` plays it in C minor (E♭, A♭).
- `sfx_ui_soft` is derived from `sfx_ui_click` as specified: 1440 Hz (×1.2) and volume 0.25 (≈0.35×0.7).
  `sfx_evolve` has its bell chord at 0.90 s.
- Originality: the data is recipes only (no binaries or external sound files). The melodies are original apart from the spec's own motif. Nothing was copied from SPD.
- Loading in Unity: the files load through the same Core loader (`AudioLibrary.Parse`) that `SoundBoard.FromResources` uses, the Resources path is unchanged, and the .meta files are intact.

## Findings

### F-1 (medium, required) sfx_alarm: rhythm does not match the row, and there is no decaying tail
- Location: `Unity/Assets/Game/Audio/Resources/Audio/sfx.json:277-293`
- Problem: the sound is 8 back-to-back tones of 0.125 s (B5/F#5 ×4, triangle + square). Seven of them have no decay and only a 0.01 s release, so they are flat beeps.
  Only the last tone has decay (τ 0.08). In the Core render, the last fifth of the sound peaks at 1.00 of the overall peak. That is the worst of all 78 sounds; the median is far lower.
  §9.3 (PRESENTATION_SPECS.md, introduction to the table) says "짧은 삑 소리가 아니라 감쇠 꼬리". The row says "두 음 번갈아 '삐용' 4 Hz, 2번 / 1.00초".
  If 4 Hz is the tone-switch rate, that means 0.25 s tones and 2 삐용 cycles fill 1.0 s. If 4 Hz is the 삐용 rate, that means 2 pairs (0.5 s) followed by a fading tail.
  The data plays 4 pairs of 0.125 s tones, which matches neither reading.
- Impact: the alarm trap sound is the most beep-like sound in the game and does not match its spec row. No later task owns `Audio/`.
- Fix: choose one of the two readings. (a) Two cycles of 0.25 s tones (B5 0.25, F#5 0.25 ×2), each tone with an exponential decay (for example τ 0.12–0.2), and a longer decay/release on the last tone.
  (b) 2 pairs at 4 Hz in 0–0.5 s, then a fading tail in 0.5–1.0 s (a long decay on the last tone or `echo` {delay ≈0.12, taps 2, feedback ≈0.35}).
  Keep the length at exactly 1.00 s (layer end + delay×taps), the volume at 0.50 and the pitch at "—".
  The last fifth should end clearly below the peak. Record the chosen reading in README.md.
  (072's AudioDataTests does not pin the alarm layers; the §9.3 columns stay the same, so the tests will still pass.)

### F-2 (low, recommended) sfx_status_bad: very short tail
- Location: `sfx.json:145-151`
- Problem: 5 flat triangle segments of 0.08 s. Only the last has decay (τ 0.05). The last fifth is still at 0.89 of the peak; the level drops only in the last ~60 ms (last 10 ms 0.046).
  It does technically decay, so this is a weak tail rather than a rule break.
- Fix (in the same pass as F-1): give the last segment a longer decay/release (τ ≈0.1), or give the whole sound a short echo (delay 0.06–0.08, taps 1–2). Keep the length at 0.40 s.

### F-3 (medium, orchestration, not a 061 data defect) AC-3 "tracks load in PlayMode tests" / P-66 AC-03 has no test
- Location: task 061 acceptance_criteria[2]; PRESENTATION_SPECS P-66 AC-03; `Unity/Assets/Game/Tests/PlayMode/` (no test); SPIRITDEPTHS-062.json (not listed in its ACs)
- Problem: no PlayMode test turns the shipped sfx.json/music.json (via `SoundBoard.FromResources`) into AudioClips.
  Existing PlayMode sound tests inject inline recipes. There is also a warning path. With the shipped data, `GameApp` calls `PlayMusic("bgm_moss")`, which is now a playlist. Before 062 that fails `TryGetTrack` and logs the warning "[SoundBoard] sound 'bgm_moss' unavailable (no data) — silent", which AC-03 forbids.
  This is a known cross-task dependency: region music is silent until 062.
  DECISIONS.md hands the test to 062, but 062's ACs do not name it.
- Impact: a green `unity-playmode` run cannot settle 061 AC-3. The Core side is mostly covered (AudioDataTests renders every track with the same Synth that `SoundBoard.Clip` uses), but Resources loading and AudioClip.Create/SetData are unverified.
- Correction (Orchestrator): add an explicit AC to 062 (which owns Tests/PlayMode/) or to a qa task that depends on 062. The test builds `SoundBoard.FromResources`, prewarms or plays every `MediaValidator.MusicPlan` id plus `bgm_boss` and the `bgm_moss`/`bgm_kiln` playlists, and asserts each clip exists with samples = round(bars×beats×60/bpm × 22050). It also plays every `SfxCatalogue` id and checks that OneShots increases, then ends with `LogAssert.NoUnexpectedReceived()`.
  Do not settle 061 COMPLETED on `unity-playmode` alone until that test has run green.
  061's file_scope (Audio/) cannot add the test, so this does not count against 061's retries.

### Pre-review findings: what I kept or changed
- contract-1 (medium) and tests-unity-1 (high): the same gap, merged into F-3. I rated it medium, not high. It is a missing test owned by another task (062), not a defect in 061's data, and the Core-side synthesis of every track is already tested.
- correctness-1 (medium): kept as F-1. I confirmed it from the data and my own probe run.

## 계약 갱신 필요
- No new public API (data only).
- Documentation clarification (architect, DS-34): the table's "계산" volume rows (`sfx_hurt_warn`, `sfx_hurt_critical`) use recipe `volume` 1.0, so gain = cue.VolumeScale (P-12 formula) × (SfxVolume/100)².
  The data and README.md follow this convention, but DS-34 does not state it.
- `sfx_faint`: the recipe `pitch` is the 16-species range 0.95–1.10. The boss's 0.70 must come from the Runtime fixed `SfxCue.Pitch` (064 SfxTable); the IC-21f/§9.2 boss faint row should say so.

## Required before re-review
1. F-1: rework `sfx_alarm` to fit one reading of the row and add a decaying tail (1.00 s, volume 0.50, no pitch).
2. (Recommended) F-2: lengthen the `sfx_status_bad` tail.
3. Re-run `verify_core.sh` (3513/0 expected) and `check_scope.py`.
