# Review SPIRITDEPTHS-091: Contract sync 15

**Result: APPROVED_WITH_WARNINGS**

Base `a0f450f`, head `0b17103`. Diff covers Docs/tech/ (ARCHITECTURE, CODING_CONVENTION, DATA_STRUCTURE, INTERFACE_CONTRACTS) and the task file.

## Checks
- `check_scope.py SpiritDepths SPIRITDEPTHS-091` → OK
- `verify_core.sh SpiritDepths` → PASS (3618/3618)
- `check_meta.py Games/SpiritDepths/Unity` → OK
- No design doc changed (`git diff a0f450f HEAD -- Games/SpiritDepths/Docs/design` is empty). AC-8 is met.

## AC mapping (each claim checked against the code)
| AC | Doc location | Code evidence |
|---|---|---|
| 1 W2-1 Toast/CursorHint | IC-18 WindowLayout; IC-21o SideColumn entry | WindowLayout.cs:137-143, 145-152; UiLayout.cs:266-270 (Px) |
| 2 W2-2/3 HP bars 597..599, Front 600, spring-stone ranges, §14.4 | IC BoardLayers block; IC-18 BoardView floor note; DS-33 "고르는 규칙"; ARCH §14.4 rows 070, 085-094 | Effects.cs:785-787; Layers.cs:24, :246, :589, :591-596, :597-601, :704-715 |
| 3 087 UiChrome/busy/focus | IC-21h DrawnPixels note and "HUD 표시 덧붙임"; DS-33 ui_chrome fill rule | UiChrome.cs:107-138 (ToastFillAlpha 242, SlotFill, centre px[(n/2)n+n/2], transparent centre skipped); HudLayer.Dynamic.cs:712-747, :735; HudLayer.cs:201 |
| 4 085 StatusDisplays and the other reads, CameraRig.Scale | IC-21g "보드 읽기의 뜻"; IC-21h P-56/P-54; IC-21o | Status.cs:85-92, :95, :119-128, :131, :335-345, :453; HudLayer.Dynamic.cs:187, :199, :587-588 |
| 5 088 CONV §3 guarantee and caches | CONV §3 new bullet | BoardView.cs:213-221, :226-252, :259-278, :806-809; Terrain.cs:649-664, :708; BoardTickAllocTests A088_* |
| 6 090 W-6 SpriteCenter lift; 093 outline | IC BoardView SpriteCenter comment; IC-21h | Ambience.cs:197-208 (3 + 2 + round(Pulse) in {0,1}); HudLayer.Dynamic.cs:581-584 |
| 7 089/093/094 | ARCH §14 rows; CONV §3 clip cache, ParticlePool, z pool, drip; IC LiftOf | Effects.cs:335-385; ParticlePool.cs:400-445; Status.cs:717-751; Ambience.cs:455-458, :180, :206; BoardView.cs:373/:379 |
| 8 statements match the code | all | Every cited file:line above was spot-checked. Mismatches are listed below. |

The §14.4 statuses for 089, 093 and 094 are allowed to lag, so they are not a finding.

## Findings (all low; none blocks approval)

**W-1 (pre-review consistency-2, confirmed).** CODING_CONVENTION.md §3, new "보드 프레임 할당 보증" bullet. The header and the bullet say "085·088·089", and IC-21g sends readers to CONV §3 for 085's no-allocation rule. The cache list does not include the 085 per-actor display list (`Actor.Displays` / `DisplaysView`, refilled by `Displays()` on each call and in `TickStatus`, BoardView.Status.cs:85-92, :335-345, :453). It also does not mention its guard `StatusLookAllocTests`. Impact: the cross-reference is incomplete, but IC-21g and IC-21o hold the full rule. Fix: add a sub-bullet for the 085 display list and its read-at-once/copy rule, and list `StatusLookAllocTests` next to BoardTickAllocTests and BoardFrameAllocTests.

**W-2 (pre-review testability-1, confirmed).** INTERFACE_CONTRACTS.md IC-21g, `StatusJitterAp` (line ~4444). The doc gives only two zero cases: not scared, or not shown. The code also returns 0 when "scared" is not among the two P-29 displays (`JitterAp`, Status.cs:416-420, via `Displayed` :349-360). For example, scared + burn + dazed gives 0. Impact: a tester following the contract literally would expect ±1 there. Fix: add the zero case "겁먹음이 StatusDisplays 2개 안에 없음 → 0".

**W-3 (new).** INTERFACE_CONTRACTS.md IC-21o, StatusDisplays impact bullet. The doc says BoardTickAllocTests and BoardFrameAllocTests "use the view on purpose for allocation measurement". In the code they call it once as a premise assertion and read it immediately (BoardTickAllocTests.cs:121, BoardFrameAllocTests.cs:280). Only StatusLookAllocTests (:91-104) measures through the view. Impact: a small inaccuracy, and the conclusion (no caller keeps the list) still holds. Fix: rephrase so the two premise-only uses are not described as measurement.

**W-4 (new).** INTERFACE_CONTRACTS.md IC-21o, LiftOf impact bullet. The list of test callers leaves out `Tests/PlayMode/Screens/HudHoverOutlineTests.cs` (093 fix 1), which reads `LiftOf`. Impact: the caller list is incomplete. That test also needs the drawn value, so the conclusion stands. Fix: add HudHoverOutlineTests to the list.

## Verdict
Every acceptance criterion is satisfied. All file:line citations I checked match the code. Nothing in the docs forces a guess, so the four warnings can be fixed in the next contract sync.
