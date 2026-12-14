# Review: SPIRITDEPTHS-063: 정령 애니메이션 세트(대기·달리기·공격·시전·기절)와 그림자

- Reviewer: code-reviewer (round 2, re-review after fix round 1)
- Base: 0e98103 → HEAD a396de3 (fix commit d5676e3; main merged in a396de3 with 062's ArtDataTests fix)
- **Result: APPROVED_WITH_WARNINGS**

## 검증 (round 2)

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-063` | OK |
| `verify_core.sh SpiritDepths` | PASS 3514/3514 (DS-31 set ids, outline rule, CONTENT §14 idle, P-17 AC-01 ranges) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Python probes (scratch `/tmp/claude-0/-home-user/cc7b3717-5b6d-5a7b-8a20-75785ad2e726/scratchpad/rv063/r2/`) | 85 sprites; UTF-8 without BOM; outline rule 0 violations; no clip frame within 12 px of an idle frame; every clip frame's main colour matches its base picture's; renders in `sheet_small.png` and `sheet_boss.png` |

P-17 table re-checked. The 14 16-ap species have run 3/12 seq [0,1,2,1], attack 3/15, cast 2/10 and faint 3/10.
The bosses have run 2/8, attack 3/15, cast 2/8 and faint 4/8. Idle has 2 frames with each species' fps and seq.
Faint heights are 100 %, 75 % and 50 % of the idle height (rounded), as README now states. No shadows are drawn
in the pictures (P-49). No sprite looks SPD-derived: the 8 redrawn species keep the game's own palette and features.

## Round 1 required items: resolution

| # | Round 1 finding | Status | Evidence |
|---|---|---|---|
| F1 | 8 non-boss species were frontal and symmetric; README:19 was false | **Resolved** (option a) | Idle 0 pixels that differ from the mirror image (out of 256): sparknut 112, iciclehare 108, clodpup 120, staticfluff 84, stormjelly 110, frostcap 120, diverbug 86, foxfire 138. Before: 0–50. All face right (eyes and snout on the right; tails, fluff and flame tips trail left). Every clip was re-derived from the new frame 0. README "방향" now lists 14 right-facing 3/4 species and only the 2 bosses as frontal, which matches P-05. |
| F2 | `creature_staticfluff_cast` frame 1 equalled idle 0 | **Resolved** | The frame now spans rows 0–15 (idle: 1–15), so it is 1 ap taller. It has `l`/`w` sparks above and in front with a `k` outline, and differs from idle 0. |
| F3 | Run hop frame cut row 0 (signature features blinked) | **Resolved** | For all 14 species, the top 4 rows of run frame 1 equal idle 0's top 4 rows (0 px difference). The hop lifts the picture 1 ap when row 0 is free; otherwise it tucks the feet (bottom row 14). README documents this rule. |
| F4 (low) | diverbug, flickfinch and staticfluff stood on row 14 | **Resolved** | Every frame of every grounded species ends on row 15, except the run hop frame. stormjelly ends on row 14 as a floater, which README lists as an exception (P-49). |
| F5 (low) | moundmother faint frame 2: belly colour outnumbered the element colour | **Resolved** | `n` 153 > `m` 147. Element colour leads in all 68 clips' frames. README adds the CONTENT §14 clip rule. |
| F6 (optional) | Boss slam dust in top corners | **Resolved** | moundmother attack 1 dust motes are on row 29 next to the paws. bellcrab's top-corner sparks are now documented as lightning sparks. |

## Warnings (round 2)

### W-1 (low) AC2 ("readable at game zoom, CI tour screenshot") has only partial CI evidence
- Where: 063 acceptance criterion 2. The `creature_clips` pose in BoardPoses shows sparknut only.
- Problem: the other 16 pictures, the strike frames and the faint last frames are seen only in the offline render
  (round 1 and round 2 probes). Those renders look readable.
- Impact: Unity-side readability for most species is not yet backed by CI.
- Fix: this is already tracked in SPIRITDEPTHS-073 item (5), the every-species ShotTour pose. It is not a 063
  defect because the pose is outside 063's file_scope.

### W-2 (info) PlayMode impact of the shipped clips is not judged here
- The clip-less test fallout (CreatureClipTests, HpBarFaintTests and ImpactTests premises) was handled in 062
  (merged in a396de3). The remaining premise hardening is in 073 (3) and (4). The 063 `unity-*` items will
  confirm this in CI.

## History

- **Round 1 (38cfacb): CHANGES_REQUESTED.**
  - Required: F1 (8 frontal species versus P-17's side view, and README:19 was false), F2 (staticfluff cast
    release equalled idle 0), F3 (run hop frame cut row 0).
  - Low: F4 (feet on row 14), F5 (moundmother faint colour).
  - Optional: F6 (boss dust placement).
  - Out-of-scope follow-ups went to the Orchestrator and became SPIRITDEPTHS-073:
    - MissingInSet assertion;
    - CONTENT §14 for clips;
    - P15_AC05 and P-06 premise assertions;
    - every-species tour pose.
- **Round 2 (this report):** all round 1 items are resolved, and the two warnings above remain.

## 계약 갱신 필요
없음. 063 adds no public API. The data uses only DS-30/DS-33 fields (`fps`, `seq` and `frames`) and AD-76 set ids.
