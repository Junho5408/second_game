# Review — SPIRITDEPTHS-068 (연출 WP6b: 타이틀·2단계 정령 선택·휠 줌/드래그 둘러보기 + 074 H-1/H-2/L-4, 067 W-1, 081 W-1/W-2)

- Reviewer: code-reviewer
- Round 2 (re-review after fix round 1). Base: 2bd0dfa · Head: 61cf79b (fix commit 981e7bd), branch worktree-agent-a136ec272db5d3113
- **RESULT: APPROVED_WITH_WARNINGS**

## History
- Round 1 (head 3938a74, commit a4a87e6): CHANGES_REQUESTED, with required fixes R-1..R-8 and warnings W-1..W-7. R-1: a zoom frame skipped the hold-walker. R-2: the ShotTour scenes deviated from §0.4. R-3: the F4 helper was missing contract asserts. R-4: the title tile cap was 8. R-5..R-8: the clamp, the HUD wheel gate, the 출발 modal gate and the 067 W-1 constraints had no tests.
- Fix round 1 (981e7bd) fixes R-1..R-8 and W-1, W-2, W-3 and W-5. The Orchestrator deferred W-4, W-6 and W-7.

## Verification run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-068` | OK (PixelWindowTests.cs is in scope now) |
| `verify_core.sh SpiritDepths` | PASS (3601/3601; no Core change) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Fake-engine mutation run (`/tmp/claude-0/rr-SPIRITDEPTHS-068/mut.py`, re-run by the reviewer against head) | 17 of 18 mutants killed (table below). W2 survives (X-1) |

Mutants: R1a (early return back) → R1 test fails · R1b (zoom key stops walker) → fails · R2a (3.0 s) / R2b (SelectStarter) → fails · R4 (MaxTiles 8) → 3/3 fail · R5a (no clamp) / R5b (no SetMapSize) → fails · R6 (no UI gate) → fails · R7 (go always enabled) → MenuTests.AD65 + ScreenFlowTests fail · R8b (fader passes release) / R8c (run-ended drops release) → fails · W1 / W1rel / W5a / W5b → fails · **W2 (Tick(0f) removed) → BossBar 6/6 pass**.

## Round-1 required items
| Item | Status | Evidence |
|---|---|---|
| R-1 zoom skips hold-walker | Resolved | `InputRouter.ProcessCore` 3g now steps the zoom and falls through to h/i. `NonDirectionPress` ignores zoom keys (`IsZoomKey`). Tests: `ZoomDragTests.R1_AReleaseWithAWheelDeltaStopsHoldWalk` and `R1_AZoomKeyDoesNotStopHoldWalk` (fingerprint check). Both mutants killed |
| R-2 ShotTour §0.4 | Resolved | `TitleShotSeconds = 2.0f`, `StarterShotIndex = 0`. The new internal `ScreenFlow.PresetStarter` selects without a greeting, and the shot waits on `ScreenTime`. The test uses a profile whose newest run was 퐁당이 and asserts 불씨톨, `ScreenTime` 1.0, no greeting brightness and no crossfade |
| R-3 F4 contract asserts | Resolved | `PressF4AndAssertRejected` asserts `StepsFinished`, `ClipsStarted` and `AreSame(Resume.Pending)` |
| R-4 title tile coverage | Resolved | Per-layer `List<UiItem>` pools grow lazily to rows × cols (guard 512). They grow only when the size changes and do not allocate per frame. `R4_TheLayersCoverTheScreen` checks 1024×600, 800×600 and 1280×687 at four times |
| R-5 drag clamp | Resolved | `R5_TheDragLookStopsFourCellsOutsideTheMap` checks all four edges, "further does not move" and "back moves", with no command, no time and the fingerprint check |
| R-6 wheel over UI | Resolved | `R6_TheWheelOverTheHudDoesNotZoom` (log and party, then board) |
| R-7 출발 modal gate | Resolved | MenuTests AD65 and the ScreenFlowTests confirm case assert disabled, a failed click and no session, then re-enabled |
| R-8 067 W-1 constraints | Resolved | `PixelWindowTests.W1_InsideToOutsideIsNoEscAndABlockedReleaseIsDropped` covers (a) and (b). `W1_AfterTheRunEndedAModalGetsOnlyTheBareRelease` covers (c) |
| W-1 drag through blocks | Resolved | `UpdateDrag` ends the drag on `UiBlocked`/modal and strips its later release (`_dragReleasePending`). Test `W1_ABlockEndsTheDragLook` |
| W-2 one-frame boss HP | Code fixed, **untested** (see X-1) | `Execute` skill branch line 821-825 |
| W-3 `=`/`-` keys | Resolved | F027_AC15 extension (zoom and saved offset) |
| W-5 drag gates | Resolved | `W5_APressOverTheHudArmsNoDrag`, `W5_AModalOpenedMidDragEndsIt` |
| W-4, W-6, W-7 | Deferred by the Orchestrator | Still open as warnings (below) |

