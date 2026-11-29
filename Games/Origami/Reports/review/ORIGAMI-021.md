# Review ORIGAMI-021: first-person night lamp-lit workshop design

- Reviewer: code-reviewer
- Diff: `git diff b5001fe b32c43b -- Games/Origami/Docs/design/` (impl commit b32c43b)
- Inputs: AGENTS.md, Tasks/ORIGAMI-021.json (6 AC), DECISIONS 2026-11-29 (rows 48-51), Docs/research/2026-11-29-artdir-{plan,critique,style,design}.md (I applied the critique's "Corrected decision list" over the plan), Docs/tech/ARCHITECTURE.md and INTERFACE_CONTRACTS.md, and the current Runtime code for the seated pose (`FoldTable.cs`, `CameraRig.cs`).

## Result: **CHANGES_REQUESTED**

The rewrite is thorough and stays faithful to the research decisions. The rules side is clean: every [Core] line and every rule value is unchanged. Two new [Unity] acceptance criteria are not yet deterministic or complete (C-1 and C-2). Both are small, local fixes. The warnings below are optional clarifications.

## Objective checks

| Check | Command / method | Result |
|---|---|---|
| Scope | `check_scope.py Origami ORIGAMI-021` | `OK` (only `Docs/design/` CONTENT_SPECS, FEATURE_SPECS, GAME_DESIGN) |
| GAME_RULES.md, balance_check.py | `git diff --stat b5001fe b32c43b` | not touched |
| [Core] lines byte-identical | `grep -F '[Core]'` on each design file at both commits, then `diff` | FEATURE_SPECS: all 81 old lines are identical. The only added match is the new "수정 3차" header note, which only mentions the token and is not an AC. GAME_DESIGN: the only added match is the header note. CONTENT_SPECS and GAME_RULES: 0 matches, unchanged |
| [Core] lines in the same feature sections | prefixed each [Core] line with its `### F-xxx` heading at both commits, then `diff` | identical |
| CONTENT_SPECS rule rows | diff hunks | only §6 changed. The table, bookshelf, counter, bed and bin rows, the interaction points, start (−1.6, 0), radius 0.3 and room bounds are identical. The window and door rows changed only their decoration text. The fireplace row is decoration only ("Core 장애물 아님"). §1-§5 and §7 are untouched |
| Core build/tests | `bash studio/scripts/verify_core.sh Origami` | PASS, 735/735 |
| Meta | `check_meta.py Games/Origami/Unity` | OK |

## Task acceptance criteria

| AC | Verdict | Notes |
|---|---|---|
| 1 GAME_DESIGN "시점과 공간" | met | First person with no model, night lamp-lit room, reasons tied to DECISIONS 2026-11-29. The scope and phase tables are updated (sound is in, music is phase 3, fog and hands are out) |
| 2 F-002 | met, except C-2 | View-relative WASD, FOV 60 vertical, eye 1.55, ±80°, no bob or lag. AC-02/03/04/04b are restated with yaw. I checked the numbers: yaw 45° gives +1.06/+1.06; at yaw 225° W+D gives (−1.5, 0), which is clear of walls. AC-06 is replaced. New AC-07/08/09/10 |
| 3 F-003 | met | Centre dot plus highlight, with the 1.2 m rule kept (target = R-004 distance, independent of view direction). Picking uses `bounds` with no physics. Sitting is a 0.6 s smoothstep. The stand-up spot is unchanged at (2.5, 0.2). The 0.3 s "not a teleport" check is valid: the path is about 0.71 m and the midpoint is about 0.36 m from both ends |
| 4 F-007/F-010/F-011/F-013 | met, except C-1 | The F-010 AC-06 example 8(★2)·4(★1)·12(★3) = 24 matches F-011 AC-03 and the §5 table. Chalkboard days 1-7 follow the §5 popularity table |
| 5 CONTENT_SPECS §6 | met | Closed room, lights (2 shadowed lights, the moon unshadowed with a beam card), surfaces, fireplace, night sky, SFX list ≤ 3 MB, world text limited to digits and icons |
| 6 [Core] unchanged, no rule or number changes | met | see objective checks |

## Consistency with the research decisions

These all match the critique list: FOV 60 vertical (C4 overrides the plan's 70); eye 1.55; no fog (overrides plan §D2 fog); no hands by default (plan Q1, presentation decision 11); paper as hero (C2: fibre texture, two-sided, crease shading, contact shadow, brightest large surface); night-sky quad plus teal rim (C5); SFX for fire, room, paper, coin and steps, ≤ 3 MB, CC0 (C3); one texel density, no Gothic bed or encyclopedia set, brass trim (C1); shadow distance left to the architect. The world UI uses digits and icons only, and Korean text appears only in screen panels. GAME_DESIGN, FEATURE_SPECS and CONTENT_SPECS agree with each other on the dot size and colour, the seated FOV of 50° (= `CameraRig.FieldOfView`), the stand-up pose and the HUD colour.

Core impact: `RoomMotion.Step(position, move, dt)` takes a world-space move vector (Core/Room/RoomMotion.cs:30). View-relative movement is therefore only a Runtime rotation of the move vector, and no Core change is implied. Mouse-look and `CursorPolicy` are planned in Runtime (`Scripts/Gameplay/`).

Prop placement rule (§6.1): it adds no new Core obstacles. All new props sit on furniture, are wall-mounted with ≤ 0.15 m protrusion, or hang at ≥ 2.0 m. The fireplace hearth is recessed into the wall (x ∈ [−4.4, −4.0], room-side ≤ 0.15). It does not overlap the z = 0 test line used by F-002 AC-04 or the door. The candle shelf, chalkboard (bottom 1.375 m, above the 1.0 m counter top), lantern (2.0 m), teal spot (2.45 m), calendar and the cranes on the beams are all consistent with the existing furniture boxes. See W-2 for the wording of the clearance claim.

## Findings

### C-1 (required): the seated-view "viewport inside" checks depend on the screen aspect ratio, which is not fixed
- Where: FEATURE_SPECS F-007 AC-06 ("책 모델 중심이 뷰포트 안"), F-013 AC-03 ("종이 더미 꼬리표의 중심 … 뷰포트 안"), CONTENT_SPECS §6.7 (the placement note under the table).
- Problem: the default seated pose is `FoldTable`: yaw 0, pitch 58°, distance 4.4 × 0.1 = 0.44 m from the paper centre (2.5, 0.75, 1.6), so the camera is at about (2.5, 1.123, 1.367), with a vertical FOV of 50°. Projecting the specified positions gives these viewport x values:

  | object | 16:9 | 16:10 | 4:3 |
  |---|---|---|---|
  | book centre (2.22, 0.765, 1.6) | 0.105 | 0.061 | **−0.027** |
  | stack tag (2.78, 0.76, 1.47) | 0.966 | **1.017** | **1.121** |

  The spec names a resolution only for the dot size (1080p). Nothing in the tests or ProjectSettings pins the aspect ratio.
- Impact: the ACs pass or fail depending on the Game view or player resolution. A PlayMode run at a non-16:9 size fails, and nothing defines the size. On 16:10 laptop screens, which the Windows build will meet, the paper-count tag is actually off-screen. That defeats the purpose of F-013 AC-03 ("남은 종이 … 방 안 물건"). Even at 16:9 the tag sits only 0.014 from the 0.98 limit.
- Fix (either one): (a) state the reference aspect in the ACs and in §6.7 ("16:9, e.g. 1920×1080; the test sets `camera.aspect = 16/9`"), and also move the stack and tag inward so that 16:10 passes (offset ±0.22 gives tag x 0.907 and book x 0.155 at 16:10; the stack is 0.20 wide and the paper about 0.20 wide, so ±0.22 still clears the sheet edge at 2.6). Or (b) make the requirement aspect-proof: "at every aspect from 4:3 to 21:9", which needs offset ≤ about 0.20 or a tag nearer the paper centre line. Option (a) is the smaller change.

### C-2 (required): the cursor-lock table does not cover Core mode `Ended`
- Where: FEATURE_SPECS F-002 "커서 잠금 규칙" table and AC-08 ("위 표의 10칸과 모두 같다").
- Problem: the function's input is "모드, 덮개", but the table lists only 5 modes. `WorkshopMode` has 6 values (Core/Game/WorkshopMode.cs: Walking, Seated, Bookshelf, Counter, SleepConfirm, **Ended**), and R-003 lists "종료 중". `Ended` normally comes with Overlay Settlement or Result, but the pure function and its table test still need a defined value for `Ended × None`.
- Impact: the "full truth table" test (plan R5, critique #1 `CursorPolicy`) would cover 10 of 12 cells, and the implementer has to guess the rest.
- Fix: add the row `종료 | 풀림 | 풀림` and change AC-08 to "12칸".

### W-1 (warning): wrong rule reference for collision
- Where: CONTENT_SPECS §6.1 ("Core 장애물 상자 R-003"), §6.3 ("이동은 벽·가구에 막힌다(R-003)"), FEATURE_SPECS F-002 ("충돌 반지름 0.3m와 상호작용 거리는 R-003/R-004 그대로"), GAME_DESIGN 시점과 공간 and presentation decision 6.
- Problem: R-003 is "공방 모드" (the mode transitions). The radius and obstacle boxes live in CONTENT_SPECS §6.1/§6.3 and Core `RoomMotion` (ARCHITECTURE A2-6). Walking speed is the GAME_RULES constant WALK_SPEED.
- Fix: cite "CONTENT_SPECS §6.1 가구 상자 + 반지름 0.3 (Core `RoomMotion`)" and "WALK_SPEED" instead of R-003.

### W-2 (warning): the prop clearance claim is imprecise
- Where: CONTENT_SPECS §6.1, the last sentence of the new prop rule ("벽에서 0.15m 이하 소품은 몸·카메라와 겹치지 않는다").
- Problem: the invisible body circle reaches the wall (centre ≥ 0.3 m from it), so it does overlap a 0.15 m prop. The real guarantee is about the eye: it stays ≥ 0.15 m from the prop, which is more than the walking near clip of 0.1 m (`CameraRig.WalkNearClip`).
- Fix: reword it to the eye and near-clip guarantee. The rule itself is sound.

### W-3 (warning): F-013 AC-03 example vs. its own condition
- Where: F-013 AC-03 ("안내·거부 문구가 없을 때 … 예: 새 런 직후 '20'").
- Problem: right after a new run the walk hint *is* shown (F-013 expected behaviour and AC-04), so "no hint" and "right after a new run" contradict each other.
- Fix: write "안내·거부 문구 줄을 빼면 HUD 글 줄은 돈 숫자 1줄뿐".

### W-4 (warning): AC-08 stand-up timing vs. the pure (mode, overlay) function
- Where: F-002 AC-08 ("Q로 일어나 전환이 끝나면 → 잠금").
- Problem: Core is already `Walking` when `Stand` is accepted, so `Locked(Walking, None)` returns true during the 0.6 s blend. The AC wording suggests the cursor is unlocked until the blend ends, which this function cannot express.
- Fix: either say "잠금은 `Stand` 수락 프레임부터(전환 중 시선 입력은 F-003에 따라 무시)", or add a transition input to the function's contract (architect, 023).

### W-5 (warning): F-014 ACs need a test hook
- Where: F-014 AC-01 to AC-04.
- Problem: "소리가 N번 난다" and "1m가 6m보다 크다" are hard to observe reliably in a headless CI player, where there may be no audio device.
- Fix (architect/023): define a sound-request log (ID per accepted event) and test the AudioSource configuration (loop, spatialBlend 1, min/max distance 1/8, rolloff) instead of measured loudness. No design change is needed if 023 states this.

### Notes (no action needed)
- Dot size is 4 px @1080p versus 2 px in the plan. This is a legitimate design choice; the reference measurement in the style doc is a single pixel sample.
- The chalkboard "×1.5" uses the glyphs × and ".". These are reasonable as part of the "digits/icons" rule; the rule could mention them explicitly.
- Critique C6 (sleep fade and sale juice) is deferred by presentation decision 12. That fits the DAG, which puts "027 (UI + juice)" later, but 027 will need a small spec.
- Readability: the calendar is 0.55 m tall at 5.55 m, about 5.7° or about 100 px at 1080p. Price tags are 0.045 m at about 0.78 m from the counter point, about 3.3° or about 59 px. Both are plausible.

## The 12 presentation decisions (GAME_DESIGN "표현 결정")
All 12 are reasonable and none affects the rules. #1 (the E target follows R-004 distance, not gaze) is the right call: interaction points are ≥ 1.5 m apart, so there is normally one candidate, and it avoids missed interactions when looking down at the desk. #3 (seated FOV stays 50°) keeps F-005 unchanged. #6 (recessed fireplace) and #9 (the desk book is not a Core target) keep Core unchanged. #11 (no hands) follows the plan's default pending the user. #12 (juice deferred) is noted above.

## Places that cite the old F-013 AC-03 (now AC-04, the walk hint and Korean glyphs) — for Orchestrator planning
Live references that should be updated:
- `Games/Origami/Docs/tech/ARCHITECTURE.md:254` (ORIGAMI-014 row, owned-AC list "… F-013 AC-03 …")
- `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Screens/ScreenFlowTests.cs:342` `F013_AC03_WalkHintUntilTheFirstSit`
- `Games/Origami/Unity/Assets/Game/Tests/PlayMode/Workshop/WorkshopModeTests.cs:16` (doc comment) and `:222` `F013_AC03_WalkHintOnlyBeforeTheFirstSit`

Historical records (leave them as they are, or annotate):
- `Games/Origami/Reports/review/ORIGAMI-014.md:24`; `Games/Origami/Reports/qa/ORIGAMI-014.md:25,61`; `Games/Origami/Reports/qa/ORIGAMI-007.md:88`; `Games/Origami/Tasks/ORIGAMI-014.json:4`

The research docs (`artdir-plan.md:169,238`, `artdir-design.md:102`) use "F-013 AC-03" for the HUD change, which matches the *new* AC-03. Nothing to change there.

Related, not a renumbering: tests and docs that cite ACs whose meaning changed and will need retargeting in 023/025:
- Core tests: `Tests/EditMode/Core/Room/RoomMotionTests.cs:37,45,54,63,72` (`F002_AC02_D…`, `AC03`, `AC04_West`, `AC04b`). They are still valid as world-vector tests, but their names say "D" and "A".
- PlayMode tests: `Tests/PlayMode/Workshop/WorkshopMovementTests.cs:32,44,54,63,71,90,138,164` (`F002_AC06_*` tests a fixed offset, camera lag and no mouse rotation, and is now invalid), `WorkshopModeTests.cs:35,51,81,112,188,205`, `WorkshopScreensTests.cs:68,97,114`.
- Docs: `Docs/tech/ARCHITECTURE.md:120,127` (camera blend 0.5 s → 0.6 s), `Docs/tech/INTERFACE_CONTRACTS.md:843` (F-002 AC-02 example in terms of D) and `:998-1000` (`WalkOffset`, `SitTransition = 0.5f`).

## Required for re-review
C-1 and C-2. The W items are optional but cheap, and they live in the same files.
