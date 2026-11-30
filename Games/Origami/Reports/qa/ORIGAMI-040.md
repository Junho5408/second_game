# QA — ORIGAMI-040 (v3 content: 25 models, 6 books, balance_check v3)

- QA: qa-engineer · Date: 2026-11-30 · Branch: claude/serene-fermat-4bwjlo · HEAD: c7e2e1e (includes ORIGAMI-041 reconciliation 835b469)
- Judged against the **current merged docs (HEAD)**, as instructed (ORIGAMI-041 later reconciled 039/040)
- Inputs read: AGENTS.md, Tasks/ORIGAMI-040.json, Reports/review/ORIGAMI-040.md, Docs/research/2026-11-30-v3-brief.md, DECISIONS 2026-11-30 rows (v3 decisions plus crosscheck rulings 1–3)
- **Result: PASS.** The task needs only `review`, and that passed: APPROVED_WITH_WARNINGS. The task has no `unity-*` items.

## Commands run by QA

| Command | Result |
|---|---|
| `balance_check.py recog` | exit 0 · PASS recog-topn-needed / recog-invariance / recog-snap / recog-test-states / recog-pairs (max 0.772 < 0.80) · ALL PASS |
| `balance_check.py shortcut` | exit 0 · PASS shortcut (paid + dragon < 0.91) · ALL PASS |
| `balance_check.py errors --fresh` (no cache) | exit 0 · PASS errors-star3-sigma1 (≥ 50%) / errors-recognised-sigma2 (≥ 85%) · ALL PASS |
| `balance_check.py confusion` | exit 0 · PASS confusion-sigma3 (< 1%) · ALL PASS |
| `balance_check.py econ` | exit 0 · PASS econ-median-margin / econ-weak-fails / econ-careful-left · ALL PASS |
| `balance_check.py boss` | exit 0 · PASS boss-median-win (86.8% in 80–92%) · ALL PASS |
| `balance_check.py steps`, `books` | exit 0 · ALL PASS |
| `balance_check.py v2-econ`, `v2-recog`, `v2-steps` | exit 0 · "경제 검증 OK", "판정 검증 OK" (all J-01..J-18 lines OK) |
| QA's own table diff: every `|` block in the 8 fresh v3 outputs searched verbatim in CONTENT_SPECS.md | 41 tables, 0 missing |
| `tools/check_content_tables.py` | 표 41개 중 문서에 있음 41개 · OK |
| v2 sequences: `REF[plane/house/tulip/dog/cicada]`, `MODELS` and `BASE` loaded from base 654a469 and from HEAD, then compared | all identical |
| Op types across the 25 `REF` sequences | only `F` (99) and `C` (26). No new ops |
| `verify_core.sh Origami` | PASS (735/735) |
| `check_meta.py Games/Origami/Unity` | OK |

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| AC-1 | recog/shortcut/errors/confusion/econ/boss all exit 0 and print PASS for every gate | **PASS** | Table above. `errors` was run with `--fresh` |
| AC-2 | CONTENT §1–§2: 24 sellable models in 6 books + dragon, exact sequences, existing ops only; tables equal a fresh run | **PASS** | §1 has 25 rows (B1–B6 × 4 + `dragon`). §2 has one sequence per model. Ops are F/C only. 41/41 tables match a fresh run |
| AC-3 | v2 sequences unchanged; v2 checks pass or are superseded with a reason | **PASS** | REF/MODELS/BASE are identical to 654a469. The v2 modes still pass. §9.7 gives the reason for each superseded check |
| AC-4 | Economy and boss numbers in §5/§9 come from the script | **PASS** | §5 price table, §9.3 quota tables, §9.4 boss table and §9.5 time table are verbatim script output (in the 41). The script constants `V3_QUOTA`, `V3_SAT`, `V3_POPULAR` and `V3_BOSS_*` = 12/3/9/+2/100 match §9.1 |

## Spot checks (cross-document consistency at HEAD)

