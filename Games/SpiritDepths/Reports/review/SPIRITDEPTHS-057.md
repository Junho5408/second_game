# Review: SPIRITDEPTHS-057 (contract sync 12: presentation layer architecture)

## Round 2 (re-review after fix round 1)

**Result: APPROVED_WITH_WARNINGS**

Fix diff: `git diff 5051af3 HEAD -- Games/SpiritDepths/Docs/tech/` (commit `0b84f36`; ARCHITECTURE +/-202, CODING_CONVENTION 13, DATA_STRUCTURE 13, INTERFACE_CONTRACTS 482). The design docs did not change in the fix (`git diff 5051af3 HEAD -- Games/SpiritDepths/Docs/design` is empty).

### Checks run
- `check_scope.py SpiritDepths SPIRITDEPTHS-057` → OK
- `verify_core.sh SpiritDepths` → PASS (3322/3322; the change is docs only)
- `check_meta.py Games/SpiritDepths/Unity` → OK

### Summary
I checked every round-1 item against the fix diff myself, using the independent checker's results, and I agree with all of them. I dropped none.
- 21 of the 23 R items and all 10 W items are resolved. R-4 and R-22 are only partly resolved.
- The fix adds 9 new problems: N-1..N-4 medium and N-5..N-9 low. N-4 is the same gap as R-4, so it is counted there.
- No item is high severity. Each has a small, local fix: a reordered step, one extra branch, or reassigned tests. The design docs (PRESENTATION incl. 071, F-024/F-027..F-029, R-010/R-031, CONTENT §16) are matched.

I spot-checked these against the code under `Unity/Assets/Game/`, and the signatures can be implemented:
- `UiZoom.U` for the P-50 examples: 1600×900 → 2 / (160,45); 1280×688 → (80,−8); 1280×687 → 1.
- `ChoiceAllowed`/`HoldsChoice`, `Prewarm`/`LateRenders`, and the DS-21 W-5 examples.
- The current `GameApp.ProcessFrame`, `HudLayer`, `ScreenFlow.OpenSettings`, `InfoTests` and `CameraRigTests`.

§14.5 table: the parallel groups do not overlap.
- 061 (`G/Audio/`) ∥ 062 (`G/Scripts/`, `GP/`) ∥ 063 (`creatures.json`, `Art/README.md`).
- 065 (`fx.json`) ∥ 066 (`Scripts/Gameplay/`, `Core/Media/Autotile.cs`, `GT/Media/AutotileTests.cs`, `GP/Board/`) ∥ 067 (`Scripts/UI/`, `Scripts/Systems/`, `GP/Windows|Systems|Screens/`).
- 068 (Scripts/Screens, Gameplay, Systems; `GP/Screens|Board|Systems/`) ∥ 069 (`tiles.json`, README). 063, 069 and 070 share README but run one after another.

The only coverage gap is N-2: 067 cannot fix the router because it may not edit `Scripts/Gameplay/`, so the fix must land in 059.

Option B for R-11 (AD-81) is the approach the Orchestrator accepted, and it is carried out the same way in IC-19, DS-21, §14.5 and the IC-21m 058 row.

**Condition for the Orchestrator:** the medium items below are not blocking, but they must reach the implementers. Before dispatching, copy R-4r, R-22r and N-1 into SPIRITDEPTHS-058's acceptance criteria, N-2 and N-3 into 059's, and the N-3 tag parts into 067/068's. Alternatively, fold them into the next architect contract tidy.

