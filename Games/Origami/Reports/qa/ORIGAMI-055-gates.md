# QA ORIGAMI-055 — track "gates": balance gates, content tables, playtime, Finish performance, strict screenshots

- QA: qa-engineer · branch `claude/serene-fermat-4bwjlo` · date 2026-11-30 · tree HEAD at measurement `2016798`
- Scope of this track: AC-2 (balance_check v3 all modes, check_content_tables --fresh), AC-4 (playtime estimate vs the 2-hour
  target, Finish performance with 25 references), AC-6 (local `check_shots.py --strict` on the CI player shots).
  Other tracks: `ORIGAMI-055-fullrun.md` (AC-1), fuzz / spec transcription (AC-5) and Unity CI (AC-3) are reported separately.
  No test code was added by this track. The task status is not changed here.

## 1. Results per acceptance criterion (this track)

| AC | Item | Result | Evidence (sections below) |
|---|---|---|---|
| AC-2 | `balance_check.py` all v3 modes ALL PASS | **PASS** | §2: 9/9 modes exit 0, `ALL PASS`; 14/14 gates PASS in `all` |
| AC-2 | `check_content_tables.py --fresh` OK | **PASS** | §3: `표 41개 중 문서에 있음 41개` / `OK`, exit 0, 5 m 28 s |
| AC-4 | Playtime estimate vs 2 h target | **PASS** (median normal speed 124.0 min) | §4 |
| AC-4 | Finish performance with 25 references, measured once | **PASS** (median 2.90 ms, p95 4.31 ms, max 7.69 ms) | §5 |
| AC-6 | `check_shots.py --strict` locally on the CI player shots | **FAIL** — exit 1, one warning: `boss_window` vignette 1.66 > 0.8 | §6, BUG-055-gates-1 |

## 2. `balance_check.py` — every v3 mode

Command: `python3 Games/Origami/Docs/design/balance_check.py <mode>` (run from `Games/Origami/Docs/design`, numpy present).

| Mode | Exit | Last line | Wall time | Gate lines |
|---|---|---|---|---|
| `all` | 0 | ALL PASS | 32.9 s | 14 × PASS (all listed below) |
| `recog` | 0 | ALL PASS | 17.1 s | recog-topn-needed, recog-invariance, recog-snap, recog-test-states, recog-pairs (**max 0.772 < 0.80**) |
| `shortcut` | 0 | ALL PASS | 15.4 s | shortcut (paid + dragon < 0.91; highest paid: star 0.899, cicada 0.892, cat 0.888, pencil 0.875) |
| `errors` | 0 | ALL PASS | 0.1 s (cache) | errors-star3-sigma1 (≥ 50 %), errors-recognised-sigma2 (≥ 85 %) |
| `errors --fresh` | 0 | ALL PASS | — | same two gates; tables identical to the cached run (`diff` of all `|` lines empty) |
| `confusion` | 0 | ALL PASS | 0.2 s | confusion-sigma3 (< 1 %): **0 / 400 for all 25 models** |
| `econ` | 0 | ALL PASS | 0.3 s | econ-median-margin (≥ ×1.2), econ-weak-fails, econ-careful-left (≥ 600) |
| `boss` | 0 | ALL PASS | 1.2 s | boss-median-win (**86.8 %** in 80–92 %) |
| `steps` | 0 | ALL PASS | 0.2 s | (table only) |
| `books` | 0 | ALL PASS | 0.2 s | (table only) — `모든 책 + 보스 쪽 = 189쪽` |

Key numbers (econ, EV model, CONTENT §9.3):

| Profile | Result | Q1 / Q2 / Q3 / Q4 margin | Money after Q4 | Books | Spent on books |
|---|---|---|---|---|---|
| careful (σ 1 mm) | passes 12 nights | ×5.70 / ×4.72 / ×4.17 / ×3.26 | 1377 | 6 | 590 |
| median (σ 2 mm) | passes 12 nights | ×3.52 / ×3.85 / ×1.92 / ×1.88 | 535 | 6 | 590 |
| weak (σ 3 mm) | BAD-1 at night 12 (475 < 610) | ×3.66 / ×1.94 / ×1.71 / ×0.78 | — | 4 | 190 |
| rushed (σ 3 mm, eff 0.7) | BAD-1 at night 12 (164 < 610) | ×3.26 / ×1.54 / ×1.03 / ×0.27 | — | 3 | 90 |

