# QA ORIGAMI-055 — v3 full QA: consolidated report + completeness critic

- QA: qa-engineer (critic) · branch `claude/serene-fermat-4bwjlo` · date 2026-11-30 · tree HEAD before this commit `f254537`
- Track reports: `ORIGAMI-055-fullrun.md` (AC-1, playtime from scripts), `ORIGAMI-055-fuzz.md` (AC-5),
  `ORIGAMI-055-gates.md` (AC-2, AC-4, AC-6). This file sums them up, adds the critic's independent checks and sets the status.
- **Final QA verdict (§8): COMPLETED** — CI run 46414143597 (head `d468276`) passes compile / EditMode 1321/1321 / PlayMode 450 + 3 known inconclusive / Windows build; local `check_shots.py --strict` exit 0. All unity-* items = pass.
- Earlier verdict (history): **AWAITING_UNITY** (`core-tests = pass`; `unity-compile / unity-editmode / unity-playmode / unity-build = pending`).
  No Critical/High bug; every criterion that can be checked without Unity CI has evidence. The task was still IN_PROGRESS, and
  `task.py` only allows IN_PROGRESS → REVIEW (`transition IN_PROGRESS -> AWAITING_UNITY not allowed`). So the status was set to
  **REVIEW**. The 4 new QA test files get a code review, and then the task goes QA → AWAITING_UNITY. No review was skipped or faked. **Caveat for the Orchestrator:** AC-3 includes "screenshots
  strict", and the current runtime still produces the `boss_window` warning (BUG-055-gates-1, Medium). Resolve it (reframe
  the pose or add a documented check exemption) before or together with the ORIGAMI-055 CI run. Otherwise AC-3 will fail on that item.

## 1. Acceptance criteria

| AC | Criterion | Result | Evidence |
|---|---|---|---|
| AC-1 | Scripted full-run Core tests: median → GOOD; weak → BAD-1 at Q3; rushed → BAD-1 at Q2; RestoreChapter exact; boss win + loss; TRUE path | **PASS** (with Low spec note BUG-055-fullrun-1) | `FullRunV3QaTests` (6 tests), plus the critic's `QaCriticV3Tests` (2 tests). The rushed hand fails Q2 only with the brief's never-buy behaviour; with the CONTENT buy policy it fails Q3. |
| AC-2 | `balance_check.py` all v3 modes ALL PASS; `check_content_tables.py --fresh` OK | **PASS** | gates §2–3: 9 modes exit 0 / ALL PASS, 14/14 gates; tables 41/41 OK. Critic re-ran `econ` and `boss` with the same numbers (§3). |
| AC-3 | Unity CI run with `unity (Origami)` covering all commits: compile, EditMode, PlayMode, build, screenshots strict | **PASS** (§8) | Run 46414143597 (head `d468276`, contains all ORIGAMI-055 and ORIGAMI-058 commits, job `unity (Origami)`): 0 `error CS`; EditMode 1321/1321 incl. the 43 new QA tests; PlayMode 450 passed + 3 known inconclusive; build Succeeded, artifact `Origami-windows-build` 15376519103; strict shots exit 0. `Reports/build/ORIGAMI-055.md`. |
| AC-4 | Playtime estimate vs 2 h; Finish performance with 25 references measured once | **PASS** | Median 124.0 min at normal speed (EV plans) and 118 / 123 min (integer median script, first-try GOOD / with a BAD-2 retry). Finish median 2.90 ms, p95 4.31 ms, max 7.69 ms (.NET 8, 25 refs). |
| AC-5 | §15.9 handover: v3 shadow-model fuzz (legal/illegal sequences vs an independent GAME_RULES model; rejections leave the snapshot unchanged; determinism) and v3 spec transcription | **PASS** | `ShadowModelV3FuzzQaTests`: 240 seeds × 260 = 62,400 commands, all 15 rejection reasons, a mutation was caught. `V3SpecTranscriptionQaTests`: 32 [Core] ACs. |
| AC-6 | Run `check_shots.py --strict` locally on the CI player shots and report | **PASS** (§8) | On run 46414143597 player shots: `check_shots.py --strict` exit 0, 28/28 shots ok, `boss_window` vignette 1.66 `(exempt)` via ORIGAMI-058. (Earlier, gates §6 on run 46405288765: exit 1 → BUG-055-gates-1, now resolved.) |