### Round-1 items
| Item | Status | Note |
|---|---|---|
| R-1 | resolved | IC-19c 3 / ARCH §4.5: an adjacent Approach takes the Move attack path, and Icebound blocks only the first walking step. The IC-19f test is added. |
| R-2 | resolved | The `ResumeSlot` store/clear/keep rules equal F-028. The AC-22/25 tests are in IC-21m. |
| R-3 | resolved | `AttackTarget`: chosen target → LastHeroTargetId → `Targeting.Wilds[0]` (IC-19g, no duplicate ordering). Next wraps. Forget and the tie test are present. |
| R-4 | **partial** | Keys are fixed (3c gate, `SubmitRaw` ①, FinishNow comment). HUD window buttons are still open: see R-4r. |
| R-5 | resolved | QueueBoss from StepFinished, `ChoiceAllowed`, 3f FinishAll → Banner.EndNow → choice window first, skipped-clip base time. AD-85. |
| R-6 | resolved | `NoticeBoard` (AD-82), icebound-ally and stairs trigger rules, matching CONTENT §16.7. |
| R-7 | resolved | IC-21a row, `KeyMap.Pressed`, fixed-key list, rebound-key test, CODING_CONVENTION §3. |
| R-8 | resolved | 059 scope `G/Scripts/` and `GP/`; `BeginAim/BeginFocus(…, int? preferredId)`. |
| R-9 | resolved | `FloatingWordLayer` (AD-83), CI fallback, `FloatingTextLayer.Items` model. |
| R-10 | resolved | The P-50 U formula, Virtual and FrameOrigin; AD-79 and §15.4 rewritten; no ZoomFor coupling; 13-size test. |
| R-11 | resolved | Option B (AD-81); 058 Core scope in §14.5. |
| R-12 | resolved | `BlocksInput`/`HandleInput`, one `UiBlocked`, Fader busy → false, `SubmitRaw` order, PlayMode case. |
| R-13 | resolved | Skill keys and buttons → buffer → `TrySkill` at the input-ready point. Cursor interception gated on `InputReady`. (See N-6 for the step letter.) |
| R-14 | resolved | `StepAlerts.WildAhead`, `StopsHoldWalk(heroBefore)`, 3d Walker.Stop. |
| R-15 | resolved | IC-19c 2: "the call (Submit or Continue) whose step stops with Arrived". |
| R-16 | resolved | `CameraRig.Looking/LookAt/ReturnToHero` (059), reused by 068. (See N-3 for test ownership.) |
| R-17 | resolved | `ScreenFlash` (060, Order 700), `HurtSeverity`, callers named. (See N-5 for hit-testing.) |
| R-18 | resolved | Option A: 060 fully defines `ParticleSpec`, `Burst(…, sourceCell)`, `FadeCell`, `AmbientSpawned`. |
| R-19 | resolved | `MusicCue` (Cut/FadeIn/FadeOut/Crossfade), last request wins, single schedule slot and its cancellation. Checked against P-24 AC-05. |
| R-20 | resolved | `FrameAt` default [0,0,0,1] and `CycleSeconds` 2.0 s; the P-06 row is split 058/060. |
| R-21 | resolved | Fog with 2×2 points per cell, (2W+2)×(2H+2), unknown border; the cell centre reads 0.55. |
| R-22 | **partial** | T028 rewrite and the CameraRig move are fixed. The new "InfoTests 그대로 통과" claim is false: see R-22r. |
| R-23 | resolved | `Prewarm`/`LateRenders`, fixed synthesis points, budget ⑥ (AD-84). |
| W-1..W-10 | resolved | All fixed as asked: ZoomFor rounding kept, SFX gain formula, `OptionalArtFiles`, ≤ 8Z click, DS-21 examples, the five W-6 mismatches, `UiChrome.Piece`, large-art method, guide `Format`, playlist handoff exception. |

### Remaining findings (warnings; must go into the named task files)

**R-4r (medium; same gap as N-4) HUD window buttons bypass the run-end gate and the 3f order**
- **Location:** INTERFACE_CONTRACTS.md:4106 (frame step 1: "창·화면 버튼 … 지금처럼 `OnClick`"); code `Scripts/UI/Hud/HudLayer.cs:159-181`.
- **Problem:** `hud-btn-bag`, `hud-btn-menu`, the log click and the party portrait open windows directly, gated only by `free = !ModalOpen`. During the step that ends the run (`RunEndLocked` is true but no stage yet, so `UiBlocked` is false), clicking the bag opens it. This breaks F-027 2 and P-03 AC-06(a). The same buttons also skip 3f (buffer drop → FinishAll → Banner.EndNow → choice window first). That contradicts P-22 1-3, ARCH §15.3 ("HUD 버튼·태그·창의 명령 단추도 같은 판단") and CODING_CONVENTION:134.
- **Fix (058):** route HUD window buttons through a router window path that runs 3a-3c and then 3f, for example `Router.OpenWindowRaw(WindowId)`. At minimum, drop them while `RunEndLocked`. Test: click the HUD bag button during P-03 AC-06(a) → no window.

**R-22r (medium) `UiLayout.BoardSafeArea` redirect breaks InfoTests before 067**
- **Location:** INTERFACE_CONTRACTS.md:3766 (IC-21a row: "`UiLayout.BoardSafeArea`는 `UiZoom.BoardSafeArea`를 부르게 하며 (… `InfoTests`는 그대로 통과)").
- **Problem:** `Tests/PlayMode/Windows/InfoTests.cs:366` asserts `toast.Overlaps(UiLayout.BoardSafeArea) == false`. `AssertBoardIsFree` (InfoTests.cs:213) asserts that `HitTest` is false over the whole safe area. The toast and cursor hint stay in `WindowLayout.SideColumn` (the left column) until 067. The P-60 rect (0, 28, W−34, H−60) starts at x = 0, so both assertions fail after 058. Nothing sets `ClickThrough` on the toast or hint before 067.
- **Fix (058):** pick one.
  - Keep the old `UiLayout.BoardSafeArea` body for InfoTooltip, InfoTests and WindowLayout until 067.
  - Or have 058 rewrite those InfoTests assertions (GP/ is in its scope) and set `ClickThrough` on the toast and hint items.

  Also state that 058 removes every `UiLayout` reference from `GP/Board/CameraRigTests` (lines 90 and 143 and their helpers). 067, which runs in parallel with 066, cannot edit GP/Board.