## Checker finding
- **X-1 — confirmed, kept as a warning (low).** Removing `if (_s.Player != null && !queued && _s.Player.Blocking) _s.Player.Tick(0f);` (InputRouter.cs:825) leaves every test green (reviewer mutant W2: BossBar 6/6 pass). By reading, the fix is correct: Execute runs only at InputReady, so `queued` is false and only a skill that enqueued a step gets the tick, exactly as in `Send` (line 924-925) and Continue (596-597). Impact: the AD-86 one-frame regression would go unnoticed. It is cosmetic for one frame and has no rules effect. Fix (follow-up, together with W-4): add a PlayMode test under `Tests/PlayMode/Board/` with a visible, awake boss. Buffer a self (no-aim) skill key during a playing step so that it executes in step 5. On the submit frame, assert that `BossBarLayer.ShownHp` and the n/m text still show the played HP, and that the player has a started step (`Player.Blocking` with `ClipsStarted` increased) after that frame's `ProcessFrame`.

## New observations (round 2)
- **N-1 [info → contract] IC-21d step 3 "처음 맞는 것 하나만" no longer holds for 3g.** The zoom now falls through to h/i (the R-1 fix, the option the round-1 report suggested). A frame that zooms and also carries a command key or click now does both. This is the intended behaviour (zoom is presentation only), but the contract text says "first match only, 끝". It is listed below for the architect. No code change needed.
- No other defects found. `PresetStarter` sets `SelectedAt = −∞`, the same state as a fresh `ShowStarter`, so `SinceSelected` returns +∞ as on open and causes no NaN in `BrightnessAt`. The `_dragReleasePending` reset on `LeftDown` cannot eat a same-frame click, because `release` requires `!LeftDown`.

## Warnings (open, track as follow-up)
- **X-1 / W-2 test** (above).
- **W-4 [low]** Boss-bar played-HP depth: a burn tick or heal changing n at clip start, the bar appearing mid-step (wake), FinishAll on a non-defeating step, and a Blocking clip after `boss_defeat` (`EndDefeat` vs the `OnStepFinished` fallback). Deferred.
- **W-6 [low]** F-027 AC-15 restart/boot-at-360 path with a saved −1. Deferred.
- **W-7 [nit]** P-63 AC-02 drop-boost literal (pulse + 0.25 from spec literals). Deferred.
- Unity CI must confirm the PlayMode suite, including FxArtTests `AssertOverlaysInsideTheStep` with the LiftOutlineZ ordering. The fake-engine harness cannot load art (AmbienceTests.P49_AC03 and FxArtTests.WI_AnIceboundBoss fail there at base a4a87e6 too).

## Acceptance criteria check
| AC | Status |
|---|---|
| Every listed P-xx AC with a failing-without test | Met (R-2 and R-5..R-7 closed; mutants killed) |
| Zoom/drag never breaks click-to-move (test) | Met (P65_AC02/AC03; R-1 closed with tests) |
| 057 N-3 zoom-step-3 half of P-57 AC-02 | Met |
| 074 H-1 boss bar played HP | Met. AC-04 (a)–(e) and AC-05 tested. W-2 is fixed in code but untested (X-1). W-4 deferred |
| 074 H-2 F4 NoTarget | Met (R-3 closed) |
| 074 L-4 | Met |
| 067 W-1 | Met (R-8 closed) |
| 081 W-1 | Met (Unity CI pending) |
| 081 W-2 | Met |

## 계약 갱신 필요 (for the architect — IC-21d/g/i/j/n)
Public additions beyond the contract. All are additive and break no name.
- `CameraRig`: `Scale`, `ZoomSeconds`, `DragMarginCells`, `ZoomTransitioning`, `StepZoom(int)`, `SetMapSize(int,int)`, `Panning`, `WorldPerPixel`, `CellAt(Vector2)`, `FocusAt(Vector2)`; the `ZoomOffset` setter now clamps and snaps.
- `InputRouter`: `Dragging`, `static DragThreshold(int)`, `const SfxReject`. In IC-21d step 3c, with no session the screen flow (`ScreenFlow.HandleInput`) gets keys after the windows. Step 3g covers the zoom keys plus the fixed keypad +/−, the UI-wheel gate and the drag-look (UpdateDrag before step 3). **New in round 2:** 3g does not end the frame; it falls through to h/i, so zoom keys and wheel do not stop hold-walk (review R-1). A block (3a/3b), a modal or a screen change ends a drag-look and strips its release (W-1). A cursor-sent self skill in `Execute` gets `Player.Tick(0f)` like `Send` (W-2).
- `AppServices.FrameNumber` (internal set).
- `BossBarLayer.ShownHp`.
- `ScreenFlow`: `ShownAt`, `ScreenTime`, `SelectedStarter`, `SelectedStarterId`, `PreviousStarter`, `SelectedAt`, `SinceSelected`, `StarterCount`, `SelectStarter(int)`, `SelectNext(int)`, `Depart()`, `HandleInput(InputFrame, KeyMap)`; internal `PresetStarter(int)` (ShotTour).
- `StarterScreen.GoName` and other new name constants; `TitleScreen` name/time constants (`LayerSpeeds`, `LogoGlowAlpha`, …); `ScreenTexts.Tips/FirstTipIndex/StarterRole/StarterIntro/FirstMoveLine`.
- Test helper `AppRig.PickAndDepart`.
