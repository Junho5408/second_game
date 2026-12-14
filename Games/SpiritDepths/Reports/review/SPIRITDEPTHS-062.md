# Review: SPIRITDEPTHS-062 (WP3 presentation: floor cards, arrival pan, banners, boss moments, defeat/victory stages, music director)

**Result: CHANGES_REQUESTED**

- Base: 0e98103 · Commits reviewed: b181b87 (063 fallout), 71d8264 (WP3 runtime), 74ca725 (WP3 tests), 3b99983 (status), bf4c4e5 (gap pass)
- 71 files, +5462 / -260 (Scripts/, Tests/PlayMode/, ArtDataTests.cs)

## Verification
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-062` | OK |
| `verify_core.sh SpiritDepths` | PASS (3504/3504) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Scratch copy (`git archive HEAD`), overlaid with 063 `creatures.json` (99d3b1f) plus 061 `music.json`/`sfx.json`/`AudioDataTests.cs` (7b76bcf), then `verify_core.sh` | PASS (3514/3514). ArtDataTests DS31 accepts 063's clip sprites. With only 061's data overlaid and not its AudioDataTests, 7 DS32 tests fail; 061 owns and updates those tests, so this is not a 062 defect |
| PlayMode / Unity | Not available here. Only the developer's stand-in harness ran (493 pass, not committed). Unity CI is still required |

AD-84 hot path: full-track synthesis happens only in `SoundBoard.Prewarm`, which runs from `GameApp.Boot` and `TransitionDirector.DoBlack` (the card's black frame, including continue). `Clip()` outside Prewarm counts `LateRenders`. I found no main-thread full-track synthesis on step, clip or UI paths. However, the stall leaks into presentation time (R-6).

Pre-review findings: I re-checked every one in the code and spec, and every one is confirmed. Duplicates are merged below, with the source IDs in brackets. Two severities changed: contract-05 is raised to medium, because AD-78 forbids deferring pixel ACs; contract-06 is raised to medium, in agreement with tests-unity-05. I added one item of my own (part of R-2/R-4: IC-21 line 4122 / §1.5 clear rules).

## Required fixes (CHANGES_REQUESTED)

### R-1 [high] P-22 AC-08 (b) has no test  [contract-01, tests-unity-01]
- Location: `Tests/PlayMode/Screens/BossMomentTests.cs:194-214`. The only AC-08 test covers case (a), the wake.
- Problem: no test covers the skipped moundmother defeat. That case is: I at hero attack clip 0.05 → on that frame the bag opens and no defeat banner shows; f 0.50 at 1.50; no track at 3.00; `bgm_moss_a` at 4.30 with the bag still open. Because of this, IC-21f "창 열기는 예약을 취소하지 않음" and AD-85 (the FinishAll frame is time 0) are untested. A change that routed the window path through `CancelScheduled` would pass every test. This violates task AC-1 ("every WP3 P-xx AC with a test").
- Fix: add `P22_AC08b`. Set up `Room(5,"moundmother",1,Hunting,2)` with no learn choice, then Press(Up), Run(0.05), Press(I). Assert: Blocking false, bag open, Banner neither Showing nor Queued, `Music.Scheduled` not null. Then assert FadeGain 0.50±0.02 at +1.50, `CurrentTrack` null at +3.00, not moss_a at +4.29, and `TracksOf("bgm_moss")[0]` at +4.30 with the bag still open. End with `AssertRulesUnchanged`.

### R-2 [medium] The region music schedule leaks into the defeat and result screens  [correctness-01, plus IC line 4122]
- Location: `Gameplay/BossMoments.cs:64` (schedules whenever the step does not end in victory); `UI/Screens/TransitionDirector.cs` StartDefeat/StartVictory (no `CancelScheduled`); `UI/Screens/ScreenFlow.cs:170` `ShowStageScreen` (no `CancelScheduled` and no `Banner.Clear`).
- Problem: if the floor-5 boss is defeated and the run is then lost within 4.30 s (in the same step or a later one), `bgm_moss_a` fades in under the curtain or over the result screen, and `bgm_title` cuts it off. P-23 says there is no music from 1.80 to 3.30. P-24/P-26 cancel the schedule on "화면 전환", and IC-21 line 4122 has ScreenFlow screen changes call `Banner.Clear()` + `Music.CancelScheduled()`. `ShowStageScreen` also contradicts ScreenFlow's own class doc ("Every change cancels the scheduled music request").
- Fix: call `Music.CancelScheduled()` in StartDefeat/StartVictory and in `ShowStageScreen`. `ShowStageScreen` should also clear the overlay banner/notifies, but not FinishAll, because the stage clip is still running. In BossMoments, schedule only when the step contains no `RunEndedEvent`. Add a PlayMode test: the boss is defeated and then the hero is defeated (same step, and about 2 s later). `bgm_moss_a` must never appear in `Music.StartedTracks` before `bgm_title`.

### R-3 [medium] A boss banner appears over the result screen  [correctness-02]
- Location: `Gameplay/BossBanners.cs:66` (`For` suppresses the banner only for victory) and `BossMoments.OnStepFinished`.
- Problem: in a run-ending defeat step that also has a phase change, a wake or a boss defeat, StepFinished fires when the P-23 stage is Done (4.14 s). `QueueBoss` then shows "기세가 바뀌었어요!" or the defeat banner over the result card for 2-3 s. Banner has Order 600, above the result screen, and has no screen gate. This is easy to reach: the hero takes the boss to phase 2 and is knocked out in the same step.
- Fix: in `For`, return null for any step that contains a `RunEndedEvent`. Add a PlayMode test: a phase 2 (or boss defeat) and a hero defeat in one step → no Banner Showing and Kind null through the result screen.

### R-4 [medium] The small-notify queue (P-22 AC-03) is untested, and notifies are not cleared on a floor change  [contract-02, correctness-03, tests-unity-03]
- Location: `Fx/Banner.cs:97-102, 149-154`. No test calls `Notify`. `TransitionDirector.DoBlack` does not call `Banner.Clear`.
- Problem: 062 owns the queue, the 0.20/1.50/0.30 timing, the 62% centre line and the EndNow-keeps-notifies rule (ARCH §15 P-22 → 062), but none of it runs in any test. The recruit/evolve callers are 064's, but the mechanism must be tested here, and no deferral is recorded. IC-21 line 3893 / §1.5 say small notifies are cleared on a floor change, but they are cleared only by `InputRouter.OnScreenChange`.
- Fix: add a Banner-level PlayMode test. Call Notify(ally) and Notify(evolve) on one frame. Assert that the ally line alone shows through 1.99 s, evolve shows from 2.00 s, alpha is OutQuad(0.5) at 0.10, `EndNow` keeps the notify, `NotifyName` sits at 62% height, and a screen change and a floor-card black frame clear both. Call `Banner.Clear` (notifies) on DoBlack. Record the end-to-end AC-03 trigger as 064's.

### R-5 [medium] The Esc half of P-22 AC-07 is untested  [contract-03, tests-unity-02]
- Location: `BossMomentTests.cs:175-191`. Esc is pressed only after I has already opened the bag, so it just closes the bag.
- Fix: add a case where Esc is the first key at banner 0.50 → Banner not Showing and `Lines.Count == 0` on that frame, `WindowId.EscMenu` open, the bar still present, `CurrentTrack == BossMusicId`. Correct the doc comment.

### R-6 [medium] The Prewarm stall carries into card time and skips the P-20 card-in  [contract-06, tests-unity-05]
- Location: `UI/Screens/TransitionDirector.cs:371` (`_t += dt`), `DoBlack`→`Prewarm` (467-473), and `Systems/GameApp.cs:378` (`Time.deltaTime` is passed through without a clamp).
- Problem: after a black-frame Prewarm that synthesizes 0.3-0.8 s of music, the next frame gets up to 0.333 s of dt. `_t` jumps from 0.30 past 0.50, so `CardAlpha` goes straight to 1 and the 0.20 s OutQuad card-in never shows. This happens on the first new-run card of every launch and on the 4→5, 5→6 and 9→10 cards. The same happens at Boot, where it cuts into the 1.0 s title fade-in. The AD-84 premise ("검은 화면 동안의 멈칫은 보이지 않음") does not hold.
- Fix: when Prewarm did any work, set a flag. GameApp.Update (or ProcessFrame) then clamps the next frame's dt, for example to `min(dt, 1/30)`. Add a test: with synthesis on, after the black frame a `ProcessFrame(None, 0.33f)` still leaves CardAlpha < 1.

### R-7 [medium] P-28 boss-bar body not implemented and not declared  [contract-07]
- Location: `UI/Info/BossBarLayer.cs:139-149`. It is still the old `AddMeter` with "<name>  HP n/m".
- Problem: P-28 requires a 16×16 up portrait that switches to the phase-2 picture at phase 2 (and immediately when the phase clip is skipped, IC-21c), the name above the bar, n/m on the right, and a 160×6 up bar. ARCH §15 assigns P-28 to BossBarLayer in 062. The task notes and DECISIONS record no deferral.
- Fix: implement the portrait item (`Creature` key, or `CreaturePhase2` once BossPhase ≥ 2) and the layout, with a test that a skipped boss_phase clip gives the phase-2 portrait key. If the visual layout is deliberately left to 067 (P-51/P-52/P-60), record that in the task notes for the Orchestrator's DECISIONS entry. The portrait swap is still required now.

### R-8 [medium] The IC-21l ⑥ structure-budget test is narrower than the contract  [contract-04]
- Location: `FloorCardTests.cs:333-348` `AD84_...`. It covers boot, the new-run card and the A→B playlist step only. Its doc comment claims "a descend card", but the test never takes one.
- Fix: extend it with a 1→2 descend card (Settle), then SaveNow → ShowTitle → btn-continue → Settle, asserting `LateRenders == 0` after each step. Recommended: also a 4→5 card and the wake (bgm_boss), and a 9→10 card (finale and victory).

### R-9 [medium] The P-23 AC-06 pixel AC is deferred, against AD-78  [contract-05, tests-unity-04]
- Location: `Wp3GapTests.cs:356-398`. The test counts the UI items over (20,340) and labels the board pixel an "open item".
- Problem: AD-78 / CODING_CONVENTION §4 say pixel ACs are asserted by CPU compositing (ComposeRegion) and never deferred. With the current test, a board hidden at defeat (`_terrain.enabled=false`) would pass.
- Fix: map the GUI point to the board ap, then compose `rig.S.Board.ComposeRegion`. Assert board×(1−a) + #070A12×a with a = 0.60, ±2/255 per channel. Keep the existing single-cover and no-HUD asserts.

## Warnings (fix in the same round if cheap; otherwise record them)
- W-1 [low] Missing fingerprint check (CODING_CONVENTION §4, 060 lesson) [contract-08, correctness-04, tests-unity-07]: StageTests P23_AC03_AC05, P25_AC03, P25_AC04, P25_AC06; FloorCardTests P20_AC04 (also P20_AC03 / P21_AC02); BossMomentTests P24_AC06_SaveToTitle; Wp3GapTests P24_AC04. Add `rig.AssertRulesUnchanged()` at the end, or before the click or key that leaves the run.
- W-2 [low] `Fx/Banner.cs:218`: the P-22 big line uses only `TitleTop`, and nothing reads `TitleBottom` (no gradient). The class doc defers this to 067, but no task note does. Record it, or draw a two-band approximation [contract-09].
- W-3 [low] `Fx/Banner.cs:289`: `SpiritDepths.Runtime.UI.UiStyles.Centered` is an Fx → UI reference, which ARCH §15.2 forbids. Move the constant to Systems [tests-unity-08].
- W-4 [low] `Systems/AppServices.cs:103`: `Ui?.Register(Banner)` uses `?.` on a MonoBehaviour (CODING_CONVENTION §3, 060 lesson). Use `if (Ui != null)` [tests-unity-09].
- W-5 [low] `VictoryScreen.cs:145-149` + `ColorSprites.Circle`: a new Texture2D for each ring radius, about 85 textures (≈9 MB with the CPU copy) during the first 2 s of the victory scene. This breaks the IC-21l ③ / §3 texture budget and contradicts the ColorSprites doc. Use one ring texture scaled through the Rect, plus a TextureCount assert [tests-unity-06].
- W-6 [low] `MusicTests.cs:209`: the sfx loop `continue`s when Resolve is null, and the 'planned' gate softens the test. LogAssert does not catch warnings. Once 061 is merged, make it strict (non-null for every SfxCatalogue id, and fail on SoundBoard LogWarning) [contract-13, tests-unity-12].
- W-7 [low] `BossMomentTests.cs:162-167` P22_AC01 checks only the static `TitleAlpha`/`SmallAlpha`. Assert the live `Banner.Lines[i].Alpha` at 0.15/0.25/0.30/2.80/3.30 instead [tests-unity-10].
- W-8 [low] `FloorCardTests.cs:177-182` P20_AC05 continues from a floor-1 save. The spec AC is a floor-3 save giving "3층으로 돌아가는 중" [tests-unity-11].

## Contract sync needed (Orchestrator → architect, IC-21 sync)
- `AppOptions.ForTests` now sets `MusicSynthesis = false` (not in IC-18 ForTests). PlayMode tests in 064/067/068 must opt in to Prewarm/LateRenders. Document this in CODING_CONVENTION §4 [contract-14 a].
- New `ScreenFader.Transition(out, atBlack, in, hold, atFadeIn)` overload [b]. `CameraRig.ArrivalPan/ArrivalLeft`; `BoardView.SetBossPhase/ShownPhase/ShownPictureKey` [c]. New `ScreenId.Victory` value, which the 067/068 ScreenFlow/ScreenPoses switches must handle [d].
- `SoundBoard.DuckGain` (const 0.40) and `MusicDirector.DuckGain` (live d) share a name → rename the former to `DescendDuckGain/DescendDuckSeconds` [e].
- The P-23 defeat banner is drawn by ResultScreen, not by `Banner` (Kind "defeat"). `BossBanners.DefeatedKind` is unused, and `Banner.BlocksInput` is false during the defeat, although input is still blocked through the stage host. Update the IC-21b wording [contract-10].
- The stage clock (`TransitionDirector.Advance`) runs on raw dt, and `IStageClipHost.Tick` is a no-op, so `FxSettings.TimeScale` is not applied. This is test-only, and Fader/Flash/Banner follow the same existing pattern. Update the IC-21 header/IC-21c [contract-12].
- Harmless public additions, listed only: `Banner.Queued/Visible`/constants, `BannerSpec.Total/Notify`, `MusicDirector.OutgoingTrack/OutgoingGain/PendingTrack/StartedTracks/TracksOf`, `ClipPlanner.IsBossWake/IsStage`, EventPlayer boss constants, TransitionDirector state getters, `SoundBoard.CachedClip/MusicSourceTracks`, `ShotPose.KeepsStage`.

## Checklist summary
1. Spec/AC: most WP3 items are implemented and tested. R-1 (high) and R-4/R-5/R-8/R-9 are AC test gaps. R-7 is unimplemented spec body.
2. Conventions: Core is untouched. W-3 (Fx → UI) and W-4 (`?.` on a Unity Object) are violations; there are no UnityEngine name clashes.
3. Boundaries: scope is OK. The contract additions are listed above.
4. Invalid states: R-2 and R-3 are run-ending edge cases.
5. Performance: R-6 (dt carry-over) and W-5 (ring textures). AD-84 synthesis placement is OK.
6. Duplication: the DuckGain name clash (contract sync).
7. Regressions: the 063 fallout ACs are met, and Core passes with 061 and 063 data (3514/3514).
8. Tests: see R-1, R-4, R-5, R-8, R-9 and W-1, W-6, W-7, W-8.
