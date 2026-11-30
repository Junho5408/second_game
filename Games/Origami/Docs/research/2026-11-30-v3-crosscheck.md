# v3 문서 대조 결과 (ORIGAMI-039 ↔ 040)

I compared the two worktrees line by line, read-only; nothing was edited. WT1 is wf_9ea78668-bdd-1, task 039 (GAME_DESIGN, GAME_RULES, FEATURE_SPECS). WT2 is wf_9ea78668-bdd-2, task 040 (CONTENT_SPECS, balance_check.py). Both worktrees sit under /home/user/second_game/.claude/worktrees/, and file paths below are under Games/Origami/Docs/design/.

These match on both sides and the brief:
- 12 work days, a boss night on day 13, 4 chapters of 3 days with the same names.
- 6 sheets per day, start money 20, paper cost 2, first sheet free.
- Quotas 30/100/260/610 on nights 3/6/9/12 (total 1000).
- Grade 150/100/60, popular book ×150, saturation 100/60/30, and the same popular-book table for nights 1–12.
- Boss HP 12, 3 lamps, oil price 100 (max 1, +2 sheets), dragon ★2 wins, epilogue line at money ≥ 300.
- All 25 model ids, Korean names, book membership and catalogue order, all 24 base prices, and book names and prices B1–B4 and B6.
- The 4 endings: priority, conditions and wording.
- Story beats S1–S11: ids, triggers and wording.
- B1 page numbers in F-007 AC-01/AC-02 and the P_b examples (27 and 28 pages).
- Hand-computed checks: the R-015 and F-010 AC-06 price examples, and the F-001 AC-08/AC-09 money paths.

Two numeric conflicts are the main problems:
- **B5 price:** WT2 raised it from 150 to 200 (book total 590).
- **Boss sheets:** WT2 raised them from 8 to 9 (11 with oil).

WT2 made both changes as balance tuning, because its own sims failed the gates (weak hand barely cleared Q4; median boss win was only 76.3% with 8 sheets). WT1 still uses the brief's 150 and 8, including the hard-coded numbers in F-006 AC-07 and F-016 AC-01/02/06/07/08. My recommendation is that WT1 adopts WT2's values and the change is recorded in DECISIONS, since WT2 has the measured evidence.

The other conflicts:
- WT2 makes the window an E-interaction on day 13; WT1 deliberately decided it is not one.
- WT2 says price tags change when display order changes; WT1 says they never change once placed.
- The S6 scale lasts "only on day 8 morning" in WT2 but "from day 8 to the end" in WT1.
- What the door letter re-reads differs (WT2 lists S1 and S10, WT1 lists the letter and receipts and excludes boss scenes).
- Page 1 of each book differs (WT2: fold symbols in every book; WT1: "this book's technique" in B2–B6).
- WT1 refers to CONTENT sections and rows that do not exist in WT2.
- Smaller wording and visual details differ.

WT1 also still uses the brief's estimated economy, boss and playtime numbers, which WT2 has now measured differently.

One brief-level issue: fish is a new model with only 3 actions, but it got no landmark crease. The D16 rule says it should, and the brief's own catalogue also leaves it out.

## Mismatches

