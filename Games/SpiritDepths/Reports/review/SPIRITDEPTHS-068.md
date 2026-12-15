# Review — SPIRITDEPTHS-068 (연출 WP6b: 타이틀·2단계 정령 선택·휠 줌/드래그 둘러보기 + 074 H-1/H-2/L-4, 067 W-1, 081 W-1/W-2)

- Reviewer: code-reviewer
- Base: 2bd0dfa · Head: 3938a74 (branch worktree-agent-a136ec272db5d3113)
- **RESULT: CHANGES_REQUESTED**

## Verification run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-068` | OK |
| `verify_core.sh SpiritDepths` | PASS (3601/3601; no Core change in this task) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Pre-review fake-engine harness (`/tmp/claude-0/rv-SPIRITDEPTHS-068/`) probes and mutations M1–M11 | re-read; findings below. Unity CI not run yet |

## Summary
Most of the work is solid. The zoom model (`CameraRig.Zoom/Scale/StepZoom`, 0.15 s OutQuad, offset clamp −1..1, F-027 ignore rules) and the 8×zoom threshold with the strict `>` (M1 caught) are good. `CellAt` picks through the drawn scale. The two-step starter flow (`SelectStarter`/`Depart`/`HandleInput`) is in place, as are the F4 NoTarget Runtime reject, the boss bar's played HP (`_hold`/impact/cut), the 067 W-1 move into `HandleWindows`, and the 081 LiftOutlineZ change. Zoom and pan are Runtime only, with no Core change, and the fingerprint checks exist in ZoomDragTests and F4NoTargetTests. Title building is cached and does not allocate per frame (CODING_CONVENTION §3 OK). The new texts are original.

One behaviour defect changes the rules state from presentation input (R-1). The ShotTour scenes contradict PRESENTATION §0.4 (R-2). A test assertion the contract requires is missing (R-3). The title background is incomplete at supported sizes (R-4). Several spec rules named as key risks have no test that fails without them (R-5..R-8).

## Required fixes (CHANGES_REQUESTED)

### R-1 [medium-high] Zoom input skips the hold-walker: a released direction key keeps walking (pre-review correctness-1, confirmed)
- Where: `Scripts/Gameplay/InputRouter.cs` ProcessCore step 3g (`if (zoom != 0) { StepZoom(zoom); return PressUse.Free; }`), which runs before `Walker.Update`.
- Problem: on a frame that carries both a direction-key release and a wheel delta (or a zoom key), `HoldWalker.Update` is skipped, so `_heldAny` stays true. Step 5 `AfterPlayback` → `Walker.TryRepeat` then sends a further `Move` the player did not ask for. With smooth-scroll mice and trackpads (a wheel delta on many frames in a row) the hero keeps walking until the wheel stops. The pre-review probe `VfProbe.C_WheelOnReleaseThenScroll` showed the hero walking from (27,1) to the wall after D was released; A_NoWheel stops at once. Reading the code confirms it: HoldWalker.cs:45 updates `_heldAny` only in `Update`.
- Impact: a presentation input (zoom) changes the rules state and breaks F-027 hold-to-walk ("releasing stops"). The task brief names this risk: "presentation only".
- Fix: do not skip the walker on zoom frames. Either call `Walker.Update(frame, keys, HoldToWalk, dt)` (or `Walker.Stop()` when any direction key is released) before the early return, or step the zoom and fall through into h/i. Add a PlayMode test: hold-walk east, release D in a frame that also has `Wheel(1f)`, keep sending wheel frames, and assert no Move after the release (commands count and hero position unchanged).