Boss (20000 runs, 9 sheets / 11 with lamp oil): careful 99.6 % / 100.0 %, median **86.8 %** / 97.3 %, weak 61.1 % / 84.8 %,
rushed 53.3 % / 78.3 %. Mean boss sheets used: 5.9 / 7.5 / 8.2 / 8.4.

Note (already filed as BUG-055-fullrun-1, not re-filed): the EV model fails weak and rushed at **Q4**; the brief §10 / AC-1 wording
says Q3 / Q2. The econ gate itself ("weak fails ≥ 1 quota") passes.

## 3. `check_content_tables.py --fresh`

`python3 Games/Origami/Docs/design/tools/check_content_tables.py --fresh` → `표 41개 중 문서에 있음 41개`, `OK`, exit 0,
real 5 m 28 s (user 15 m 59 s). Every table printed by the 8 v3 modes (errors re-simulated without cache) appears verbatim in
`CONTENT_SPECS.md`.

## 4. Playtime estimate vs the 2-hour target

Model = CONTENT §9.5 / `balance_check._play_minutes` (fold timing: per action 15 / 10 / 6 s, per sheet 20 / 15 / 10 s, per night
90 / 60 / 40 s for slow / normal / fast; + first read 20 s × 4 models × owned books, story 3 min, intro 2 min; boss = mean boss sheets
× (sheet fixed + 8 dragon actions × action time) + 2 min). The plan per profile is the `v3_run` EV plan of `balance_check.py econ`;
the mean boss sheets per profile come from `_boss_stats` (same seeds as the boss gate). QA script:
`scratchpad/pt/pt.py` / `pt2.py` / `pt3.py` (imports `balance_check`, no repo change).

| Profile | Sheets | Mean actions / sheet | Books | Boss sheets | Nights (normal) | Fixed | Boss | **Total normal** | Slow | Fast |
|---|---|---|---|---|---|---|---|---|---|---|
| careful | 72 | 5.84 | 6 | 5.91 | 100.1 | 13.0 | 11.4 | **124.4 min** | 175.9 | 82.7 |
| median | 72 | 5.60 | 6 | 7.48 | 97.2 | 13.0 | 13.8 | **124.0 min** | 175.2 | 82.5 |
| weak (to BAD-1 at Q4, no boss) | 72 | 4.13 | 4 | — | 79.6 | 10.3 | — | **89.9 min** | 126.7 | 60.1 |
| rushed (to BAD-1 at Q4, no boss) | 69 | 4.27 | 3 | — | 78.1 | 9.0 | — | **87.1 min** | 123.3 | 57.8 |

- **Median: 124.0 min at normal speed vs the ≈ 120 min target (+3 %) — PASS.** Matches CONTENT §9.5 (124) exactly and the fullrun
  track's integer-script estimate (118 min first-try GOOD, 123 min with one BAD-2 retry).
- Careful: 124.4 min — careful hands fold longer models (5.84 actions) but use fewer boss sheets, so they land on the same 2 h.
- Weak: 89.9 min to the first BAD-1 (Q4, EV model). One chapter-4 retry (nights 10-12) adds 19.5 min, the boss (if then passed) 15.0 min
  → ≈ 124 min for a weak hand that retries once and reaches the boss. With the integer Core script (fullrun track: BAD-1 at **Q3**),
  nights 1-9 take 60.1 min + ≈ 7 min fixed ≈ 67 min to the first BAD-1; a chapter-3 retry adds ≈ 20.0 min.
- Rushed: 87.1 min to BAD-1 (Q4, EV); integer Core script with no books: BAD-1 at Q2 after nights 1-6 = 39.9 min + fixed ≈ 45 min.
- Limits: formula estimate with assumed action/sheet/night times (CONTENT W-4), not a human playtest. A weak hand is plausibly also a
  slower hand (slow column: 126.7 min to BAD-1).

## 5. Finish recognition performance with 25 references (measured once)