- B5 book price / book total. WT1: GAME_RULES.md:21 (B5 150, total 540), GAME_DESIGN.md:19 and :67 (B5 150), matching brief D7. WT2: CONTENT_SPECS.md:18 (C-7), :327, :331 (total 590), :799, :871 (B5 200). Change WT1 to 200/590 (WT2 tuned it to pass the econ weak-fails gate) and record it in DECISIONS; or the Orchestrator rejects the tuning and WT2 reverts and reruns econ.
- Boss sheets. WT1: GAME_RULES.md:29 (BOSS_SHEETS 8), :332 and :355 (8, 10 with oil), GAME_DESIGN.md:105 (8 +2); FEATURE_SPECS.md:136 (F-006 AC-07, 7 left), :394 (AC-01, 8), :395 (AC-02 sheet count), :399 (AC-06: Waste×8 ends, Waste×7 leaves 1), :400 (AC-07: Waste×4 + 4 Ref leaves 0), :401 (AC-08: 10 with oil). WT2: CONTENT_SPECS.md:18, :762 (pile 0~11), :803 (9), :844-849, :872, and balance_check.py:1683 (V3_BOSS_SHEETS = 9). Change WT1 to 9 (11 with oil) and recompute every hard-coded AC count (e.g. AC-06 becomes Waste×9 / Waste×8, AC-07 needs Waste×5).
- Window as an interactable. WT1: GAME_RULES.md:111 (targets are table/bookshelf/counter/bed/door, tie order ends at door), :115 and :367 (the window is NOT an E target), GAME_DESIGN.md:145 (assumption 4); FEATURE_SPECS.md:376 (F-015 AC-07: shutter already open on the morning of day 13). WT2: CONTENT_SPECS.md:19 (C-8 'two new interactions: door letter and window'), :593, :608 (window 'E: 창 열기' on day 13 only; the shutter opens on E or automatically at boss start), :612 (tie order adds window). Change WT2 to drop the window interaction and keep the shutter open from the morning of day 13.
- Price tag after display order changes. WT1: GAME_RULES.md:229 and FEATURE_SPECS.md:269 (displays are only appended, so a placed tag never changes; there is no reorder command). WT2: CONTENT_SPECS.md:588 ('changing the display order changes the tags'). Change WT2.
- Price tag colouring. WT1: FEATURE_SPECS.md:270 (F-010 AC-07: numbers for k >= 2 shown dimmed; no popular colour). WT2: CONTENT_SPECS.md:709 (popular price in vermilion #C0301C with underline; no saturation dimming). Align both: WT2 adds the dimming rule, or WT1's AC adds the popular colour.
- Door prompt and what the door re-reads. WT1: GAME_RULES.md:112-113 ('E: 편지 보기', re-reads already-triggered letters and receipts), FEATURE_SPECS.md:366 and :375 (list of S1/S3/S5/S7/S8, boss scenes excluded). WT2: CONTENT_SPECS.md:609 ('E: 편지 읽기', re-reads S1 and boss-page S10), :755 (letter prop shown while S1/S10 is unread). Change WT2: use '편지 보기', include the receipts, drop S10 (the player cannot reach the door during the boss).
- S6 paper scale duration. WT1: GAME_RULES.md:317 (from the morning of day 8 until run end), GAME_DESIGN.md:83, FEATURE_SPECS.md:376. WT2: CONTENT_SPECS.md:757 ('only on the morning of day 8, on an empty counter'). Change WT2.
- Book page 1 contents. WT1: GAME_RULES.md:174 (page 1 = fold symbols in B1, 'this book's technique' in B2–B6) and :161 (B4 page 1 = this book's technique). WT2: CONTENT_SPECS.md:338 (page 1 = fold symbols in every book; the technique is one line on page 0). Change WT1 R-010/R-008, since CONTENT owns the page layout.
- Section name. WT1 cites 'CONTENT §3 책 구성': GAME_RULES.md:6, :47, :174, FEATURE_SPECS.md:4, :206. WT2's §3 is titled '책' with §3.1 '책 목록 · 가격 · 쪽' (CONTENT_SPECS.md:317, :319). Change either: WT1 cites §3.1 '책 목록 · 가격 · 쪽', or WT2 renames §3.
- Stale reference. WT1 GAME_RULES.md:194 cites 'CONTENT_SPECS.md §4.2 [3]' (exhaustive full-fold search on the tulip). WT2 §4.2 (CONTENT_SPECS.md:409-418) has no item [3]; it is the top-N necessity table. Change WT1 to cite §4.2 (tulip full-fold 0.396).
- Missing CONTENT rows. WT1 FEATURE_SPECS.md:266 (F-010 AC-03) cites a '반으로 접은 직사각형' row in §4, and :398 (F-016 AC-05) cites a 'dragon ★1' row in §4. WT2 §4 (CONTENT_SPECS.md:366-545) has neither. Change WT2 to add both rows (and a dragon ★1 test state), or WT1 to cite a J id.
- Similarity table scope. WT1 FEATURE_SPECS.md:247 (F-009 AC-02) expects all 25×25 reference similarities to match a §4 table within ±0.01. WT2 §4.1 (CONTENT_SPECS.md:374-403) lists only each model's nearest neighbour and the top 12 pairs. Change WT2 to publish the full matrix (or a balance_check output path), or WT1 to restrict the AC to the listed pairs.
- Economy outcomes. WT1 GAME_DESIGN.md:42 (rushed hand blocked in chapter 2, weak hand in chapter 3; lesson 'buy B3 earlier'), :98 (median margins ×2.6/×2.8/×1.29/×1.32, about 196 left after Q4), from the brief EV sim. WT2 CONTENT_SPECS.md:827-840 (median ×3.52/×3.84/×1.92/×1.88, 534 left; weak and rushed both fail at Q4 on night 12; lesson is failing to buy B5). Change WT1 to cite CONTENT §9.3.
- Median book-buying schedule. WT1 GAME_DESIGN.md:63 (B6 bought on day 9). WT2 CONTENT_SPECS.md:827 and :839 (B6 bought on the morning of day 8). Change WT1.
- Boss win rates. WT1 GAME_DESIGN.md:43 (brief sim: 90%, 96% with oil). WT2 CONTENT_SPECS.md:847 and :853 (86.8% with 9 sheets, 97.3% with oil). Change WT1, together with the boss-sheet change.
- Playtime. WT1 GAME_DESIGN.md:39 (median 120 min, fast 75, slow 165, 5.5 actions per sheet). WT2 CONTENT_SPECS.md:857-865 (124 / 82 / 175 min, 5.6 actions). Low priority; change WT1 to cite CONTENT §9.5.
- Lamp oil name. WT1 uses '등불 기름' everywhere (GAME_RULES.md:31, R-026; FEATURE F-016). WT2 uses '등잔 기름' at CONTENT_SPECS.md:18, :758, :804 and balance_check.py:1745. Change WT2 to '등불 기름' (player-facing name).
- Calendar markings. WT1 FEATURE_SPECS.md:319 and GAME_DESIGN.md:80 (today = red circle; quota days = red ring + amount; next quota ring drawn thicker). WT2 CONTENT_SPECS.md:706 (today = thick red cell border; quota days = red circle on the date + amount + coin; paid quota = X over the amount; no thicker next-quota ring). Align them; suggest WT1 follows CONTENT §6.7, since two red circles would be ambiguous.
- Chalkboard icon. WT1 FEATURE_SPECS.md:288 (F-011 AC-08: book cover picture). WT2 CONTENT_SPECS.md:710 (book-spine picture + book number 1–6). Minor; change either.
- Sound on quota payment. WT1 FEATURE_SPECS.md:342 (F-014: paper/receipt sound on quota payment, plus a paper sound when a story overlay opens; it also keeps the stale v2 phrase '페이지 사기'). WT2 CONTENT_SPECS.md:742 (coin sound on quota payment; no story-overlay sound). Align them: WT1 removes '페이지 사기' and both agree on the quota and overlay sounds.
- Free first sheet. WT2 CONTENT_SPECS.md:796 says 'only the first sheet of day 1 is free'. WT1 GAME_RULES.md:159 (R-008) says the run's first sheet is free even if taken on day 2 or later. Change WT2 to 'the run's first sheet'.
- Day-13 table prompt. WT1 GAME_RULES.md:114 ('E: 마지막 밤' on day 13). WT2 CONTENT_SPECS.md:603 lists only 'E: 앉기' for the table. Minor; change WT2 to add the day-13 prompt.
- D16 landmark crease. WT1 GAME_DESIGN.md:68 states every new model with ≤ 3 actions gets +1 landmark crease. WT2 CONTENT_SPECS.md:14 (C-3) and :186-192: fish is new with 3 actions and 0 creases (the brief catalogue also omits it). Change WT2 (add a crease or state the exception), or WT1 restates D16 as 'models marked +C in the brief'.
- Undocumented brief deviations, now no longer flagged in WT1 (information only; no WT1 change needed): WT2 CONTENT_SPECS.md:17 (C-6) drops the top-N marking on fish and boat (brief §6 had N2 and N2×2); CONTENT_SPECS.md:15 (C-4) raises blintz from 4 to 6 actions and star from 8 to 10. WT1 does not contradict either.
- WT2 internal defect. CONTENT_SPECS.md:315 has a stray 'ALL PASS' line at the end of §2 (pasted script output). Change WT2 to remove it.