**N-1 (medium) The run-end gate swallows keys for windows opened without a session**
- **Location:** INTERFACE_CONTRACTS.md:4040 (`RunEndLocked` "세션 없음도 참") and 4111 (3c ends the frame before 3e).
- **Problem:** Settings opens from the title (`ScreenFlow.OpenSettings`, no session). Today `GameApp.cs:103-106` sends keys to `Windows.HandleInput` regardless of the session. With the new order, Esc, arrows and Enter never reach the Settings window. From 067, `KeyBindWindow` key capture opened from the title cannot work either. No test covers this, so the regression would be silent.
- **Fix (058):** run 3e (already-open windows and cursor) before 3c, or restrict 3c to window-opening and game input. Keep "no session → no game input or window opening" as a separate rule. Test: Settings opened from the title closes with Esc.

**N-2 (medium) The danger-tag click has no working path**
- **Location:** IC-21h HUD tags ("위험 = `NextTarget`" via `Router.SubmitRaw`, INTERFACE_CONTRACTS.md:4336); `SubmitRaw` ④ and `Execute` (4042, 4119); 3h (4116).
- **Problem:** `Execute` handles only Skill1..3, Focus and Resume, and sends everything else to `InputMapper.Resolve`, which returns null for `NextTarget`. So at the input-ready point the tag does nothing. During playback it is buffered, which contradicts 3h ("명령·버퍼가 아니라 즉시"). 067 cannot fix this because `Scripts/Gameplay/` is outside its scope.
- **Fix (059):** in `SubmitRaw`, after ①-③, handle `NextTarget` the 3h way (`Target.Next` + LookAt rule), never buffered.

**N-3 (medium) Tag and zoom ACs are assigned to 059, which cannot build them**
- **Location:** IC-21m 059 row ("F-028 AC 전부"); IC-21g camera tests ("059 = P-57 AC-02 (위험 태그 클릭 …)", INTERFACE_CONTRACTS.md:4269).
- **Problem:** Tags are built in 067, and zoom → Z in 068. F-028 AC-22 ("태그가 보임"), AC-23 ("계단 태그 클릭 → 내려감") and AC-26, and P-57 AC-02, need them.
- **Fix:**
  - 059 asserts the underlying state (`Router.Target`, `Resume.Pending`, `Notices`, `CameraRig.Looking` through the Tab key) and the board marker.
  - Move tag visibility and tag clicks in F-028 AC-21..23/26 and P-57 AC-01..05 to 067.
  - Move the zoom-step-3 half of P-57 AC-02 to 068.

**N-5 (low) No owner for drawing the new `UiItem` fields**
- **Location:** INTERFACE_CONTRACTS.md:4290-4300.
- **Problem:** 058 adds the new fields, but `UiRoot` is marked "067이 바꿈". 060 and 062 need outline, alpha and colour drawing before 067.
- **Fix:** state that 058 implements the `UiRoot.OnGUI` drawing and the `HitTest` skip for `ClickThrough` together with the fields. Also state that `ScreenFlash` (700) and `FloatingWordLayer` (150) emit no hit-testable items.

**N-6 (low) Stale step letter**
- **Location:** INTERFACE_CONTRACTS.md:4112 (3e).
- **Fix:** "g로 내려가 버퍼" should read "i".

**N-7 (low) AD-71 contradicts AD-81**
- **Location:** ARCHITECTURE.md:463 (AD-71).
- **Problem:** AD-71 still says "058이 Core 없이 끝남" and "Core 변경 없이 058을 끝낼 수 있음", which AD-81 contradicts.
- **Fix:** reword: `StepAlerts` adds no Core API, and 058 owns the AD-81 Core surface.

**N-8 (low) Gaps in the notice and resume rules**
- **Problem:**
  1. `Notices.Clear()` is only in `Execute`. The `WindowContext.Submit` path (an item used from the bag) can leave a stale stairs or reject line.
  2. 3d does not say which "issued"/"autoCommand" `OnSubmitted`/`ResumeSlot.OnResult` receive on `StopAuto`.
- **Fix:**
  1. Clear inside `OnSubmitted` before `Show`.
  2. Pass the running auto command, so an Interrupted stop stores it (F-028 AC-23(a)).

**N-9 (low, next tidy)**
- `RunPendingPress` (step 1) reads `Fader.Alpha` before `Fader.Tick` (step 2), so the P-01 AC-04 threshold is judged one frame late. Name this in the test.
- "FadeIn drops the previous track immediately" is an architect choice that P-26 does not state. It does not conflict with the current P-26 rows and can go to the design tidy.

