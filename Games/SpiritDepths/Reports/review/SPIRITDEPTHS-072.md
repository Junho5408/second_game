# Review — SPIRITDEPTHS-072 (AudioDataTests → §9.3 catalogue / P-66 music plan) — re-review

- Reviewer: code-reviewer
- Branch: worktree-agent-a0f8ff193a58ec80d, base bfed6a1
- 072 commits: d86d284, 34c6fb3 (round 1); fa6a985, a7cec0a (fix round 1)
- Reviewed file: `Unity/Assets/Game/Tests/EditMode/Core/MediaData/AudioDataTests.cs`

## RESULT: APPROVED_WITH_WARNINGS

Both round-1 findings are fixed. The decay-tail test now checks that each sound *ends* in a tail, both structurally and in the rendered audio. My own break-the-data probes confirm that it fails for the mutations that passed before.
One low warning remains (W-1): a contrived recipe can still pass. No action is required.

## History
- **Round 1 — CHANGES_REQUESTED.**
  - F-1 (medium): `P38_EverySoundHasADecayingTail` passed whenever *any* layer had a decay. The flat `sfx_alarm` and a checker mutation of `sfx_level_up` both passed, so AC-3 was not met.
  - F-2 (low): P-66 AC-01 was split across two tests without `_Part` names (C-01).
- **Round 2 (this report)** reviews the fix round 1 changes (fa6a985).

## Round-1 items

| # | Required item | Status | Evidence |
|---|---|---|---|
| 1 | F-1: decay-tail test, structural + render, landed after 061's data fix, with a break-the-data result | Resolved | **Structural:** if a sound has no echo, the loudest layer among those ending at the latest end (±1e-9) must have `Decay > 0` or be low-passed noise. The exception is justified in the doc comment (cast_earth / status_burn / boss_roar). **Render:** the peak of the last 10 % must be ≤ 0.5 × the overall peak; calibration is recorded (worst real sound 0.162, old alarm 0.708). **Order:** 061 data fix 9d1d313 lands before 072 fix fa6a985. Probes are below. |
| 2 | F-2 (recommended): `_Part` naming | Resolved | `P66_AC01_Part_PlannedTracks` and `P66_AC01_Part_TempoLengthLevel`. Each comment names the missing part and links the other test with `<see cref>`. |
| 3 | verify_core 0 failures, check_scope OK | Resolved | See the verification table. |

## Verification run

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-072` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS: 3513 passed / 0 failed |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Break-the-data probes (scratch copy of Core.Tests + Unity/Assets; `dotnet test --filter AudioDataTests`, 19 tests; baseline 19/19 pass) | See below |

Probe results. Each mutation was made on the scratch copy only; the original sfx.json was restored and compared byte-identical afterwards.

| Mutation | Result |
|---|---|
| A: `sfx_alarm` replaced by the old flat recipe from dd60fe6 | 1 fail: `P38_EverySoundHasADecayingTail`, render check (0.284 > 0.201) |
| B: round-1 checker mutation of `sfx_level_up` (no echo, decay only on the low triangle, final chord lengthened to end at 1.20 s) | 1 fail: decay-tail test, structural check |
| C: `sfx_block` loses the decay on its last-ending loud layer | 1 fail: decay-tail test, structural check |
| D: `sfx_alarm` final tone pair loses its decay | 1 fail: decay-tail test, structural check |
| F: every sound loses all decay and its echo | decay-tail test fails, plus column and spot-check tests |
| E (adversarial, informational): `sfx_alarm` as flat 0.15 s beeps without decay (release 0.02), plus a quiet 0.02 s decaying tick (gain 0.05) ending at 1.0 s | **passes all 19 tests**. See W-1 |

## What meets the spec (unchanged since round 1, re-checked)
- **AC-1**: verify_core is 3513/0 with 061's data.
- **AC-2 (old → new mapping)**: every old DS32 assertion has an equal or stronger catalogue/P-66 replacement (mapping as in round 1):
  - BOM/parse;
  - 11 ids → 78 catalogue ids in order;
  - 3 tracks → 8 tracks plus playlists;
  - audible / distinct / no clip;
  - spot checks;
  - tempo, bars, voices, samples;
  - region instruments;
  - `sfx_move` → `sfx_step` row.
- **AC-3**: the decay-tail gap from round 1 is closed (probes A–D). All other tests failed for their mutations in round 1.
- Conventions: the code is C# 9 / netstandard2.1 with no UnityEngine. `TailPeakLimit` is a named constant with its calibration documented. `Synth.Render` per sound is cheap (the test runs in tens of ms).

## Findings

### W-1 (low, warning — no action required) A flat beep sequence followed by a tiny decaying tick passes the decay-tail test
- Location: `AudioDataTests.cs` `P38_EverySoundHasADecayingTail` (about lines 204–229)
- Problem: the structural check looks only at layers that end last, and the render check looks only at the last 10 %. A recipe can end its flat, decay-free beeps before the last 10 % and append a near-silent decaying layer. It then passes both checks (probe E), although the audible part is "a short beep".
- Impact: low. It takes a deliberately contrived recipe. The natural regressions (old flat alarm, removed final decay, removed echo) are all caught.
- Correction (optional, future): add a small render-level guard. For example, require the loudest last-ending layer to carry at least a set share of the recipe's maximum layer gain. Or check that the windowed RMS envelope does not drop abruptly to near-silence before the tail. Calibrate it on the current 78 sounds.

## 계약 갱신 필요
- None from 072. This task only changes tests and does not add or change any public Core API or data contract.
- The data-contract observation behind probe C still applies (MediaReader rejects `decay: 0`, so "no decay" means the key is left out). It is already the documented reader behaviour, so no sync is needed.
