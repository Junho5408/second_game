# Review: SPIRITDEPTHS-057 (contract sync 12: presentation layer architecture)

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
