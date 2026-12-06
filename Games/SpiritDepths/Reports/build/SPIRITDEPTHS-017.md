# Unity CI verification: SPIRITDEPTHS-017 (P15 windows, menus and UI)

**Verdict: FAIL (code failure, compile error). It is not an environment failure.**
The test-only fix was made by qa-engineer, the reassigned owner, in `qa(SPIRITDEPTHS-017)`. The task needs a new `unity` run.

| Item | Value |
|---|---|
| Run | https://github.com/Junho5408/second_game/actions/runs/47705269419 (workflow `unity.yml`, push) |
| Branch / commit | `claude/blissful-albattani-jbtdzm` @ `b92dcbf` (merge of the 017 work; contains the review-approved 017 commits) |
| Jobs | `detect` pass · `unity (SpiritDepths)` **FAIL**, job 146258321583, step "Unity tests (EditMode + PlayMode)" · `skipped` skipped (secrets present) · `screenshots (SpiritDepths)` **FAIL**, job 146259251104 |
| Test counts | EditMode: not run. PlayMode: not run. The log has no `<test-run` element and no "Test run completed". |
| Windows build | not built (step skipped) |
| Artifact `SpiritDepths-windows-build` | not produced |

## BUG-SPIRITDEPTHS-017-1: PlayMode test assembly does not compile in Unity (CS0104 `CursorMode`)

- **Affected feature:** P15 PlayMode tests `Tests/PlayMode/Windows/InfoTests.cs`, which covers F-020 AC-05, F-024 info cursor and F-022 aim. Because of it the whole Unity verification of the game fails: unity-compile, unity-editmode, unity-playmode and unity-build.
- **Severity:** Critical. CI cannot compile the project, no tests run and no build is produced. Production code is not affected.
- **Preconditions:** Real Unity 6000.3.29f1 compiles `SpiritDepths.Tests.PlayMode`, whose references include UnityEngine.
- **Reproduction:** Push b92dcbf, or run `gh workflow run unity.yml --ref claude/blissful-albattani-jbtdzm -f game=SpiritDepths`. Then run `gh run view 47705269419 --log-failed`.
- **Expected:** All assemblies compile. EditMode and PlayMode tests run, and the Windows build is uploaded.
- **Actual:** Bee/Csc fails for `Library/Bee/artifacts/2400b0aEDbg.dag/SpiritDepths.Tests.PlayMode.dll` with these errors:

```
Assets/Game/Tests/PlayMode/Windows/InfoTests.cs(77,29): error CS0104: 'CursorMode' is an ambiguous reference between 'SpiritDepths.Runtime.UI.CursorMode' and 'UnityEngine.CursorMode'
Assets/Game/Tests/PlayMode/Windows/InfoTests.cs(79,29): error CS0104: (same)
Assets/Game/Tests/PlayMode/Windows/InfoTests.cs(188,29): error CS0104: (same)
Assets/Game/Tests/PlayMode/Windows/InfoTests.cs(197,29): error CS0104: (same)
Assets/Game/Tests/PlayMode/Windows/InfoTests.cs(201,29): error CS0104: (same)
Assets/Game/Tests/PlayMode/Windows/InfoTests.cs(244,29): error CS0104: (same)
Assets/Game/Tests/PlayMode/Windows/InfoTests.cs(251,29): error CS0104: (same)
*** Tundra build failed (4.79 seconds), 17 items updated, 257 evaluated
## Script Compilation Error for: Csc Library/Bee/artifacts/2400b0aEDbg.dag/SpiritDepths.Tests.PlayMode.dll (+2 others)
Aborting batchmode due to failure:
Scripts have compiler errors.
##[error]The process '/usr/bin/docker' failed with exit code 1
```

  The same 7 lines repeat across the editor launches (9 copies of each in the log). No other `error CS` appears anywhere in the log. `SpiritDepths.Core`, `SpiritDepths.Runtime`, `SpiritDepths.Editor` and `SpiritDepths.Tests.EditMode` all compiled and were copied to `Library/ScriptAssemblies` (Bee steps 242–252).
- **Root cause:** `InfoTests.cs` has both `using UnityEngine;` and `using SpiritDepths.Runtime.UI;`. Its namespace, `SpiritDepths.Tests.PlayMode.Windows`, is not inside `SpiritDepths.Runtime.UI`. So the simple name `CursorMode` is found in two using-imported namespaces: the P15 enum `SpiritDepths.Runtime.UI.CursorMode` in `Scripts/UI/Cursor/CursorWindow.cs` and the built-in `UnityEngine.CursorMode` (Auto/ForceSoftware). C# then reports CS0104. Production code compiles because `CursorWindow.cs` and the other users of the enum sit in `namespace SpiritDepths.Runtime.UI`, and C# looks in the enclosing namespace before the using-imported ones. The developer's stand-in UnityEngine has no `CursorMode`, so the stand-in run (224/0/4) could not catch this.
- **Local repro of the language rule:** a two-namespace dotnet project in the scratchpad gives `error CS0104: 'CursorMode' is an ambiguous reference between 'SpiritDepths.Runtime.UI.CursorMode' and 'UnityEngine.CursorMode'`. With `using CursorMode = SpiritDepths.Runtime.UI.CursorMode;` added, the build succeeds and prints `Info`.
- **Reproducibility:** 100%. Compilation is deterministic.

### Licensing line: not the cause
`[Licensing::Module] Error: Access token is unavailable; failed to update` appears once in this run, on log line 1079 in the second editor launch. The same line appears in the last green run, https://github.com/Junho5408/second_game/actions/runs/47695030499 (log line 1397), which then printed `Test run completed. Exiting with code 0 (Ok)` with 168 passed, 0 failed and 3 skipped. In this run the license was activated anyway: `Successfully activated ULF license`, then `Successfully returned ULF license` at shutdown. The editor stopped with `Scripts have compiler errors.`, not a license error.

