# Review — SPIRITDEPTHS-013 (P11 정보 조회·자동 조준·상황 가이드·기준 봇·밸런스 시뮬) — re-review after fix pass 2

- Reviewer: code-reviewer · Branch: `worktree-agent-a1659c68da032370f`
- Reviewed fix commits: 5e0471b (QA BUG-1, BUG-2: `Core/Query/Targeting.cs` only), cfd2ba3 (status)
- **RESULT: APPROVED_WITH_WARNINGS** → next status QA (verification has `qa`)

## History

- **Round 1 (f4c0eae): CHANGES_REQUESTED.** R-1: the throw preview revealed unseen creatures. R-2: the knot rule depended on the unsaved `LastResult`. R-3: the bot's §13.2 rules had no tests. R-4: no Recorder test on real runs. Warnings W-1 to W-4.
- **Round 2 (d6d5365): APPROVED_WITH_WARNINGS.** R-1 to R-4 were resolved. W-5 (Recorder inputs not asserted) and W-6 (held-open door with an unseen creature not tested) were left for QA.
- **QA (1619258): FIX_REQUIRED.** W-5 and W-6 were closed by QA tests. BUG-1 (Medium): `ForMove` bolt/beam candidates depended on unseen wilds. BUG-2 (Low): `ThrowPath` revealed the terrain of unexplored cells.
- **Round 3 (this report): APPROVED_WITH_WARNINGS.** BUG-1 and BUG-2 are resolved. One checker finding was confirmed and is kept as a low warning (W-7).

## Verification

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-013` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 3194/3194. Includes the 4 QA repro tests that failed in the QA report. |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test --filter FullyQualifiedName~Qa013LeakFuzzSim` (scratch copy of HEAD) | 8/8 passed, including `BUG1_ForMove` (1 m 12 s) |
| Regression guard: `Targeting.cs` reverted to 65cd3e0 (scratch copy, non-Sim suite) | 4 tests fail: BUG1_Bolt, BUG1_Beam, BUG2, BUG1_ForMove_RevealsNoHiddenState. The fix is protected. |
| Checker probe `RrProbe` (X-1) on HEAD (scratch copy) | Fails for `spark_flick` and `bonfire_lance`: `Expected "#3 fallback " But was "fallback (5,3)"`. Confirmed, see W-7. |
| Bot / Sim impact | `ReferenceBot` and `GuideConditions` use only `Targeting.VisibleWilds/HpPct/SortWilds`, not `ForMove`/`ThrowPath`. Bot decisions and the balance Sim are unchanged by this fix. |

## Required items from earlier rounds

| Item | Status | Evidence |
|---|---|---|
| R-1 to R-4 (round 1) | Resolved (round 2) | No regression. The fix keeps `SeenCreatureAt` for the creature stop and the held-open door. |
| W-5 Recorder inputs | Resolved (QA) | `Qa013RecorderTests`. QA reports 9/9 mutations killed. |
| W-6 held-open door with an unseen creature | Resolved (QA) | `Qa013TargetingLeakTests` W-6 cases pass on HEAD. |
| QA BUG-1: `ForMove` reveals unseen wilds | **Resolved** | `KnownHit` replaces `MoveUse.Targets` with the line as the party knows it. A bolt stops only at a hostile the party can see, and a door counts as open only under a creature the party can see. `BUG1_Bolt`, `BUG1_Beam`, `BUG1_ForMove_RevealsNoHiddenState` and the Sim `BUG1_ForMove` pass. AC-03 is still covered: dropping the visible-hostile stop fails `F022_AC03_AWildBehindAnotherOnTheBoltLineIsNoCandidate` (checker mutation). The real move still hits true positions, as the class summary documents. |
| QA BUG-2: `ThrowPath` reveals unexplored terrain | **Resolved** | A cell that is neither visible nor remembered counts as open (`Known(w,p) && BlocksKnownLine`). `BUG2_ThePreviewDoesNotRevealTheTerrainOfUnexploredCells` passes. Remembered cells use the current terrain, as accepted for W-3. The doc comment is updated. |
| DECISIONS entry for the preview/real difference | Present on the Orchestrator's main branch (bcea0f9, DECISIONS line 95), not on this branch. It arrives with the merge. |

## Checker findings (verified)