## 2. User v3 request → evidence

| User requirement (DECISIONS 2026-11-30) | Evidence | Gap / only verifiable by |
|---|---|---|
| ≈ 2 h playtime | Formula estimate 118–124 min (normal speed); slow 167–175, fast 79–83 | **Human playtest only**: the per-action times are assumptions (CONTENT W-4) |
| Short story: why trapped, who buys the paper, revealed at the boss | Beat table S1–S11 transcribed (F-015 AC-01, 9 texts); the median run logs S1 S2 S3 S5 S6 S7 S8 S9 S10 S11; S10 reveal at HP 0 (F-016); ending texts name the master | Reading flow and pacing: playtest. S4 fires only if B3 is opened, so a player who never opens B3 skips it (by design, R-024) |
| Many models, bought one book at a time | 6 books × 4 = 24 + dragon; prices total 590 (`BookCatalogTests`, `CatalogCompleteTests`); `BuyBook` in fuzz (76 purchases) and in every scripted run; recog / shortcut / confusion gates PASS | — |
| Money quotas; bad ending if one is missed | Q 30/100/260/610 on nights 3/6/9/12; BAD-1 at Q2 (rushed), Q3 (weak), **Q4 (critic, natural run)**, Q1 (`F001_AC03`); bankruptcy → BAD-1 (`WorkshopV3ReplayQaTests`); fuzz: 148 failed quotas, 13 bankruptcies | — |
| One final boss | Boss only on day 13 (fuzz invariants, `Inv`); BAD-2 and its retry; GOOD/TRUE; NoRetry after a win | Boss feel / readability: playtest; visuals partly CI screenshots |
| Kept: first-person night workshop, 3D drag folding, fold from the book only, shape grading with stars, guide on the first sheet only | Core parts: R-008 guide in fuzz + `WorkshopTutorialQaTests`; grading in `RecognitionSpecQaTests` | First-person / 3D drag / UI: Unity PlayMode (CI) + playtest |

## 3. Critic's independent re-checks

| Check | Command | Result |
|---|---|---|
| Core suite | `bash studio/scripts/verify_core.sh Origami` (before adding tests) | `Passed: 1256, Failed: 0`, PASS. Matches the fuzz/gates claim of 1256. |
| Spot check 1: econ margins | `python3 Games/Origami/Docs/design/balance_check.py econ` | median ×3.52 / ×3.85 / ×1.92 / ×1.88, careful 1377, weak 475 < 610, rushed 164 < 610, play time 124 min; ALL PASS. Matches gates §2. |
| Spot check 2: boss win rate | `balance_check.py boss` | median 86.8 % (97.3 % with oil), careful 99.6 %, weak 61.1 %, rushed 53.3 %; ALL PASS. Matches. |
| Spot check 3: `boss_window` vignette | `gh api …/actions/artifacts/15372107380/zip`; `metrics.json` read with `python3 -I`; PNG inspected | `corner 0.0683, centre 0.0412, vignette 1.658, warnings ["vignette 1.66 > 0.8"]`. Matches gates §6. Visually the scene is readable: a dark window pane in the centre and a lamp-lit wall in the corners. This confirms the Medium (not High) rating: the gate and the pose disagree, not a rendering defect. |
| Claim "054 reports say no warnings" | `Reports/qa/ORIGAMI-054.md:24`, `Reports/build/ORIGAMI-054.md:38` | Confirmed wrong; metrics.json lists the warning. |
| Claim "no runtime change since c7a6e80" | `git diff --stat c7a6e80..HEAD` | Only Docs/design, Reports, Tasks and QA test files changed. Confirmed. |