### Screenshots job: a follow-on failure
`screenshots (SpiritDepths)` has `needs: [detect, unity]` with `if: !cancelled() && ...`, so it runs even after the unity job fails. Its first download step failed:
```
##[error]Unable to download artifact(s): Artifact not found for name: SpiritDepths-windows-build
```
The artifact does not exist because the unity job skipped "Windows build" after the test step failed. The shot tour itself never ran. Once the compile error is fixed, no separate screenshot fix is needed.

## Fix (test-only, in QA scope)
`Tests/PlayMode/Windows/InfoTests.cs`: added `using CursorMode = SpiritDepths.Runtime.UI.CursorMode;` after `using UnityEngine;`. In C#, a using alias takes precedence over types imported with `using`, so all 7 sites now bind to the P15 enum. No assertion or behaviour changed, and no production code changed.

## Sweep for the same class of error (CS0104 between project types and UnityEngine, NUnit or System types)
Method: I used a scanner script that follows C# simple-name lookup. It checks the enclosing namespace and its parent namespaces first, then aliases, then types imported with `using`. A name counts as ambiguous when it resolves to two or more types with the same generic arity. The scanner covered all 649 `.cs` files under `Scripts/`, `Tests/` (PlayMode and EditMode), `Editor/` and `Core/`. The external type lists came from the public types in:
- UnityEngine.Modules 2021.3.33 reference DLLs, for all `UnityEngine.*` namespaces including UIElements. This is the newest version on NuGet.
- netstandard 2.1 (`NETStandard.Library.Ref` 2.1.0), for `System.*`.
- NUnit 3.5.0, for `NUnit.Framework`.
- A hand-made list for `UnityEngine.TestTools`, plus the Unity 6 `Awaitable` types.

| Result | Detail |
|---|---|
| Before fix | Exactly 1 finding: `InfoTests.cs` `CursorMode` at lines 77, 79, 188, 197, 201, 244 and 251. These are the same 7 lines CI reported, which shows the scanner matches the compiler. |
| After fix | 0 findings in 649 files. |

I also checked by hand the names you listed (Cursor, CursorMode, Screen, Time, Input, Random, Debug, Event, Tooltip, Toast, Camera, Sprite, Color, Font, Label, Button, Image, Slider, Toggle, Application, Settings, Assert, Is, Range) and the other short project type names:
- **`CursorMode`** (Runtime.UI) collides with `UnityEngine.CursorMode`. Users of it:
  - `InfoTests.cs`: fixed with the alias.
  - `CursorTests.cs`, `KeyTests.cs`, `BagWindowTests.cs` and `PartyWindowTests.cs` do **not** have `using UnityEngine;`, so they are not ambiguous today. This is a latent risk: if anyone adds `using UnityEngine;` to them, they need the same alias. They compiled in this run because the compiler reported no errors for them.
  - `CursorWindow.cs` (production) is resolved by namespace nesting, so it is not ambiguous. It needs no developer action.
- **`Settings`** (Core.Session), `Tile`, `Key` (nested in HudLayer), `Entry`, `Report`, `Mode`, `Side`, `Dir`, `Link`, `Command`, `Profile`, `World`, `Bag`, `Party` and `Deck` have no counterpart in UnityEngine, UIElements, TestTools, NUnit or the imported System namespaces. `Tile` exists only in `UnityEngine.Tilemaps`, which no file imports. `Trace` (an EditMode test helper) would collide only with `System.Diagnostics`, which those files do not import, and that assembly compiled in CI.
- No project type is named Cursor, Screen, Time, Input, Random, Debug, Event, Tooltip, Toast, Camera, Sprite, Color, Font, Label, Button, Image, Slider, Toggle, Application, Assert, Is or Range.
- No file imports `UnityEngine.UI`, `UnityEngine.UIElements` or `UnityEngine.TestTools.Constraints`. Only `UnityEngine.TestTools` is imported, in 8 files, and it has no colliding names.
- **No production collisions** need a developer.

## Other Unity-only compile risks in the P15 tests
- Real csc compiled every file in `SpiritDepths.Tests.PlayMode`, including all P15 tests (CursorTests, InfoTests, KeyTests, MenuTests, PartyWindowTests, WinRig, WindowsInstallTests, BagWindowTests, ChoiceWindowTests, ScreenFlowTests, HudLightOutTests), and reported only the 7 CS0104 errors. Roslyn reports every binding error in a compilation, so any other API that Unity 6000.3 lacks, or any `Assert.That` overload difference, would have been listed. Cascading errors are suppressed only inside the 7 failing expressions. Each of those is `Assert.AreEqual(CursorMode.X, <CursorMode>[, string])`, which binds to NUnit 3.5 `AreEqual(object, object[, string])` once the enum resolves.
- The P15 test files contain no `#if` blocks, so no code was hidden from that compile.
- `MenuTests` checks fullscreen through an injected hook (`fullscreen` list) and does not read `Screen.fullScreen`, so batchmode's fullscreen behaviour does not affect it.

## Untested / open
- The P15 PlayMode and EditMode tests have **not yet run in real Unity**. So far they have only passed on the stand-in runner. Their runtime results, such as IMGUI layout and timing under the real engine, are unknown until the next `unity` run that includes `unity (SpiritDepths)`.
- Windows build and screenshots: not produced yet. They depend on the next run.
- Next step for the Orchestrator: push the `qa(SPIRITDEPTHS-017)` commit. If the push-triggered run does not include the game, run `gh workflow run unity.yml --ref <branch> -f game=SpiritDepths`, then settle the run.