| # | Value / rule | CONTENT | GAME_RULES / FEATURE / GAME_DESIGN | OK |
|---|---|---|---|---|
| 1 | Quotas 30/100/260/610 (sum 1000) on nights 3/6/9/12 | §9.1, §6.7 | R-022 table row, GD l.21/65/100, F-008 AC-11 | yes |
| 2 | Book prices 0/30/60/100/**200**/200, sum 590 | §3.1, §9.1 | GR l.21 + "브리프와 다른 점" 9, GD l.70 | yes |
| 3 | Boss sheets 9, +2 with oil = 11; HP 12; lamps 3; oil 100, max 1 | §9.1, §6.10 | R-025, GR constants l.27/31, F-016 AC-01/AC-08 | yes |
| 4 | Sale formula and example values: plane ★3 popular 13→7→3, house 18→10→5, house normal 12 | §5 table | R-015 example l.227 | yes |
| 5 | Hand-computed price cells: cicada ★3 normal k1 = 78, cicada ★1 popular k3 = 13, star ★2 popular k2 = 39, boat ★1 normal k2 = 9 | §5 | formula R-015 | yes |
| 6 | Popular book schedule B1 B2 B1 B3 B2 B4 B3 B5 B4 B6 B5 B6 | §5 | R-015 table l.224, `V3_POPULAR` | yes |
| 7 | Page counts P_b = 2 + Σ(actions + 2), hand-computed: B1 27, B2 26, B3 28, B4 26 (covers 2/7/13/19), B5 29, B6 41 (cicada 29), BOSS 12; spreads = ceil(P/2) | §3.1 | F-007 AC-01 | yes |
| 8 | B1 page 6 = plane step 4. Line (0,1)–(−0.8284,−1) = (−2t,−1). Arrow (−1,0)→(0,−0.4142) | §2 plane | F-007 AC-02 | yes |
| 9 | Ending priority BAD-1 > BAD-2 > TRUE > GOOD, texts, epilogue line at money ≥ 300 | §8 | R-018 table, F-012 AC-02, GD l.118 | yes |
| 10 | Window is not an E target (shutter open from day 13); door at (−3.0,−2.2) is 4.32 m from bed and 5.54 m from counter (≥ 1.5 m); start point is 2.04 m from bed and 2.61 m from door | §6.1, C-8 | R-004 l.115, "다른 점" 1, DECISIONS ruling 2 | yes (review W-2 resolved) |
| 11 | Fish gets a D16 diagonal crease (3 → 4 actions); gates re-run | §0 C-3, §1, §2 fish | DECISIONS ruling 3 | yes (review W-3 resolved) |
| 12 | Quota-margin arithmetic: 500/260 = ×1.92, 1145/610 = ×1.88, 475/610 = ×0.78, 1987−610 = 1377. Book spend: weak 190 (B2+B3+B4), rushed 90 | §9.3 | GD l.42–43, l.101 | yes |
| 13 | Boss demand list: top-4 sold, ties broken by catalogue order, padded with B1 models; phase 2 dragon ★1 = sheet lost only | §9.4 | R-025 | yes |
| 14 | Grade thresholds 85/93/97, GRADE_PCT 150/100/60, START 20, PAPER 2, DAILY_SHEETS 6, saturation 100/60/30 | §4, §9.1 | GR constants l.16–26, F-011 AC-04 | yes |

## [Core] ACs that use CONTENT values (testability)

| AC | Exact expected values in CONTENT? | Verdict |
|---|---|---|
| F-007 AC-01 (page layout) | §3.1 covers and page counts. QA recomputed all of them by hand | testable |
| F-007 AC-02 (B1 p.6 diagram) | §2 plane step 4 line and arrow (t-exact) | testable |
| F-010 AC-03 (T-01: house 0.728 ±0.01) | §4.3 T-01 row (passes as gate `recog-test-states`) | testable |
| F-010 AC-05 (24 × 3 × 2 × 3 price cells) | §5 table, every cell present | testable |
| F-011 AC-01 (J table) | §4.3 gives the result and top candidate ±0.01. The J **inputs** are not in CONTENT v3; they are only in `balance_check.py` (lines ~740–760) and in the v2 Core tests | testable via script/v2 tests (see O-2) |
| F-011 AC-02 (25 nearest + top 12 ±0.01, 300 pairs < 0.81) | §4.1 table and top-12 line | testable |
| F-016 AC-05 (T-02: dragon 0.888 ★1) | §4.3 T-02 row (passes as gate `recog-test-states`) | testable |

## Bugs

None at Critical, High or Medium severity.

### BUG-ORIGAMI-040-1 (Low) — stale cross-reference in the balance_check.py docstring (review N-1, still open)
- Feature: balance_check.py header documentation
- Preconditions / steps: `sed -n 20p Games/Origami/Docs/design/balance_check.py`
- Expected: "이유는 CONTENT_SPECS v3 §9.7" (the v2 supersession table)
- Actual: "이유는 CONTENT_SPECS v3 §9.4" (§9.4 is the boss section)
- Reproducibility: always. Impact: documentation only

### BUG-ORIGAMI-040-2 (Low) — wording in §9.3: "9일에 책 6권" vs "8일 아침 B6"
- Feature: CONTENT_SPECS §9.3 second bullet
- Steps: read CONTENT_SPECS.md line 848 next to the §9.3 table (median row, night 8 `267 +B6`)
- Expected: "8일 아침에 책 6권을 모두 가지고". This is how GAME_DESIGN l.43 says it
- Actual: "9일에 책 6권을 모두 가지고(8일 아침 B6)". It is not wrong, but the two docs phrase the day differently
- Reproducibility: always. Impact: none on numbers

## Observations (not bugs)

- O-1 (review W-1): Q3/Q4 tension drift is accepted. DECISIONS ruling 3 makes CONTENT §9 the numeric source of truth, and GAME_DESIGN l.42 quotes ×1.92/×1.88. Weak and rushed now fail only at night 12. Re-check this in playtest.
- O-2: F-011 AC-01 points to the "§4 J 표" for J-02..J-18, but CONTENT v3 lists only IDs and results, not the inputs. The inputs are in `balance_check.py` and the existing v2 Core tests (735 pass). F-011 belongs to ORIGAMI-039/041 scope; this note is for the implementer.
- O-3 (review N-2): the shortcut beam search was not run for the 20 new models. This is a recorded assumption.

## Untested areas

- Human-error, econ and boss figures come from a model of player behaviour and are not playtested (C-10). This is by design.
- Unity behaviour is not covered (no `unity-*` items; docs-only task).

## Status

All four ACs pass and review passed. No Critical or High bugs → **COMPLETED** (`qa=pass`, `review=pass`).