### R-2 [medium] ShotTour title/starter scenes do not match PRESENTATION §0.4 (contract-01, confirmed)
- Where: `Scripts/UI/Screens/ScreenPoses.cs:49-73` (`TitleShotSeconds = 3.0f`, `StarterShotIndex = 1`, waits on `SinceSelected`); `Tests/PlayMode/Screens/TitleStarterTests.cs:452-480` (`TheTitleAndStarterScenesShowTheirScreens`).
- Problem: §0.4 defines title = "타이틀을 연 뒤 2.0초" and starter = "정령 고르기, 불씨톨 골라짐, 연 뒤 1.0초" (owner 068, IC-21j row). The code shoots the title at 3.0 s. For the starter it selects 퐁당이 and shoots 1.0 s after that selection. The test asserts the deviating values, which locks them in.
- Impact: the P-63 AC-05 and P-64 eye checks are made on frames the spec does not define. A spec value was changed silently, without a design decision.
- Fix: `TitleShotSeconds = 2.0f`. For the starter, show the screen on a profile with no records (selection 0 = 불씨톨, no `SelectStarter` call, no greeting) and wait until `flow.ScreenTime` ≥ 1.0. Update the test to assert 2.0 s, `SelectedStarter == 0`, `ScreenTime` ≈ 1.0 and the 불씨톨 name, and drop the "a light drop is falling" assertion. If a falling drop or 퐁당이 is wanted in the shot, ask the Orchestrator for a game-designer change to §0.4 first; do not deviate in code.

### R-3 [medium] F-028 AC-21 (g1)–(g3) tests omit assertions the contract requires (contract-05, confirmed)
- Where: `Tests/PlayMode/Board/F4NoTargetTests.cs:68-95` `PressF4AndAssertRejected`.
- Problem: INTERFACE_CONTRACTS IC-21m row 068 (l.4527) requires the (g1)–(g3) tests to assert that `Router.Resume.Pending`, `Player.StepsFinished` and `Player.ClipsStarted` are unchanged. The helper asserts none of the player counters, and asserts `Resume.Pending` only in g3/L-4.
- Impact: a regression that plays a synthetic reject step for F4 (for the line and the sound) without a Core command would pass.
- Fix: record `Player.StepsFinished`, `Player.ClipsStarted` and `Router.Resume.Pending` before `Key(app, GameKey.F4)` and assert all three unchanged afterwards (`AreSame` for Pending).

### R-4 [medium] Title parallax layers do not cover the screen at supported sizes (correctness-2, confirmed)
- Where: `Scripts/UI/Screens/TitleScreen.cs:70` `MaxTiles = 8`, `AddBackground` lines 221-233.
- Problem: rows × cols is capped at 8 and filled row by row. With the 180-up fallback tile (no `title_layer_*` art exists yet), U=1 sizes need more: 800×600 needs 10, 1024×600 and 1280×687 need 15. The lower rows of all four layers are then never drawn. P-63 says "배경만 화면 전체". CI sizes (640×480, 1280×720) need ≤ 8, so no test catches it.
- Impact: visible spec deviation on real windowed sizes (bands missing in the lower screen).
- Fix: size the pool from the needed count (grow `_tiles` lazily per layer to rows × cols; it is allocated once per size, so there is no per-frame allocation), or compute the maximum from the smallest U. Add a test at 1024×600 that checks the union of one layer's tile rects covers 0..H for a few offsets.

### R-5 [medium] Drag-look clamp (P-65 "지도 + 바깥 4칸") untested (contract-02 + tests-unity-2, merged)
- Where: `Scripts/Gameplay/CameraRig.cs` `Pan` clamp; `Scripts/Systems/GameApp.cs:397` `SetMapSize`; `Tests/PlayMode/Board/ZoomDragTests.cs`.
- Problem: mutations M2 (no clamp) and M3 (margin 0) leave ZoomDragTests 9/9 green, and dropping the `SetMapSize` call would silently disable the clamp. The clamp code itself is correct: x ∈ [−4, W+4], y ∈ [−H−4, 4], consistent with `CellAt`.
- Impact: the task brief lists this as a key risk ("pan limits") and the rule has no guard.
- Fix: add a ZoomDragTests case at 1280×720 on a small room. Drag far past each edge over several Hold frames and assert `cam.Position` equals the limits (±1e-3). Assert that further drag does not move it, that no commands are issued and `World.Now` is unchanged, then run the fingerprint check.

