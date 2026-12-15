# Review SPIRITDEPTHS-076: PlayMode StepResult test factory and MediaValidator doc comment

- Reviewer: code-reviewer
- Base: b33178b, reviewed commits 40dd2ba and 3117103
- **Result: APPROVED_WITH_WARNINGS**

## Verification run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-076` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS: 3601/3601, 0 failed |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `grep -rn "BindingFlags\|System.Reflection\|GetConstructor" Unity/Assets/Game/Tests/PlayMode` | no matches |

## Acceptance criteria
1. **Public add-only factory in Core/Testing, covered by a Core test.** Met. The new member is `SessionTestHooks.StepOf(SessionState, params GameEvent[])` (SessionTestHooks.cs:34). StepOfTests runs 8 cases (5 TestCase states, plus empty, copy and invalid input).
2. **No reflection in SfxCatalogueTests; the played-table tests still assert the same thing.** Met.
   - `using System.Reflection` is removed, and nothing under Tests/PlayMode still matches BindingFlags or reflection.
   - `Step(...)` now returns `StepOf(AwaitingCommand, events)`. The old reflection call passed the same values: `(true, None, events, AwaitingCommand, null)`. Only the helper changed, so the row assertions are unchanged.
   - `using SpiritDepths.Core.Testing` was already in the file. The PlayMode asmdef references `SpiritDepths.Core`, so the call should compile in Unity. `unity-compile` and `unity-playmode` will confirm this.
3. **MediaValidator: the IC-20b 3 summary is on CheckRegionPairs and IsReplacedTile has its own one-line summary.** Met. The change only moves lines; behaviour is the same.
4. **The completion report lists the new public member for the next contract sync.** Met. The task note on 40dd2ba records it.

## Checklist notes
- **Dependency direction.** StepOf lives in Core.Testing and refers only to Session types (StepResult, SessionState, RejectReason) and Events. `GameSession.cs:8/61` is still the only Session → Testing reference, and this change adds no new one.
- **API surface.**
  - The `StepResult` constructor stays `internal` (StepResult.cs:16).
  - The factory fixes `Accepted=true`, `Reject=None` and `AutoStop=null`, so it cannot build rejected or auto-stopped results.
  - The internal `Append` is not exposed.
  - Nothing in production code calls StepOf.
- **Copy semantics.** The StepResult constructor copies the events into a new `List`. `StepOf_CopiesTheEvents` tests this: changing the caller's array afterwards does not reach the result.
- **Invalid input.** Each case throws as its doc comment says, and each has a test.
  - A null array throws `ArgumentNullException`. The null check runs before the state check.
  - A null element throws `ArgumentException` with its index in the message.
  - An undefined state such as `(SessionState)99` throws `ArgumentOutOfRangeException`.
  - `Assert.Throws<T>` checks the exact type, and the types match.
- **W-03.** Every API used is on the allowlist: `Assert.IsTrue/AreEqual/IsNull/AreSame/Throws<T>(…, message)`, `CollectionAssert.IsEmpty` and `[TestCase]`. The file uses no C# 10+ syntax and no UnityEngine.
- **.meta.** `StepOfTests.cs.meta` is new and has a unique GUID; check_meta reports OK.
- **Performance and memory.** Not relevant; the factory is test-only.

## Findings

### W-1 (low): the new public member is missing from the IC-13 contract (pre-review contract-01, confirmed)
- **Location:** `Core/Testing/SessionTestHooks.cs:34`, compared with `Docs/tech/INTERFACE_CONTRACTS.md`, IC-13 SessionTestHooks block.
- **Problem:** IC-13 lists only the instance hooks: GiveExp, Roll, ApplyAt, WaitUntil, Repeat, Spawn, SetHp and Remove. `grep StepOf Docs/` finds nothing.
- **Impact:** The contract and the code differ. Behaviour is not affected. Docs are outside this task's scope, and AC 4 expected this follow-up.
- **Fix:** The architect contract sync should add the member described under "계약 갱신 필요" below.

### W-2 (low): test names lack a spec ID (pre-review tests-unity-1, confirmed)
- **Location:** `Tests/EditMode/Core/Testing/StepOfTests.cs:22,39,48,61`.
- **Problem:** CODING_CONVENTION §2 requires a spec ID in test names, for example `IC01_Pcg32Vector`. Sibling tests such as `SessionTestHooksTests` use the `IC13_` prefix, but these four methods have none: `StepOf_BuildsAnAcceptedStepInTheChosenState`, `StepOf_NoEventsGivesAnEmptyStep`, `StepOf_CopiesTheEvents` and `StepOf_RejectsInvalidInput`.
- **Impact:** A search by contract ID (`IC13_*`) misses them. This is a convention breach only; it does not affect function or coverage.
- **Fix:** Rename them to `IC13_StepOf_…`, either in a later task that owns `GT/Testing/` or together with the IC-13 sync.

### W-3 (info, added by this review): Runtime can also reach the factory
- **Location:** `Core.Testing` is public. Runtime already uses `SpiritDepths.Core.Testing` in `WindowPoses.cs`, `ScreenPoses.cs` and `BoardPoses.cs`.
- **Problem:** Production Runtime code could call StepOf to build a fake step. Nothing calls it today.
- **Impact:** Low. Existing public hooks in Testing have the same exposure.
- **Fix:** When the contract is synced, have its text say that StepOf is for tests only (PlayMode and presentation) and that Runtime does not call it. No code change is needed.

I reviewed both pre-review findings and agree with both; none were dropped.

## 계약 갱신 필요 (Orchestrator → architect)
- **IC-13 SessionTestHooks block.** Add:
  ```
  public static StepResult StepOf(SessionState state, params GameEvent[] events);
  ```
  - Purpose: a session-free accepted step for presentation and PlayMode tests (AD-21, review 064 R2-W1).
  - Fields: `Accepted=true`, `Reject=None`, `AutoStop=null`, `State=state`, `Events` = a copy of the given events in order.
  - Invalid input: a null array throws ArgumentNullException, a null element throws ArgumentException, and an undefined state throws ArgumentOutOfRangeException.
  - Usage: test-only. Runtime does not call it.
- **CODING_CONVENTION §1.4 (AD-21), optional.** Add one line: PlayMode tests build `StepResult` through `SessionTestHooks.StepOf`, never through reflection.

## Status
`review=pass` moves the task to **AWAITING_UNITY**, because its verification items include unity-compile and unity-playmode.