### Checklist (round 2)
1. Spec/AC: met. Every P-xx has an owner, module and interface. The remaining items are wording, ordering and test-assignment gaps that have concrete fixes.
2. Conventions: OK. Core is engine-free; the AD-81 Core surface is limited and deterministic.
3. Boundaries: §14.5 has no overlaps. N-2 must land in 059 because of 067's scope.
4. Invalid states: R-4r and N-1 (gate order).
5. Performance: R-23 is resolved (prewarm and budget).
6. Duplication: none new (Targeting.Wilds is reused, and CameraRig is shared by 059 and 068).
7. Breakage: R-22r (InfoTests) and N-1 (keys for the title Settings window). Both are listed for 058.
8. Tests: IC-21m is present. N-3 moves some ACs to 067/068.
9. Guessing: with the fixes above copied into the task files, 058-070 can be implemented without guessing.

---

## Round 1


**Result: CHANGES_REQUESTED**

Base `4adaeb8`, head `80a53b7`. Diff: Docs/tech (ARCHITECTURE +219, CODING_CONVENTION +20, DATA_STRUCTURE +107, INTERFACE_CONTRACTS +684) and the task file.

## Checks run
- `check_scope.py SpiritDepths SPIRITDEPTHS-057` → OK
- `verify_core.sh SpiritDepths` → PASS (3322/3322; docs-only change)
- `check_meta.py Games/SpiritDepths/Unity` → OK

## Summary
The structure is sound: Fx, EventPlayer, SoundBoard, Media schemas, BoardView layers, UiZoom, the §14.5 scope table and AD-70..80. Core stays engine-free. The new Media and Synth parts are deterministic. `profileVersion` stays 1 and the new keys are optional (DS-21, AD-73). The run-save format is unchanged. The pending follow-ups (051 W-2, 052 W-1/W-2, §11 timings) are applied, apart from the stale AD-69 note (W-6).

Several contracts, however, contradict the approved rules (R-003, R-031, F-027, F-028, P-22). Some P-xx and 055 Runtime items have no interface or no owner. A few files sit outside the scope of the task that must change them. Under checklist item 9 these force the implementer to guess. I re-checked every pre-review finding against the docs and the code. I merged the duplicates (consistency-1 = testability-02, consistency-2 = testability-03, consistency-3 = testability-14, consistency-5 = testability-17 = original-4, consistency-6 = testability-01, consistency-7 is part of testability-12, consistency-8 = testability-04, consistency-12 overlaps testability-05/07/18, coverage-02 and coverage-03). I dropped none, but I downgraded some (see Warnings).

SPIRITDEPTHS-071 is now merged on the main branch (`dd80049`) but is not an ancestor of this branch. Its hand-off list (PRESENTATION_SPECS line 1923 on main) asks 057 for: the P-50 U formula, frame origin and clipping; the boss banner removed by FinishAll, with the choice window taking priority; window keys ignored during the run-ending step; cancelling a scheduled music request and the default crossfade at the current f; and hiding the HUD during stages, with click-through HUD elements. **Merge main into the branch before the fix round** and absorb all of these. Several fixes below depend on them.

## Required fixes

### R-1 (high) IC-19c 3: Approach on an adjacent target while icebound
- **Location:** INTERFACE_CONTRACTS.md:3546.
- **Problem:** The contract says the adjacent attack is rejected with "꽁꽁이면 `Icebound`". R-003 (GAME_RULES:114), R-031 ③ (GAME_RULES:544), F-028 AC-18(e) and MovementRules.cs:30 all allow the basic attack while icebound.
- **Impact:** 059 would implement a rejection that the rules forbid.
- **Fix:** Delete the clause. State that the adjacent attack goes through the `Move(dir)` attack path and ignores Icebound. Icebound rejects only the first walking step. Add a 059 test: an icebound hero uses Approach on an adjacent wild and attacks.

### R-2 (high) IC-21d `ResumeSlot`: when the slot is stored and cleared
- **Location:** INTERFACE_CONTRACTS.md:3953.
- **Problem:** The contract stores on "조건 1~7·TargetLost" and clears on any "새 명령". F-028 (FEATURE_SPECS:779-781) stores only on conditions 1-6 or Interrupted. It clears only on a hero-cell-changing Move, Travel or Approach, on resume execution, on a rejected R, on floor arrival, on run end, and on leaving to the title or continuing a save. It keeps the slot through attacks, skills, items, Wait/Rest/Search and windows.
- **Impact:** The "새 적을 보고 멈춤 → 싸움 → R" behaviour breaks, and F-028 AC-22/AC-25 fail.
- **Fix:** Restate the slot rules in F-028's terms.

