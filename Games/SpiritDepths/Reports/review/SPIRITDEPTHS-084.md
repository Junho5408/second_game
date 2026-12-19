# Review — SPIRITDEPTHS-084 (design tidy 4)

**Result: APPROVED_WITH_WARNINGS** (round 2, after fix round 1)

## Round 2 (re-review of fix round 1)
- Fix commits: 78ac56d (PRESENTATION_SPECS.md), a42e8b4 (task file). Diff checked: `git diff 11e311d HEAD`. Only `Docs/design/PRESENTATION_SPECS.md` and the task file changed.
- `check_scope.py SpiritDepths SPIRITDEPTHS-084` → OK
- `verify_core.sh SpiritDepths` → PASS (3614/3614). `check_meta.py Games/SpiritDepths/Unity` → OK. No code changed.
- §0.4 (lines 49–73) is untouched. `git diff e41ceea HEAD` has no hunk there; the first body hunk is at :131. AC numbering is unchanged (P-39 AC-01/02, P-40 AC-01..03, P-43 AC-01..04, P-49 AC-01..04).
- A grep of Docs/design for the stale terms ("들어올림 외곽선", "걸음 클립", "문틀", "관찰 항목 I-1", "P-41·P-42·P-43 모르는") finds nothing.

### Round-1 items
| Item | Status | Evidence |
|---|---|---|
| R-1 | Resolved | P-43 :1137 defines the wall shape (wall, hidden secret door or unknown) and says (x, y−2) is repainted when it changes. The reason (the top 4-bit value reads (x, y−1)) and P-39 AC-01 "정확히 9" are now limited to changes that keep the wall shape. Matches Layers.cs:433-438 (`wasShapeWall != SigShapeWall(sig)` → `Mark(x, y−2)`) and ShapeWall/IsTop :693-697. |
| R-2 | Resolved | Step 6 lists only the mirrored overlays (tint/glow, ice, P-17 cast fallback outline, recruit outline) and the HP bar. Step 7 = eaves (top colour) and lintels; wall tops are in step 2. Step 8 adds P-29 particles, daze dots and the sleep icon. Matches SetActorOrder (BoardView.cs:431-440) and Status.cs:563/659/730 (Effect, Effect+1, Effect+2). P-49 :1240 now points the dots, the icon and the particles to step 8. |
| R-3 | Resolved | P-43 AC-01: "아래가 아는 바닥 → 면, 아래가 벽이거나 모르는 칸 → 윗면". Matches IsFace/IsTop. |
| R-4 | Partially resolved (see W2-1) | One feet definition: ground point + the P-49 lift at that moment, no P-02 hop and no P-08 lunge. Matches FeetRowOrder (BoardView.cs:423-428). The term "이동 클립(P-02: Step·Swap)" is fixed, and the non-floater t = 0.81 is right. The floater numbers are wrong (W2-1). |
| R-5 | Resolved | "시전 대체 외곽선(P-17)" is used throughout; it is the `a.Outline` mirrored by SetActorOrder. |
| R-6 | Resolved | "문 상인방(door_lintel)" and "앞 잎 덮개(grass_front_*)" are in the excluded list. 바닥 includes its variants, floor_deco_* and spring_stone; 문 includes door_front_* and door_side_*. The text points to MediaValidator.BakedEdgeTileNames and DS-31/DS-33 as the exact list. "리뷰 079 I-1, §14.2 관찰 항목" resolves (:1976). |
| R-7 | Resolved | The header reads "P-42·P-43 모르는 칸 = 벽(면·윗면·면 안개)이고 P-41·처마는 아는 벽만", which matches KnownWall/ShapeWall. |
| W-1 | Resolved | §1.4 :137 now says the boss is behind every leaf. Matches BossOrder = Item−5 vs LeafOrder = Creature+1+y (Terrain.cs:623). |
| W-2 | Resolved | §12 world-light-halo is "변형" with the E-1 reason; P-48 gives the shader/ProjectSettings reason and points to §14.2. world-baked-grid stays "채택". |
| W-3 | Resolved | §14.2 has two new "그대로 둔 것(플레이테스트 관찰 항목)" bullets: the veiled halo and grid lines on shores or traps. |

I agree with all of the independent checker's results and dropped none. Its R-4 finding was recomputed against the code and holds; it is W2-1 below.

