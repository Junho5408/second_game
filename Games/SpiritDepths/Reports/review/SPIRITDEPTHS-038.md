# Review — SPIRITDEPTHS-038

**Result: APPROVED**

Base 63e414c · commits daafd29 (W-1), 366c2f4 (W-2), bf29dde (W-3), 66aec62 (W-6), e27d0da (W-4), e269e61 (W-5), c1c69b4 (comment), 900c32e (REVIEW) · reviewer: code-reviewer

## Verification (run by the reviewer)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-038` | OK |
| `git diff 63e414c --stat -- Unity/Assets/Game/Core Unity/Assets/Game/Scripts` | empty: no production change |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 2502/2502 |
| `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` | 29/29 pass. `[Sim] F-011 AC-10: seeds 1–200 × floors 1–4·6–9 = 1600 floors checked, 496 with a secret room, violations 0` |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK. The two new files have their `.meta` |

### Mutations (run in a scratchpad copy; the worktree was not touched)

| Mutation | Result |
|---|---|
| M1 `ItemRules.ValidateEquip`: BagFull check moved above the same-kind check | `F013_AC29_SameKindIsCheckedBeforeBagFull` fails (Expected InvalidItemTarget, was BagFull) |
| M2 `RecruitRules.Fail`: `c.LastSeen = c.Pos` after BecomeHunting | `F008_AC12a_TheFailedRecruitItselfSetsLastSeenToTheHero` fails ((1,1) vs (2,1)). R015_Failure… fails too. As review 037 expected, the Submit-level assert in the AC-12a ribbon test stays green: the wild's own sight refresh hides the fault. |
| M3 `FloorTransition.EnterFloor`: every trap of the arrived floor revealed after PlaceArrivals, with no event and no roll | `F017_AC12_ArrivalIsNotEntering_NoProgressRoll` fails on the generation reference (`trap_bogH` vs `trap_bogR`). The old second-session comparison would have stayed green, because both sides change. |
| M4a checker: condition-② walk not confined (`within: null`) | `splitWithSideOpening` fails (both test cases) |
| M4b checker: condition ③ never reported | `doorCutOff` fails (both test cases) |
| M4c checker: the `onRing` check removed | `doorInsideRoom` fails (both test cases) |
| M4d checker: the condition-③ walk treats the secret door as blocking | valid hand floor, seeds 1–3 companion and `splitWithSideOpening` count all fail |

## Warning-by-warning

