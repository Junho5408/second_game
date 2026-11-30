# QA ORIGAMI-055 — track "fuzz": v3 shadow-model fuzz + v3 spec transcription

- Task: ORIGAMI-055 (full v3 QA), track **fuzz** (ARCHITECTURE §15.9 items handed to T14: "v3 shadow-model fuzz" and "v3 spec QA transcription tests").
- Branch: `claude/serene-fermat-4bwjlo`. Production code was not changed. Task status was not changed (other QA tracks are still running).
- Verdict for this track: **PASS**. The game matched the independent model after all 62,400 fuzz commands. All 32 transcribed ACs pass. No code defect was found. One Low finding is a documentation mismatch (BUG-055-fuzz-1).

## 1. Deliverables

| File | Content |
|---|---|
| `Unity/Assets/Game/Tests/EditMode/Core/Qa/ShadowModelV3FuzzQaTests.cs` (+ .meta) | v3 shadow-model fuzz: 3 tests |
| `Unity/Assets/Game/Tests/EditMode/Core/Qa/V3SpecTranscriptionQaTests.cs` (+ .meta) | literal transcription of 32 FEATURE [Core] ACs that no QA test covered yet |

## 2. Shadow-model fuzz (`ShadowModelV3FuzzQaTests`)

### What the model contains (typed by QA, not read from the Core catalogue)
- **Data**: book prices (0/30/60/100/200/200), page counts (27/26/28/26/29/41, BOSS 12), the 24 base prices in catalogue order (CONTENT §1), the R-015 popular-book table, quotas 30/100/260/610 on nights 3/6/9/12, beat table order S1..S11, and the R-018 ending table.
- **Rules**:
  - R-002 start state and C-360 `RunSetup` Day/Eve start states (paid quotas, S3/S5/S7/S8/S6 already fired).
  - R-003 mode table, including day 13 (table and bed give WrongMode) and boss mode.
  - The rejection order of every command (R-006, R-007, R-009, R-010, R-014, R-019, R-023, R-025, R-026).
  - R-006 sheets: free first sheet, 6 per day, free boss sheets.
  - R-008 guide visibility and step-score count.
  - R-010 current book, page per book, `TurnPage` clamp/even rule, locked book shows page 0, BOSS readable only in phase 2.
  - R-013 candidates.
  - R-014 `BuyBook`.
  - R-015 saturation price tags and settlement lines.
  - R-016/R-017/R-022 settlement, quota, 13th morning and bankruptcy (no check after night 12).
  - R-020 records and money identity.
  - R-023 snapshots (days 1/4/7/10/13, not on a bankrupt morning), `RestoreChapter` and retry count.
  - R-024 beats (fire once, table order, S4 on the first visible B3 whether owned or not, S6 on the day-8 morning).
  - R-025 boss: demand list (my own sort), damage of ★ (HP floored at 0), demand cycle, lamps, phase 2 with dragon, ★1 rule, loss checks (lamps, and the last sheet).
  - R-026 lamp oil.
- **Taken from the game** (not modelled): fold-engine geometry (whether a `Fold`/`Crease` with layers ≥ 0 is accepted) and the recognition of free-hand random folds. For random folds the model still checks:
  - the recognised model is a current candidate (R-013);
  - the grade matches the percent thresholds 97/93/85 (R-012);
  - a crumpled result is below 85 %.
- **Predicted by the model**: the recognition of every QA-transcribed CONTENT §2 macro. The macros are plane, house, dog, tulip and cicada (via `V2SpecBook`), plus envelope, hat, pencil, sailboat, penguin and dragon typed from §2, plus `Var(0.01/0.06/0.15)` and dragon T-02. Expected results:
  - candidate: (model, grade), with score ±0.01 of CONTENT §4.3; references must be 100 %;
  - not a candidate: crumpled.

### Driver
- **Seeds**: 240 fixed seeds (`55000 + i·7919`), 260 commands each, so **62,400 commands**.
- **Start states**: 25 % `NewRun`, 50 % `RunSetup(day 1..12, money ∈ {0..1000}, random books, random sales)`, 25 % `Eve` (day 13).
- **Commands**: all 21 commands. The generator is biased by mode and also sends invalid arguments (`door`, `null`, `""`, `B7`, `BOSS`, `b1`, layers −1/9, points off the paper). About 45 % of the time when seated or in boss mode with no sheet, it inserts a "Ref macro" (TakeSheet → §2 steps → Finish). In boss mode the macro aims at the current demand or the dragon.

