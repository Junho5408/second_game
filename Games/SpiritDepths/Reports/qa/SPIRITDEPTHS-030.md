# QA: SPIRITDEPTHS-030 — tests for the new ACs from design pass 029

- Agent: qa-engineer (implementer of this test task)
- Test file: `Unity/Assets/Game/Tests/EditMode/Core/Qa/Qa029AcceptanceTests.cs` (13 tests, default rule set, ScenarioBuilder as written in the AC)
- Result: **all ACs pass. No bugs found.**

## Per-AC result

| AC | Test(s) | Result | Asserted |
|---|---|---|---|
| F-001 AC-12 (a) | `F001_AC12a_…` | PASS | 1 RunEnded (Defeat), cause "돌무지견 · 쿵쿵 발구름" (event and `Run.DeathCause`), 1 faint (hero), ally stays in the party at HP 0, last ally = puddlit |
| F-001 AC-12 (b) | `F001_AC12b_…` | PASS | Defeat, 2 faints in order ally → hero, allies 0, last ally = 없음 |
| F-002 AC-09 | `F002_AC09_…` | PASS | after `UseMove(1)` hero is hasted and now = 0.5; 9 `Wait` → 5.0, haste gone; next `Wait` → 6.0 |
| F-010 AC-19 (a) | `F010_AC19a_…`, `…_Control_WithoutBurn_…` | PASS | count 1·2·3·4 after turns 0–3, HP 15·14·13, goal and position (16,1) kept, each tick → hunting with last seen = own cell; time-4 turn → wandering + one step. Control without burn: wanders on the time-3 turn |
| F-010 AC-19 (b) | `F010_AC19b_…` | PASS | turn 0 → (15,1), count 0; tick 1 → hunting, last seen (15,1); turn 1 → goal (15,1), arrival wait, count 1 |
| F-010 AC-20 (a)(b)(c) | `F010_AC20a/b/c_…` | PASS | (a) forced roll unused on turns 0 and 1, still asleep; used on turn 2 → hunting. (b) turn 0: no roll, no damage, dazed removed, next 1.0; turn 1: `Roll(1,100)` used, hero damaged. (c) turn 0: stays (6,1) wandering; turn 1: hunting, (5,1) |
| F-010 AC-21 | `F010_AC21_…` | PASS | `ScoreX100(snow_lull → hero)` = 800 with 3 and with 1 adjacent hostiles; 0 when the hero is already asleep |
| F-012 AC-08 | `F012_AC08_…` (seeds 1–10) | PASS | one spawn at time 60, wild, x > 3 (behind the wall), spawned wandering; no spawn at 120 (the unreachable wild counts as living) |
| F-023 AC-11 | `F023_AC11_…` | PASS | first step to (2,2), HP 0, 1 RunEnded (Defeat), 0 AutoStopped, `AutoStop` null, state RunEnded; later `Travel` → rejected RunEnded |
| F-023 AC-12 (condition-1 part) | `F023_AC12_…` | PASS | at (5,2), time 4, exactly 1 AutoStopped(NewWildSeen), state AwaitingCommand, healing dew still on the floor (count 1), bag empty |

## Test-writing notes (not defects)
- Observation timing: after the hero's k-th `Wait`, the wild has taken its turns 0..k-1 **and** the tick at time k has already run. So in AC-19, after turns 1 and 2, the wild is already "hunting" again from the next tick. The tests check the investigate state only where no tick follows (turn 3), and check hunting + last seen = own cell after each tick.
- For AC-21 the scenario is built with `BuildWithoutStart()`. `Build()` would run the asleep hero's forced waits and use up "asleep" before the score is read.

## Not tested here (out of this task's scope)
- F-023 AC-12 pickup parts (`PickUp` after the stop, auto-pickup without the frostcap, BagFull), F-023 AC-13, F-017 AC-09: need the P08 PickUp handler, the P09 light phase and traps.
- Unity side: none of these ACs are [Unity]. The new file compiles under dotnet; Unity EditMode compilation is checked by the Core milestone `unity-editmode` item. The test uses only NUnit allowlist APIs (CODING_CONVENTION §2).

## Verification
- `bash studio/scripts/verify_core.sh SpiritDepths` → PASS (2031/2031, including 13 new)
- `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` → see completion report
- `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-030` → see completion report