### Warnings (round 2)
- **W2-1 (low): P-49 "이동 중의 줄" gives the wrong floater lift and switch range.**
  - Location: PRESENTATION_SPECS.md:1239, "떠 있는 종은 5 ap ± 1 ap 출렁임" and "약 t = 0.69, 출렁임에 따라 0.625~0.75".
  - Problem: PictureLift (Ambience.cs:192-202) computes LiftAp 3 + FloatLiftAp 2 + Round(FloatBobAp 1 × Pulse), and Pulse is in [0, 1]. The lift is therefore 5 or 6 ap, never 4. With t = 1 − L/16, 5 ap gives t = 0.6875 and 6 ap gives t = 0.625, so the range is 0.625–0.69, not up to 0.75. "± 1 ap" also disagrees with the P-49 bullet two lines above, which says "추가로 2 ap 위, 1 ap 위아래 Pulse". The error came from the wording suggested in round-1 R-4 of this review; the designer copied it.
  - Why this is a warning and not a required fix: the rule itself is exact and correct ("발 = 땅 점 + 그 순간의 P-49 들어올림"). The lift is defined unambiguously by the P-49 bullet and the Pulse definition, and the wrong numbers are a derived parenthetical marked "약". An implementation or a test built from the rule matches the shipped code, and the stated range contains the true one, so no test written from it fails the code.
  - Impact: a reader who uses only the parenthetical could expect a 4 ap lift or a switch at t = 0.75, and neither happens.
  - Fix (next design tidy): "떠 있는 종은 5~6 ap(2 ap + 출렁임 0~1 ap)" and "약 t = 0.69, 출렁임이 1 ap인 순간이면 0.625". Optional: say that the switch frame follows the lift at that moment. The bob is sampled every frame, so a bob change inside the 0.625–0.69 window can switch the order back for one frame, and "한 번에" strictly holds only for a fixed lift.
- **W2-2 (nit): P-39 "보이는 것" (:1074) still says "벽 위 … 생물 앞에 그려질 수 있고".** Read as wall tops, this conflicts with §1.4 step 2 (tops are base terrain); only eaves are in front. This predates the task. Fix in a later tidy: "처마".
- **W2-3 (nit): P-39's 3×3 repaint (:1075) has no back-reference to the extra (x, y−2) repaint in P-43.** Round-1 R-1 allowed the text to go in P-43, so this does not block. Optionally add "(벽 모양이 바뀌면 P-43의 두 줄 위 칸도)".

### For the Orchestrator
- W2-1 should be fixed in the next design tidy (a two-number wording change). Round-1 O-1 (DECISIONS.md:143 y-direction) and O-2 (ARCHITECTURE.md:750 P-37 layer) still stand; they are outside this task's scope.

---

## Round 1

**Round 1 result: CHANGES_REQUESTED**

- Base: e41ceea. Commits: 7ddd1ac, 0129a26. Changed: `Docs/design/FEATURE_SPECS.md`, `Docs/design/PRESENTATION_SPECS.md`, the task file.
- `check_scope.py SpiritDepths SPIRITDEPTHS-084` → OK
- `verify_core.sh SpiritDepths` → PASS (3614/3614). `check_meta.py` → OK. No code was changed.
- Checked against DECISIONS 2026-12-14/15 (rows 138, 143, 145, 148, 150, 153, 155, 156) and the shipped code: BoardView.cs (FeetRowOrder, SetActorOrder), BoardView.Status.cs (OverlayZ, IceOverlayZ, DazeDot/Z/Emo orders), BoardView.Terrain.cs (LeafOrder), BoardView.Ambience.cs (BossOrder, PictureLift), BoardView.Layers.cs (header, ShapeWall, repaint at :433-438) and MediaValidator.BakedEdgeTileNames.

### Items (a)–(f)
| Item | Result |
|---|---|
| (a) W3-1 F-028 AC-21 "(g1)·(g2) 모두" (both places); W3-2 P-15 AC-05 parentheticals merged | Done, correct |
| (b) E-1 P-48 alpha-blended light | Done. Warning W-2 |
| (b) E-3 per-row leaves in step 6, eaves/lintels stay in step 7 | Done. The designer's reading "아래 줄 = y가 큰" matches the code (LeafOrder = Creature+1+y, creature order Creature+1+y, leaf nearer in z at a tie). Defects R-2 and W-1 |
| (b) E-4 unknown cell = wall (face/top/mask/face fog only; eaves and P-41 use known walls only) | Scope matches row 145 and Layers.cs:693. Defects R-1, R-3, R-7 |
| (c) W-D feet-row order at t≈0.81, overlay order body < lift outline < tint/glow/recruit < ice | Matches row 148/150 and the 068 W-1 intent. Defects R-4, R-5 |
| (d) 079 P-40 AC-01 scope | Kinds match row 153. Defect R-6 |
| (e) g2 may remove C instead of moving it; §0.4 unchanged | Done. §0.4 is untouched (confirmed in the diff) |
| (f) P-40 AC-02 / P-46 palette colours | Not needed, confirmed: neither text contains a hex colour |

