# Review — SPIRITDEPTHS-085 (068 후속: 보스 막대 재생 HP 시험·줌 전환 중 HUD 크기·BoardView 프레임 할당)

**Result: APPROVED_WITH_WARNINGS**

- Base 42b9f14, head 88178f6 (commit 7f5b63b + task commit). Branch worktree-agent-ab83e2107bbb7e9d6.
- Verification items: review, unity-compile, unity-playmode → next status AWAITING_UNITY.

## Verification run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-085` | OK |
| `verify_core.sh SpiritDepths` | PASS (3614/3614; no Core change) |
| `check_meta.py Games/SpiritDepths/Unity` | OK (2 new .meta for the 2 new test files) |
| Fake-engine PlayMode harness (pre-review copy, identical to head), baseline | BossBarPlayedHpTests 9/9, HudZoomTransitionTests 2/2, StatusLookAllocTests 3/3 (recorder probe 56 B, queries 0 B), ZoomDragTests.F027_AC15 1/1, TitleStarterTests.P63_AC02 1/1 |
| Reviewer mutants (same harness) | X1 (remove `Player.Tick(0f)` in InputRouter Execute skill branch) → X1 test FAIL; enddef (drop `EndDefeat`) → W4_ABlocking FAIL; flight (`16f * Zoom`) → Item5 flight FAIL; zoomset (AppSettings does not apply ZoomOffset) → F027_AC15 FAIL. Pre-review also killed tick, wake, finish, outline, allocSD, allocDisp, disp3. dotpx and tintfe survive (see W-1). |

## Acceptance criteria
| AC | Status | Evidence |
|---|---|---|
| X-1/W-2: buffered self skill starts on its submit frame with the played HP | Met | `BossBarPlayedHpTests.X1_…`: ShownHp, n/m and fill equal the played HP; `Player.Blocking`, `ClipsStarted` increased. The X1 mutant fails it. |
| W-4: tick, mid-step wake, FinishAll non-defeat, EndDefeat | Met | 4 tests (tick ×2 TestCases). Each has a killing mutant (tick/wake/finish/enddef). |
| W-6: restart with saved −1, boot at 360 | Met | `ZoomDragTests.F027_AC15`: BootRaw, ScreenSize 640×360 before Settle, asserts the offset −1 and step 1, then 720 → 1 (not 2). The zoomset mutant fails it. |
| W-7: drop boost from spec literals | Met | `SpecGlow` + 0.25 / 0.125 / 0 from P-63 literals; the production function is no longer used. See I-1. |
| Item 5: flight/outline use CameraRig.Scale; mid-transition sample | Met | `HudLayer.Dynamic.BoardScale()`; `HudZoomTransitionTests` samples at 0.075 s (2.75). There are no other `Camera.Zoom` uses in `Scripts/UI/`. |
| 081: Displays()/per-frame use allocates nothing; test covers it | Met (partly weak, W-1) | `Displays` refills `Actor.Displays`. `Displayed` counts without a list. `StatusLookAllocTests` measures the same static functions through StatusDisplays/StatusJitterAp. The allocSD/allocDisp mutants fail it. |
| ScreenSize, W-03 asserts, fingerprint check | Met | Every new test sets `Ui.ScreenSize`. The added asserts are AreEqual/AreNotEqual/AreSame/Fail/Greater/GreaterOrEqual/Ignore/IsTrue/IsFalse/IsNull/IsNotNull/Less and CollectionAssert.AreEqual, all on the W-03 list. Every test ends with `AssertRulesUnchanged` or a fingerprint comparison. |

Code correctness: `Displayed` keeps the old semantics (true iff the id is among the first two present statuses in priority order). `BeginMove` keeps its behaviour (`from != to && Displayed(a,"hasted")`). In `TickStatus` the `foreach` over the shared list is safe, because nothing in the loop (`Emit`, `Particles.Burst`) calls `Displays` again. `StatusFxTests:281` reads `StatusDisplays` at once. `DotPixel` re-fetches a torn-down sprite (Unity-null). Flakiness: every frame uses a fixed dt (`Wp3Rig.Dt`, explicit `ProcessFrame` dt) and the rolls are forced. The alloc test warms up first and checks the recorder with a known allocation (the accepted HudFollowUpTests W-8 precedent).