### Gap found and closed: `QaCriticV3Tests.cs` (2 tests, new)
No earlier test played a run **from NewRun** that passes Q1–Q3 and fails **Q4**. Q4 is where CONTENT §9.3 (EV model) puts the
weak and rushed failures. Chapter-4 `RestoreChapter` had only been checked from a `RunSetup` start.
- `Critic_NaturalRun_PassesQ1ToQ3_FailsQ4_Bad1_RestoreEqualsTheDay10MorningOfThatRun`: median nights 1–9 (money 114, 6 books, 3 quotas
  paid), then nights 10–12 with every sheet wasted: 102 / 90 / 78. Q4 fails with shortfall 532, giving BAD-1, day 12, chapter 4,
  no epilogue, and RunEnded rejection. `RestoreChapter` equals that run's day-10 morning by reflection compare (only RetryCount
  excluded). Replaying the same choices reproduces the same end state.
- `Critic_Q4Retry_ThenBetterChapter_ReachesTheBossEve_AndWins`: same failure → restore → median nights 10–12 give 306 after Q4,
  day 13, RetryChapter 5, RetryCount 1. The boss demands are bird / star / cat / boat; four ★3 hits plus a ★3 catalogue dragon with
  6 books give TRUE with the epilogue line (306 ≥ 300). Then `RestoreChapter` is rejected with NoRetry.
- Both pass. A mutation (shortfall 532 → 531 and a different demand order) made both fail, and the file was restored.
- `verify_core.sh Origami` after adding them: **`Passed: 1258, Failed: 0`**, PASS. `check_meta.py`: OK.

## 4. Open bugs

| ID | Severity | Feature | Summary | Owner |
|---|---|---|---|---|
| BUG-055-gates-1 (**RESOLVED** by ORIGAMI-058, verified §8) | **Medium** | CI screenshot tour `boss_window` / `check_shots.py` vignette rule | Strict check exit 1: vignette 1.66 > 0.8 (centre = dark window pane). Blocks the AC-3 item "screenshots strict". The ORIGAMI-054 QA and build reports wrongly say there were no warnings. | ORIGAMI-054 owner (`Scripts/Systems/ShotPoses.cs`) or a studio change to `check_shots.py` with a DECISIONS entry; Orchestrator decides |
| BUG-055-fullrun-1 | Low | Spec: where the weak / rushed hands fail | Brief/AC say Q3/Q2; CONTENT §9.3 EV says Q4/Q4; integer scripts give Q3 (weak, short by only 6) and Q3 (rushed with the buy policy) or Q2 (rushed, never buys). The gate "weak fails ≥ 1 quota" holds in every model. | game-designer (CONTENT §9.3 wording) / Orchestrator (AC wording) |
| BUG-055-fuzz-1 | Low | FEATURE "공통 표기" `Var(0.06)` | The spec says house ★2 (95 %); the game scores 0.9499, shown as 94 %. Within tolerance; documentation only. | game-designer |

Details, steps and evidence for each bug are in the track reports.

## 5. Not verified here: only CI or a playtest can verify these

- **Unity CI (AC-3)**: compile, EditMode, including the 4 new QA files (fullrun, fuzz, transcription, critic; the 62,400-command fuzz takes about 23 s on
  dotnet and will be slower on Mono), PlayMode (only the known 3 OnGUI inconclusive allowed), Windows build `Origami-windows-build`,
  screenshots strict. These must be judged from a `unity` run whose job list has `unity (Origami)` and whose head contains `f254537`
  plus the critic commit `7ab02b4`.
- **Finish time in the Windows player** (Mono/IL2CPP); only .NET 8 was measured.
- **Playtime ≈ 2 h**: formula only; needs a human playtest. A weak hand is probably also slower; at slow speed it reaches BAD-1 at about 127 min.
- **Human-hand difficulty**: the σ-based grade rates (errors gate) are simulated. Real drag accuracy in 3D first-person has not been measured.
- **Story readability, boss presentation, sound, Korean text rendering, OnGUI drawing** (3 inconclusive OnGUI tests): playtest.
- Boss-sheet tutorial status on an Eve start (fuzz assumption; spec silent) — suggest a sentence in GAME_RULES R-025.

## 6. Verification commands (critic)

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` (before) | Passed 1256, Failed 0, PASS |
| `dotnet test … --filter QaCriticV3Tests` | 2/2 passed; mutated → 2/2 failed; restored |
| `bash studio/scripts/verify_core.sh Origami` (after) | Passed 1258, Failed 0, PASS |
| `balance_check.py econ`, `balance_check.py boss` | ALL PASS, numbers equal to the gates report |
| artifact 15372107380 `metrics.json` | `boss_window` vignette 1.658, warning present |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-055 --role qa` | OK |

