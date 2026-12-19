# Review SPIRITDEPTHS-090: design tidy 5 (wording only)

**Result: APPROVED_WITH_WARNINGS**

- Base: `e5b7fd1`. Commits: `470ed19` (doc), `1a2bd63` (status).
- Changed: `Docs/design/PRESENTATION_SPECS.md` (+8/−8 lines), `Tasks/SPIRITDEPTHS-090.json` (status, notes and base_commit via task.py).
- `check_scope.py SpiritDepths SPIRITDEPTHS-090`: OK. Only Docs/design changed.
- `verify_core.sh SpiritDepths`: PASS (3616/3616). `check_meta.py`: OK.
- AC numbering: no `AC-` line is added, removed or edited in the diff.

## Acceptance criteria against the shipped code

| AC | Doc text | Code | Verdict |
|---|---|---|---|
| 084 W2-1 P-49 | floater lift 5~6 ap (2 + bob 0~1); north switch at about t = 0.69 (1 − 5/16), 0.625 (1 − 6/16) at bob 1; the switch follows the lift of that frame | `PictureLift`: 3 + 2 + Round(1 × Pulse), so 5 or 6 (Ambience.cs:192-203). `FeetRowOrder`: feet = Pos.y − 0.5 + LiftNow (BoardView.cs:493-498). `SetMoveProgress` Lerp is linear (BoardView.cs:407-417), so crossing is at s = 1 − L/16 = 0.6875 / 0.625. LiftNow is recomputed every frame before FeetRowOrder (BoardView.cs:476/480). | OK |
| W2-1 flip-back sentence | inside 0.625~0.69, a bob change can return the order to the previous row for one frame | A 1→0 bob drop while s ∈ [0.625, 0.6875) puts the feet back below the line until s = 0.6875. The window is 0.0625 × 0.10 s clip (P-02) = 6.25 ms, under one frame below ~160 fps, so "one frame" holds. A 0→1 change only switches earlier. | OK (see I-1) |
| 084 W2-2 P-39 | 처마 (P-43), not "벽 위"; wall top is base terrain (§1.4) | Layers.cs:24/641-652/699 (eave = bottom 6 ap of a non-wall cell above a known wall, Front layer); §1.4 item 7 says the same. | OK |
| 084 W2-3 P-39 | wall-shape change also repaints (x, y−2) | Layers.cs:438 `if (wasShapeWall != SigShapeWall(sig)) Mark(new Pos(p.X, p.Y - 2));`. Matches P-43 line 1137. P-39 AC-01 "exactly 9" is still covered by P-43's room-interior note. | OK |
| 085 W-3 P-54/P-56 + §1.1 | size × 그려지는 보드 배율 (zoom step at rest, fractional during the 0.15 s transition) | `BoardScale() = max(1, CameraRig.Scale)` (HudLayer.Dynamic.cs:199). `CameraRig.Scale` = Zoom except during the transition (CameraRig.cs:70-76). Outline `(w + 2) × z`, fallback `18 × z` (:584). Flight `16 × BoardScale()` (:187). | OK (see W-4, W-5) |
| 085 I-1 P-63 | drop k falls in [1.6k − 0.40, 1.6k), lands at 1.6k; nothing in 0~1.2 s; t = 0 is the title's first frame | `DropProgress`/`SinceLanding` (TitleScreen.cs:142-157); `Time` = ScreenTime (:25, :127). INTERFACE_CONTRACTS 4719 says the same. | OK |
| P-63 AC-02 | alpha 0.15 at 0 s and 0.45 at 2.0 s | At 0 s no drop and Pulse(0) = 0 → 0.15. At 2.0 s: drop 1 landed at 1.6, its boost ended at 1.9, and drop 2 falls only from 2.8; Pulse(2, 4) = 1 → 0.45. | Still holds |

Meaning: P-49 replaces the wrong "0.625~0.75" (a lift of 4 ap that the code never produces) with the code's values. The P-56 change from "× Z" to the drawn scale is the accepted 085 W-3 alignment; at rest with zoom offset 0 the two are equal. No other rule or AC changes. No contradiction with Docs/tech was found except W-6, which comes from the tech side.

## Findings

### W-1 (medium, shipped code bug, not caused by 090): P-54 hover outline drawn 3 ap below the picture
- Location: `Unity/Assets/Game/Scripts/UI/Hud/HudLayer.Dynamic.cs:580`. Spec: PRESENTATION_SPECS P-54 line 1342.
- Problem: the outline is centred on `WorldToGui(SpriteCenter(c.Id))`. `SpriteCenter` returns `a.Pos` without the P-49 lift (BoardView.cs:155-158), but the picture is drawn at `Pos + PictureLift` (BoardView.cs:476). The outline is the picture's own silhouette (`OutlineOf(body)`, (w+2)×(h+2)), so it lands 3 ap × scale below the picture (5~6 ap for floaters) and does not frame it. The P-57 marker already handles this with `Pos + LiftNow` (BoardView.cs:588, review 066 R-1).
- Impact: visibly wrong outline position. P-54 AC-03 only checks that the outline is present, so no test catches it. P-54's "그 파티원에게 … 테두리" already states the intent, so this is a code defect, not a spec gap that forces guessing.
- Fix (Orchestrator): open a developer fix task that adds `_s.Board.LiftOf(c.Id) / 16f` (or uses the P-57 picture centre) before `WorldToGui`, plus a PlayMode check that the outline centre equals the drawn picture centre (±1 screen px). Optionally, in a later design tidy, add "테두리 가운데 = 그려진 그림 가운데(P-49 들어올림 포함, P-57과 같음)" to P-54.