## Warnings
- **W-1 [low] The DotPixel fix has no test, and the test summary overclaims.** `Tests/PlayMode/Board/StatusLookAllocTests.cs:14-22, 85-111`; production `Scripts/Gameplay/BoardView.Status.cs:588-589`. The GC.Alloc check measures only `StatusDisplays`/`StatusJitterAp`. It never measures `BoardView.Tick` → `TickStatus` → `RefreshStatusLook`. Reverting to `r.sprite = Pixel();` brings back the per-frame `"pattern:" + name` concat (SpriteBank.cs:231) for every dazed actor. That mutant (dotpx) passes StatusLookAllocTests 3/3 and StatusFxTests 23/23, yet the class summary says it covers "the per-frame status look (dazed dots, …)". Impact: a regression of an extra 085 fix would go unnoticed. Fix (follow-up): after a warm-up, measure `AllocSamples(() => { for (int i = 0; i < 30; i++) board.Tick(Dt); })` on a dazed wild whose statuses emit no particles (e.g. dazed + asleep) and assert 0, or assert that the dot sprite stays `ReferenceEquals` across frames. Otherwise drop "dazed dots" from the summary. (I dropped the pre-review's TintOf part: `TintOf` runs only from `SnapTint`, at the end of a fade, so it is not a per-frame path.)
- **W-2 [low, contract] `StatusDisplays(int)` changed from a snapshot to a live view, and the contract does not record it.** `Scripts/Gameplay/BoardView.Status.cs:82-92`. Before 085 the method returned a new list. Now it returns a read-only view of `Actor.Displays`, which the next call and every board frame overwrite. "Not shown" returns a shared empty instance. Docs/tech does not mention `StatusDisplays` (nor `StatusJitterAp`/`DazeDotsShown`, the 064 public members under the 075 N-1 deferral). The current callers are safe: StatusFxTests:281 reads at once, and StatusLookAllocTests holds the view on purpose. A future caller that keeps the result would silently read changed data. Fix: a doc line in the next IC-21g sync (below).
- **W-3 [low, design doc] P-56 wording.** `Docs/design/PRESENTATION_SPECS.md` P-56 says "보드 크기(16 ap × Z)", where Z is the integer step. The code (`HudLayer.Dynamic.cs:185, 582`) and `HudZoomTransitionTests` now use the drawn scale (2.75 → 44 px) mid-transition. That follows the task AC and the spec's intent ("board size"; PRESENTATION_SPECS already lists the P-65 transition and the P-56 flight as exceptions to integer scaling), but the literal text disagrees. Fix: in the next doc sync, the game-designer changes it to "16 ap × 그려지는 보드 배율(P-65 전환 중 소수)" and adds the same rule for the P-54 hover outline (18 ap × the drawn scale).

## Info
- **I-1** P-63 says only "1.6초마다 … 떨어져 0.40초 뒤 닿는다". It does not fix the phase of the first drop. The W-7 test assumes landings at 1.6 s and 3.2 s (the implementation's phase: the first fall starts at 1.2 s). The boost values are spec literals, so W-7 is met. If the designer means "the first drop falls at 0 s" (landing at 0.4 s and 2.0 s), both AC-02's 2.0 s value and this test would change. A one-line clarification in P-63 would remove the guess.
- **I-2** The task asked for the developer's mutation table, but the commit and the task note give only "15 mutants killed". I re-ran 4 mutants myself (table above). Future completion reports should list the mutants.
- **I-3** When settling unity-playmode, the Orchestrator should confirm in the CI log that `StatusLookAllocTests.W081_TheDisplayPickAndCheckAllocateNothing` reports Passed, not Ignored (the same request as review 080 W-8).

## 계약 갱신 필요
- IC-21g "BoardView·CameraRig 덧붙임" (architect): `BoardView.StatusDisplays(int id)` → P-29's displays (at most two, priority order) as a **read-only live view** of the actor's list. It is valid until the next call or the next board frame, and callers that keep it must copy it. Not shown → empty (a shared instance). Add `StatusJitterAp(int)`, `StatusTintStrength(int)`, `DazeDotsShown(int)` at the same time (the 075 N-1 deferral).
- No new public members in 085. `BoardScale`, `DotPixel`, `NoDisplays` and the `Actor` fields are private.
- Design doc (game-designer): P-56 and P-54 "× drawn board scale" (W-3). P-63 drop phase (I-1).

## Required fixes
None blocking. W-1 should be done in a follow-up test task (or folded into the next BoardView status task).