- **W-1: fixed.** `KnotTests.F013_AC29_SameKindIsCheckedBeforeBagFull` sets up a full bag (16 slots) with the sturdy stack at 20 and the hero wearing sturdy. The result is InvalidItemTarget. The same bag with a nimble knot worn gives BagFull. Both cases check the preconditions (FreeSlots 0, count 20, no nimble stack) and that nothing changed (bag, knot, time). M1 confirms the test catches the reorder.
- **W-2: fixed.** The ribbon test now asserts `LastSeen == (1,1)` after `Submit`, which checks the AC clause literally. The new RecruitRules-level test presets LastSeen to (4,4), calls `RecruitRules.Attempt` directly with `Roll(100)`, and asserts the forced roll was used, the wild stayed Wild and turned Hunting, LastSeen is (1,1), TraitFleeUsed is kept and no time passed. M2 shows it isolates the fail path.
- **W-3: fixed. I accept the implementer's reading.** The reference is `gen.Rules.Floors.Build(gen, 2)` on a fresh `Ac12(seed, false)` world. That is the generation result for (run seed, starter, floor 2) at the same generation state, with no Descend and no arrival. `GenPreview` or `GenFixtures.Trace` would be the wrong reference here. They generate floor 1 first and advance the generation decks, while this scenario's floor 1 is a hand-built room. `DungeonGenerator` says the result depends on the "generation state at the start of N", so their floor 2 would differ. Dropping the "all traps Hidden" fallback is also correct: the generator places revealed traps (M3 output shows `trap_warpR` on the reference), so that assert would be false. The review asked for either option, and the primary one was implemented. The test also has non-vacuity asserts: over the 30 seeds there is at least one trap and at least one secret door. The second-session comparison (F-011 AC-02) is kept as an extra check.
- **W-4: fixed.** There are three new cases: `doorCutOff` (corridor cell (3,18) walled → ③), `doorInsideRoom` (door moved to (3,20) inside the room → ① not on the ring) and `splitWithSideOpening` (row y=22 walled, ring cell (1,22) opened → ②). `TheNewBrokenCasesReportOnlyTheirCondition` also pins the exact count and kind of each case's problems (16 / 1 / 4), so the cases cannot pass because of a side effect. `Walk` now takes `within`, and condition ② walks `within: room`. Condition ③ still walks unconfined, which is right. M4a–c show each case is needed.
- **W-5: fixed.** `CharmTests` uses `as SecretDoorRevealedEvent` and `Assert.IsNotNull`. No `Assert.IsInstanceOf` is left under `Tests/EditMode/Core`.
- **W-6: fixed.**
  - `SecretRoomEscapeCheck.cs` (internal static helper) and `SecretRoomEscapeTests.cs` (7 checker cases, 3 only-their-condition cases, `TheValidHandFloorEscapes` and the seeds 1–3 companion) have no `#if` and no `Explicit` or `Category`. The only `UNITY_5_3_OR_NEWER` mention in the helper is in an XML doc comment.
  - `SecretRoomEscapeSimTests.cs` is still fully wrapped. It now holds only the `[Category("Sim"), Explicit]` class, which has one Sim test. The unused `Core.Util` using is gone.
  - The unwrapped files refer to the Sim class only through `<c>…</c>`, not `cref`, so no doc reference points at a type compiled out under Unity.
  - Unity compile check:
    - The NUnit APIs used are all on the W-03 allowlist: `[Test]`, `[TestCase]`, `Assert.IsTrue/AreEqual/Greater/IsNotNull`, `CollectionAssert.IsEmpty`.
    - The BCL calls exist in netstandard2.1: `List.Exists/TrueForAll`, `Queue<T>`, `nameof`, LINQ `Count` in TrapTests with `using System.Linq`.
    - No C# 10+ syntax is used.
    - The internals used (`HandFloor`, `GenFixtures`, `Creature` internal setters, `Diagnostics.Rooms`) are visible through `InternalsVisibleTo("SpiritDepths.Tests.EditMode")`. `HandFloor`/`GenFixtures` are unwrapped test helpers that other unwrapped tests already use.
  - This file pair has not been compiled by Unity yet. The task's `unity-editmode` item settles that.
- **StatusEffectTests comment: fixed.** It now reads "Tested in full by P08 (SPIRITDEPTHS-010)".

## Checklist

1. **Spec / AC.** All six acceptance criteria are met (see above). The test names match the AC numbers.
2. **Conventions.** The AD-22 Sim and light split is followed, and the APIs are on the W-03 allowlist. Core is untouched.
3. **Boundaries.** Test-only change. The new helper is `internal`, inside the test assembly.
4. **Null / invalid.** `Broken()` throws `ArgumentException` on an unknown case name, so a typo cannot pass silently.
5. **Performance.** The light companion generates 3 seeds × 9 floors, which is small (about 0.3 s in dotnet). In F017_AC12, the 30 extra `Floors.Build` calls are negligible.
6. **Duplication.** The checker now lives in one place and both test classes share it. The duplicate `SecretRoom` lookup was removed.
7. **Regression risk.** None: no production code changed. The Sim result is unchanged (1600 / 496 / 0).
8. **Tests.** Every new test is mutation-sensitive (M1–M4).

## Notes (no action required)

- `TrapTests.cs` F017_AC12 counts secret doors with `part.StartsWith("S")`. That overload compares by culture, while CODING_CONVENTION §1 asks for `StringComparison.Ordinal`. It is harmless for an ASCII "S" in test code. If the line is touched again, use `StartsWith("S", StringComparison.Ordinal)` or count `Tile.SecretDoor` cells directly.
- The F017_AC12 reference calls the same `IFloorBuilder.Build` that the arrival path uses. That matches its purpose: it isolates arrival-time changes. Generator correctness is the job of the F-011 tests.

## 계약 갱신 필요

None. The change only adds test-assembly internals (`SecretRoomEscapeCheck`) and adds or changes no public Core API.

## Status

Verification items are `core-tests`, `review` and `unity-editmode`, with no `qa`. The next status is **AWAITING_UNITY** (`review=pass`).
