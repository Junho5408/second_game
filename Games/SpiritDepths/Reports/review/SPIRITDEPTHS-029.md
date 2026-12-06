# Review: SPIRITDEPTHS-029 — 기획 보완 1: 구현·QA 규칙 해석 질문 정리

- Reviewer: code-reviewer
- Base commit: 76db9aa44e10318150192eea70d971b6065da42d
- Current result (round 2, re-review after fix pass 1): **APPROVED_WITH_WARNINGS**

---

## Round 2 — re-review of fix pass 1 (commits 934688c, 21ad320; diff `227ba07..HEAD`)

### Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-029` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2018/2018) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

Changed in the fix: `Docs/design/FEATURE_SPECS.md` (F-023: run-end bullet, new exception sub-bullet, edge-case list, new AC-13), `Docs/design/GAME_RULES.md` (R-019: one sentence), and the task file (status and notes only). Nothing else changed. The other eight items approved in round 1 are untouched.

### F1 (round 1): RESOLVED
The fix keeps the code behaviour (option 1 from round 1) and documents it consistently.
- F-023 run-end bullet adds: "목적지에 닿은 걸음이어도 주인공 차례가 오기 전에 런이 끝나면 '도착'도 없다". This matches `GameSession.EvaluateAutomation`: `stop == RunEnded` sets `_auto = null` and returns null before any `CheckStop`. It also matches IC-09c ("도착 여부와 상관없이 … 조용히 버려진다").
- The new exception sub-bullet says that after an "Arrived" stop with auto-pickup, if the later Advance ends the run, the order is AutoStopped(Arrived) → RunEnded and the stop reason is Arrived. This matches the code. `EvaluateAutomation` → `AutoPickUp()` → `h.Execute` + `TurnEngine.Advance` → `StopAutomation(Arrived)` emits `AutoStopped`. After that, `Finish` → `AnnounceRunEnd` appends `RunEnded`, so `RunEnded` stays the last rule event and `AutoStop = Arrived`. It also matches IC-09c (INTERFACE_CONTRACTS.md line 1487), "Travel 자동 줍기 경로 하나뿐".
- R-019 mirrors the exception and calls it the only exception to the F-023 rule. The edge-case list is updated. The design docs no longer contradict each other, and they no longer contradict IC-09c.

### F-023 AC-13: concrete and constructible
I traced the scenario: `Room*(15,3)`, hero 불씨톨 HP=1 at (1,2), light 0, no revival lamp, healing dew at (5,2), `Travel((5,2))`.
- The hero moves 4 times at cost 1.0, arriving at times 1–4. Under R-011 (light 0), the hero loses 1 HP only at integer times that are multiples of 5, so no HP is lost on the way. Light does not drop below 0 and crosses no boundary, so condition 4 does not fire. Natural regen (multiples of 10) is irrelevant here. No wild exists, so conditions 1–6 are absent at time 4 → "Arrived".
- Auto-pickup: the bag grows by 1 and the PickUp cost of 1.0 brings the time to 5 (same cost as AC-12). The post-pickup Advance processes the time-5 light tick: HP 0 → defeat, cause "빛이 꺼짐" (HpCause.Light via `ApplyDamage`, AD-35).
- Expected events are fully specified: AutoStopped(Arrived) before RunEnded, RunEnded is the last rule event, exactly one AutoStopped, AutoStop = Arrived, State = RunEnded. Every input has a defined result.

### Warnings

#### W1 (minor): AC-13's test-readiness note names only P08, but the AC also needs the P09b light phase
- **Location:** `Docs/design/FEATURE_SPECS.md` F-023 AC-13, "(PickUp 처리기가 있어야 시험 가능, P08)"; also task note "F-023 AC-13 추가(P08 PickUp 설치 후 시험 가능)".
- **Problem:** The defeat comes from the R-011 light-out tick. That is the P09 "빛" survival phase, and ARCHITECTURE.md line 407 places it in **P09b** (`Rules/Survival/`). The auto-pickup itself needs the P08 PickUp handler (SPIRITDEPTHS-010). ARCHITECTURE.md already schedules the sibling F-023 AC-05 (arrive + pick up) in P09b for the same reason. With only P08 installed, the AC as written cannot run: the light never kills the hero, and the run does not end.
- **Impact:** SPIRITDEPTHS-010 (P08) may think it owns AC-13 and then either fail to construct it or substitute a different death source without saying so. The expected result itself is unambiguous, so this is not blocking.
- **Recommended correction:** The Orchestrator or architect should list F-023 AC-13 under **P09b** in the ARCHITECTURE.md phase/AC table, next to F-023 AC-05. The design note can read "(P08 PickUp + P09b 빛)" the next time FEATURE_SPECS is touched. Optionally, P08 can test the same event order earlier with a fake `ITimePhase` that calls `EndInDefeat` after the pickup. That would be an IC-09c session test, not AC-13 itself.

