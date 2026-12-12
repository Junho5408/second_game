# Review — SPIRITDEPTHS-053

**Result: APPROVED**

Base commit `8bbb682`, reviewed commits `46213a2`, `c0f6097` (branch `worktree-agent-a67242413c5b25cfa`).

## Scope
- `check_scope.py SpiritDepths SPIRITDEPTHS-053` → OK
- Changed: `Tests/EditMode/Core/Save/FinishedRunSaveTests.cs` (+ `.meta`), `Tests/PlayMode/Windows/MenuTests.cs`,
  `Core/Bot/ReferenceBot.cs`, the task file. All within file_scope.

## Acceptance criterion
"F-019 AC-11 test runs under verify_core.sh with identical assertions and is gone from PlayMode; ReferenceBot.cs diff is
comment-only; verify_core passes."

1. **Moved test**: `FinishedRunSaveTests.F019_AC11_AFloorThreeRunEditedToVictoryIsNeitherResumedNorRecorded` keeps
   every assertion and message from the removed PlayMode test. The only change is `AppRig.Boot()` + `AppRig.Db(app)`,
   which became `TestContent.Db` (internal `Tests/EditMode/Core/Support/TestContent.cs`, same assembly). Namespace
   `SpiritDepths.Tests.Save` matches the folder convention. It is under `Tests/EditMode/Core/**`, so Core.Tests compiles
   and runs it (the 3308 total covers it). The developer and the independent checker both did mutation checks. The test
   fails when the resume guards are switched off ("a finished run is not resumed") and when NewRun records an abandon
   for a finished save ("a finished run is not recorded as an abandon"). So the test still protects the behaviour.
2. **Removed from PlayMode**: the test is deleted from `MenuTests.cs`. The now-unused `using System.Text.RegularExpressions`
   is removed too, and no `Regex` use is left. The other usings are unchanged. Unity CI has not compiled this yet; the
   `unity-editmode`/`unity-playmode` items will cover it.
3. **ReferenceBot.cs**: only the `///` summary lines changed. The new text names `World.Now` together with
   `FloorState.ArrivalTime`, which matches the code (`w.Now - f.ArrivalTime`). Both crefs resolve.

## Verification
- `bash studio/scripts/verify_core.sh SpiritDepths` → Passed 3308/3308, `== SpiritDepths: PASS ==`
- `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` → OK (new `.meta` with a unique GUID)
- Docs: no reference to the old test location for F-019 AC-11 (the MenuTests references in INTERFACE_CONTRACTS/
  ARCHITECTURE concern the settings and modal tests, which stay).

## Findings
None.

## Next
Verification includes `unity-editmode` and `unity-playmode`, so the status goes to AWAITING_UNITY.
