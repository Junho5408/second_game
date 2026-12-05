# QA: SPIRITDEPTHS-025 (AD-35 적용: 사인 구조화 기록 · 런 종료 알림 · 미룬 쓰러짐 목록)

**Result: PASS** → COMPLETED (the verification items are `core-tests`, `review` and `qa`, with no `unity-*` items)

Scope tested: commits `187900c` and `85db59d` on branch `worktree-agent-aaaabb8f8403b8e76`, against the specs ARCHITECTURE §14.3 "AD-35 적용", AD-35 ①~⑦, IC-05/07/09c/10a, GAME_RULES R-002/R-027, and review `Reports/review/SPIRITDEPTHS-025.md` (APPROVED_WITH_WARNINGS).

## Verification
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 1252/1252 (the developer's 1237 plus 15 new QA tests) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-025 --role qa` | OK |
| Mutation probe (in a scratch copy, not committed) | see below |

**Mutation probe (review W-2 risk).** In a throwaway copy I moved `AnnounceRunEnd` out of `GameSession.Finish` and into `Proceed`, right after `TurnEngine.Advance`. That is before `EvaluateAutomation`/`AutoPickUp`. Three tests failed:
- the new `AD35_ADefeatDuringTravelPickUpIsAnnounced`;
- `R027_W1_NoQueueProcessingAfterAnAutoPickUpEndedTheRun`, now that its fake uses `EndInDefeat`;
- the developer's `AD35_ADefeatOutsideACommandIsAnnounced`.

Without the QA tests, only the `RunOutsideCommand` test caught it, so nothing guarded the Travel path. The gap W-2 reported is now closed. A first variant only *added* the call in `Proceed` and kept the one in `Finish`, and every test passed. That is expected: the `Finish` call still announces the end, and `EndPending` prevents a second announcement.

## Acceptance criteria
| AC | Status | Evidence |
|---|---|---|
| §14.3 (1)~(5) implemented | PASS | Code read against IC-07/09c (`World.EndInDefeat/EndInVictory/End`, `RunInfo.SetEnded/ClearEndPending`, `PendingFaint`, `DeathRecord`, `Texts.DeathCause`, `GameSession.AnnounceRunEnd` in `Finish`). The QA tests below pass on every step path: Start (hook and first time events), Submit, Submit that interrupts Travel, Continue (Travel mid-route, Travel arrival and AutoPickUp, Rest), and RunOutsideCommand |
| §14.3 State/Session test list; old fakes use EndInDefeat | PASS | The developer's tests pass (State/RunEndTests, Session/RunEndAnnouncementTests). On review I-1, QA also switched its own fakes (below), and they now assert the announcement |
| Review 023 X-1: live `PutSpec.Stats` checks the HP range | PASS | `SessionTestHooksTests.IC13_LiveStatsChecksTheHpRange` passes. Not re-tested further: it is a test-builder guard |

## Edge cases checked (new file `Tests/EditMode/Core/Qa/QaRunEndAnnouncementTests.cs`, 15 tests)
| Test | Checks |
|---|---|
| `AD35_ADefeatDuringTravelPickUpIsAnnounced` (review W-2) | Travel (1,1)→(4,1) onto glow_fruit with `FakePickUpHandler`. A phase calls `EndInDefeat(Light)` at t=4, during AutoPickUp's Advance. Checks: exactly 1 RunEnded at t=4, the last rule event, `AutoStopped(Arrived)` right before it, ItemPickedUp before that, `AutoStop == Arrived`, DeathCause "빛이 꺼짐", the log line, Continue throws, and the hand-over and list are empty |
| `AD35_ADefeatMidRouteDuringTravelIsAnnounced` | A Trap(trap_spike) defeat at t=2 mid-route. Checks: 1 RunEnded "가시 함정", hero at (3,1), the phase ran at 1 and 2 only, RunAuto has nothing left |
| `AD35_ASubmitThatInterruptsTravelAndEndsTheRunIsAnnouncedLast` | Interrupt AutoStopped at the head, AutoStop Interrupted, RunEnded the last rule event (only the interrupt line and log lines after it) |
| `AD35_TwoPhasesOfOneTimeStepTheFirstEndWins` ×2 | Defeat or victory first from phase A, then the opposite in phase B at the same t. Phase B never runs (R-002 break), the first result is announced once, FinalAllies are recorded |
| `AD35_TwoEndsWithinOneRuleActionTheFirstWinsAndTheRecordIsKept` ×2 | A second `EndIn…` returns false, and a second defeat does not replace the first record (cause stays "흙강아지 · 기본 공격") |
| `AD35_ADefeatFromAnApplyAtHookAtTheStartTimeIsAnnouncedByStart` | `ApplyAt(0)` before Start, with a status fake that ends the run. Start's result has RunEnded at t0, and a later Submit is rejected |
| `AD35_ADefeatInTheFirstTimeEventsOfStartIsAnnouncedAndT0EventsDoNotRun` | Hero `Next(1)`: no phase runs at t0 (AD-19), the defeat in the events of t=1 is announced by Start |
| `AD35_ARejectedResultNeverCarriesRunEnded` | A handler reject before the end (NothingHere) has no RunEnded. After the end, all 18 command kinds are rejected with RunEnded: no RunEnded event, fingerprint and World.Log unchanged, hand-over empty |
| `AD35_AfterTheEndNoTestHookAnnouncesAgain` | `GiveExp` (RunOutsideCommand) after the end: no second RunEnded |
| `AD35_AResolvedDeferredHeroFaintEndsTheRunWithItsRecordAndLeavesTheListEmpty` | P05 stand-in: wild and hero entries (plus a duplicate hero entry, ignored), `TakePendingFaints`, `EndInDefeat` from the hero's entry. The cause comes from the first entry, and the list is empty |
| `AD35_AnEndWithEntriesStillListedEmptiesTheList` | An entry is listed, then `EndInVictory`: the list is emptied, Victory is announced |
| `AD35_TheHandOverAndTheListAreEmptyAfterEveryStepOfANewRun` | Default rules, seed 42, 12 steps (moves, Travel, Rest, Descend): after every step `EndPending == false`, `PendingDeath == null`, `PendingFaints` is empty, and there is no RunEnded |
| `AD35_SameSeedSameCommandsGiveTheSameFingerprintsAndTheSameRunEndedText` | Two identical seeded sessions where a wild ends the run at 3.5: same fingerprints after each step, same event traces including RunEnded result/cause and all log-line texts |

## Review I-1: QA fakes now end runs through `EndInDefeat`
Each test keeps its intent (the engine and automation stop on `Run.Ended`) and now also asserts the announcement:
- `QaFixtures.QaRunEndingPickUpHandler` uses `EndInDefeat(Trap, null, "trap_spike")`. `R027_W1_…` asserts 1 RunEnded, the last rule event, AutoStopped right before it, and `EndPending` false.
- `QaAutomationEdgeTests.R027_ARunEndingStepDuringTravelEndsTheAutomation` uses `EndInDefeat(Trap…)` and asserts 1 RunEnded "가시 함정".
- `QaTurnEngineEdgeTests.R027_ARunEndedByAWild…` uses `EndInDefeat(Attack, self.SpeciesId, "bump")` and asserts 1 RunEnded "흙강아지 · 기본 공격" at 0.5.
- `QaTurnEngineEdgeTests.R002_ARunEndedDuringTimeEvents…` uses `EndInDefeat(Light)` and asserts 1 RunEnded "빛이 꺼짐".

Deliberately left alone:
- `QaRejectAndDeterminismTests.cs:50` writes `Run.Result` *between* steps to model an already-ended (restored) run for the R-029 reject checks. Using `EndInDefeat` there would leave `EndPending == true` across a step boundary, because rejected steps never reach `Finish`, which breaks the DS-20 invariant.
- `Rules/Movement/EnterSequenceTests.cs:143` is the developer's test and is not a QA fake. It is still valid, since it checks the listener order.

## Bugs
None found.

## Observations (not defects)
- O-1: When the run ends mid-Travel (no arrival), the result has no `AutoStopped` event and `AutoStop == null`, because `EvaluateAutomation` drops the automation on `RunEnded`. This matches the existing code. The specs say nothing explicit about it, and I did not assert it.
- O-2: Review W-1 (stale `ITimePhase.Run` comment) is still open. It is documentation only and outside QA scope.

## Untested areas
- Real P05 combat (`ApplyDamage(deferFaint)`/`ResolvePendingFaints`/`ResolveFaint`) and P10 boss victory do not exist yet. Their flows were simulated with fakes only.
- Save round-trip of an ended run (P10 codec): an ended run is deleted (R-028), so nothing was tested beyond the developer's WorldJson invariance tests.
- Unity EditMode execution of these tests: no `unity-*` item on this task. They use only the NUnit APIs already used by the existing Qa tests.