AC numbering and cross-references are intact. Apart from the defects below, no rule or AC meaning changed beyond the rulings, and no new feature text was added.

### Required fixes
The purpose of this task is consistency between the docs and the shipped code. The new text adds several contradictions, and checklist 9 says a contradiction gets CHANGES_REQUESTED, not a warning. Every fix is a wording change.

### R-1 (medium): the new P-43 "모르는 칸" sentence states something false about repainting
- Location: PRESENTATION_SPECS.md:1137, last sentence "칸을 알게 되면 P-39의 다시 그리기로 맞는 조각이 된다", together with P-39:1075 ("그 칸과 둘레 8칸(3×3)").
- Problem: a top piece at (x, y−2) reads (x, y) through IsTop(South). When a cell's wall shape changes, which includes an unknown cell becoming known (almost every exploration step), the cell two rows up must also be repainted. The code does this (BoardView.Layers.cs:436-438, `if (wasShapeWall != SigShapeWall(sig)) Mark(new Pos(p.X, p.Y - 2));`). The spec says the 3×3 repaint is enough.
- Impact: a re-implementation or a test written from the spec would leave the top piece two rows up wrong.
- Fix: in P-43 (or P-39), say that when a cell's wall shape changes (wall, hidden secret door or unknown ↔ any other known cell), the cell (x, y−2) is repainted too, because its top 4-bit value reads (x, y) through (x, y−1). Say that P-39 AC-01 (exactly 9) is about a room-interior change that keeps the wall shape.

### R-2 (low): §1.4 steps 6 and 7 do not match the code or P-49
- Location: PRESENTATION_SPECS.md:131.
- Problem 1: the new step 6 text "생물에 붙은 상태 효과(P-29, 자기 생물과 같은 자리)" puts every P-29 display in its creature's slot. Only the tint, the glow and the ice (plus the cast and recruit outlines) mirror the creature's order. The daze dots (Status.cs:563), the z icon (:659, Effect+1) and the emotion icon (:730) are in the Effect band, step 8. P-49:1240 lists only the mirrored overlays, so the two sections disagree.
- Problem 2: step 7 still says "벽 윗면·처마". The tops are painted in the base terrain (step 2). The Front layer holds only eaves (in top colour) and lintels (Layers.cs:23).
- Fix: step 6 → "생물에 붙은 덮개(P-29 물들임·빛, 얼음 덮개, 시전 대체·영입 외곽선 — 자기 생물과 같은 자리, P-49)·HP 바(P-14)". Say that P-29 particles, the daze dots and the z icon are in step 8. Step 7 → "앞 덮개: 처마(윗면 색), 문 상인방(P-43)".

### R-3 (low): P-43 AC-01 still states the old unconditional rule
- Location: PRESENTATION_SPECS.md, P-43 AC-01.
- Problem: under E-4, a wall above an unknown cell is a top piece. The AC still says "아래가 바닥인 벽 칸은 면 조각", so within the same section the AC contradicts the new bullet.
- Fix: "아래가 아는 바닥인 벽 칸은 면 조각, 아래가 벽이거나 모르는 칸인 벽 칸은 윗면 조각". A case with an unknown cell below is optional.

### R-4 (low): P-49 "이동 중의 줄" gives two different feet definitions, and the clip term is new
- Location: PRESENTATION_SPECS.md:1239.
- Problem: "발 = 그림 아래 끝" and "곧 땅 점에서 들어올림 3 ap 위의 점" differ for floating species. The code uses the actual lift, LiftNow = (3 + 2 + bob)/16 (BoardView.cs:425, Ambience.cs PictureLift), and leaves out the P-02 hop and the P-08 lunge. A floater therefore switches at about t ≈ 0.69 (0.625–0.75 depending on the bob), not at 0.81. Also, "걸음 클립" is new. The spec everywhere else says "이동 클립" (P-02: Step and Swap), and the code applies the rule to both.
- Fix: "발 = 땅 점 + 그 순간의 P-49 들어올림(3 ap; 떠 있는 종은 5 ap ± 1 ap 출렁임), P-02 튐·P-08 찌르기는 넣지 않음". Then "떠 있지 않은 생물의 한 칸 북쪽 이동이면 약 t = 0.81; 떠 있는 종은 들어올림에 따라 더 일찍". Use "이동 클립(P-02: Step·Swap)".

