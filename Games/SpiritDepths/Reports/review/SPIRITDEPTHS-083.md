# Review: SPIRITDEPTHS-083 — APPROVED

Base: 57b7673 · Head reviewed: 42ee730 · Branch: worktree-agent-a7279d3a35bf1b93e

## Verification
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-083` | OK |
| `verify_core.sh SpiritDepths` | PASS, 3614/3614 |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 57b7673 -- Unity/Assets/Game/Core Unity/Assets/Game/Scripts` | empty (no production change) |
| Mutation probe (scratch copy): comment out `break;` in `MediaValidator.CheckBakedEdges` (line 482) | 1 failure (`P40_AC01_TwoBakedFramesAreOneErrorNamingFrame0`), 3613 pass: the mutant is killed |

The independent checker also ran helper mutants in a scratch copy. Each of these failed the new tests: no per-kind count check, no eave size check, no transparent-pixel check, eave rows widened to 0-3, and frames iterated in reverse.

## Checklist
1. **Acceptance criteria**
   - AC1 (079 W-1): `P40_AC01_TwoBakedFramesAreOneErrorNamingFrame0` asserts exactly 1 error. It must name `tile_moss_water frame 0` and `right column` and must not name `frame 1`. The mutant fails it.
   - AC2 (079 W-2): the moss-negative loop now rejects `region_moss`, `moss:` and `tile_moss_`. Two synthetic negative cases cover the checks:
     - `P43_AC04_AnExtraPieceFailsTheKindCount` covers the per-kind count and the total.
     - `P43_AC04_AWrongEaveFailsTheCompletenessCheck` covers the 16x5 size and a transparent pixel in row 2 of frame 1. A row-3 hole is allowed, and the test includes a clean control.
   - AC3 (076 W-2): the four `StepOf` tests are renamed `IC13_StepOf_*`.
   - AC4: verify_core passes.
2. **Conventions**
   - Only W-03 allowlisted asserts are used: `Assert.AreEqual/IsTrue/IsFalse/IsEmpty`, `CollectionAssert.AreEqual`, `StringAssert.Contains`.
   - C# 9 constructs only: `out _`, out-var declared in an expression, `params string[][]`.
   - The new helpers (`ReplacingSprites`, `SpriteJson`, `Repeat`) reuse the existing Core `JsonReader`/`JsonWriter`/`JsonValue` API, which `WithoutSprites` already uses.
3. **Boundaries:** the change is test-only. All 3 changed files are in `file_scope`.
4. **Null/invalid states:** not applicable. The premise asserts guard the synthetic data (the extra piece is read, and the small eave is read with height 5).
5. **Performance:** two extra `LoadArt` calls in one test, which is negligible.
6. **Duplication:** `ReplacingSprites` builds on `WithoutSprites` instead of duplicating it. This is acceptable.
7. **Regressions:** existing asserts are unchanged. The only change to an existing assert widens the moss check, which makes it stricter.
8. **Tests:** sufficient. The exact-list assertions are deterministic because they rely on helper message formats and on the content counts already fixed by `P43_AC04_TheRegionSetsAreComplete`. Palette letter `3` is opaque in `tiles.json`. If it changed, the clean control or the parser would fail loudly instead of passing silently.
9. Not a doc task.

## Findings
None.

## Notes
- Unity EditMode compilation of the new test code is confirmed only by the task's `unity-editmode` CI item, so the next status is AWAITING_UNITY.
- The old `StepOf_*` names remain only in the historical report `Reports/review/SPIRITDEPTHS-076.md`. This is expected.
