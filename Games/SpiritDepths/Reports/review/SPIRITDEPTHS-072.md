# Review — SPIRITDEPTHS-072 (AudioDataTests → §9.3 catalogue / P-66 music plan)

- Reviewer: code-reviewer
- Branch: worktree-agent-a0f8ff193a58ec80d, base bfed6a1 (072 commits d86d284, 34c6fb3)
- Reviewed file: `Unity/Assets/Game/Tests/EditMode/Core/MediaData/AudioDataTests.cs`

## RESULT: CHANGES_REQUESTED

One test (`P38_EverySoundHasADecayingTail`) does not test its rule: a sound that breaks the §9.3 "감쇠 꼬리" rule passes it.
That fails AC-3 ("each new test fails when the matching data rule is broken"). The rest of the file is good.

## Verification run

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-072` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS: 3513 passed / 0 failed |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| sfx.json inspection (python) | `sfx_alarm`: 16 layers, 0.125 s tones, decay only on the two layers at 0.875 s. `sfx_status_bad`: 5 × 0.08 s, decay only on the last one. Neither has an echo |
| Independent checker (break-the-data probes on a scratch copy) | 18 kinds of mutation (ids, order, columns, echo, tempo, playlists, finale note, instruments, vibrato, ui_soft, evolve chord) each failed their test. One decay-tail mutation passed (F-1) |

## What meets the spec
- **AC-1**: verify_core is 3513/0 with 061's data.
- **AC-2 (old → new mapping)**: every old assertion has an equal or stronger replacement.
  - BOM/parse: kept.
  - 11 required ids → 78 ids in table order, equal to `SfxCatalogue`, legacy ids absent, and the validator reports no errors.
  - 3 tracks = `RequiredMusic` → exactly 8 tracks in order. `RequiredMusic` is written out as a literal, and playlist/track resolution is checked.
  - Audible / distinct / no clip: kept.
  - Spot checks: hit vs strong, level_up rising and stairs falling are kept and extended.
  - Tempo / bars / 4-4 / voices / samples / peak: kept per track. The checker recalculated the sample counts and they are correct.
  - Moss/kiln instruments, moss ≠ kiln: extended to all four region tracks pairwise.
  - The old `sfx_move < 0.12 s` check is replaced by the `sfx_step` 0.18 s row in `P38_TheCatalogueColumns` (§9.3 renamed the sound).
- The expected values are spec literals, not copies of `MediaValidator`, so a wrong validator and wrong data both fail. Good.
- Conventions: only W-03 allowed APIs, C# 9 / netstandard2.1, no UnityEngine. The static `Loops` cache is cleared in `[OneTimeTearDown]`, and the shared `Audio` is not changed.

## Findings

### F-1 (medium, required) `P38_EverySoundHasADecayingTail` accepts sounds without a decaying tail
- Location: `AudioDataTests.cs:187-198`
- Problem: the test passes if **any** layer has `Decay > 0` or the sound has an echo. It never checks that the sound **ends** in a decaying tail.
  - Real data passes it although it breaks the rule. `sfx_alarm` is flat 0.125 s beeps with decay only on the final tone pair. Its last fifth renders at 1.00 of its peak (review 061 F-1).
  - Mutation proof (checker, scratch copy): `sfx_level_up` was changed to have no echo and decay only on the low triangle, with the final chord lengthened 0.2 s so the length stays 1.20 s. All 19 AudioDataTests still passed.
- Impact: the task's "decay tail on every sound" rule is effectively untested, and AC-3 is not met. Future data edits can make sounds beep-like (the one quality rule §9.3 states up front) without CI noticing.
- Correction: make the test check what the rule says.
  1. **Structural check**: every layer whose end (start + length) equals the recipe's latest layer end (within 1e-9) must have `Decay > 0`, unless the recipe has an echo. This catches the level_up mutation.
  2. **Render check**: this is needed to catch `sfx_alarm`, whose last layer does decay. Render the sound with `Synth.Render` and require the peak of the final part to be clearly below the overall peak. For example, require the last 10 % of samples to peak at ≤ 0.5 × the overall peak. Calibrate the threshold so that real tails pass, and record the chosen numbers in the summary comment.
  - Sequencing: the render check fails on today's `sfx_alarm` (and possibly `sfx_status_bad`, last fifth 0.89, see 061 F-2). Both tasks are on this branch. Land the 061 F-1/F-2 data fix first, then this test, so verify_core stays green at the 072 commit. Re-run the break-the-data probe for this test (the level_up mutation above, plus "alarm with flat last tone") and list it in the notes.

### F-2 (low, recommended) P-66 AC-01 is split across two tests without `_Part`
- Location: `AudioDataTests.cs` `P66_AC01_ThePlannedTracksAndNothingElse` and `P66_AC01_TrackTempoLengthAndLevel`
- Problem: CODING_CONVENTION §2 (C-01) says one AC = one test (a value table goes in `[TestCase]`). If a test covers only part of an AC, its name gets `_Part` and its comment names the missing part.
- Impact: naming/traceability only. A reader cannot tell from the names which test covers which half of AC-01.
- Correction: rename them, for example `P66_AC01_Part_PlannedTracks` and `P66_AC01_Part_TempoLengthLevel`. Give each a comment that points to the other test for the rest of AC-01.

## Required before re-review
1. F-1: strengthen the decay-tail test (structural + render), after 061's sfx_alarm fix. Show the break-the-data result for it.
2. (Recommended) F-2: `_Part` naming.
3. Re-run `verify_core.sh` (0 failures) and `check_scope.py`.