### W-7 (low) — `ForMove` still uses the real terrain of cells the party has never seen (checker X-1, confirmed)
- Where: `Core/Query/Targeting.cs` `KnownHit`, line 260 `if (!g.InBounds(p) || BlocksKnownLine(w, g, p)) return false;`. The doc at line 246 says "Terrain is the real terrain".
- Problem: an unexplored cell on the bolt/beam line to a visible wild, for example behind tall grass or a target only an ally sees, decides the candidate list by its real terrain. This is the BUG-2 leak class. It departs from R-004 ("자동 조준은 파티 시야/기억을 쓴다"). It also disagrees with `ThrowPath`, which treats the same cell as open, and with the spirit of DECISIONS line 95 ("ForMove도 던지기 미리보기와 같은 원칙"). The QA leak fuzz cannot catch it, because its variant worlds never change the terrain of unknown cells.
- Evidence: the probe from QA's BUG-1 layout. Room(9,7), grass (2,3), wall (4,4), hero (1,3), ally (5,5), wild #3 (5,3). The only difference between the two worlds is a Wall at (3,3), and (3,3) is Unknown in both. Result: `#3` without the wall, `fallback (5,3)` with it, for both bolt and beam.
- Why only a warning: the practical leak is close to nil. A bolt or beam whose line is blocked is rejected `NoTarget` with no state change and no time cost (`UseMoveHandler`). So the player gets the same fact for free by pressing the key. The throw preview (BUG-2) was different, because a throw is never rejected and spends the item and a turn. The code also documents the behaviour explicitly.
- A fix also touches QA-owned tests. I tried both options from the checker on a scratch copy (non-Sim suite):
  - (a) treat an unknown cell as open, as `ThrowPath` does: `if (!g.InBounds(p) || (Known(w, p) && BlocksKnownLine(w, g, p))) return false;`. The probe passes. Only the premise assertion of `Qa013TargetingLeakTests.BUG1_Beam_…` fails ("the closed door stops the beam"), because its door at (3,3) is itself unexplored. The test's main assertion (same with and without the wild) still holds.
  - (b) treat an unknown cell as blocking. `Qa013TargetingLeakTests.BUG1_Bolt_…` fails, because it expects `#3` across the unknown (3,3).
- Recommended correction (Orchestrator decides, low priority):
  - Either apply (a), so it is consistent with `ThrowPath`, and change the KnownHit and class-summary docs. QA then moves the `BUG1_Beam` door to a remembered cell, or drops that premise, and adds the probe as a with/without-unexplored-wall test for bolt and beam. This test file is outside the developer's `file_scope`.
  - Or accept the current behaviour in DECISIONS with the free-rejection rationale above.

## Code notes on the fix (no action)

- `KnownHit` walks `StraightLine.Cells` with the same length rule as `MoveShapes` (bolt → Chebyshev to the target, beam → range). Out of bounds ends the line. It allocates one list per candidate wild, which is fine for a per-keypress query.
- The removed `Contains` helper had no other callers. `BlocksFlight` was renamed to `BlocksKnownLine` and is now shared by the preview and aiming. No duplication remains.
- No new module dependency. Core still has no UnityEngine.

## 계약 갱신 필요 (architect contract sync)

1. ARCHITECTURE §2.1: the Query row adds `Session (Texts.ItemName, AD-46 ④), Events, Content`; the Guides row adds `Events, Content` (and `Query`, `State` if not listed — GuideConditions already used them). Show Query → Session in the §3.1 graph.
2. IC-16 `BotRunResult`: add `int RejectedCommands`, and state that `Fingerprints` holds 16-hex FNV-1a digests of `GameSession.Fingerprint()` (or rename the field).
3. IC-16 `BalanceSummary`/`BalanceMetric`: the public members `Runs, Finished, RejectedCommands, Starters, Metrics, AllPass, Find(id), ToMarkdown()` and `BalanceMetric` (id, label, unit, ValueTenths, Min/Max, Pass, N), plus the metric id scheme (`win_rate`, `win_rate:<starter>`, `boss1_reach`, `boss1_win`, `win_time_median`, `floor_time_median`, `boss1_level_median`, `boss2_level_median`, `boss1_allies_mean`, `boss2_allies_mean`, `light_zero_rate`, `dim_no_fruit_rate`, `boss2_light_median`, `death_share:<n>`, `death_share:<starter>:<n>`, `floor1_death_gap`).
4. IC-15: the members of `StatusInfo`, `MoveInfo` and `TrapInfo` (for example Slot, CooldownTurnsLeft, Remaining, CountsActions, trap Name/Description), which the P15 info panel will bind to.
5. ~~IC-16 `ReferenceBot` comment~~ — resolved by R-2. IC-15 `ThrowPath`: reflects only creatures the party can see, and treats never-seen cells as open (DECISIONS, R-1, BUG-2). **New:** IC-15 `ForMove`: bolt/beam candidates use the line as the party knows it (only visible creatures stop a bolt or hold a door open), while the real move hits true positions (BUG-1). Add the outcome of W-7 for never-seen cells.
6. (design, game-designer) CONTENT §13.2: the knot preference order (sturdy → nimble → resonance, replace only with a more preferred kind) and rule 9 (walking fallback across revealed traps and unused springs, then Search). Both are already in DECISIONS.

## Checklist summary

1. Spec/AC: F-022 AC-01 to AC-05 hold. BUG-1 and BUG-2 are fixed. Unknown terrain in `ForMove` is a small R-004 deviation with no practical leak (W-7).
2. Conventions: Core has no UnityEngine and no `Assume`. Doc comments match the code, including the stated real-terrain behaviour.
3. Boundaries: no new dependencies.
4. Null/invalid: `InBounds` is checked before indexing, and the target cell ends the walk.
5. Performance: one small list per candidate per query; the bot does not call it.
6. Duplication: the blocker check is shared by the preview and aiming.
7. Regressions: the full non-Sim suite passes and the leak-fuzz Sim passes. The bot does not use the changed functions.
8. Tests: QA's repro tests protect both fixes (reverting fails 4 tests). The developer added no new tests in this pass, which is acceptable because QA's repros cover the change. The unknown-terrain case is untested (W-7).