### R-3 (high) IC-21d `AttackTarget` order and fallback
- **Location:** INTERFACE_CONTRACTS.md:3949.
- **Problem:** The contract orders by distance, then Id, and returns null when the target is lost.
- **Fix:** Use the F-028 order:
  1. The chosen target (Tab or danger tag), if visible.
  2. Otherwise `World.LastHeroTargetId`, if visible.
  3. Otherwise distance → hp% → Id, the same order as the existing F-022 Core order (IC line 2536).
  
  `Next()` cycles over that same list with wrap-around. Losing the chosen target falls back to the default, and the result is null only when no wild is visible. Clear the chosen target on floor arrival and run end. Add a tie test (same distance, different hp%).

### R-4 (high) Frame order 3d has no run-ended gate
- **Location:** INTERFACE_CONTRACTS.md:3965 and §15.3.
- **Problem:** While the step that ended the run is playing, 3a is not active yet. Step 3d would FinishAll that step, including the defeat or victory stage, and open a window. This breaks F-027 2 ("런이 끝난 뒤에는 어느 창도 열지 않는다"), PRESENTATION §1.5 and F-027 AC-24, and it contradicts 071's "런 종료 걸음의 창 키 무시". Today GameApp.cs:107 checks `AcceptsGameInput` before `TryWindow`. The new order checks it only in 3f.
- **Fix:** Add a gate before 3d. When the session is RunEnded, window inputs are ignored: no FinishAll, no window, no buffer. Fix the `IStageClipHost.FinishNow` "라우터가 막음" comment to match. List the test (F-027 AC-24, 071 P-03 AC-06) under 058/062.

### R-5 (high) Choice-window delay and boss-banner ordering
- **Location:** IC-21b/d/i; INTERFACE_CONTRACTS.md:3965, IC-18 `LearnChoiceWindow`/`ItemChoiceWindow.IsOpen => Pending != null`.
- **Problem:** P-22 (AC-05) and F-029 AC-07 require this order: step playback, then the boss banner, then the choice window on the frame after the banner ends. 071 P-22 AC-06(c) adds that a window key during playback, before the banner starts, suppresses the banner. PRESENTATION §14.2 explicitly asks 057 for this. The IC says only "선택 창은 `Pending`을 따라 스스로 열림".
- **Fix:**
  - 062 queues the boss banner from StepFinished.
  - Choice windows open only when `Pending != null && !Player.Blocking && !Banner.HoldsChoice` (or an equivalent `WindowContext` gate).
  - 3d calls `Banner.EndNow()` after `FinishAll()`, and EndNow also cancels a queued banner.
  - Name the tests.

### R-6 (high) Runtime notice lines have no API and no owner
- **Problem:** CONTENT §16.7 defines two Runtime notice lines. One is the stairs notice "계단이에요. {키:내려가기} 키로 내려가요.", shown on Travel(…, descend) arrival without descending and on every Move onto stairs. The other is the icebound-ally swap line "꽁꽁 언 동료와는 자리를 바꿀 수 없어요." Core reports that case as the generic `Blocked`. Neither line has an API, a trigger rule or an owner. The §15.5 list of 055 Runtime items omits them.
- **Impact:** F-028 AC-23/AC-26 and F-027 AC-11 cannot be assigned or tested.
- **Fix:**
  - Add a notice API, e.g. `AppServices.Notices.Show(string)`, drawn as one line in the log area.
  - Define the trigger rules for both lines. For the icebound-ally line: a `Blocked` reject whose target cell holds an icebound ally replaces the generic reason line and keeps `sfx_reject`.
  - Assign both lines to 059 (scope permitting, see R-8).

### R-7 (high) Window and cursor keys do not follow `KeyMap`
- **Problem:** F-027 5 requires the cursor, next-candidate, aim-confirm and window-close keys to follow the current bindings. IC-21a/e replace only the `InputMapper` fixed keys. The code still uses fixed `GameKey.Alpha1`/`Tab` in CursorWindow.cs:234/268, `L` in LogWindow.cs:66, `I` in BagWindow.cs:46 and `P` in PartyWindow.cs:57.
- **Impact:** F-027 AC-26 fails.
- **Fix:** Add an IC-21a row: window and cursor `HandleInput` resolve actions through `Services.Keys`. Esc, Enter and numpad stay fixed. Assign it to 058, which touches every window for `InputFrame`, and add a PlayMode test with a rebound key.