### R-6 [medium] Wheel over UI (log/party) must not zoom — untested (tests-unity-3, confirmed)
- Where: `InputRouter.ZoomInput` UI gate (`!frame.HoverCell.HasValue && Ui.HitTest(...) → 0`).
- Problem: F-024 "휠(보드 위)" and F-027 8 (edge case "로그 창 위 휠(로그)") require this gate. Mutation M5 (gate removed) passes ZoomDragTests and HudTests.
- Impact: a regression would zoom from the log and save `Settings.ZoomOffset`.
- Fix: send a wheel frame at the `hud-log` rect centre with hover null at 1280×720 and assert `Zoom`, `ZoomOffset`, `Profile.Settings.ZoomOffset` unchanged and `ZoomTransitioning` false. Then send the same wheel over a board cell and assert it zooms.

### R-7 [medium] AD-65 modal gate on the new "출발" button untested (tests-unity-1, confirmed)
- Where: `Scripts/UI/Screens/StarterScreen.cs:300` (`free` flag is the only guard — `ScreenFlow.Depart` has no modal check); `Tests/PlayMode/Windows/MenuTests.cs` `AD65_StarterButtonsAreDisabledUnderAModal`; `ScreenFlowTests` confirm-open case.
- Problem: mutation M6 (go always enabled) passes MenuTests, ScreenFlowTests and TitleStarterTests.
- Impact: with Settings open over the starter screen, an enabled 출발 would start a run under the modal window.
- Fix: in the AD-65 test assert `Find(app, StarterScreen.GoName).Enabled == false`, that `Click(...)` returns false and that `Host.Session` is null. After closing the window, assert it is enabled again. In the confirm-open case, assert 출발 is disabled.

### R-8 [medium] 067 W-1 AC constraints not all tested (tests-unity-4, confirmed)
- Where: `InputRouter.HandleWindows` / `BareReleaseToModal`; `Tests/PlayMode/Windows/PixelWindowTests.cs:87-119` (P51_AC01). PixelWindowTests is outside 068's scope, so the new cases can go into a 068-scope test file (e.g. `Tests/PlayMode/Board/` or `Screens/`), or the Orchestrator can extend the scope.
- Problem: the task AC names three constraints: release delivered without AnyInput (tested, M4 caught), blocked input skipped, and a drag from inside to outside is not Esc. The last two have no test. The run-ended path (`session != null && RunEndLocked` with a modal) is unguarded (M11 passes).
- Fix: add (a) a press inside the bag frame and a bare release outside → bag stays open; (b) a fader-busy frame (`UiBlocked`) with a bare outside release → modal stays open; (c) optionally a run-ended session with a modal and a bare outside click → closes.

## Warnings (fix in this round if cheap, otherwise track)

- **W-1 [low] Drag-look runs through blocked frames** (correctness-3, confirmed in code). `InputRouter.Process` calls `UpdateDrag` before the 3a/3b gates. With a drag held across a floor card or fader ≥ 0.5, `CameraRig.Pan` still moves the camera and cancels `ArrivalPan` (P-21), contrary to IC-21d (3g input is discarded under 3a/3b). Fix: in `UpdateDrag`, end the drag (still stripping its release) when `UiBlocked`.
- **W-2 [low] One-frame post-step boss HP on a buffered self skill** (correctness-4, confirmed in code). `WindowContext.Submit` enqueues without `Player.Tick(0f)`, unlike `InputRouter.Send` and Continue. A buffered non-aim skill submitted in step 5 leaves the step unstarted at `Ui.Refresh`, so `BossBarLayer` shows the rule state for one frame (AD-86). WindowContext is outside 068's scope. The in-scope fix is to `Tick(0f)` after `cursor.TrySkill` in `Execute`'s skill branch when the player queued a step, or to have BossBarLayer hold on Enqueue.
- **W-3 [low] Zoom keys `=`/`−` (KeyAction.ZoomIn/ZoomOut) never exercised** (contract-04). F027_AC15 sends only NumPlus/NumMinus. Add `GameKey.Equals` → 3 and `GameKey.Minus` → 2.
- **W-4 [low] Boss-bar played-HP depth** (contract-06, tests-unity-5). There are no tests for a burn tick/heal changing n at clip start, the bar appearing mid-step (wake), FinishAll on a non-defeating step, or a Blocking clip after `boss_defeat` (in the current test the `OnStepFinished` fallback decides the cut, not `EndDefeat`; M7 passes). The code reads correctly. The required P-28 AC-04 (a)–(e) and AC-05 are covered.
- **W-5 [low] Drag gates** (tests-unity-6 a/b). A press on the HUD log must not arm a drag (M8 passes), and opening a modal mid-drag must end it (M10 passes). Part (c) of the pre-review finding is **dropped**: `HandleScreen` runs only after `HandleWindows`, which consumes every key while a modal is open (WindowHost returns true), so its `ModalOpen` check is redundant and no test could fail without it.
- **W-6 [low] F-027 AC-15 restart/boot-at-360 path** (tests-unity-7). The test resizes one app instance instead of restarting and booting at 360 with the saved −1. P65_AC01 already covers a restart with +1.
- **W-7 [nit] P-63 AC-02 drop boost** (tests-unity-8). Line 137 compares with `TitleScreen.LogoGlowAlpha` itself. The required 0 s / 2.0 s literals are asserted. Optionally assert pulse + 0.25 at landing from spec literals.
- Fake-engine harness note: `/tmp/claude-0/rv-SPIRITDEPTHS-068/full.txt` shows art/overlay test failures (FxArtTests, BoardLayerTests, …). They look like the fake engine's lack of texture loading rather than this change. Unity CI must confirm FxArtTests `AssertOverlaysInsideTheStep` with the new LiftOutlineZ ordering asserts.

