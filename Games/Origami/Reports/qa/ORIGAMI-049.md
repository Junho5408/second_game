# QA ORIGAMI-049: B4 「바다」 and B5 「연 접기」 (T8)

**Result: PASS → COMPLETED.** The task has verification items `core-tests` and `review` only. It has no `unity-*` items.

Branch: worktree-wf_6b061817-9ae-3. QA was run on commit 8171bf3, which contains fa876b6, 32d06af and the review commit.

## Commands run
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS: Passed 1002, Failed 0, Skipped 0 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 Docs/design/balance_check.py recog` (independent rerun) | Nearest-pair column and §4.2 sailboat 0.495 reproduce the CONTENT values that the tests hard-code |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-049` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-049 --role qa` | OK |

## Acceptance criteria
### AC-1: same standard as T7
**PASS**

- **B4 is 26 pages.** P = 2 + Σ(actions + 2) = 2 + 5 + 6 + 6 + 7 = 26. The covers are sailboat 2, fish 7 (2+5), whale 13 (7+6) and boat 19 (13+6). This matches CONTENT §3.1 and the F-007 AC-01 example. `F007_AC01_B4Layout` asserts it, along with page kinds, step indices and clamping.
- **B5 is 29 pages.** P = 2 + 7 + 7 + 6 + 7 = 29. The covers are icecream 2, tie 9, penguin 16 and bird 22. This matches CONTENT §3.1. `F007_AC01_B5Layout` asserts it.
- **Steps match CONTENT §2.** I compared Book4.cs and Book5.cs by hand against the §2 tables for all 8 models: grab and drop points, crease or fold, layers and mountain flag.
  - Sailboat step 3 is the only "위 1겹" step: `F(C,(0.36,0.36),false,1)`.
  - Bird step 5 is the only mountain fold.
  - Fish has the D16 crease `Cr((−1,0),(0,−1))`.
  - Boat has 4 free full-layer folds, per C-6.
  - The test tables (Section2) also hold the CONTENT line literals at ±1e-4, for example tie (−0.355635,0.555635)–(0.555635,−0.355635), penguin (−0.151472,−0.648528)–…, and bird (−0.45,−0.45)–(−0.677817,−0.222183). They also hold the magnet columns (P/M) and the step texts verbatim. All of these pass.
- **Kite drop point (t, t) is exact (D-312).** `BookAuthoring.Kite` = `F(A, V(T,T))` and `F(B, V(T,T))` with T = √2 − 1. KiteHalf is (1, 2T−1)→(2T−1, 1). The tests check bit equality with T and with the Python repr 0.41421356237309515. No 6-digit rounded value is used.
- **Full-layer sailboat is not recognised (CONTENT §4.2).** `Sailboat_OneLayerStepWithAllLayers_IsNotRecognised_ContentSection4_2` replays sailboat with step 3 changed to full layers. It scores 0.495 ±0.01 against sailboat, the result is not sailboat, and it is not a piece, so it counts as crumpled paper. This value agrees with my independent `balance_check.py recog` output (`sailboat | 3단계 위 1겹 | 0.495`).
- **CONTENT §1 data matches.** ids, names, base prices (20/22/24/28, 26/28/30/34), difficulty, techniques and action/fold/crease counts all match. The tests assert them.
- **§4.1 pair scores and nearest neighbours are tested.** Pairs against every model currently in the catalogue are checked at ±0.01 and < 0.81. The rerun's nearest-neighbour values match the hard-coded ones: sailboat–penguin 0.757, fish–cup 0.771, whale–bird 0.767, boat–pencil 0.721, icecream–blintz 0.699, tie–tulip 0.772.
- **Recognition at ★3 is tested.** The exact reference scores ★3 100%, also after the R-021 magnets.

### AC-2: check_scope OK, verify_core PASS, .meta present
**PASS** (see the commands above)

## Tests added
None. The developer's 36 test cases already cover every criterion with values recomputed from the spec.

## Bugs
None found.

## Untested areas
- Unity-side presentation of the B4/B5 pages (book UI, PaperStackView). This task's verification has no `unity-*` items. ARCHITECTURE §15.10 covers the PlayMode expectations.
- Pairs against models that are not merged yet are skipped until T6, T7 and T9 land. The table already contains those ids, so those pairs will be checked automatically once those models are merged.
- icecream/blintz and tie/tulip nearest-neighbour checks are skipped while blintz and tulip are absent from the catalogue.