### R-8 (high) Runtime items outside the owning task's scope
- **Problem:** §15.5 gives "Tab/Q·F4 우선" to 059, but the aim and focus default target is chosen in `UI/Cursor/CursorWindow.BeginAim`/`BeginFocus` (line 187 reads `LastHeroTargetId`). That file and its tests (`GP/Windows/`) are outside 059's scope. No interface passes a preferred target to the cursor.
- **Impact:** F-028 AC-21(d)/(e) cannot be done in 059.
- **Fix:** Add `G/Scripts/UI/Cursor/`, `G/Scripts/UI/Info/` (guide toast, see W-9) and `GP/Windows/` to 059's scope. This is safe because 059 runs alone. Add `CursorWindow.BeginAim(slot, int? preferredId)` or an equivalent fed from `AttackTarget.Id`.

### R-9 (high) Korean floating words on the board have no rendering path
- **Location:** IC-21b `FloatingTextLayer` (INTERFACE_CONTRACTS.md:3791).
- **Problem:** The layer is defined only as PixelFont glyphs in `BoardLayers.AboveFog`. PixelFont has digits, A-Z, `+`, `-` and `?`, and maps any other char to `?`. P-13 requires a closed list of Korean words (빗나감, 면역, 레벨 업!, 진화!, 영입!, 실패, 새 기술!, status names) in the P-52 Korean font, 7×Z px with a 1 px outline. `KoreanFont` can be null in CI.
- **Fix:**
  - Specify the word path, e.g. textures baked once per (word, colour, Z) from `KoreanFont`, with the outline stamped 8 ways, cached.
  - Specify the fallback when there is no font or no graphics device.
  - Expose a text model (`FloatingTextLayer.Items`: text, colour, size class, position, alpha) so P-13 AC-01..07 can be asserted without glyph pixels.

### R-10 (high) 071 N-1: U formula and frame
- **Location:** IC-21h `UiZoom.U` (INTERFACE_CONTRACTS.md:4088), AD-79 (ARCHITECTURE.md:471), §15.4 (ARCHITECTURE.md:659).
- **Problem:** The docs fix U = round(h/360) with AwayFromZero, minus 1 when W/U < 480, tie it to `CameraRig.ZoomFor`, and say 071 changes only `Frame`. Merged 071 P-50 (main line 1225) defines U = max(1, min(floor(W/480), floor(H/344))), computed separately from Z, with frame origin (floor((W−480)/2), floor((H−360)/2)) and top/bottom clipping. The two formulas disagree: 1600×900 gives 3 vs 2, 1920×1017 gives 3 vs 2, 1280×687 gives 2 vs 1.
- **Fix:** Update `U`, `Virtual`, `Frame`, AD-79 and §15.4 to P-50, and drop the coupling. The signatures already absorb this, so only the bodies, comments and AD text change.

### R-11 (medium) 058 depends on 059 Core types
- **Problem:** `FxSettings.ScreenFx` (IC-21b:3765, marked 058) uses `ScreenFxLevel` (IC-19d, 059). `InputMapper.Resolve` "058: Move(d, pickup: true)" (3940) uses `Command.Move(Dir, bool)` (IC-19a, 059). §14.5 removes all Core scope from 058.
- **Impact:** 058 cannot compile these contracts, and the F-027 ACs that assert `Move(동, 줍기)` cannot be tested in 058.
- **Fix:** Pick one option and say which in IC-21b/d and §14.5.
  - Option A: 058 emits `Move(d)` and has no ScreenFx, Shake or Flash scales. 059 adds them and switches the mapper to pickup, and the pickup-form assertions move to 059.
  - Option B: give 058 the minimal Core additions plus `G/Core/Commands/` and `GT/Commands/` in its scope.

### R-12 (medium) Input gating is incomplete
- **Problem:**
  1. `IStageClipHost` and `Banner` have no `BlocksInput` member and no fixed-key handler, so the region-story advance keys (F-029 4, AC-06) have no route. The `BannerSpec` "입력을 받는가(BlocksInput)" wording reads as the opposite meaning.
  2. Step 1 `RunPendingPress` runs before any fader or stage check. P-01 drops input while fader alpha ≥ 0.5 (AC-04).
  3. `ScreenFader.Transition` has no rule for a call while `Busy` (P-01 AC-06: the second request is dropped).
  4. `SubmitRaw` never checks `AutoPhase`, so a HUD button clicked during Travel or Rest gets buffered, which F-027 2 forbids.
- **Fix:**
  - Add `bool BlocksInput` and `bool HandleInput(InputFrame)` to IStageClipHost, and `BlocksInput` to Banner.
  - Add one `InputBlocked` predicate used by both `RunPendingPress` and `Process`.
  - State that `Transition` while Busy is ignored.
  - Make `SubmitRaw` apply 3a, then 3b, then execute or buffer.
  - Add a PlayMode case: click a HUD button during Travel → Interrupted, then 0 further commands.

