# Review ORIGAMI-055 — v3 full-QA test files

- Reviewer: code-reviewer · branch `claude/serene-fermat-4bwjlo` · base `151bbba` · date 2026-11-30
- Scope reviewed: the 4 new QA test files under `Unity/Assets/Game/Tests/EditMode/Core/Qa/` (+ .meta) from commits
  `ef73c06`, `2016798`, `7ab02b4`; QA reports `Reports/qa/ORIGAMI-055*.md` read for context.
- **Result: APPROVED_WITH_WARNINGS**

## Verification

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-055` | OK |
| `git show --stat` of every `ORIGAMI-055` commit | only Tests/EditMode/Core/Qa (4 .cs + 4 .meta), Reports/qa, task file. **No production code changed.** |
| `bash studio/scripts/verify_core.sh Origami` | Passed 1258, Failed 0 (1 m 6 s) — PASS |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `dotnet test --no-build --filter` the 4 new classes (trx timing) | 43/43 passed, 30.8 s total: fuzz 22.8 s, determinism 4.8 s, careful run 1.4 s, all others < 0.4 s |

## Checklist

1. **Spec / AC** — AC-1 (median GOOD/TRUE/BAD-2+retry, weak BAD-1 at Q3, rushed BAD-1 at Q2, exact RestoreChapter, boss win+loss,
   TRUE) is covered by `FullRunV3QaTests` (6 tests) plus `QaCriticV3Tests` (Q4 failure from NewRun, chapter-4 restore, retry → TRUE).
   AC-5 is covered by `ShadowModelV3FuzzQaTests` (independent model, rejected ⇒ same snapshot reference, no side outputs,
   determinism trace compare) and `V3SpecTranscriptionQaTests` (32 [Core] ACs).
   Spot checks of expectations against the specs:
   - Median table nights 1–3 recomputed by hand (20 − 10 paper + 48 = 58; 58 − 30 − 12 + 73 = 89; 89 − 60 − 12 + 76 − 30 = 63): match.
   - `QaCriticV3Tests` 114 − 3×12 = 78, shortfall 610 − 78 = 532: match.
   - F-016 AC-06 / AC-07 tests match FEATURE_SPECS lines 399–400 literally.
   - Shadow-model data (book prices 0/30/60/100/200/200, quotas 30/100/260/610 on 3/6/9/12, R-015 price formula with
     150/100/60 grade, 150 popular, 100/60/30 saturation, R-018 ending table, epilogue ≥ 300) is typed in the test, consistent with GAME_RULES.
2. **Conventions** — Tests are in the `Origami.Tests.Qa` namespace, inside the existing EditMode assembly. No UnityEngine. They are C# 9 compatible
   and build under `Core.Build`. Helpers reused: `WsDriver`, `GameScenarios.AssertSameState`, `V2SpecBook`, all in the same assembly.
3. **Boundaries / independence** — The shadow model does not read Core catalogues, rules or pricing. It takes only two things from the game, and both
   are declared in the file header and in the fuzz report §2: fold-engine acceptance for layers ≥ 0, and recognition of random free-hand folds.
   For those, the model still checks the candidate set, the grade ↔ percent thresholds, and crumpled < 85 %. The full-run scripts use
   `ModelCatalog.Find(id).Steps` only to fold. All money values are QA-computed constants. A mutation was reported as caught, both for the fuzz and for the critic tests.
4. **Null / invalid states** — The fuzz deliberately sends null, empty and unknown ids, negative and oversized layers, and points off the paper. It compares all 15
   rejection reasons and asserts that rejected commands carry no beats, settlement, recognition, plan or guide score.
5. **Performance** — see W-1.
6. **Duplication** — see W-2.
7. **Regression risk** — These are test-only changes. No existing test was modified or weakened.
8. **Test sufficiency** — Good. The coverage guards in the fuzz test fail if the random walk stops reaching quotas, bankruptcy, boss
   phase 2, BOSS pages, retries, S4, or any rejection reason. This prevents a silent loss of fuzz strength.

Determinism: fixed seeds (`55000 + i·7919`) and `System.Random(seed)`. The traces are culture-invariant (`CultureInfo.InvariantCulture`), and the code uses no time or
environment inputs. The same-seed test compares 24 seeds line by line.

## Findings

### W-1 (Low) — EditMode runtime grows by about 31 s on dotnet
- **Where:** `ShadowModelV3FuzzQaTests.cs:1159` (240 seeds × 260 commands, 22.8 s) and `:1197` (24 seeds run twice plus 2 more runs, 4.8 s).
- **Problem:** The new classes take about 46 % of the dotnet Core suite time (31 of 66 s). Unity EditMode runs on Mono, which is usually
  2–3× slower, so this may add 1–1.5 min to the CI EditMode step.
- **Impact:** CI time only. It is not a correctness problem, and the total is still reasonable.
- **Recommendation:** Check the EditMode duration in the ORIGAMI-055 CI run. If it becomes an issue, lower the determinism test to
  about 8 seeds (the full fuzz already proves agreement), or put the fuzz under `[Category("Slow")]`. No change is needed now.

### W-2 (Low) — Median hand table and fold helper are duplicated
- **Where:** `QaCriticV3Tests.cs:29-42` (`MedianRows`) and `:44-60` (`FoldCat3`), duplicating `FullRunV3QaTests.cs:62-76` and `:139-153`.
  The dragon sequence is also typed three times: `FullRunV3QaTests.Dragon`, `ShadowModelV3FuzzQaTests.DragonSteps`, and the transcription file.
- **Impact:** If CONTENT changes prices or the dragon sequence, the copies must all be edited the same way. A missed copy gives a
  confusing failure, not a false pass, so the risk is limited to maintenance.
- **Recommendation:** When these tests are next touched, make `FullRunV3QaTests.Median` / `FoldCat` `internal static` and reuse them. Optional.

### W-3 (Info) — Model follows the game on one rule that the spec does not state
- **Where:** fuzz report §6. A boss sheet on an `Eve` start is non-tutorial and leaves `FreeSheetAvailable` unchanged.
- **Impact:** If the designer later decides otherwise, the fuzz will need a matching update. The assumption is documented.
- **Recommendation:** game-designer adds a sentence to GAME_RULES R-025 (already suggested in the QA report).

### Info — Open QA bugs are not test defects
- BUG-055-fullrun-1: the rushed hand fails Q2 only with the never-buy script. The test names say so (`RushedNoBooks`,
  `RushedContentPolicy_FailsQ3NotQ2`), so the tests are honest. The AC/CONTENT wording is a decision for the Orchestrator or game-designer.
- BUG-055-fuzz-1: the fuzz checks the score within ±0.01 and only records the percent difference, which is consistent with R-011.
- BUG-055-gates-1 (Medium, boss_window strict shot) is outside the test files. It will block AC-3 at the CI stage, not this review.

No Critical, High or Medium findings in the reviewed files.