Harness: throwaway console app in the QA scratchpad (`scratchpad/timing/`, net8.0 Release, `ProjectReference` to
`Games/Origami/Core.Build/Core.Build.csproj` = the netstandard2.1 / C# 9 Core build). It calls
`Recognizer.Recognize(ModelCatalog.ReferenceState(id), <all 25 ids>, ModelCatalog.Recognition)` for each of the 25 reference
states (24 sellable + dragon), 3 warm-up passes, then 20 timed calls per model (n = 500). Machine: 4 vCPU Intel Xeon @ 2.30 GHz.

| Measure | Value |
|---|---|
| Recognition catalogue size | 25 references × 8 D4 outlines |
| First access `ModelCatalog.Recognition` (cold, incl. static catalogue + reference folding + JIT) | **683.5 ms** (paid at load: `OrigamiApp.Build` touches it before the first Finish, `OrigamiApp.cs:592`) |
| First `Recognize` (JIT cold) | 9.86 ms |
| Warm `Recognize`, 25 candidates — median / p95 / max | **2.90 ms / 4.31 ms / 7.69 ms** |
| Slowest models (median) | cicada 4.39 ms, plane 4.10 ms, rocket 3.52 ms, star 3.50 ms, dragon 3.50 ms |
| Fastest (median) | house 2.09 ms, fish 2.24 ms, pencil 2.25 ms |
| Correctness side check | 25 / 25 references recognised as themselves (★3), 0 mismatches |

Finish is a one-off per sheet (not per frame); < 8 ms worst case is below one 60 Hz frame (16.7 ms) on this CPU. No cull needed
(brief §6 / ARCHITECTURE §15 assumption confirmed). Not measured: Unity Mono/IL2CPP on the Windows player (typically slower than
.NET 8 RyuJIT; no on-device numbers).

## 6. Strict screenshot check on the CI player shots

- Run: https://github.com/Junho5408/second_game/actions/runs/46405288765 (branch `claude/serene-fermat-4bwjlo`, head `c7a6e80`,
  conclusion success; jobs `unity (Origami)` success, `screenshots (Origami)` success). `git diff c7a6e80..HEAD` touches no
  `Scripts/`, `Core/`, `Data/`, `Art/` or `check_shots.py`, so the shots still represent the current runtime.
- Artifact `Origami-screenshots` (id 15372107380, 43 421 082 bytes, sha256 `40c44f79…315efd`) downloaded with
  `gh api repos/Junho5408/second_game/actions/artifacts/15372107380/zip`, extracted in the scratchpad.
- Player tour `shots.json`: status ok, exitCode 0, Direct3D11 "Microsoft Basic Render Driver", 1024×720, 32.3 s.
- Per DECISIONS 2026-11-29 the strict brightness gate applies to the player shots **without `_rt`** (14 PNGs + `shots.json`).

`python3 studio/scripts/check_shots.py --strict <14 player shots>` → **exit 1**

| shot | mean | vignette | paper | magenta | result |
|---|---|---|---|---|---|
| bed | 0.093 | 0.30 | - | 0.0 % | ok |
| boss_dragon | 0.120 | 0.37 | - | 0.0 % | ok |
| **boss_window** | 0.115 | **1.66** | - | 0.0 % | **vignette 1.66 > 0.8** |
| calendar | 0.089 | 0.23 | - | 0.0 % | ok |
| counter | 0.132 | 0.32 | - | 0.0 % | ok |
| desk | 0.091 | 0.18 | - | 0.0 % | ok |
| desk_deferred | 0.093 | 0.18 | - | 0.0 % | ok |
| desk_nopost | 0.162 | 0.59 | - | 0.0 % | ok |
| door | 0.068 | 0.29 | - | 0.0 % | ok |
| door_inside | 0.157 | 0.34 | - | 0.0 % | ok |
| fireplace | 0.164 | 0.25 | - | 0.0 % | ok |
| seated | 0.267 | 0.14 | 0.758 | 0.0 % | ok |
| seated_deferred | 0.272 | 0.14 | 0.772 | 0.0 % | ok |
| walk_start | 0.081 | 0.23 | - | 0.0 % | ok |