### R-13 (medium) Skill keys and aim buttons during blocking playback
- **Location:** IC-21a (AD-64 row) and 3c.
- **Problem:** An aim-opening HUD skill button calls FinishAll, and the always-open idle cursor consumes keys 1-3 before the buffer (CursorWindow.cs:225-236). Both happen while `Player.Blocking`. F-027 2 and §1.5 limit FinishAll to the listed window inputs and buffer command inputs.
- **Fix:** Buffer skill keys and buttons, opening the aim at the input-ready point, and gate the cursor's skill-key interception on `Player.InputReady`. Alternatively, record an AD and align the design docs.

### R-14 (medium) Hold-to-walk stop rules
- **Location:** IC-21d `StopsHoldWalk`, step 5③.
- **Problem:** `StopsHoldWalk` has no direction, so it cannot judge "다음에 갈 칸에 보이는 야생". Step 3b does not say what happens to the walker during AutoPhase.
- **Fix:**
  - In 5③, if the next cell in the walker's direction holds a visible wild, call `Walker.Stop()` and submit nothing.
  - In 3b, call `Walker.Stop()` on any press during AutoPhase and start no combo.
  - Cover F-027 AC-08 and AC-23(b).

### R-15 (medium) Travel(cell, thenDescend) arriving inside Submit
- **Location:** IC-19c 2 (3543).
- **Problem:** The text attaches the arrival pickup and Descend only to the `Continue()` result. A Travel to adjacent stairs (F-028 rule 4) arrives inside `Submit`.
- **Fix:** Say "the result of the call (Submit or Continue) whose step stops with Arrived". Add an IC-19f test.

### R-16 (medium) Camera override for Tab and the danger tag
- **Problem:** F-028 "카메라" and P-57 (Exp k=6 to an off-screen target, back to the hero on the next Core command, AC-02) have no API. `CameraRig` has only SetTarget, Snap, Pan and EndPan. The owner is 067, whose scope excludes `Scripts/Gameplay/`, and 068 builds a similar return for drag-look.
- **Fix:**
  - Add a `CameraRig.LookAt(focus, k)` / `ReturnToHero` API owned by 059. InputRouter clears it on submit or when an auto step starts. 067 (danger tag) and 068 (pan) reuse it.
  - Name the owner in the P-57 row of §15.5.

### R-17 (medium) Screen flash overlay (P-12) is undefined
- **Problem:** No class, Order, trigger API, "keep the larger alpha" rule or alpha observable exists for the shared full-screen flash: the red hurt flash plus 7 coloured flashes. 062 (boss) and 064 (evolve, recruit, revive, teleport, map charm) must call it, and P-12 AC-01/AC-04 assert its alpha.
- **Fix:**
  - Add `ScreenFlash : IUiLayer` (060), with:
    - an Order between 600 and 890
    - `Flash(Color32, peak, fade)` × `FlashScale`
    - `Alpha` and `Color`
  - Add `AppServices.Flash` and a frame step.
  - Add the callers to the P-12, P-24, P-32 and P-33 rows.

### R-18 (medium) P-47 ambient particles vs 066 scope and the ParticlePool contract
- **Problem:** `ParticlePool` (Scripts/Fx, 060) has no source cell or fade-by-cell, no alpha pulse in `ParticleSpec` (whose shape is only a comment), and no spawned counter. P-47 AC-01 counts spawned particles. 066's scope excludes `Scripts/Fx/`.
- **Fix:** Pick one.
  - Option A: 060 fixes ParticleSpec fully (including an alpha pulse) and adds `Burst(…, Pos? sourceCell)`, `FadeCell(Pos, seconds)` and `AmbientSpawned`.
  - Option B: add `G/Scripts/Fx/ParticlePool.cs` to 066's scope. It does not overlap 065/067.

### R-19 (medium) `MusicCue` is not defined
- **Location:** IC-21f.
- **Problem:** The cue lists only Cut, Crossfade and FadeOutThen. P-26 mostly uses "페이드인 x초", and the same-frame last-request-wins rule (AC-07) is missing. The 071 additions are also missing: cancelling a scheduled request, and the default crossfade from the current f.
- **Fix:** Define `MusicCue` with factories FadeIn(s), FadeOut(s), Crossfade() and Cut(). Specify delayed requests (5층 +4.30 s) and their cancellation, and last-request-wins.

### R-20 (medium) Default idle animation (P-06)
- **Location:** IC-20a `FrameAt`, IC-21g `IdlePhase`.
- **Problem:** The default sequence 0..n−1 at 2 fps gives [0,1] over 1.0 s. P-06 requires [0,0,0,1] over 2.0 s (AC-02). The `IdlePhase` cycle length is undefined.
- **Fix:** State the 2-frame default and the cycle length, both in 058 BoardView and in 060 `FrameAt`.

