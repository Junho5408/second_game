# Review: SPIRITDEPTHS-020 — P03 follow-up: WorldJson encoding test hardening (W7)

**Result: APPROVED**

| Item | Value |
|---|---|
| Base commit | 7953d2c |
| Reviewed commits | d396f45 (tests), c680d48 (status) |
| Changed files | `Unity/Assets/Game/Tests/EditMode/Core/State/WorldJsonTests.cs` (test only), task file |
| Core diff | empty (`git diff 7953d2c -- Unity/Assets/Game/Core` → no files) |

Scope note: the independent checker's text in the dispatch prompt describes the W-01..W-03 fixes of SPIRITDEPTHS-019
(already COMPLETED). It does not cover this task. This review judges SPIRITDEPTHS-020 against its own acceptance criterion
and against W7 in `Reports/review/SPIRITDEPTHS-005.md`.

## Verification run

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-020` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (969/969) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Encoder mutation runs on a scratch copy (one mutation at a time, full suite each time, baseline restored = 969/969) | 16/16 mutations killed (table below) |

## Acceptance criterion

AC: "Each mutation that replaces a W7-listed leaf with a constant fails at least one test (checked per mutation)." **Met.**

I wrote my own mutations of `Core/State/WorldJson.cs`. They are independent of the developer's 18. Where possible I chose
constants equal to the Rich() value, which is the hardest case, because then only the isolating single-leaf tests can catch them.

| Mutation (WorldJson.cs) | Failed tests |
|---|---|
| PosJson `y` → const 1 | 5 |
| PosJson x/y swapped | 5 |
| traps `y` → const 4 (= Rich value) | 1 |
| traps `y` → `Cell.X` | 1 |
| piles `y` → const 3 (= Rich value) | 1 |
| placements `y` → const 3 (= Rich value) | 1 |
| `progress.inc` → `Hex(State)` | 1 |
| `progress.inc` → `Hex(0UL)` | 1 |
| identified ids → const `"charm_map"` (= Rich value) | 1 (W07 two-id order test) |
| finalAllies ids → const `"clodpup"` (= Rich value) | 1 |
| candidate `creature` → const 1 (= Rich value) | 1 |
| override Atk/Def swapped | 3 |
| override Hp/Agi swapped | 3 |
| override Agi → const 44 (= Rich value) | 1 |
| `lastSeen` writes `AiGoal` | 4 |
| `aiGoal` writes `LastSeen` | 4 |

Every W7 fix suggestion is covered:
- y-only mutations exist for arrival, stairsDown, aiGoal, lastSeen, traps, piles and placements.
- Override `[11,22,33,44]` has a value assert plus one mutation per slot.
- identified has a value assert and a two-id definition-order assert in `W07_DictionaryCollectionsUseDefinitionOrNameOrder`.
- finalAllies has a value assert and a same-length replacement.
- The candidate creature id has a mutation of its own.
- `progress.inc` is checked against `Seeds.Create(7, StreamKind.Progress).Inc`.

## Checklist

1. Spec/AC: met (see above).
2. Conventions: test-only change, namespace and style match the file. Core is untouched. The `inc` hex assert uses `CultureInfo.InvariantCulture`.
3. Boundaries: only `WorldJsonTests.cs` changed (`StateFixtures.cs` was in scope but not needed).
4. Null/invalid state: n/a (tests only). The new Rich() fields (final ally, ally override, wild lastSeen) leave all existing asserts valid (969/969).
5. Performance: 13 new test cases, each one Rich() and two encodes. Negligible.
6. Duplication: `W7_SingleLeafMutationChangesExactlyThatLeaf` reuses the existing `Diff` harness and `Diagnostics` helper. It is stricter than the
   `Mutations` table (the diff must equal exactly `[path]`), so the second table is justified rather than duplicated.
   The `run.finalAllies` table entry was correctly changed to a length change, because Rich() now has one id.
7. Regression risk: none. Production code is unchanged, and the full suite passes.
8. Test sufficiency: shown by the mutation table.

## Findings

None blocking. No warnings.

Note (no action): the developer recorded the per-mutation check only as an aggregate in the task note ("18 encoder mutations ... each fail
>=1 test"). The per-mutation evidence the AC asks for is in the table above.
