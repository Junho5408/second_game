# Review SPIRITDEPTHS-095: design tidy 6 (090 W-2..W-5, 093 F-2)

Result: **CHANGES_REQUESTED**

Base b591695. Commits 8f06841 and 27f3e06. Changed: `Docs/design/PRESENTATION_SPECS.md` (header, §1.1, P-13, P-37, P-43, P-54, P-56, §14.1 43) and the task file.

## Checks
- `check_scope.py SpiritDepths SPIRITDEPTHS-095` → OK
- `git diff b591695 -- Docs/tech Unity` → empty. No tech or code change.
- `verify_core.sh SpiritDepths` → PASS (3618/3618)
- `check_meta.py Games/SpiritDepths/Unity` → OK

## Acceptance criteria → doc → code
| AC | Doc | Code check | Verdict |
|---|---|---|---|
| W-2 | P-37 1047, P-43 1134 | BoardView.Ambience.cs:33 LiftAp 3 / FloatLiftAp 2 / FloatBobAp 1; PictureLift :197-207 gives 5 or 6 ap. Leaves cover 0..8 ap: rows 0..2 at bob 0, rows 0..1 at bob 1. Eaves cover 0..6 ap: row 0 at bob 0, no rows at bob 1. | met |
| W-3 | §1.1 78, P-13 460 | CameraRig.cs:161 (Zoom = max(1, auto+offset)), :255 ZoomFor = max(1, RoundToInt(h/360)) (banker's rounding, 900p → 2), :74-76 Scale. GameApp.cs:132 Text.Zoom = CameraRig.Zoom. | partly met. See R-1 and R-2. |
| W-4 | P-56 1360 | HudLayer.Dynamic.cs:177-191: size = 16 × BoardScale() once per ItemPickedUp, FromSize reused, stagger 0.08 s | met |
| W-5 | P-54 1342 | SpriteBank.OutlineOf :257-271 draws a 1 px 4-neighbour outline on a (w+2)×(h+2) canvas. HudLayer.Dynamic.cs:587-588 box = (rect+2) × BoardScale(). A null body or outline gives a null sprite, so nothing is drawn. | met |
| F-2 | P-54 1342, §14.1 43 | SpriteCenter = a.Pos with no hop, bump or lunge (BoardView.cs:151-159). LiftOf returns a.LiftNow (Ambience :180). This matches the marker's Pos + LiftNow (BoardView.cs:588). | met |
| consistency | header, §14.1 43 | The cross-references hold and no AC numbering changed. The P-13 parenthetical contradicts the code (R-1). | not met |

The W-3 "P-12 → P-13" move is correct. Line 460 is P-13's "크기" line (floating text). P-12 (damage flash) has no "× Z" size.

## Findings

### R-1 (medium, required): P-13 says glyph size does not follow the fractional scale. For numbers it does.
- Location: P-13 "크기" line 460, the parenthetical "확대 전환 0.15초 동안은 이미 새 단계(글자 크기는 소수 배율을 따르지 않는다)". Also the §1.1 line 78 exception list (line 81).
- Problem: number glyphs are board world-space sprites (FloatingText.cs:72 "Board world space"). Draw() at :296-301 sizes a font pixel as `GlyphCellPixels(size, Zoom) / Zoom` ap and the outline as `1/Zoom` ap. The board camera draws at the fractional `Scale` (CameraRig.cs:192 orthographicSize = H / (2·16·Scale)). During the 0.15 s transition the on-screen font pixel is therefore count × Scale / step. Example: 2→3 at the start of the transition, Normal is 4 × 2/3 ≈ 2.7 px, not 4 px. The 1-screen-px outline scales the same way. Only words (FloatingWordLayer.cs:37-38, UI space, WordFontPixels(step)) keep the step size.
- Impact: this is a wording task whose only purpose is to state what the code does, and this sentence is new and false. A mid-transition size check would fail correct code.
- Fix: in P-13, the glyph pixel counts (Small Z / Normal floor(1.5Z) / Big 2Z, outline 1) are chosen for the zoom step, which is already the new step during a transition. Numbers and their outline are drawn on the board, so for those 0.15 s their on-screen size is count × 그려지는 보드 배율 / 확대 단계, like the board. Words (7 × step px, min 8, UI font) do not change during the transition. Remove "글자 크기는 소수 배율을 따르지 않는다". Add P-13 numbers to the §1.1 transition exception list (line 81) next to P-54 and P-56.

### R-2 (low, fix in the same round because it is the ambiguity W-3 targeted): P-13 AC-04 "Z = 2"
- Location: P-13 AC-04, line 490.
- Problem: §1.1 now defines Z as the automatic scale, but the AC's numbers use the zoom step (GameApp.cs:132, GlyphCellPixels). At 720p with offset +1 (Z = 2, step 3) the code gives 20/25/30 px.
- Fix: write "확대 단계 2(조정값 0인 720p)에서 …" or "Z(확대 단계) = 2에서 …". This removes the ambiguity in the test setup and does not change what the AC requires.

### W-1 (low, follow-up, not blocking): the new P-54 rules have no assertable AC
- Location: P-54 AC-03, line 1346.
- Problem: the new size rule ((w+2)×(h+2) × scale), centre rule (Pos + drawn lift, no hop, lunge or bump) and no-picture rule are not covered by any AC. AC-03 only checks that an outline is visible. AC-03 also says 0.25 s while the rule and the code say 0.20 s (HoverOutlineDelay, HudLayer.Dynamic.cs:25). That is valid as a "later than the delay" check, but the wording looks like a mismatch.
- Fix: in a later design or QA task, add P-54 AC-04 [Play]: a 16×16 member hovered past the delay at step Z has an outline rect of 18Z × 18Z, its centre equals the P-57 marker centre and stays put during a hop or lunge, and with no picture no HudOutline is drawn. Alternatively, list it in §14.2.

## Pre-review findings
- consistency-1 and testability-01: kept, merged as R-1. I re-derived them from FloatingText.Draw and CameraRig.WriteSize.
- consistency-2: kept as R-2.
- testability-02: kept as W-1, with the 0.25 vs 0.20 s observation added.
- Nothing dropped.

---

# Re-review (fix round 1)

Result: **APPROVED_WITH_WARNINGS**

Fix commits 3f510a9 and 97d909b (diff `git diff 5305b7d HEAD`). Changed: `Docs/design/PRESENTATION_SPECS.md` (§1.1 line 81, P-13 line 460, P-13 AC-04 line 490, P-54 AC-03 line 1346) and the task file.

## Checks
- `check_scope.py SpiritDepths SPIRITDEPTHS-095` → OK
- `git diff 5305b7d HEAD -- Docs/tech Unity` → empty. No tech or code change.
- `verify_core.sh SpiritDepths` → PASS (3618/3618)
- `check_meta.py Games/SpiritDepths/Unity` → OK

## Round-1 findings
| ID | Status | Evidence |
|---|---|---|
| R-1 | resolved | P-13 line 460 drops "글자 크기는 소수 배율을 따르지 않는다". It now says numbers and their outline are board-space sprites, with cell = screen px ÷ step ap and outline = 1 ÷ step ap, and that during the transition their size is px × drawn scale ÷ new step. Words stay at 7 × step (min 8). Code: FloatingText.Draw (cell = GlyphCellPixels(size, Zoom)/Zoom, px = 1/Zoom), CameraRig.ApplyZoom (Zoom = new step at once, `_zoomFrom = Scale`), WriteSize (orthographicSize uses the fractional Scale), FloatingWordLayer.Build (WordFontPixels(_model.Zoom)). Example 2→3 Normal: floor(4.5) × 2/3 ≈ 2.67, ending at 4. This is correct for a transition that starts at rest, and the doc labels it "전환 시작 프레임". §1.1 line 81 adds P-13 numbers and outline to the transition exception list and excludes the words. |
| R-2 | resolved | AC-04 now reads "확대 단계 2(조정값 0인 720p, 확대 전환 아님)": 3/4/2 per cell × 5 rows gives 15/20/10. The transition exclusion is needed after R-1. |
| W-1 (wording) | resolved | AC-03 now reads "지연 0.20초(위 규칙)를 넘기면(예: 0.25초 뒤)". Code: HudLayer.Dynamic.cs:25 HoverOutlineDelay = 0.20f, and :575 `now - _hoverSince >= HoverOutlineDelay`. Adding P-54 AC-04 was deferred on purpose, so it is not a finding. |

No new false statement found.

## New findings (non-blocking)

### N-1 (low, nit): duplicated word size and an unqualified outline clause in P-13 "크기" (line 460)
- Problem: the word size appears twice, in "새 확대 단계의 크기(7 × Z, 최소 8화면픽셀)" and in the old "낱말 글자 크기 = 7 × Z 화면 픽셀, 최소 8화면픽셀". The closing "모두 외곽선 1화면픽셀 #1B1426", read alone, ignores the fractional number outline during the transition. The earlier sentence qualifies it, so nothing is false.
- Impact: readability only.
- Fix (next design tidy): drop the duplicate sentence and change the closing clause to "외곽선 #1B1426, 쉬는 동안 1화면픽셀".

### N-2 (low, info, outside this task's scope): the tech doc does not mention the transition
- Location: `Docs/tech/INTERFACE_CONTRACTS.md`:3972. The number cell sizes are given in Z with "외곽선 1 화면 픽셀" and no mention of the zoom step or the transition scale.
- Impact: the line is true at rest and the tech docs were not in scope. It is not a finding against 095.
- Fix: optional architect sync with P-13 later.

## Checker results
I agree with all five items (R-1, R-2, W-1 resolved, N-1 and N-2 nits) and re-derived each from the diff and code above. None dropped.