## Acceptance criteria check
| AC | Status |
|---|---|
| Every listed P-xx AC with a failing-without test | Partly met. P-63 AC-01..04, P-64 AC-01..05 and P-65 AC-01..04 have tests. The spec rules behind the key risks (clamp, wheel over UI, 출발 modal gate) have none (R-5..R-7), and the screenshot scenes deviate (R-2) |
| Zoom/drag never breaks click-to-move (test) | Met: P65_AC02 (10/16/20 px), P65_AC03. But R-1 shows that zoom input can cause unintended moves |
| 057 N-3 zoom-step-3 half of P-57 AC-02 | Met (`P57_AC02_ZoomStep3_…`) |
| 074 H-1 boss bar played HP | Implemented, AC-04 (a)–(e) and AC-05 tested. W-2 and W-4 are open |
| 074 H-2 F4 NoTarget | Implemented. Tests are missing the contract asserts (R-3) |
| 074 L-4 | Met (F4NoTargetTests Travel/Approach resume-slot cases) |
| 067 W-1 | Implemented, workaround removed. Constraint tests missing (R-8) |
| 081 W-1 | Met (LiftOutlineZ −0.00001, ordering asserts; Unity CI pending) |
| 081 W-2 | Met (IsNotNull premises in WC_/WI_) |

## 계약 갱신 필요 (for the architect — IC-21d/g/i/j/n)
Public additions beyond the contract. All are additive and break no name.
- `CameraRig`: `Scale`, `ZoomSeconds`, `DragMarginCells`, `ZoomTransitioning`, `StepZoom(int)`, `SetMapSize(int,int)`, `Panning`, `WorldPerPixel`, `CellAt(Vector2)`, `FocusAt(Vector2)`; `ZoomOffset` setter now clamps and snaps.
- `InputRouter`: `Dragging`, `static DragThreshold(int)`, `const SfxReject`. In IC-21d step 3c, with no session the screen flow (`ScreenFlow.HandleInput`) gets keys after the windows. Step 3g covers the zoom keys plus the fixed keypad +/−, the UI-wheel gate and the drag-look (UpdateDrag before step 3).
- `AppServices.FrameNumber` (internal set).
- `BossBarLayer.ShownHp`.
- `ScreenFlow`: `ShownAt`, `ScreenTime`, `SelectedStarter`, `SelectedStarterId`, `PreviousStarter`, `SelectedAt`, `SinceSelected`, `StarterCount`, `SelectStarter(int)`, `SelectNext(int)`, `Depart()`, `HandleInput(InputFrame, KeyMap)`.
- `StarterScreen.GoName` and other new name constants; `TitleScreen` name/time constants (`LayerSpeeds`, `LogoGlowAlpha`, …); `ScreenTexts.Tips/FirstTipIndex/StarterRole/StarterIntro/FirstMoveLine`.
- Test helper `AppRig.PickAndDepart`.