### W-2 (low, older wording that now sits next to the new P-49 text): floater covered rows assume bob 0
- Location: P-37 line 1047 "떠 있는 종(+2 ap)은 줄 0~2" and P-43 line 1134 "떠 있는 종(+2 ap)은 줄 0만".
- Problem: at bob 1 (lift 6) the leaves (0~8 ap) cover rows 0~1 and the eaves (0~6 ap) cover no row. P-49 now states 5~6 ap.
- Impact: a render test that catches a floater under grass or an eave gets a result that depends on the bob phase. No AC tests floaters.
- Fix: P-37 "떠 있는 종은 출렁임 0이면 줄 0~2, 1 ap이면 줄 0~1"; P-43 "떠 있는 종은 출렁임 0이면 줄 0만, 1 ap이면 가리지 않음".

### W-3 (low, older text): §1.1 "보드 줌 Z" vs the new "그려지는 보드 배율"
- Location: §1.1 line 78 (screen px = ap × Z, Z = round(H/360)), the edited line 81, P-12 line 460, and P-54/P-56.
- Problem: §1.1 still defines the board scale as the automatic Z, while P-65 draws at the zoom step max(1, auto + offset), and 090 now uses "그려지는 보드 배율". Nothing links the two, and P-12 font sizes "× Z" are ambiguous at offset ±1.
- Fix: in §1.1 say "화면 픽셀 = ap × 그려지는 보드 배율(쉬는 동안은 P-65 확대 단계; Z = round(H/360)은 그 자동 배율)", and say which one P-12's Z means.

### W-4 (low): P-56 "그 순간의 소수 배율" does not say which moment
- Location: P-56 line 1360; code HudLayer.Dynamic.cs:187-189.
- Problem: the code samples `16 × BoardScale()` once, when `ItemPickedUp` is handled. The staggered 2nd/3rd flights (+0.08 s × i) reuse it, and it is not updated during the flight.
- Fix: "시작 크기 = ItemPickedUp를 받은 순간의 그려지는 보드 배율(같은 스텝의 늦은 비행도 같은 값, 비행 중 바꾸지 않음)".

### W-5 (low): P-54 "18 ap 정사각형" shape and the no-picture case
- Location: P-54 line 1342; code HudLayer.Dynamic.cs:577-585; UiRoot.cs:136-144.
- Problem: (a) "정사각형" can be read as a square frame, but the code draws the picture's 1 ap silhouette outline inside a (w+2)×(h+2) box. (b) With no board picture (`CreatureSprite` null), the code still adds a `HudOutline` item of 18 × z with a null sprite. `IconOf` then returns null and nothing is drawn. The spec gives no result for this case. "(그림 + 2) ap" otherwise matches the code exactly.
- Fix: "테두리 = 그림 모양을 1 ap 둘러싼 외곽선, 그 상자 = (그림 + 2) ap(16 ap 생물이면 18×18 ap) × 배율; 보드에 그림이 없으면 보이는 테두리 없음".

### W-6 (low, tech side, belongs to 091): INTERFACE_CONTRACTS 4382 "떠 있는 종 +2 ±1"
- The code and now the design say +2 + 0~1. SPIRITDEPTHS-091's ACs do not name this item; only the generic "every statement matches" covers it.
- Fix (Orchestrator): add "SpriteCenter comment: 떠 있는 종 +2 + 0~1 (5~6 ap)" to 091's acceptance criteria.

### I-1 (info): flip-back window stated for north moves only
- The P-49 caveat names 0.625~0.69 (a north move). A south move has the matching window s ∈ [0.3125, 0.375) (lift 5/6, bob 0→1 lifts the feet back). The general sentence ("'한 번에'는 들어올림이 그대로인 동안의 말") already covers it, so no change is required.

## Pre-review findings disposition
- consistency-1 and testability-01: kept, merged as W-1. Medium, but a code bug predating 090. It does not block this doc task.
- consistency-2 and testability-03: kept as W-2 (low).
- consistency-3: kept as W-3 (low).
- consistency-4 and testability-02: kept as W-4 (low).
- consistency-5: kept as W-6 (low, routed to 091).
- testability-05: kept as W-5. Added detail: the fallback item exists but draws nothing (null sprite → `IconOf` null).
- Added: I-1.

No high-severity gap. Every 090 AC is met and matches the code, and nothing in the diff forces an implementer to guess.