### R-21 (medium) Fog texture resolution
- **Location:** ARCHITECTURE.md:657.
- **Problem:** The (W+1)×(H+1) corner grid contradicts P-42's 2×2 points per cell. With shared corners, the centre of a remembered cell is not 0.55 (P-42 AC-01, `FogAlphaAt`).
- **Fix:** Use a 2W×2H point texture with centres at 4 and 12 ap. Treat the border outside the map as unknown.

### R-22 (medium) HUD rewrite (067) breaks a test owned by 066
- **Problem:** `GP/Board/CameraRigTests` T028 asserts that HUD panels do not overlap `UiLayout.BoardSafeArea`, and `CameraRig.cs:76` uses `UiLayout`. 067's P-60 layout lets the log and party panels overlap the safe area, and 067 cannot edit `GP/Board/` or `Scripts/Gameplay/`. 066 runs in parallel with 067.
- **Fix:** Have 058, which already moves the camera to the P-07 safe area, decouple CameraRig from `UiLayout` and rewrite T028. Alternatively, assign the test to 067. Record the choice in §14.5.

### R-23 (medium) Music synthesis timing
- **Problem:** Tracks are now 60-120 s with per-sample vibrato, decay, lowpass and echo, but background music is still synthesised synchronously on first use (AD-12). That first use lands at boss phase changes and mid-floor playlist A→B switches, so a main-thread hitch is likely. IC-21l does not budget synthesis.
- **Fix:** Add `SoundBoard.Prewarm(ids)` with defined call points (boot, the fader-black part of the floor card) or incremental rendering. Add a structural budget item (no `RenderLoop` call outside a prewarm point) and let tests inject a short AudioLibrary.

## Warnings (should fix in the same round; not blocking alone)
- **W-1** `CameraRig.ZoomFor` is labelled "그대로" but specifies AwayFromZero. The current `Mathf.RoundToInt` rounds half to even (900 px: 2 vs 3). Keep the current rounding, or mark it as a change with a test (INTERFACE_CONTRACTS.md:4078).
- **W-2** SFX vs music gain (IC-21f `Requests`, §15.4): f and d apply to music only. SFX gain = recipe × cue volume × (SfxVolume/100)² (P-18 4). The ambiguity starts in §1.10 of the design, so this is low.
- **W-3** `SpriteBank.ArtFiles` (IC-17:3027) still lists four files. Add `OptionalArtFiles {fx, title}` to IC-20 (064) and to `MediaDataFiles`, with a test that a present `fx.json` is validated. Otherwise the 065 and 070 content never loads while tests stay green.
- **W-4** P-65 click/drag boundary: a drag of exactly 8×Z px is a click (≤), not "미만" (`InputFrame.ClickCell`).
- **W-5** DS-21: "언제나 모두 쓴다" vs "`keys`는 null이 아닐 때만". State the exception and give one example for each case.
- **W-6** Small mismatches:
  1. `ScreenFader.Tick` says "6단계"; it is step 2.
  2. The Fx/Systems "순환 방지" wording.
  3. `MusicPlan` "8곡" vs the 7-track + 2-playlist set, and whether bgm_boss's length check is part of it.
  4. The decay formula is written differently in IC-20c and DS-34.
  5. The stale AD-69 last sentence and the misplaced "(622.4 s)".
- **W-7** CPU assertion for P-51 AC-03 on the fallback: add `UiChrome.Piece(id)`, returning the texture actually drawn (art or fallback). P-23 AC-06 and P-60 AC-03 can be asserted from `ComposeRegion` plus item-model rects (testability-19 partly refuted).
- **W-8** Art production for the large grids (title layers up to 480×360, 192×108 illustrations): state the intended layer height (prefer 60-90, tiled vertically). Either allow a committed deterministic generator under a scoped path in 069/070 or a compact row encoding. Low, because content can still be authored.
- **W-9** `guides.json` placeholders (059) are shown raw until 067. Include the guide-toast `KeyMap.Format` in 059 (covered by the R-8 scope change) and add a "no `{키:` shown" assertion.
- **W-10** MusicDirector AudioSource handoff for playlists: state the loop flag, how the next clip starts or seeks on a logical track change, and the resync tolerance as an explicit exception to CODING_CONVENTION §3.

## Checklist
1. Spec/AC: not met. AC-1 fails (R-6, R-9, R-16, R-17 lack an owner or interface). AC-2 fails (R-1..R-5, R-10 contradict approved rules).
2. Conventions: OK. Core is engine-free and the Media additions are pure.
3. Boundaries: R-8, R-11, R-18 and R-22 put work outside the owning task's scope or before the types it needs exist.
4. Invalid states: R-4, R-12, R-14.
5. Performance: R-23.
6. Duplication: R-16 (three tasks could build separate camera overrides).
7. Breakage: R-22 (T028), R-7 (rebound keys).
8. Tests: the ACs named in each fix must be listed under their owning task.
9. Doc task without guessing: fails for the items above.