Post vs nopost: desk 0.18 / 0.59 vignette, 0.091 / 0.162 mean → vignette visible.
For reference (not gated): all 28 player PNGs incl. `_rt` → exit 1 with the same single warning (`boss_window_rt` 0.72 ok);
the editor (llvmpipe, Gamma) `_rt` set has 10 "mean outside 0.06-0.35" warnings (known, report-only by DECISIONS 2026-11-29).

## 7. Bugs

### BUG-055-gates-1 — strict screenshot gate fails on the player shot `boss_window` (Medium)
- **Feature:** CI screenshot tour, boss phase-1 view (`ShotPoses` row `boss_window`, ORIGAMI-054) vs `studio/scripts/check_shots.py`
  vignette rule (corner/centre luma ≤ 0.8). Blocks ORIGAMI-055 AC-3/AC-6 ("screenshots strict").
- **Preconditions:** CI run 46405288765 artifact `Origami-screenshots`.
- **Steps:** download the artifact (above) → copy `player/*.png` without `_rt` + `player/shots.json` to a folder →
  `python3 studio/scripts/check_shots.py --strict <folder>`.
- **Expected:** exit 0, every player shot `ok` (as for ORIGAMI-028…034).
- **Actual:** exit 1. `boss_window` 1024×720: corner 0.0683, centre 0.0412, vignette **1.658 > 0.8**. The CI's own `metrics.json`
  in the same artifact already records `"warnings": ["vignette 1.66 > 0.8"]` for `boss_window` (the workflow step is report-only,
  so the job stays green). `Reports/qa/ORIGAMI-054.md` line 24 and `Reports/build/ORIGAMI-054.md` line 38 state that metrics.json has
  no warnings for the player boss shots — that statement is wrong.
- **Analysis (from the image):** the pose looks straight at the night window, so the centre 20 % box is the dark pane (thin demand
  outline only) while the corners are the lamp-lit plaster wall. The scene is readable (window, 12 paper scraps, plane silhouette,
  inset, sheet count 9 all visible); the metric's "centre brighter than corners" assumption does not hold for this composition.
  So this is most likely a gate/pose mismatch, not a rendering defect — but the strict gate fails as specified.
- **Owner / fix options (Orchestrator decision):** ORIGAMI-054 owner (`Scripts/Systems/ShotPoses.cs` — reframe `boss_window` so the
  centre box is not the bare pane), or a studio change to `check_shots.py` (per-shot vignette exemption for window shots) with a
  DECISIONS entry. Also correct the ORIGAMI-054 QA/build report sentence.
- **Reproducibility:** always (deterministic metric on the archived PNG).

No other defects found in this track.

## 8. Verification commands

| Command | Result |
|---|---|
| `balance_check.py all / recog / shortcut / errors / confusion / econ / boss / steps / books` | 9 × exit 0, `ALL PASS` |
| `balance_check.py errors --fresh` | exit 0, `ALL PASS`, tables identical to cached |
| `tools/check_content_tables.py --fresh` | `표 41개 중 문서에 있음 41개` / `OK`, exit 0 |
| scratch timing harness (Core.Build, Release) | 25 refs, warm median 2.90 ms, p95 4.31 ms, max 7.69 ms, cold catalogue 683.5 ms |
| `check_shots.py --strict` (14 player shots, no `_rt`) | **exit 1** — boss_window vignette 1.66 > 0.8 |
| `bash studio/scripts/verify_core.sh Origami` | `Passed: 1256, Failed: 0`, `== Origami: PASS ==` (includes the other tracks' test files in the tree) |

## 9. Untested / limits

- Finish timing measured on .NET 8 RyuJIT only; Unity Mono / Windows player timings not measured.
- Playtime is a formula estimate (assumed per-action/sheet/night times), not a human playtest; chapter-retry time is estimated
  from the replayed nights only.
- Screenshot judgement covers the pixel metrics + visual check of `boss_window`/`boss_window_rt`; other shots were not inspected
  visually in this track. In `boss_window` a 2 s result toast "종이비행기 ★3 (일치도 100%)" from the tour's scripted day-12 Finish is
  still on screen at boss start; it is an artefact of the instant debug state replay (real play has walk/sleep/settlement in between),
  so it is not reported as a bug.
- The CI run predates the ORIGAMI-055/057 commits (no runtime changes since); a CI run containing all ORIGAMI-055 commits is the
  CI track's responsibility.