### R-5 (low): "들어올림 외곽선" is undefined
- Location: PRESENTATION_SPECS.md:1240 (twice).
- Problem: the term comes from code comments. The overlay is the P-17 cast fallback outline (Effects.cs DrawOutline, `a.Lifted`), which P-16, P-17 and §14.1 #33 call "시전 (대체) 외곽선". Inside P-49, "들어올림" already means the 3 ap picture lift.
- Fix: write "시전 대체 외곽선(P-17)".

### R-6 (low): the P-40 AC-01 checked set cannot be rebuilt exactly
- Location: PRESENTATION_SPECS.md:1086.
- Problem: "문틀" is not a P-43 term. The excluded piece is the 상인방 (`door_lintel`), while `door_front_*` and `door_side_*` are checked. The front-leaf overlays `grass_front_*` are excluded in code but not named, so a tester would count them as "풀". `floor_deco_*` and `spring_stone` are checked, but the text does not say they count as "바닥". "관찰 항목 I-1" is not defined in the design docs; it means review 079 I-1.
- Fix: "문틀" → "문 상인방(door_lintel)". Add "앞 잎 덮개(grass_front_*, P-37)" to the excluded list. Say that 바닥 includes its variants, decorations and 샘돌, and 문 includes the front and side door pieces, or point to MediaValidator.BakedEdgeTileNames / DS-31 and DS-33 as the exact list. "(관찰 항목 I-1)" → "(리뷰 079 I-1)", or point to a §14.2 entry (see W-3).

### R-7 (low): the header summary contradicts the body
- Location: PRESENTATION_SPECS.md:3, 084 entry "P-41·P-42·P-43 모르는 칸 = 벽".
- Problem: the P-41 text says unknown cells are not walls (known walls only).
- Fix: "P-42·P-43 모르는 칸 = 벽(면·윗면·면 안개), P-41·처마는 아는 벽만".

### Warnings (fix in the same round if convenient, not blocking)
- **W-1** §1.4 boss bullet (:137) and P-49: the order between the boss and leaves is not stated. In code the boss (BossOrder = Item−5) is behind every leaf (Creature+1+y). Read literally, the new leaf bullet puts row-y leaves behind any lower-row creature, the boss included. Add "보스는 줄 정렬에서 빠지고 모든 풀잎보다도 뒤".
- **W-2** §12 table row `world-light-halo` (:1875) still says "채택", but P-48 now departs from the additive FEEL_GAP recommendation. Change it to "변형" with a note, following the world-ambient-emitters precedent. In P-48, give the reason from DECISIONS row 143: an additive look needs shader/ProjectSettings work, so it would be an architect task, not a Runtime-only switch. The `world-baked-grid` half of the pre-review finding coverage-1 is dropped. The AC-01 scope covers everything that recommendation names, so "채택" is right.
- **W-3** §14.1/§14.2: 084 adds no §14 entries. 074 is the precedent. Add a §14.2 "그대로 둔 것(플레이테스트 관찰 항목)" bullet for (1) a veiled or muddy halo → architect additive-material task and (2) grid lines on shore or trap cells → widen the P-40 AC-01 scope. This keeps both questions in the playtest ask.

### For the Orchestrator (outside this task's scope)
- **O-1** DECISIONS.md:143 (E-3) reads "y−1 이하(아래쪽) 줄 정령 뒤", which inverts the coordinates. Lower rows have larger y. The spec (§1.4 "아래 줄(y가 큰)") and the code agree. Please add a correction note to the row.
- **O-2** ARCHITECTURE.md:750 still maps P-37 to "BoardView(Front 층)". The leaves are in the Creature band now (E-3). Hand this to the next architect contract sync.

### Pre-review findings
All were re-checked against the code and kept, except for the `world-baked-grid` half of coverage-1, which is dropped. Merged duplicates: consistency-1/testability-3 → R-2; consistency-4/testability-2/original-3/testability-9 → R-4; consistency-6/testability-4/original-2 → R-6; consistency-8/testability-11 → O-1; coverage-1/coverage-2/original-1 → W-2/W-3. Added: R-1 raised to required (medium, a false statement introduced by this change), O-2.