### Checks after every command
1. The predicted reason (or acceptance) equals the game's reason, and `Accepted` agrees with it.
2. Rejected commands:
   - `Snapshot` is the **same reference** (unchanged);
   - no beats, settlement, recognition, plan or guide score;
   - `FoldError` is set only for InvalidFold, and is `InvalidLayers` when layers < 0.
3. Accepted commands:
   - a new snapshot is published;
   - a settlement is returned only for `Sleep(yes)` and a recognition only for `Finish`;
   - the beat list equals the model's;
   - fold plans and guide scores are present exactly when expected;
   - the settlement (lines model/book/grade/popular/k/price, total, quota status/night/amount, money after, end reason, next day, next popular book) equals the model's, and each price tag equals its settlement price.
4. A full view is compared field by field (`ViewOf(model)` == `ViewOf(snapshot)`):
   - day, money, sheets, mode, book open/visible, current book, all 7 pages, owned books and models;
   - free sheet, tutorial finished, HasSat;
   - the sheet: tutorial flag, folds, actions, can-undo, guide visible, score count, area 4;
   - display (with price tags), completions by grade, sales, failures, all totals, quotas count/total;
   - retry count, retry chapter, chapter, popular book, next quota, story log, lamp oil;
   - the full boss state, BOSS pages available, end reason, ending, epilogue, ended, can-restore.
5. R-020: money = 20 + sales − paper − books − oil − quotas, and money ≥ 0.

### Tests and results
| Test | Result |
|---|---|
| `V3Fuzz_240Seeds_GameMatchesShadowModel_AfterEveryCommand` | **pass** (23 s dotnet) |
| `V3Fuzz_SameSeed_GivesTheSameTrace_AndDifferentSeedsDiffer` (24 seeds run twice, every trace line identical — R-001) | **pass** (4 s) |
| `V3Fuzz_EveryNoRetryPath_IsReached` (scripted boss win → `RestoreChapter` NoRetry → `NewRun` through the same model) | **pass** |

Coverage of the 240-seed run (the test fails if any of these coverage counts drops below its minimum):

```
Commands 62400, Accepted 48174, Settlements 1408, PaidSales 696, QuotasPaid 203, Night12Paid 9, QuotaFailed 148,
Bankrupt 13, BossStarts 106, BossHits 189, BossPhase2 24, BossWon 20, BossLost 73, TrueEndings 4, DragonStar1 3,
Restores 183, MaxRetry 5, NewRuns 504, Pieces 3737, MacroFinishes 4728, BooksBought 76, OilBought 8,
BossBookOpened 3, MaxDay 13, S4 101;
rejections RunEnded 155, WrongMode 5154, UnknownTarget 134, SheetOnTable 667, NoSheetsLeft 375, NotEnoughMoney 580,
NoSheet 4386, InvalidFold 263, NothingToUndo 296, NoFolds 406, NoGuide 703, UnknownBook 738, AlreadyOwned 192,
NotAvailable 104, NoRetry 73
```

All 15 rejection reasons were produced and matched.

**Sensitivity check (mutation)**: I removed the day-10 chapter snapshot from the model. The fuzz then failed at seed 78757 step 137 with `retryChapter model 3 / game 4`. I then restored the model. This shows the comparison catches a single-rule deviation.

## 3. V3 spec transcription (`V3SpecTranscriptionQaTests`)

**Newly transcribed** — these [Core] ACs were not covered by any earlier test in `Tests/EditMode/Core/Qa/`. All pass.

| Feature | ACs | Test(s) |
|---|---|---|
| F-001 | AC-03, AC-13, AC-14 | `F001_AC03_…`, `F001_AC13_…`, `F001_AC14_…` (also checks the QA-computed day-4 sales 38) |
| F-003 | AC-02, AC-03 | `F003_AC02_…`, `F003_AC03_…` |
| F-004 | AC-03, AC-04, AC-05, AC-06, AC-07 | `F004_AC03…AC07` |
| F-005 | AC-01, AC-02, AC-03, AC-05 (including the Flip-only `Unfold`), AC-08 | `F005_AC01_AC02_…`, `F005_AC03_…`, `F005_AC05_…`, `F005_AC08_…` |
| F-007 | AC-04, AC-06, AC-07 | `F007_AC04_…`, `F007_AC06_…`, `F007_AC07_…` |
| F-008 | AC-01, AC-05 (both paragraphs) | `F008_AC01_…`, `F008_AC05_…` |
| F-009 | AC-07 | `F009_AC07_…` (dragon from the QA transcription vs 24 candidates and 24 + dragon) |
| F-015 | AC-01 (beat table typed from R-024, 9 texts = 339 chars, rereadable door list), AC-02, AC-05 | `F015_AC01_…`, `F015_AC02_…`, `F016_AC02_F015_AC05_…` |
| F-016 | AC-01 … AC-10 | `F016_AC01…AC10` |

