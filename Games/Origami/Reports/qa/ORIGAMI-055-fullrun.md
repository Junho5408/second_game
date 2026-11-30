# QA ORIGAMI-055 — track "fullrun": scripted 12-night full runs (brief §10 T14, ARCHITECTURE §15.9)

- QA: qa-engineer · branch `claude/serene-fermat-4bwjlo` · date 2026-11-30
- Scope of this track: AC-1 (scripted full-run Core tests) and the §15.9 replacement for the deleted `WorkshopEconomyRunQaTests`
  (12-night scripts: median → GOOD, weak → Q3 BAD-1, rushed → Q2 BAD-1). Also reports a playtime estimate from the scripts.
  Other ORIGAMI-055 tracks (fuzz, spec transcription, Unity CI, screenshots) are reported in separate files; task status is not changed here.
- New test file: `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Qa/FullRunV3QaTests.cs` (+ `.meta`), 6 tests.

## 1. How the hand scripts were derived

Source: `python3 Games/Origami/Docs/design/balance_check.py econ` (output ALL PASS, same numbers as CONTENT §9.3) and its
functions `v3_run` / `_night` / `V3_PROFILES` (CONTENT §9.2: σ, efficiency, practice loss; purchase policy "buy the next book if
money − price + expected net income to the next quota night ≥ quota × 1.1 and today's paper is still affordable").

The econ model is fractional (expected values). The Core runs need whole sheets and real grades, so QA used one deterministic rule
for every hand (script in the QA scratch area, reproduced in the test's doc comment):

1. Every morning apply the CONTENT purchase policy to the **actual integer money** of the scripted run.
2. Waste round(practice loss × books bought today) sheets (practice).
3. Take the econ plan for the night (best expected sale first). Fold each planned sheet with the catalogue sequence (★3) and display it
   **as long as the night's sales stay ≤ the econ expected income of that night**; otherwise the hand spoils the sheet (`Waste`).
   Unplanned remainder sheets are wasted too. Six sheets every day.
4. All money values in the tables were computed by QA with exact integer R-015 (grade 150, popular book 150, saturation 100/60/30),
   R-016 and R-022 arithmetic, then asserted against Core after every night (settlement total, money after sales / after quota,
   quota status, shortfall) plus the records (total sales, paper 2 × 6 × days − 2, book cost, failures, quotas paid).

Because every scripted night earns ≤ the econ expected value, the scripts are a conservative realisation of the CONTENT profiles.

## 2. Results per scenario (all asserted by Core tests, dotnet PASS)

| Scenario (test) | Books bought (day) | Money after sales / quota (Q1 · Q2 · Q3 · Q4) | Final day | Final money | Ending |
|---|---|---|---|---|---|
| Median → BAD-2 → retry → GOOD (`T14_Median_12Nights_BossLostBad2_RetryEqualsEve_ThenGood`) | B2 2, B3 3, B4 5, B5 7, B6 9 (590) | 93→63 (×3.10) · 318→218 (×3.18) · 374→114 (×1.44) · 916→306 (×1.50) | 13 | 306 (boss loss), 306 (win) | BAD-2, then **GOOD** + epilogue line (306 ≥ 300), retry count 1 |
| Median + lamp oil → TRUE (`T14_Median_LampOil_DragonStar3_SixBooks_IsTrue`) | same | same | 13 | 206 | **TRUE** (dragon ★3, 6 books), no epilogue (206 < 300), 11 boss sheets, 5 used |
| Careful (`T14_Careful_12Nights_LeavesAtLeast600`) | B2 2, B3 3, B4 4, B5 6, B6 7 | 147→117 · 322→222 · 900→640 · 1682→1072 | 13 (eve) | 1072 | — (run continues to the boss; gate ≥ 600 met) |
| Weak (`T14_Weak_FailsQ3_Bad1_RetryRestoresDay7_AndReplaysIdentically`) | B2 2, B3 5 (90) | 95→65 (×3.17) · 142→42 (×1.42) · **254 < 260** | 9 | 254 | **BAD-1 at Q3**, retry chapter 3 |
| Rushed, never buys (brief §5 behaviour) (`T14_Rushed_NoBooks_FailsQ2_Bad1_RetryEqualsFreshReplayOfChapter1`) | none | 79→49 (×2.63) · **82 < 100** | 6 | 82 | **BAD-1 at Q2**, retry chapter 2 |
| Rushed, CONTENT purchase policy (`T14_Rushed_ContentPurchasePolicy_FailsQ3NotQ2`) | B2 2, B3 5 | 87→57 · 125→25 · **219 < 260** | 9 | 219 | BAD-1 at **Q3** (not Q2) |

Boss details (median): R-025 demand list from the scripted sales = `bird, star, cat, boat` (bird 4, star 4, cat 3, boat 3; ties by
catalogue order) — asserted. Loss: three `plane` ★3 pieces (not a demand) → 3 lamps out, 3 sheets used → BossLost / BAD-2.
Win: 4 ★3 hits (HP 12 → 9 → 6 → 3 → 0, S10), dragon from the QA transcription of CONTENT §2: tail (0, 0) → ★2 → GOOD;
tail (0.1, 0.1) → ★3 100 % → TRUE. Story log after GOOD = S1 S2 S3 S5 S6 S7 S8 S9 S10 S11 (S4 never fires because the hand never
opens B3 — expected, R-024). `RestoreChapter` after GOOD → NoRetry.

### RestoreChapter = exact state (reflection compare, `GameScenarios.AssertSameState`, only `RetryCount` excluded)

| Case | Compared with | Result |
|---|---|---|
| BAD-2 → `RestoreChapter` | snapshot object captured on the day-13 morning (boss eve, before lamp oil) | equal; RetryCount 1 |
| Weak BAD-1 (Q3) → `RestoreChapter` | day-7 morning snapshot captured during the run | equal; RetryCount 1 |
| Weak: chapter 3 replayed after the retry | the first failed attempt's end state | equal (money 254, day 9, BAD-1) — determinism R-001 |
| Weak: second `RestoreChapter` | day-7 morning | equal; RetryCount 2 |
| Rushed BAD-1 (Q2) → `RestoreChapter` | day-4 morning snapshot **and** a fresh `OrigamiGame` replaying nights 1-3 | equal to both (R-023 "restore = replay") |

### Comparison with `balance_check.py econ` (CONTENT §9.3, EV model)

| Profile | econ (EV) | Scripted Core run | Note |
|---|---|---|---|
| median | passes, 535 after Q4, margins ×3.52 / ×3.85 / ×1.92 / ×1.88 | passes, 306, ×3.10 / ×3.18 / ×1.44 / ×1.50 | every margin ≥ ×1.2 gate; B6 one day later (9 vs 8) because real money is lower |
| careful | 1377 | 1072 | gate ≥ 600 holds |
| weak | fails **Q4** (475 < 610) | fails **Q3** (254 < 260, short by 6) | B3 bought day 5 (EV: day 4); the integer run is below EV every night |
| rushed | fails **Q4** (164 < 610) | content policy: fails **Q3** (219 < 260); no books: fails **Q2** (82 < 100) | the EV of the no-book rushed hand itself fails Q2 (≈ 98.6 < 100) |

## 3. Acceptance criterion (this track)

| AC-1 item | Result | Evidence |
|---|---|---|
| Median hand reaches GOOD | **PASS** | `T14_Median_12Nights_BossLostBad2_RetryEqualsEve_ThenGood` |
| Weak hand hits BAD-1 at Q3 | **PASS** | `T14_Weak_…` (CONTENT policy, 254 < 260) |
| Rushed hand hits BAD-1 at Q2 | **PASS (with the brief §5 no-book behaviour)** | `T14_Rushed_NoBooks_…`; with the CONTENT purchase policy it fails Q3 instead (`T14_Rushed_ContentPurchasePolicy_FailsQ3NotQ2`) — see BUG-055-fullrun-1 |
| RestoreChapter restores the exact state | **PASS** | 5 reflection compares above |
| Boss win and loss (BAD-2) | **PASS** | median tests |
| TRUE path (dragon ★3 + all 6 books) | **PASS** | `T14_Median_LampOil_DragonStar3_SixBooks_IsTrue` |

## 4. Playtime estimate from the median script (CONTENT §9.5 formula)

72 sheets, 5.46 mean catalogue actions per sheet (spoiled sheets counted at the planned model's full length, practice sheets at the
day's mean), 6 books × 4 first reads × 20 s, story 3 min, intro 2 min, boss sheets × (sheet fixed + 8 dragon actions) + 2 min:

| Speed | First-try GOOD (5 boss sheets) | BAD-2 + retry + GOOD (8 boss sheets) |
|---|---|---|
| slow (15 s / 20 s / 90 s) | 167 min | 174 min |
| normal (10 s / 15 s / 60 s) | **118 min** | **123 min** |
| fast (6 s / 10 s / 40 s) | 79 min | 82 min |

Normal speed ≈ 2 h — matches the brief target (≈ 120 min) and CONTENT §9.5 (124 min). A chapter retry adds the replayed chapter
(≈ 20-30 min, CONTENT) on top. This is a formula estimate, not a measured human playtime.

## 5. Bugs / findings

### BUG-055-fullrun-1 — spec inconsistency: where the weak / rushed hands fail (Low)
- Affected: AC-1 of ORIGAMI-055 / brief §10 T14 ("weak hits BAD-1 at Q3, rushed at Q2") vs `Docs/design/CONTENT_SPECS.md` §9.3
  (`balance_check.py econ`: 서툰 and 서두름 both fail at night 12 / Q4; §9.3 already notes the difference from the brief).
- Preconditions / reproduction: `python3 Games/Origami/Docs/design/balance_check.py econ` → weak `475 < 610 → BAD-1`, rushed
  `164 < 610 → BAD-1`. Run `FullRunV3QaTests`: the integer realisation of the same profiles fails weak at Q3 (254 < 260) and rushed
  at Q3 (219 < 260); rushed fails at Q2 (82 < 100) only when it never buys a book (brief §5 behaviour).
- Expected: one documented expectation for where weak / rushed fail. Actual: three sources disagree (brief: Q3/Q2; CONTENT EV: Q4/Q4;
  scripted integer runs: Q3/Q3, or Q2 with the brief no-book behaviour).
- Impact: no code defect, no gameplay block — the CONTENT gate ("weak fails ≥ 1 quota") holds in every model. The weak Q3 failure is
  marginal (short by 6), so its chapter is sensitive to small balance changes.
- Owner: game-designer (CONTENT §9.3 wording) / Orchestrator (AC wording). Reproducibility: always (deterministic).

No Core code defects were found by this track: every QA-computed money value, quota result, record, ending, story log and restore
compare matched Core on the first run.

## 6. Verification

- `bash studio/scripts/verify_core.sh Origami` → `Passed: 1221, Failed: 0` (1215 before + 6 new), `== Origami: PASS ==`.
- `dotnet test --filter FullRunV3QaTests` → 6/6 passed, 2.9 s total; no compiler warnings from the new file.
- Mutation check: changing the weak night-9 expected money 254 → 255 made `T14_Weak_…` fail (shortfall 5 vs 6) — the tables are
  really asserted. File restored afterwards.
- `python3 Games/Origami/Docs/design/balance_check.py econ` → `ALL PASS` (same table as CONTENT §9.3).

## 7. Untested / limits

- Scripts sell only ★3 pieces (catalogue sequences); ★2 / ★1 sales in a full run are not exercised here (covered by unit tests of
  R-015). The hand's lower skill is modelled as spoiled sheets, capped by the EV income per night.
- Boss loss by running out of sheets inside a full run is not scripted here (covered by BossNightV3QaTests / F016 tests).
- Bankrupt endings inside a full run: not reached by any profile script (covered by WorkshopV3ReplayQaTests).
- Unity execution of these tests: pending the ORIGAMI-055 CI run (the file is under `Tests/EditMode/Core/`, so Unity EditMode runs it).
