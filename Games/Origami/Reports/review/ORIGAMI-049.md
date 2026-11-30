# Review ORIGAMI-049 — B4 「바다」 / B5 「연 접기」 (T8), round 1

**Result: APPROVED**

Base: 06af5b8 · Reviewed commits: fa876b6, 32d06af (branch worktree-wf_6b061817-9ae-3)

## Verification run by reviewer
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-049` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS, 1002/1002 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK (2 new test .meta files) |
| `dotnet build Core.Tests` → count of CS0618 | 0 (no shim use in GT/) |
| Independent script: every step text in CONTENT §2 for the 8 models appears verbatim in Book4.cs/Book5.cs | 35/35 steps match |
| Independent script: the 192 pair values hard-coded in Book4/Book5CatalogTests vs `balance_check._pair_table(grid(R_FINE))` | 192/192 within 5e-4 |

## Spec compliance (recomputed by hand against the spec)
- **CONTENT §1**: ids, names, base prices (20/22/24/28, 26/28/30/34), techniques strings, and action/fold/crease counts all match. Book order in B4 and B5 matches the §1 catalogue order 13–20. Difficulty ★ matches §4.4 (1,1,2,3 / 2,3,1,2).
- **CONTENT §2 steps**: checked step by step: sailboat `Tri+Diag+F(C,(0.36,0.36),valley,1)`; fish `F(A,C),F(B,C),Cr((−1,0),(0,−1)),F(C,(0.3,0.3))` (D16 crease, C-3); whale `Kite+KiteHalf`; boat `Half+…` (4 free folds, full layers per C-6); icecream `Kite+Cr(TR,C)+F(TR,O)`; tie `…+F(TR,(−0.8,−0.8))`; penguin `Kite+F(C,(0.2,0.2))`; bird `Kite+KiteHalf+F(C,(0.1,0.1),mountain)`. Only sailboat step 3 has layers≠0, and only bird step 5 is a mountain fold. Both match §1 and §4.2.
- **D-312 exact values**: the kite drop is `BookAuthoring.Kite` = `(T,T)`, where T = √2−1. The kite half-fold is `(1,2T−1)→(2T−1,1)`. No 6-digit rounding was used. Tests assert bit equality and check Python repr 0.41421356237309515.
- **CONTENT §3.1 / F-007 AC-01**: B4 has 26 pages with covers at 2·7·13·19, and B5 has 29 pages with covers at 2·9·16·22. Tests assert this along with page kinds, step indices and clamping.
- **CONTENT §4.2**: sailboat with step 3 as a full-layer fold scores 0.495±0.01 and is not recognised as a sailboat (crumpled paper). Tested.
- **CONTENT §4.1**: pair scores are checked in both directions (max) at ±0.01 and < 0.81 against every model currently in the catalogue. Pairs against models that are not merged yet are skipped. Every other catalogue id is in the table, so the test stays valid after the T6/T7/T9 merges. Nearest-neighbour values match the §4.1 column (sailboat–penguin 0.757, fish–cup 0.771, whale–bird 0.767, boat–pencil 0.721, …).
- Book header literals (`price`, `teaches`, colour) are unchanged from T3. The BookAuthoring API and BookCatalog were not touched (§15.8 T8 scope).

## Checklist
1. Spec/AC: satisfied (above).
2. Conventions: Core only, no UnityEngine, namespace `Origami.Core.Catalog.Books`, uses only BookAuthoring helpers, and book files do not reference each other.
3. Boundaries: only the 4 scoped files and their .meta files changed. No Runtime code, so there is no Unity API risk.
4. Null/invalid states: n/a (static data). Concat type safety comes from T3.
5. Performance: the tests run the recogniser over the catalogue. The total suite time is about 14 s, which is acceptable.
6. Duplication: the two test files repeat small helpers (LineIs/Close/Snapped). This is acceptable because each file is owned by one task. Not a finding.
7. Regression risk: low. The suite stays 1002/1002 green.
8. Tests: meaningful. They cover exact drop points, line endpoints ±1e-4, magnet kind, magnet-preserves-line, Star3 100% exact and after snapping, reference = engine replay, area 4.0, pair table and the §4.2 negative.

## Findings
None blocking. No warnings.
