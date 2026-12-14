# Review: SPIRITDEPTHS-062 (WP3 presentation: floor cards, arrival pan, banners, boss moments, defeat/victory stages, music director)

**Result: APPROVED_WITH_WARNINGS** (round 2, re-review after fix round 1)

- Base: 0e98103 · Round 2 reviewed: 4eeeade (fix round 1), 6755d7d (status)
- Fix round: 23 files, +901 / -78 (Scripts/, Tests/PlayMode/, new `Wp3FixTests.cs` + .meta)

## History
- Round 1 (ebfc408): CHANGES_REQUESTED. R-1 (high) P-22 AC-08(b) had no test. R-2 to R-9 (medium): schedule leak into defeat/result, boss banner over result, notify queue untested and not cleared on floor change, Esc half of AC-07 untested, Prewarm dt carry-over, P-28 body missing, IC-21l ⑥ test narrow, P-23 AC-06 pixel deferred. W-1 to W-8 (low).
- Round 2 (this report): all required items resolved; see the table. Checker findings: none were supplied (empty list).

## Verification
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-062` | OK |
| `verify_core.sh SpiritDepths` | PASS (3504/3504) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| PlayMode / Unity | Not available here. The developer reports a stand-in harness that is not committed. Unity CI (compile/editmode/playmode/build) is still required |

## Round-1 required items
| Item | Status | Evidence |
|---|---|---|
| R-1 P-22 AC-08(b) test | Resolved | `BossMomentTests.P22_AC08b_ASkippedDefeatKeepsTheSchedule`: I at 0.05, bag open, no banner shown/queued, schedule set; f 0.50 at 1.50, no track at 3.00, not at 4.29, moss at 4.30 with the bag open; `AssertRulesUnchanged` |
| R-2 schedule leak | Resolved | `BossMoments.EndsRun` (any `RunEndedEvent`); `CancelScheduled` in StartDefeat/StartVictory and `ScreenFlow.ShowStageScreen` (+ `Banner.Clear`, no FinishAll). Tests: `Wp3FixTests.R2_R3_BossDefeatAndHeroDefeatInOneStep`, `R2_HeroDefeatTwoSecondsAfterTheBossDefeat`, `R2_TheResultScreenChangeCancelsAndClears` |
| R-3 boss banner over result | Resolved | `BossBanners.For` returns null for any run-ending step; `R3_PhaseTwoAndHeroDefeatInOneStepShowNoBanner` (800 frames, no Showing/Queued) |
| R-4 notify queue + floor-change clear | Resolved | `P22_AC03_TheSmallNotifyQueue` (one at a time, 0.75 at 0.10, 62 % centre, EndNow keeps, 1.99/2.00 handover, screen change clears); `TransitionDirector.DoBlack` calls `Banner.Clear`, tested by `P22_TheCardBlackFrameClearsNotifies`. The end-to-end recruit/evolve trigger is recorded as 064's (task notes) |
| R-5 Esc half of AC-07 | Resolved | `P22_AC07_EscEndsTheBossBannerAndOpensTheMenu` (no lines on the frame, EscMenu open, bar stays, bgm_boss, no command); the I-half doc comment is corrected |
| R-6 Prewarm stall dt | Resolved | `SoundBoard.PrewarmStalled/TakePrewarmStall`; `GameApp.ProcessFrame` clamps the next frame to `StallFrameSeconds` (1/30). This also covers Boot. `R6_APrewarmStallDoesNotSkipTheCardIn` (0.33 s frame → CardAlpha in (0,1); the next frame is not clamped) |
| R-7 P-28 body | Resolved | `BossBarLayer.Build`: 16×16 up portrait (`PortraitKey`, phase-2 picture following `BoardView.ShownPhase`), name at left, "n/m" at right (`UiStyles.SmallRight`), 160×6 up bar. Tests: `P28_TheBossBarBody`, `P28_ASkippedPhaseClipSwapsThePortraitAtOnce`, `P28_ThePortraitSwapsWithTheBoardPicture`. The P-51 frame and P-52 pixel digits stay with 067 (their owner) |
| R-8 IC-21l ⑥ breadth | Resolved | `AD84_...` covers boot, new run, A→B, 1→2, save→title→continue, 4→5 + bgm_boss, 9→10 + finale + victory, with `LateRenders == 0` after each |
| R-9 P-23 AC-06 pixel | Resolved | `P23_AC06_TheBoardShowsThroughTheCurtain`: the board pixel from `ComposeRegion` (which skips disabled renderers, so a hidden board fails the alpha-255 assert), with the UI blended in draw order, ±2/255 per channel |
| W-1 fingerprints | Resolved | Added to every listed test; `Wp3Rig.AssertNewRunUnchanged` for title-started runs; continue tests compare to the saved session |
| W-2 gradient | Resolved | Two-band title (`TitleBottomName` with `UiItem.Clip`; UiRoot draws it inside `GUI.BeginGroup`); tested in P22_AC01 |
| W-3 Fx→UI | Resolved | `UiItem.CenteredLabelStyle` in Systems; `UiStyles.Centered` aliases it; Fx has no UI reference |
| W-4 `?.` on UiRoot | Resolved | `if (Ui != null)` |
| W-5 ring textures | Resolved | 8 pre-made radii (36..120 step 12), scaled by Rect; `P25_TheVictoryRingsMakeNoTexturesPerFrame` |
| W-6 strict sfx | Resolved | Strict once sfx.json has catalogue ids; a `logMessageReceived` hook catches SoundBoard warnings |
| W-7 live alpha | Resolved | `Banner.Lines[i].Alpha` and the drawn items at 0.15/0.25/0.30/2.80/3.05/3.30 |
| W-8 floor-3 continue | Resolved | "3층으로 돌아가는 중" with a floor-3 save, plus a fingerprint check |
| contract-12 / contract-14 e | Resolved in code | Stage clock is dt × TimeScale (`TheStageClockFollowsTheTimeScale`); `SoundBoard.DescendDuckGain/DescendDuckSeconds` |

## Warnings (non-blocking)
- W-9 [low] `UI/Screens/TransitionDirector.cs` StartDefeat; `Wp3FixTests.R2_HeroDefeatTwoSecondsAfterTheBossDefeat` (`noBanner: false`).
  - Problem: if a boss defeat banner from an earlier step is still running when the P-23 stage starts, it keeps drawing until `ShowStageScreen` at 2.70. Banner is Order 600, so it draws above the curtain, not "under the curtain" as the test comment says. It can overlap the P-23 big line ("작은 빛이 잠들었어요", from 0.60) for about 1.5 s. The spec does not define this case.
  - Impact: a rare visual overlap of two big centred lines.
  - Fix: call `Banner.EndNow()` (boss banners only) in StartDefeat and tighten the test, or have the game-designer state the rule in P-22/P-23. Fix the test comment either way.
- W-10 [low] `Systems/GameApp.cs:115-117`.
  - Problem: the stage/card clock is now scaled by `FxSettings.TimeScale`, but `Fader.Tick` still uses raw dt.
  - Impact: under TimeScale ≠ 1, the card's black frame and the fader curve desync. TimeScale is test-only, so this does not affect gameplay.
  - Fix: record it in the IC-21 header (see contract sync below), or scale the fader during a card if a test ever needs it.
- Open: every PlayMode behaviour above is verified only by reading the code and by the developer's uncommitted harness. Unity CI must settle compile, EditMode, PlayMode and build.

## Contract sync needed (Orchestrator → architect, IC-21 sync)
Carried over from round 1, updated with this round:
- `AppOptions.ForTests` sets `MusicSynthesis = false`, which is not in IC-18 ForTests. PlayMode tests in 064/067/068 must opt in to Prewarm/LateRenders. Document this in CODING_CONVENTION §4 [contract-14 a].
- New `ScreenFader.Transition(out, atBlack, in, hold, atFadeIn)` overload [b].
- `CameraRig.ArrivalPan/ArrivalLeft`; `BoardView.SetBossPhase/ShownPhase/ShownPictureKey` [c].
- New `ScreenId.Victory`, which the 067/068 ScreenFlow/ScreenPoses switches must handle [d].
- `SoundBoard.DuckGain/DuckSeconds` are now `DescendDuckGain/DescendDuckSeconds` (code done). Update the IC-21f text [e].
- The P-23 defeat banner is drawn by ResultScreen, not `Banner`. `BossBanners.DefeatedKind` is unused. `BossBanners.For` now returns null for any run-ending step (R-3), and a run-ending step schedules no region music (R-2). Update the IC-21b/IC-21i wording [contract-10].
- The stage clock (`TransitionDirector.Advance`) now runs on dt × `FxSettings.TimeScale`, while Fader/Flash/Banner keep raw dt (W-10). Update the IC-21 header/IC-21c [contract-12].
- New public members:
  - `UiItem.Clip` (Label-only clipping) and `UiItem.CenteredLabelStyle`; `UiStyles.SmallRight` (50).
  - `SoundBoard.PrewarmStalled/TakePrewarmStall`; `GameApp.StallFrameSeconds` (the dt clamp after a Prewarm stall, AD-84).
  - `BossBarLayer.PortraitName/NameLabel/HpLabel/PortraitKey` and the size constants; `Banner.TitleBottomName`; `VictoryScreen.RingTextureStep/RingTextureRadius`.
- Harmless public additions, listed only: `Banner.Queued/Visible`/constants, `BannerSpec.Total/Notify`, `MusicDirector.OutgoingTrack/OutgoingGain/PendingTrack/StartedTracks/TracksOf`, `ClipPlanner.IsBossWake/IsStage`, EventPlayer boss constants, TransitionDirector state getters, `SoundBoard.CachedClip/MusicSourceTracks`, `ShotPose.KeepsStage`.

## Checklist summary
1. Spec/AC: all round-1 AC gaps are closed with tests. The P-22 AC-03 end-to-end trigger is 064's (recorded).
2. Conventions: Core is untouched; the Fx→UI reference and the `?.` on a Unity Object are both removed.
3. Boundaries: scope OK, meta OK. Contract additions are listed above.
4. Invalid states: run-ending edge cases (R-2/R-3) are handled. W-9 is a remaining minor overlap.
5. Performance: the stall clamp and the pre-made ring textures are in place; AD-84 synthesis placement is unchanged.
6. Duplication: the DuckGain name clash is resolved.
7. Regressions: InfoTests is adjusted for the "n/m" text. Core passes 3504/3504. Unity CI is still pending.
8. Tests: sufficient for the changed behaviour, pending CI execution.
