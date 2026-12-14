# Review — SPIRITDEPTHS-061 (사운드 콘텐츠: 효과음 카탈로그·타이틀·지역 곡·보스·징글)

- Reviewer: code-reviewer
- Branch: worktree-agent-a0f8ff193a58ec80d, base 0e98103
- Round 2 (re-review): fix commit 9d1d313 (+ 491bde1 task file). Diff checked: db595d3..HEAD -- Audio/
- Reviewed files: `Unity/Assets/Game/Audio/Resources/Audio/sfx.json`, `Audio/README.md` (music.json unchanged since round 1)

## RESULT: APPROVED_WITH_WARNINGS

Both data findings from round 1 are fixed. The fix only touches `sfx_alarm`, `sfx_status_bad` and two README lines,
and it adds no regressions. The leftovers are a test-coverage gap and an orchestration note, both outside 061's
file_scope (`Audio/`). They are warnings below.

## History
- Round 1 (db595d3): CHANGES_REQUESTED. F-1 (required) `sfx_alarm` matched neither reading of the §9.3 row and had no
  decaying tail. F-2 (recommended) `sfx_status_bad` had a weak tail. F-3 (orchestration): P-66 AC-03 / 061 AC-3
  had no PlayMode test, so it was handed to 062.
- Round 2 (this report): APPROVED_WITH_WARNINGS.

## Verification run (round 2)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-061` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS: 3513 passed / 0 failed (includes 072's AudioDataTests P38_EverySoundHasADecayingTail and DS31_MediaValidatorReportsNoErrors) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK (no new files) |
| `git diff db595d3 HEAD -- Games/SpiritDepths/Unity/Assets/Game/Audio/` | Only sfx_alarm, sfx_status_bad and 2 README lines changed |

## Round-1 items

| Item | Status | Evidence |
|---|---|---|
| F-1 `sfx_alarm` rhythm + decaying tail (required) | Resolved | Reading (a), per the Orchestrator ruling. 4 tones of 0.25 s (B5→F#5 ×2), triangle + square layers. Each tone glides down and decays (τ 0.16 / 0.1); the last tone fades (τ 0.07, release 0.12). The last layer ends at 1.00 s and there is no echo, so the length is 1.00 s. Volume 0.50, no `pitch`. Checker render: last-10 % ratio 0.708 → 0.100. With the old data, P38_EverySoundHasADecayingTail fails, so this fix is guarded by a test. The README records reading (a). |
| F-2 `sfx_status_bad` tail (recommended) | Resolved | Segments are now 0.07 s ×5 (ends at 0.35 s), with decay 0.04 on the last segment and echo {0.05, 1 tap, 0.3}. Length 0.35 + 0.05 = 0.40 s; volume 0.38 and pitch 0.95–1.05 are unchanged. Checker render: last 20 % went from 0.887 to 0.251 of the peak. |
| Re-run verify_core / check_scope | Done | See the table above. |
| F-3 PlayMode loading test (orchestration) | Open, outside 061's scope | See W-2. |

## Checker findings

- **X-1 (low): confirmed, kept as W-1.** The data fix for F-2 is real, but no test pins it. The old `sfx_status_bad`
  already had a last-layer decay of 0.05 and a last-10 % ratio of 0.347, so it passed both checks in
  P38_EverySoundHasADecayingTail (limit 0.5). This is not a 061 data defect, and 061 cannot edit Tests/.

## Warnings

### W-1 (low) The `sfx_status_bad` tail has no regression test
- Location: `Unity/Assets/Game/Tests/EditMode/Core/MediaData/AudioDataTests.cs` P38_EverySoundHasADecayingTail (owned by 072); data at `sfx.json:145-151`.
- Problem: the last-10 % check (≤ 0.5 × peak) does not catch the old "last fifth at 0.89 of peak" shape.
- Impact: the weak tail could come back without any test failing.
- Correction (Orchestrator → 072 or a qa task, not a 061 retry; optional): add a check that the peak of the last 20 % is ≤ 0.5 × the overall peak, at least for `sfx_status_bad` (old 0.887, new 0.251). Otherwise accept as is.

### W-2 (medium, orchestration) 061 AC-3 "tracks load in PlayMode tests" still depends on a 062 test
- Location: 061 acceptance_criteria[2]; PRESENTATION_SPECS §10 P-66 AC-03 ([WP3 재생]); `Tasks/SPIRITDEPTHS-062.json` (ASSIGNED).
- Problem: 062's ACs cover this test only through "Every WP3 P-xx acceptance criterion implemented with a test", because P-66 is tagged WP3. They do not name the shipped-data loading test from round-1 F-3: `SoundBoard.FromResources`, every MusicPlan id + `bgm_boss` + the `bgm_moss`/`bgm_kiln` playlists, every SfxCatalogue id, and `LogAssert.NoUnexpectedReceived`.
- Impact: a green `unity-playmode` run before 062 lands does not prove 061 AC-3. Region music is also silent until 062 adds playlist playback.
- Correction (Orchestrator): when settling 061's AWAITING_UNITY, use a `unity` run whose head contains 062's P-66 AC-03 test. If 062's reviewer does not find that test, add it as an explicit AC.

## 계약 갱신 필요
- No new public API (data only).
- Documentation clarification (architect, DS-34): the table's "계산" volume rows (`sfx_hurt_warn`, `sfx_hurt_critical`) use recipe `volume` 1.0, so gain = cue.VolumeScale (P-12 formula) × (SfxVolume/100)². The data and README.md follow this convention, but DS-34 does not state it.
- `sfx_faint`: the recipe `pitch` is the 16-species range 0.95–1.10. The boss's 0.70 must come from the Runtime fixed `SfxCue.Pitch` (064 SfxTable); the IC-21f/§9.2 boss faint row should say so.
- New (round 2): the README now defines the tail rule as "last 10 % peak ≤ 0.5 × overall peak" and fixes the `sfx_alarm` reading (a). §9.3 / DS-34 could adopt both wordings so that the spec and the 072 test agree.
