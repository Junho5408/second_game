# Review: SPIRITDEPTHS-025 (AD-35 적용 + 리뷰 023 X-1)

**Result: APPROVED_WITH_WARNINGS**

Base `539d026` → `85db59d` (branch worktree-agent-aaaabb8f8403b8e76). Spec: ARCHITECTURE §14.3 "AD-35 적용", AD-35 ①~⑦, IC-05/07/09c/10a/13.

## Verification
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-025` | OK |
| `verify_core.sh SpiritDepths` | PASS, 1237/1237 |
| `check_meta.py Games/SpiritDepths/Unity` | OK (3 new .cs each have a .meta) |

## Acceptance criteria
| AC | Status | Evidence |
|---|---|---|
| (1) `CreatureFaintedEvent.Cause` is now `HpCause` | met | CreatureEvents.cs. Surface test line updated. AutomationTests and LogWriterTests constructors updated. No runtime consumer read the old string (LogWriter uses the species/side only) |
| (2) `ApplyDamage(..., source, detailId, deferFaint)` | met | ICombatRules, NullCombatRules and the RuleSetTests calls |
| (3) DeathRecord, PendingFaint, RunInfo hand-over, World API | met | Matches the IC-07 signatures and comments exactly. `End()` checks `Run.Ended` before writing anything, so the first end wins and a second call changes nothing. It writes FinalAllies in recruit order (from the `Allies` view) and clears the pending list. `SetEnded` rejects any result other than Victory/Defeat. `TakePendingFaints` returns a new List and clears the buffer. `AddPendingFaint` ignores a second entry for the same TargetId and throws ANE on null. Neither the hand-over nor the list is encoded in WorldJson (both tested) |
| (4) `Texts.DeathCause(World, HpCause, string sourceSpeciesId, string detailId)` | met | All 5 rows of the IC-09c table are implemented. A null or unknown Id gives `Unknown` for that part. `LogWriterTests.R027_DeathCauseTexts` covers every row, including Drain, the "그 밖" row and w null |
| (5) Run-end announcement in `GameSession.Finish` | met | `AnnounceRunEnd` runs first in `Finish`, before `TakeEvents` and `LogWriter`. A defeat sets DeathCause from the record, or `Unknown` if there is none. It emits `RunEndedEvent(Now, Result, DeathCause)` and then calls `ClearEndPending`. Start, Submit, Continue and RunOutsideCommand all return through `Finish`. Continue's NoStep early return also goes through Finish, but that path cannot end the run. `Rejected` does not go through Finish, so the rejected path is unchanged |
| §14.3 test list (State and Session) | met | State/RunEndTests.cs (17 tests) and Session/RunEndAnnouncementTests.cs. Session cases: exactly one RunEnded, the last rule event with only LogLines after it, the cause sentences (Light, Trap, Burn, the Unknown parts), victory with a null cause, victory first, a later Move rejected with the fingerprint and log count unchanged and no second RunEnded, and GameHost deleting the save and recording DeathCause plus FinalAllies. The step paths covered are Start (wild brain), Submit (command), Rest Continue and RunOutsideCommand. The GameHostTests, TurnEngineTests, GrowthDelegationTests and SessionFakes `EndRunHandler` fakes now call `EndInDefeat` |
| Review 023 X-1: live `PutSpec.Stats` checks HP | met | `Live(ApplyStatsChecked)` = ApplyStats + CheckHp. The builder path still uses the unchecked ApplyStats (Hp is applied last there). `IC13_LiveStatsChecksTheHpRange` checks keep, throw and default-to-max. IC-13 line 1841 now matches the code |

Key risks I re-checked:
- **0 or 2 RunEnded:** there is a single emitter (`AnnounceRunEnd`), guarded by `EndPending`, and `ClearEndPending` runs right after it. `EndIn…` cannot set `EndPending` again once the run has ended. After the end, Submit is rejected before any handler runs. RunOutsideCommand after the end: `EndIn…` returns false, so nothing is announced.
- **Last rule event:** in `Finish` the order is [interrupt AutoStopped] + stepEvents (RunEnded last) + interrupt LogLines + step LogLines. On Travel arrival, `StopAutomation` emits `AutoStopped(Arrived)` *after* the ending rule, but before Finish, so RunEnded is still last (see W-2).
- **Determinism:** the sentence reads only content names. The event time is `w.Now`, and TurnEngine stops at the end time. Nothing new is encoded.

## Findings

### W-1 (low): `ITimePhase.Run` doc comment not updated for AD-35
- **Where:** `Unity/Assets/Game/Core/State/ITimePhase.cs:13`. It says "Returns at once if the run ended (hero fainted)."
- **Problem:** The INTERFACE_CONTRACTS header (line 7) lists "IC-08 `ITimePhase.Run` 주석" as part of AD-35. IC-08 (line 1170) now reads "런이 끝나면(w.Run.Ended — 주인공 패배·승리) 즉시 return". The file is in this task's scope (Core/State/).
- **Impact:** Documentation only. A P09 or P10 implementer reading the in-code contract could keep a time phase running after `EndInVictory`.
- **Fix:** Change the summary to "Process the events at t. Returns at once if the run ended (w.Run.Ended — hero defeat or victory, AD-35)." This can wait for the next touch of the file (for example P05 or P09). No re-review is needed for it.

### W-2 (low): no test for a run that ends on the Travel / AutoPickUp path
- **Where:** `Tests/EditMode/Core/Session/RunEndAnnouncementTests.cs`, the "every step path goes through Finish" group.
- **Problem:** Travel arrival is the only path where the session emits a rule event (`AutoStopped(Arrived)` from `StopAutomation`) after the rule that ended the run. The current code is correct here, because the announcement lives in `Finish`, after `EvaluateAutomation`. The pre-review probe confirmed the order [..., ItemPickedUp, AutoStopped, RunEnded, LogLine×3]. But if the announcement moved earlier (for example into `Proceed` right after `TurnEngine.Advance`), every committed test would still pass. The existing Qa Travel run-end tests (`QaAutomationEdgeTests`) write `Run.Result` directly, so no announcement happens and they assert nothing about RunEnded. The task named AutoPickUp as a key risk.
- **Impact:** Regression protection only. Behaviour is correct today, and §14.3 does not require this case.
- **Fix:** Add `AD35_ADefeatDuringTravelPickUpIsAnnounced`. Use `SessionOnly` with a `FakePickUpHandler` and a `RecordingPhase` that calls `w.EndInDefeat(HpCause.Light, null, null)` at t=4. Set up `RoomKnown(5,1).Item(4,1,"glow_fruit")` with the hero at (1,1), then `Submit(Travel(4,1))` and `RunAuto()`. Assert `AssertSingleRunEndedLast(r, Defeat, Texts.LightOut)`, `AssertHandOverCleared`, and `AutoStop == Arrived`. The QA pass (this task has `qa`) is the natural place to add it, since `Tests/EditMode/Core/` is in QA's scope.

### I-1 (info, for QA): Qa fakes still end runs by writing `Run.Result`
- **Where:** `Tests/EditMode/Core/Qa/QaFixtures.cs:189`, `QaAutomationEdgeTests.cs:150`, `QaTurnEngineEdgeTests.cs:73,108`, and `Rules/Movement/EnterSequenceTests.cs:143`. All of these are outside this task's scope, as the developer noted.
- **Impact:** These tests still pass, and they are valid for the property they check (the engine stops on `Run.Ended`). They now exercise a path rules may no longer use, and no RunEnded event is emitted on it. `AD35_ARunEndedByWritingTheResultDirectlyIsNotAnnounced` pins that behaviour deliberately (IC-09c).
- **Suggestion:** In the QA pass, consider switching the QA fakes to `EndInDefeat` so they also cover the announcement. This is not required.

No findings on: null handling (null record → Unknown, null ids → Unknown, AddPendingFaint(null) → ANE), allocation (one small list per run end, plus one copy per Take — fine), duplicated abstractions, or module boundaries (State does not reference Session, and Texts is used only from Session).

## 계약 갱신 필요 (for the Orchestrator → architect)
No public surface was added beyond the contract. Every new member is `internal` and matches IC-07 and IC-09c. The test-only fake fields are internal to the tests. Two contract notes are now stale:
1. INTERFACE_CONTRACTS line 7: the "AD-35 계약 변경(SPIRITDEPTHS-023, **아직 코드에 없음**)" header. The code now implements it (except IC-08's in-code comment, W-1). Remove or reword the note.
2. INTERFACE_CONTRACTS line 1358: "'AD-35 적용' 작업 전 코드는 `Creature source`를 받고 알림이 없다". This is now historical, so drop the sentence or mark it done.

## Conclusion
All five §14.3 items and review 023 X-1 are implemented to contract. The required tests are present and pass, and the scope and meta checks are clean. Two low warnings remain (a stale comment and a missing Travel-path regression test), and neither blocks. Verification includes `qa`, so the task moves to **QA**.