#### W2 (minor, carried from the round-1 task notes): new ACs are not yet allocated to implementation phases
- The ACs added in this task (F-001 AC-12, F-002 AC-09, F-010 AC-19~21, F-012 AC-08, F-017 AC-09, F-023 AC-11~13) do not appear in the M-lists in ARCHITECTURE.md §phases. The task notes already list which ones need test reinforcement. The Orchestrator should create the follow-up test tasks or add them to the pending P08/P09 tasks so the new ACs are not orphaned.

### Status
APPROVED_WITH_WARNINGS → COMPLETED (verification: `review` only), review=pass.

---

## Round 1 — original review (commits 4669ab4, 82fd6a2) — CHANGES_REQUESTED

### Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-029` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2018/2018) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

Changed files: `Docs/design/FEATURE_SPECS.md`, `Docs/design/GAME_RULES.md`, task file (status/result/notes only).

### F1 (major — blocks next task): F-023 "run ends during automation" rule contradicts code and IC-09c for the Travel auto-pickup path
- **Location:** `Docs/design/FEATURE_SPECS.md` F-023, new bullet "Travel·쉬기 중 런이 끝나면(주인공 쓰러짐·승리, R-027) 자동 행동도 그 걸음에서 끝나지만 "자동 중단" 사건·문구는 내지 않는다." (and the edge-case entry "이동 중 런 종료(자동 중단 사건 없음)"); related wording in `GAME_RULES.md` R-019 ("목적지가 아이템 칸이면 도착 후 `PickUp`").
- **Problem:** The bullet states the rule with no exception. The code does not behave that way in one case. `Core/Session/GameSession.cs` `EvaluateAutomation`: on an `Arrived` stop for Travel it runs `stop = AutoPickUp()`. That function executes the PickUp handler and calls `TurnEngine.Advance` again. After that it always calls `StopAutomation(reason)`, which emits `AutoStopped(Arrived)`. If the run ends in that second Advance, the step result contains `AutoStopped(Arrived)` followed by `RunEnded`, with `AutoStop = Arrived`. IC-09c (INTERFACE_CONTRACTS.md line 1487) documents this exception explicitly. The task notes say "동작 변경 없음", but the report did not list this case.
- **Impact:** Design and tech docs contradict each other. SPIRITDEPTHS-010 (P08) installs the PickUp handler and would have to guess which document wins.
- **Recommended correction:** Either keep the code behaviour and add the exception to F-023/R-019 with an AC, or change the behaviour and record it (IC-09c, SPIRITDEPTHS-010).

### Items verified as correct (no action)
1. Travel stop order: conditions 1–6 are checked before Arrived/NoStep. An arrival step with another condition does not pick up. BagFull only emits `CommandRejected` and uses no time (R-019, F-023 AC-12).
2. R-002 "배율은 처리 뒤": `ActionClock.Spend` runs last (F-002 AC-09; F-017 AC-09 needs P09 traps).
3. Hero and ally faint in one burst: hero first → the ally stays at HP 0 as the "last ally". Ally first → it is removed (R-008, R-027, F-001 AC-12).
4. 살핌 센 수 semantics match `WildBrain`, `Perception.BecomeHunting`, `AlarmRules.Raise` (R-017, F-010 AC-19).
5. Dazed/asleep turns skip the brain, so there is no wake roll (R-009, R-017, F-010 AC-20).
6. R-018: status-only moves score 800 regardless of target count (F-010 AC-21).
7. New-run confirm happens when a starter is picked, and an incompatible save is deleted without a record (R-028, F-019 AC-06).
8. Respawn counts an unreachable cell as ≥ 10 steps (R-021, F-012 AC-08).
9. AC numbering is contiguous, the 기능↔규칙 table matches, and nothing conflicts with the DECISIONS entries of 2026-12-05/06.

Status (round 1): CHANGES_REQUESTED → FIX_REQUIRED (review=fail).