**Already covered by earlier QA tests** (not duplicated):

| Feature | ACs | Covered in |
|---|---|---|
| F-001 | AC-01, 02, 04–12 | `WorkshopAcSpecQaTests`, `WorkshopV3ReplayQaTests` |
| F-001 | AC-15 | Every `WsDriver.Ok` invariant check, and now every fuzz step |
| F-003 | AC-01, 04, 08 | — |
| F-004 | AC-01, 02 | — |
| F-005 | AC-04, 07, 10, 11 | `F005_CommandLevel_…` |
| F-005 | AC-06, 09, 12–16 | `FoldingSpecQaTests` / `WorkshopAcSpecQaTests` |
| F-006 | AC-01–08 | `WorkshopTutorialQaTests` |
| F-007 | AC-01, 02, 03, 05 | — |
| F-008 | AC-02, 03, 04 | — |
| F-009 | AC-01–06 | `RecognitionSpecQaTests` |
| F-010 | AC-01–06 | — |
| F-011 | AC-01–07 | — |
| F-012 | AC-01–08 | — |
| F-013 | AC-01, 02 | — |
| F-015 | AC-03, 04 | — |

[Unity] ACs are outside this track; they are covered by the CI track of ORIGAMI-055.

## 4. Verification

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | **PASS** — 1256/1256 (1 m 7 s), including the 3 fuzz and 32 transcription tests |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-055 --role qa` | OK (run before commit) |

## 5. Bugs

### BUG-055-fuzz-1 — FEATURE "공통 표기" gives `Var(0.06)` as 95 %, the game scores it 94 % (Low, documentation)
- **Affected**: FEATURE_SPECS "공통 표기" (`Var(0.06) = house ★2(95%)`) and CONTENT §4.3 J-05 (`house 0.951`). Owner: game-designer (doc). The code is within tolerance.
- **Precondition**: B1 owned.
- **Steps**: `Sit`, `TakeSheet`, `Fold((−1,1),(−1,−1))`, `Fold((−1,0),(−0.6,−0.74))`, `Fold((1,0),(0.6,−0.74))`, `Finish`.
- **Expected (FEATURE text)**: house ★2, 95 %.
- **Actual**: house ★2, score 0.9499, so **94 %**.
  - The grade is correct.
  - The score is within R-011 ±0.01 of CONTENT and within MATCH_ERROR_MAX 0.005 (difference 0.0011).
  - The result screen would show "94%" where the spec text says 95 %.
- **Evidence**: fuzz output line `percent notes: … var006: FEATURE 95% / CONTENT 0.951, game 0.9499 = 94%`.
  - Also observed and within tolerance: dragon T-02 `CONTENT 0.888, game 0.8901 = 89%`. FEATURE gives no percentage for T-02.
- **Reproducibility**: always (deterministic).
- **Suggestion**: write `Var(0.06) = house ★2 (94–95 %)` or drop the percentage from the abbreviation. No code change is needed.

No Critical, High or Medium defects were found by this track.

## 6. Untested areas and assumptions
- **Fold geometry and recognition of free-hand folds**: these are taken from the game. They are covered separately by `FoldingSpecQaTests` and `RecognitionSpecQaTests`.
- **Boss-sheet tutorial status (assumption, spec silent)**: on an `Eve` setup, `FreeSheetAvailable` is still true, so the first boss sheet is the run's first `TakeSheet`. R-008 calls that sheet the tutorial sheet. The game treats boss sheets as non-tutorial and leaves `FreeSheetAvailable` unchanged, and the model follows the game. R-025 does not say which is right. I did not report this as a bug; it may be worth a sentence in GAME_RULES R-025.
- **`DemandIndex` after entering phase 2**: not compared (no spec value). `CurrentDemandId` (null in phase 2) is compared.
- **Fuzz reach**: models without a QA transcription (rocket, crown, cup, rabbit, fox, cat, fish, whale, boat, icecream, tie, bird, blintz, star) appear only through random folds or `RunSetup` sales. They are not used as Ref macros.
- **Out of scope for this track**: Runtime/UI, PlayMode, the Unity CI run, balance scripts and playtime (other ORIGAMI-055 tracks).
