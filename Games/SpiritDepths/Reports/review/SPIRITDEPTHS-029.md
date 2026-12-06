# Review: SPIRITDEPTHS-029 — 기획 보완 1: 구현·QA 규칙 해석 질문 정리

- Reviewer: code-reviewer
- Base commit: 76db9aa44e10318150192eea70d971b6065da42d
- Reviewed commits: 4669ab4, 82fd6a2
- Result: **CHANGES_REQUESTED**

## Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-029` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2018/2018) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

Changed files: `Docs/design/FEATURE_SPECS.md`, `Docs/design/GAME_RULES.md`, task file (status/result/notes only).

## Findings

### F1 (major — blocks next task): F-023 "run ends during automation" rule contradicts code and IC-09c for the Travel auto-pickup path
- **Location:** `Docs/design/FEATURE_SPECS.md` F-023, new bullet "Travel·쉬기 중 런이 끝나면(주인공 쓰러짐·승리, R-027) 자동 행동도 그 걸음에서 끝나지만 "자동 중단" 사건·문구는 내지 않는다." (and the edge-case entry "이동 중 런 종료(자동 중단 사건 없음)"); related wording in `GAME_RULES.md` R-019 ("목적지가 아이템 칸이면 도착 후 `PickUp`").
- **Problem:** The bullet states the rule with no exception. The code does not behave that way in one case. `Core/Session/GameSession.cs` `EvaluateAutomation` (lines 268–280): on an `Arrived` stop for Travel it runs `stop = AutoPickUp()`. That function executes the PickUp handler and calls `TurnEngine.Advance` again (line 298). After that it always calls `StopAutomation(reason)`, which emits `AutoStopped(Arrived)`. If the run ends in that second Advance, the step result contains `AutoStopped(Arrived)` followed by `RunEnded`, with `AutoStop = Arrived`. `Docs/tech/INTERFACE_CONTRACTS.md` IC-09c (line 1487) documents this exception explicitly: "`AutoStopped(Arrived)` 뒤에 `RunEnded`가 오는 경우는 Travel 자동 줍기 경로 하나뿐". The task notes say "9건 모두 코드 동작대로 명시(동작 변경 없음)". That is not true for this case, and the report does not list it as a behaviour change with affected ACs/tasks (task AC 1).
- **Impact:** Design and tech docs now contradict each other. Today no test sees this because the PickUp handler is not installed (`AutoPickUp` returns early). SPIRITDEPTHS-010 (P08, assigned) installs the handler. It would have to guess which document wins and could write a test that encodes either behaviour. Per the review checklist (item 9), a gap that forces guessing is a blocking finding.
- **Recommended correction (pick one, explicitly):**
  1. Keep the code behaviour. Add the exception to the F-023 bullet, e.g. "단, 목적지 아이템 칸에 도착해 자동 줍기(R-019)를 한 뒤의 진행에서 런이 끝나면 '도착' 자동 중단 뒤에 런 종료가 온다 — 도착 판정은 줍기 전에 이미 끝났으므로". Mirror it briefly in R-019, and ideally add an AC (or extend F-023 AC-11/12) that fixes the event order for this path so P08 can test it. Or:
  2. Change the behaviour (no `AutoStopped` when the post-pickup Advance ends the run). Record it in the notes as a code change. Name the affected contract (IC-09c line 1487) and the task that must implement it (SPIRITDEPTHS-010 / an architect update to IC-09c).

## Items verified as correct (no action)
The independent check and my own reading of the diff against the code agree:
1. Travel stop order: `Automation.CheckStop` evaluates conditions 1–6 before Arrived/NoStep. An arrival step with another condition does not pick up. BagFull only emits `CommandRejected` and uses no time (R-019, F-023 AC-12).
2. R-002 "배율은 처리 뒤": `MoveUse.Perform` and `HeroMove` call `ActionClock.Spend` last (F-002 AC-09; F-017 AC-09 is consistent and can only be exercised once traps land in P09).
3. Hero and ally faint in one burst: hero first → the ally stays at HP 0 and becomes the "last ally". Ally first → it is removed (R-008, R-027, F-001 AC-12 a/b). This matches the existing QA007 behaviour.
4. 살핌 센 수 semantics (+1 / reset / keep; icebound; no-candidate) match `WildBrain`, `Perception.BecomeHunting` and `AlarmRules.Raise` (R-017, F-010 AC-19).
5. Dazed/asleep turns skip the brain (`ConsumeForcedWait` before the brain), so there is no roll and no transition (R-009, R-017, F-010 AC-20).
6. R-018: a status-only move scores 800 regardless of how many targets it hits (`ActionScoring`, F-010 AC-21).
7. New-run confirm happens when a starter is picked (`ScreenFlow`, `GameHost.NewRun`), and an incompatible save is deleted without a record (R-028, F-019 AC-06).
8. Respawn counts an unreachable cell as ≥ 10 steps (`RespawnPhase`, R-021, F-012 AC-08).
9. New AC numbering is contiguous. The 기능↔규칙 대응 table matches the edited 관련 규칙 lines (F-001, F-010, F-017, F-023). Nothing conflicts with the DECISIONS entries of 2026-12-05 and 2026-12-06.

The independent checker wrote 13 probe tests (scratch copy, not committed) that follow the new ACs literally. All pass against the current code. The exceptions are F-017 AC-09 (needs P09 traps) and the pickup parts of F-023 AC-12 (needs the P08 PickUp handler), which cannot run yet. Nothing in the current code contradicts them.

## Status
CHANGES_REQUESTED → FIX_REQUIRED (review=fail). Fix is doc-only and small (F1).
