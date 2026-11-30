# Review — ORIGAMI-040 (v3 content: 6 books, 25 models, balance_check v3)

- Reviewer: code-reviewer · Date: 2026-11-30 · Base: 654a469 · Head: 6d67479
- Commits: f34175b (balance_check v3), 4875d0f (CONTENT_SPECS v3), 6d67479 (task → REVIEW)
- **Verdict: APPROVED_WITH_WARNINGS**

## Verification run by the reviewer

| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-040` | OK |
| `balance_check.py recog` | exit 0 · PASS recog-topn-needed / recog-invariance / recog-snap / recog-pairs (max 0.772 < 0.80) |
| `balance_check.py shortcut` | exit 0 · PASS shortcut (paid + dragon < 0.91; closest star 0.899) |
| `balance_check.py errors --fresh` (no cache, ~4 min) | exit 0 · PASS errors-star3-sigma1 (min cicada 70%) / errors-recognised-sigma2 (min cicada 94%) |
| `balance_check.py confusion` | exit 0 · PASS confusion-sigma3 (25 × 0/400) |
| `balance_check.py econ` | exit 0 · PASS econ-median-margin (×3.52/×3.84/×1.92/×1.88) / econ-weak-fails (Q4 ×0.78) / econ-careful-left (1376) |
| `balance_check.py boss` | exit 0 · PASS boss-median-win (86.8% in 80–92%) |
| `balance_check.py books`, `steps` | exit 0, ALL PASS |
| `balance_check.py v2-econ`, `v2-recog`, `v2-steps` | exit 0 (경제 검증 OK, 판정 검증 OK) |
| Own table diff: every `|` block of the 8 fresh mode outputs searched verbatim in CONTENT_SPECS.md | 40 tables, 0 missing |
| `tools/check_content_tables.py` | 표 40개 중 문서에 있음 40개 · OK |
| v2 sequences: `REF[m]` for plane/house/tulip/dog/cicada, `MODELS`, `BASE` loaded from 654a469 vs HEAD | all identical; lines 1–1055 of balance_check.py differ only in the docstring |
| `tools/gen_parity.py` vs committed `PythonParityData.cs` | identical (1627 lines, 518 snaps) |
| `verify_core.sh Origami` | PASS (735/735) |
| `check_meta.py Games/Origami/Unity` | OK |

## Acceptance criteria

| AC | Result |
|---|---|
| All six gate modes exit 0 and print PASS for every gate | Met (re-run above, errors with `--fresh`) |
| CONTENT §1–§2: 24 sellable in 6 books + dragon, exact sequences, existing ops only; tables equal a fresh run | Met. Ops used: F (valley/mountain, layers), C, flip only. 40/40 tables match |
| v2 sequences unchanged; v2 checks pass or superseded with reason | Met. v2 modes still run; supersession table §9.7 |
| Economy and boss numbers in §5/§9 come from the script | Met (§5 price table, §9.3, §9.4, §9.5 are verbatim outputs) |

## Brief fidelity

Matches the brief: catalogue order and book membership (D6/§6), base prices, quotas 30/100/260/610, DAILY_SHEETS 6, popular-book table, saturation 100/60/30, sale formula (checked `v3_sale` operator order), GRADE_PCT, START/PAPER, lamp oil 100/+2, HP 12, lamps 3, endings §8 (text, priority, buttons), dragon candidate only in boss phase 2. Action counts match the brief's F/N/C/+C notation except the recorded deviations.

Recorded deviations (all with reason): C-3 D16 landmark creases mostly guide-only; C-4 blintz/star +2 diagonal creases; C-5 exact kite/cup values; C-6 fish/boat top-N removed; C-7/§9.6 B5 150→200 and BossSheets 8→9, with the measured "before" values and alternatives tried. The reason for skipping the Q3/Q4 knob first (sum 1000 bound to letter S1, fragile 1–2 % margins) is reasonable.

## Findings

### W-1 (medium) — Q3/Q4 tension and failure timing drift from the brief
- Where: CONTENT_SPECS.md §9.3 (econ table + "브리프 EV 표와의 차이" bullet).
- Problem: With per-model MC rates the median margins are ×1.92/×1.88 at Q3/Q4 (brief ×1.29/×1.32), and both weak and rushed now fail only at Q4 (night 12). The brief (D3) expected weak to fail at Q3 and rushed at Q2.
- Impact: The gates still pass. But the weaker profiles now play ~12 nights (≈ 1.5–2 h) before BAD-1, and the median feels little quota pressure. That weakens the D3 intent that "tension sits in Q3/Q4". It is documented, but it is a design change the Orchestrator should accept explicitly.
- Recommendation: Record it in DECISIONS.md (Orchestrator) as an accepted deviation, or open a follow-up tuning task. Candidates: tighter Q3 within the 1000 sum, or B4/B6 prices. Re-check during playtest.

### W-2 (low) — Window interaction point violates the §6.1 spacing rule
- Where: CONTENT_SPECS.md §6.1 window row and the note under the table.
- Problem: The window point (−1.8, 2.2) is 0.28 m from the bed point (−2.0, 2.0). §6.1 itself requires ≥ 1.5 m. The exception depends on R-004/R-005 v3 (window a candidate only on day 13, bed not a candidate on day 13), which ORIGAMI-039 owns.
- Impact: If GAME_RULES does not encode the day-13 exclusivity, the two prompts conflict near the bed.
- Recommendation: ORIGAMI-039 must state the exclusivity in R-004/R-005 (already in the task notes). Also amend the §6.1 spacing sentence to name this exception.

### W-3 (low) — D16 not applied to fish
- Where: CONTENT_SPECS.md §0 C-3, §1 row 14 (`fish`, 3 actions, 0 creases).
- Problem: D16 says every new model with ≤ 3 actions gets +1 landmark crease. C-3 reads D16 as "models marked +C in the brief table", so fish (3 actions, no +C in the brief) gets none. The exemption is not stated.
- Impact: None measured (fish ★3@σ1 94%), but the rule as written and the content disagree.
- Recommendation: Add one sentence to C-3 saying fish is exempt and why (★3@σ1 94% without a landmark), or add the crease.

### N-1 (nit) — stray gate line and wrong cross-reference
- CONTENT_SPECS.md line 315: a bare `ALL PASS` line, pasted from the `steps` output, sits between the dragon table and §3. Remove it.
- balance_check.py docstring line 20 says the v2 supersession reason is in "CONTENT_SPECS v3 §9.4". It is in §9.7 (§9.4 is the boss section). Fix the reference.

### N-2 (info) — shortcut coverage for new models is subsequence-only
- Where: CONTENT_SPECS.md §4.6 last bullet.
- Problem: The beam search over off-book folds (which found the v2 plane shortcut) is not run for the 20 new models. That is within the brief's wording ("every subsequence with fewer folds"), and the assumption is recorded.
- Recommendation: No change needed now. QA/T7–T9 could add a bounded beam run for the closest cases (star 0.899, cicada 0.892, cat 0.888) when the C# catalogue lands.

## Checklist summary
1. Spec/AC: satisfied. 2. Conventions: docs/tools only, no Unity code. 3. Boundaries: only scoped files changed; task file edited in status/result/notes (+ base_commit set by task.py). 4. Invalid states: the econ model handles bankruptcy, quota failure and partial sheets; the boss handles sheets = 0 and lamps = 0. 5. Performance: the full run is ~5 min with a seeded, hash-keyed cache, and `--fresh` reproduces it. 6. Duplication: the v2 code is preserved under `v2-*` modes on purpose. 7. Breakage: v2 REF and the parity data are byte-identical, and Core tests pass. 8. Tests: gates are machine-checked, and `check_content_tables.py` guards doc/script drift.

## Scope check
`check_scope.py Origami ORIGAMI-040` → OK
