# Review: ORIGAMI-041 — v3 design doc crosscheck cleanup (039 ↔ 040)

- Reviewer: code-reviewer
- Base: c70250b → HEAD 7e1be52 (implementation commit 835b469)
- Result: **APPROVED_WITH_WARNINGS**

## Verification run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-041` | OK |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK (no Unity files changed) |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735) |
| `TMPDIR=<scratch> python3 Games/Origami/Docs/design/tools/check_content_tables.py --fresh` | 41 of 41 tables present, OK, exit 0 (fresh MC with an empty cache) |
| `balance_check.py all / books / steps / recog / shortcut / errors / confusion / econ / boss` | each exit 0, ALL PASS. Gates: recog-topn-needed, recog-invariance, recog-snap, **recog-test-states** (new), recog-pairs 0.772, shortcut, errors σ1/σ2, confusion σ3, econ median/weak/careful, boss median 86.8% |

The fresh outputs match what the docs quote. econ median gives ×3.52 / ×3.85 / ×1.92 / ×1.88 with 535 left, careful 1377, weak BAD-1 at night 12. Playtime is 124 / 83 / 175 min at 5.6 actions per sheet. Boss is 86.8% with 9 sheets and 97.3% with oil (11). GAME_DESIGN §타깃 경험 and §경제 now quote exactly these values.

## Crosscheck items (Docs/research/2026-11-30-v3-crosscheck.md), each checked against DECISIONS 판정 1/2/3
| Item | Status |
|---|---|
| B5 200, total 590 | Resolved. GAME_RULES constants table and 다른 점 #9, GAME_DESIGN pillar 3 and the book list, CONTENT §3.1/§9.1 all agree |
| Boss sheets 9 (11 with oil) | Resolved. GAME_RULES BOSS_SHEETS, R-025, R-026 (9→11), GAME_DESIGN, and FEATURE F-006 AC-07 (8 = 9−1), F-016 AC-01 9, AC-02/04 8 after one sheet, AC-06 Waste×9 ends / ×8 leaves 1, AC-07 Waste×5 + 4 Ref = 9 → 0, AC-08 11. I recomputed all of them by hand |
| Window not an E target | Resolved. CONTENT C-8, §6 intro, §6.1 window row (decoration, no point, shutter open from the morning of day 13), and the tie order no longer lists window. Start-position distances were updated |
| Price tag fixed once placed | Resolved (CONTENT §5) |
| Tag colouring: popular vermilion plus saturation dim | Resolved, both sides (CONTENT §6.5/§6.7, FEATURE F-010 AC-07 with a worked example) |
| Door '편지 보기', S1/S3/S5/S7/S8, no boss scenes | Resolved (CONTENT §6.1, §6.10 letter prop) |
| S6 from day 8 to run end | Resolved. The prop moved behind the display row at (2.5, 1.005, −2.5), which is inside the counter box z ∈ [−2.6, −2.0]. GAME_RULES S6 and FEATURE F-015 AC-07 extended |
| Page 1 = fold symbols in every book; technique is a line on page 0 | Resolved (GAME_RULES R-008/R-010, FEATURE F-007) |
| §3 → §3.1 / §3.2 references | Resolved. Every `CONTENT_SPECS.md §x[.y]` reference in the 3 docs resolves to an existing heading |
| §4.2 [3] stale reference | Resolved: it now cites the §4.2 tulip row, and 0.396 is present |
| Missing rows: half-fold rectangle, dragon ★1 | Resolved. New T-01/T-02 rows in §4.3 come from the script's new `recog-test-states` gate. F-010 AC-03 cites house 0.728 (equals J-09) and F-016 AC-05 cites T-02 (0.888, ★1 band) |
| Similarity table scope | Resolved: F-009 AC-02 is restricted to the §4.1 values, plus all 300 pairs < 0.81 |
| Economy, schedule, boss rates, playtime | Resolved: GAME_DESIGN quotes §9.3/§9.4/§9.5, with the B6 purchase on day 8 |
| '등불 기름' name | Resolved (CONTENT C-7, §6.10, §9.1, script output). The remaining '등잔' hits are the desk-lamp prop, which is correct |
| Calendar per CONTENT §6.7 | Resolved (GAME_DESIGN, GAME_RULES S2 and assumption 7, FEATURE F-013 and AC-03) |
| Chalkboard = book spine plus number | Resolved (F-011 AC-08, GAME_DESIGN) |
| Quota coin sound; paper_unfold when an overlay opens; '페이지 사기' removed | Resolved (FEATURE F-014 and AC-04, CONTENT §6.9 coin and paper_unfold rows) |
| Free sheet = the run's first | Resolved (CONTENT §9.1) |
| Day-13 table 'E: 마지막 밤' | Resolved (CONTENT §6.1) |
| D16 fish crease | Resolved: the crease was added, fish now has 4 actions. B4 pages recomputed (sailboat 2, fish 7, whale 13, boat 19; 26 pages, 13 spreads), which I checked against P_b = 2 + Σ(n+2). All gates re-run and pass. Recorded in GAME_RULES 다른 점 #11 and CONTENT C-3 |
| Stray 'ALL PASS' in §2 | Removed |

## Independent conflict sweep
I grepped the four docs for stale values: 540, B5 150, 8 boss sheets / 10 with oil, 등잔 기름, 편지 읽기, 창 열기, 고리, 196, ×2.6, ×1.29, 120/75/165 min, 5.5 actions, 90%/96%, 534, 1376, ×3.84, B6 on day 9, 페이지 사기, §3 책 구성, §4.2 [3], and "1일 첫 종이". Every hit is a "brief value → adjusted value" history note or an unrelated value, such as the F-012 AC-01 test money of 196. I found no live conflict. F-006 AC-07 also changes its second sentence: it no longer says "boss NoSheetsLeft". This is correct per R-006's check order and R-025's defeat check, because the last boss sheet always ends the run first.

## Findings
- **W1 (low)**. Location: `CONTENT_SPECS.md` §4.3 heading. Problem: the heading still reads "(정보 — 테스트 이전용)", but the section now also holds T-01/T-02, which F-010 AC-03 and F-016 AC-05 cite as test expectations. Impact: someone writing tests might treat T-01/T-02 as informational. Fix: in a later doc pass, retitle the heading (e.g. "… · v3 시험 상태") or move T-01/T-02 into their own §4.x.
- **W2 (low, informational)**. Location: `balance_check.py` fish comment (around line 1131). Problem: the comment says "놓는 점 (0.3, 0.3)이 종이 밖이라 자석은 생기지 않는다". That sentence is about step 4, but the new crease step 3 itself shows magnet `P` in the §2 table. Impact: a reader could misread the comment. Fix: reword it to "4단계의 놓는 점…".
- **I1 (info, pre-existing, outside the crosscheck)**. Location: `GAME_DESIGN.md` cut list. Problem: it reads "B5를 3작품으로(22종)", but that change leaves 23 sellable models (24 counting the dragon). Fix: correct the count the next time GAME_DESIGN is edited.

None of these blocks the task. All three acceptance criteria are met.
