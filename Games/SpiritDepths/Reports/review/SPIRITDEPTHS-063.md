# Review: SPIRITDEPTHS-063 — 정령 애니메이션 세트(대기·달리기·공격·시전·기절)와 그림자

- Reviewer: code-reviewer
- Base: 0e98103 → HEAD 34ad957 (content commit 99d3b1f)
- **Result: CHANGES_REQUESTED**

## 검증

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-063` | OK |
| `verify_core.sh SpiritDepths` (이 브랜치) | FAIL 1/3503: `ArtDataTests.DS31_NoSpriteOutsideTheRequiredList` only (known, fixed by 062 b181b87) |
| `verify_core.sh` with b181b87 `ArtDataTests.cs` applied in a scratch worktree | PASS 3504/3504 (outline rule, DS-31, P-17 AC-01 range checks, CONTENT §14 all pass) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Python probes (scratch `/tmp/claude-0/-home-user/cc7b3717-5b6d-5a7b-8a20-75785ad2e726/scratchpad/rv063/`) | 85 sprites, 17 idle + 68 clips; UTF-8 no BOM, 148 441 bytes; outline rule 0 violations; renders `sheet_small.png`, `sheet_boss.png` |

Data fits the P-17 table: 16 ap species run 3 frames 12 fps seq [0,1,2,1], attack 3/15, cast 2/10, faint 3/10;
bosses run 2/8, attack 3/15, cast 2/8, faint 4/8; idle 2 frames, fps 1–4, seq 4–8 steps with each species'
P-17 idle fps. Faint heights are about 100/75/55 % (16 ap) and 100/90/70/53 % (bosses). No shadow is drawn inside
the pictures (P-49 Runtime). `RunFrame` uses the clip's fps and the seq only when one is given, which matches the
data (bosses have no run seq). Originality: the pictures are the game's existing designs plus derived poses;
nothing looks SPD-derived. Overall quality at 4× is good: attack strike frames lean and spark, faints read clearly.

## Findings

### F1 (medium, required) Eight non-boss species are still frontal and symmetric, and the README says otherwise
- Where: `creatures.json` idle frame 0 of sparknut, iciclehare, clodpup, staticfluff, stormjelly, frostcap,
  diverbug and foxfire (all unchanged from base), plus every clip derived from them. Also `Art/README.md:19`.
- Problem: P-17 asks for "옆 3/4 시점, 오른쪽을 봄". P-05 gives the right-facing drawing to 063 and exempts only
  the two bosses, and the task asks for "facing-ready (side view)". Mirror probe on idle 0 (pixels that differ
  from the horizontal mirror, out of 256): stormjelly 0, diverbug 0, frostcap 2, clodpup 4, sparknut 8,
  iciclehare 14, staticfluff 18, foxfire 50. The real side views score 118–184. README:19 says "모든 그림은
  오른쪽을 본다", which is false for these eight.
- Impact: the P-05 flip has almost no visible effect while about half the roster stands idle, including
  sparknut (starter / default hero). Facing shows only in the 1–2 ap lean of clip frames.
- Fix: either (a) redraw these species' frame 0 as right-facing 3/4 views and re-derive their clips, or
  (b) have the Orchestrator record a DECISIONS/P-17 exception for frontal designs (a floating jelly or wisp is a
  reasonable candidate) and correct README:19 to list them. Either way, README and data must agree.

### F2 (medium, required) `creature_staticfluff_cast` frame 1 (release) is a copy of idle frame 0
- Where: `creatures.json` ~2126 (`creature_staticfluff_cast`, frame 1).
- Problem: it differs from `creature_staticfluff` frame 0 by 0 pixels. It is the only clip frame among the 68
  clips that equals an idle frame. It has no +1 ap stretch and no up/forward `l`/`w` sparks (README:16 recipe).
- Impact: P-17 AC-04 holds this frame until launch, so a staticfluff bolt cast looks like "gather, then back to
  idle", and the cast cannot be read (P-17 AC-05).
- Fix: redraw the release pose. The body already uses rows 0–14, so stretch by repeating one mid-body row and
  using row 15, or lift the spikes. Add 2–3 `k`-diamond sparks above and in front (right). Keep the outline rule.

### F3 (medium, required) The run hop frame (run 1) clips the top feature row of every picture that reaches row 0
- Where: `_run` frame 1 of hearthtail, puddlit, wellfawn, frostbun, iciclehare, cairnhound, staticfluff,
  stormjelly, diverbug, foxfire and flickfinch (e.g. ~305 hearthtail, ~793 wellfawn, ~1769 cairnhound,
  ~2257 stormjelly).
- Problem: the frame was shifted up 1 row inside the 16×16 box, so row 0 was lost and replaced with a flat `k`
  cap. Pixels lost against idle 0: hearthtail A2 y2 (flame tip), wellfawn j3 (antler water), cairnhound h3
  (top cairn stone), stormjelly w6 (crown nubs become a flat bar), diverbug B6, staticfluff y5 l2 (tufts),
  plus smaller losses elsewhere. Species with an empty row 0 (sparknut, clodpup, frostcap) are fine.
- Impact: with seq [0,1,2,1] this frame is on screen for half of every run cycle, so the signature top
  feature blinks at about 6 Hz. That breaks silhouette consistency with frame 0, which is visible in the render.
- Fix: show the hop by tucking the feet (drop a leg or duplicated body row, leave the bottom row empty) and keep
  rows 0..n intact. Then re-run the outline check.

### F4 (low) The README's "feet on the bottom row" rule is false for diverbug, flickfinch and staticfluff
- Where: `Art/README.md:22`, plus those species' frames.
- Problem: their idle and every clip frame (faint last frame included) end at row 14, so they stand 1 ap above
  the P-49 shadow line, unlike the other grounded species. stormjelly and foxfire float, so they are excluded.
- Fix: shift these species down 1 ap (preferred; can be combined with F2/F3) or list them as exceptions.

### F5 (low) `creature_moundmother_faint` frame 2: the belly colour outnumbers the element colour
- Where: `creatures.json` ~3735.
- Problem: `m` #D4A878 = 152 pixels against `n` #B5835A (earth) = 148, which breaks CONTENT §14 (the main body
  colour is the element colour). It is the only clip frame among the 85 sprites whose most frequent colour
  differs from its base picture's. `CONTENT14_BodyColourIsTheElementColour` checks only idle pictures, so no
  test catches it.
- Fix: recolour about 3 or more belly pixels to `n` (063 scope). Test extension: see follow-ups.

### F6 (low, optional) The boss attack strike "dust" sits at the top corners
- Where: `creature_moundmother_attack` frame 1 (rows 0–2, cols 1–3 and 28–30), and the same spark placement in
  `creature_bellcrab(_p2)_attack` frame 1.
- Problem: the README says "내려찍기 + 먼지", but the motes float in the top corners, far from the slam at the
  bottom, so they read as stray specks rather than impact dust. For bellcrab, `klk` lightning sparks fit better.
- Fix: optionally move moundmother's dust motes next to the feet or paws (rows ~26–29).

## 동의하지 않거나 범위 밖으로 돌린 사전 리뷰 항목
- contract-1 and correctness-3 describe the same issue and are merged into F1. correctness-1 and tests-unity-2 are
  the same issue and are merged into F2. I agree with all four.
- contract-3, tests-unity-1 and tests-unity-3 are confirmed, but they are test or verification-planning gaps outside
  063's file_scope (creatures.json and README only), so they are not 063 defects. They are listed under follow-ups.
  I confirmed that b181b87 still calls `FxRig.Start(Kill)` in `HpBarFaintTests.P15_AC05_TheGeneratedSquash`
  (line 439). With 063's `creature_clodpup_faint` shipped, that test no longer reaches `Squash`.

## Orchestrator 후속(063 범위 밖)
1. A test task (062 owner or a new one):
   - `HpBarFaintTests.P15_AC05`: use `FxRig.Start(Kill, clipLessArt: true)` and add a premise assertion that no
     faint clip exists.
   - P-06 `ClipTests.P06_AC01_AC02`: run on clip-less idle (no fps/seq), because it now passes only due to the
     data's 1/4 duty cycle (README:50).
   - ArtDataTests: assert `MediaValidator.MissingInSet(Art, creature_clips)` is empty, so AC1 is pinned.
   - Extend CONTENT14 to the clip sprites.
2. AC2 ("CI tour screenshot") covers only sparknut, one middle frame per clip (BoardPoses `creature_clips`, as
   specified). For the other 16 pictures and the strike/faint-last frames, the only evidence is the offline
   render. Consider a ShotTour pose with every species.
3. If F1 takes option (b): add a DECISIONS entry and a P-17/P-05 exception.

## 계약 갱신 필요
없음. 063 adds no public API. The data uses only DS-30/DS-33 fields (`fps`, `seq`, `frames`) and AD-76 set ids.

## 재작업 범위(063, creatures.json/README만)
F1 (redraw, or README once the Orchestrator has decided), F2, F3 required. F4 and F5 are recommended in the same
pass because they are cheap. F6 is optional.