## 7. Post-review QA pass (task in QA)

- Review `Reports/review/ORIGAMI-055.md`: **APPROVED_WITH_WARNINGS**. W-1 (about 31 s of dotnet runtime) has the reviewer's recommendation
  "no change needed now; check the EditMode duration in the CI run", so the EditMode step time will be checked when the CI result is read.
  W-2 (duplicated median table/helpers) is optional maintenance. It does not change behaviour, so the test files were not touched in this pass.
  W-3 is a spec note for game-designer (GAME_RULES R-025) and does not belong in a test file.
- Re-run on HEAD `be30af8`: `bash studio/scripts/verify_core.sh Origami` → Passed 1258, Failed 0, `== Origami: PASS ==`;
  `check_meta.py Games/Origami/Unity` → OK.
- BUG-055-gates-1: ORIGAMI-058 (`aae622c`, a check_shots vignette exemption for `boss_window`) has been committed and reviewed, but it is not
  COMPLETED. AC-3 "screenshots strict" depends on it. The CI judgement must use a run that also contains the ORIGAMI-058 commits.
- **Status: QA → AWAITING_UNITY**, with `unity-compile / unity-editmode / unity-playmode / unity-build = pending`. The Orchestrator should push and then run
  `unity.yml` with `game=Origami` on a commit that contains `be30af8` (or later). After that run, QA reads the CI result, runs `check_shots.py --strict` on the
  player shots, and settles the task.

## 8. Unity CI verification (task in AWAITING_UNITY)

- Run https://github.com/Junho5408/second_game/actions/runs/46414143597 — `workflow_dispatch`, `game=Origami`, head `d468276`,
  conclusion success; job `unity (Origami)` 141838058920 success, `screenshots (Origami)` 141847151886 success.
  Every ORIGAMI-055 commit (de5d55d … d468276) and ORIGAMI-058 commit (aae622c, be30af8, 2b8211f) is an ancestor of the head.
- **Compile:** 0 `error CS` (editmode.log, playmode.log, job log).
- **EditMode:** 1321 total / 1321 passed / 0 failed. New QA tests 43/43 passed: FullRunV3QaTests 6, ShadowModelV3FuzzQaTests 3,
  V3SpecTranscriptionQaTests 32, QaCriticV3Tests 2.
- **EditMode duration vs run 46405288765:** 297.80 s → 460.87 s (+163.07 s, +54.8 %); the 4 QA classes take 214.65 s, of which
  ShadowModelV3FuzzQaTests 199.22 s (≈ 23 s on dotnet). Test step 11 m 13 s → 13 m 25 s. Review W-1 asked for this check: not a defect
  and well within the job's limits, but it is the slowest class in the suite. Recommendation (optional, Orchestrator decides): cut the
  fuzz seed count under Unity (e.g. 240 → 60 seeds) and keep the full 240 on dotnet. No test changed in this pass.
- **PlayMode:** 453 total / 450 passed / 0 failed / 3 inconclusive — only the known `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`,
  `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`, `BossHudInsetTests.OnGui_DrawsTheInsetInPhase1`.
- **Windows build:** `Build Finished, Result: Success.`, `[StudioBuild] result=Succeeded errors=0 size=108731496`; artifact
  `Origami-windows-build` id **15376519103**, 45,474,119 B.
- **Screenshots strict (AC-3 / AC-6):** artifact `Origami-screenshots` 15376963546 downloaded via `gh api`;
  `python3 studio/scripts/check_shots.py --strict <dl>/player` → **exit 0**, 28/28 shots `ok`, `boss_window` 1.66 `(exempt)`.
  BUG-055-gates-1 is resolved.
- Open (Low, unchanged, documentation only): BUG-055-fullrun-1, BUG-055-fuzz-1. No Critical/High/Medium bug open.
- **Status: AWAITING_UNITY → COMPLETED**, `unity-compile / unity-editmode / unity-playmode / unity-build = pass`.
