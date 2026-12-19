# Review: SPIRITDEPTHS-094 (follow-up tests for 089 W-1..W-3)

**Result: APPROVED_WITH_WARNINGS**

Base commit: e7d09987. Commits reviewed: b3df6a8 (tests), d2a2213 (task to REVIEW).

## Scope / verification
- `check_scope.py SpiritDepths SPIRITDEPTHS-094` -> OK. Changed: `Tests/PlayMode/Board/BoardFrameAllocTests.cs` (+251) and the task JSON (status/result/notes only). No production code changed, no new files, so no new `.meta`.
- `verify_core.sh SpiritDepths` -> PASS (3618/3618).
- `check_meta.py Games/SpiritDepths/Unity` -> OK.
- Independent checker: the fake-engine harness ran BoardFrameAlloc 19/19. Mutants clipkeyig, phelem, zfade, zage and zfresh are killed. zfadeage and zfadefresh survive, and they are equivalent: `SetResting(false)` is the only place that sets FadeFrom >= 0, and the same code resets FadeAge and FadeFresh. Both are read only while FadeFrom >= 0.
- Unity was not run. unity-compile and unity-playmode are still open for CI. All the APIs the tests use (SetBossPhase, HoldCreatureClip, CurrentClip, ShownPictureKey, SpriteKeys.CreaturePhase2/CreatureClip/EmoZ, BoardView.MaxZ/ZLife/ZEvery/RestFadeSeconds, SetResting, SetAiSleep, IsCreatureShown, FxRig.First, BossPhaseChangedEvent.BossId/ElementId) exist and are public.

## Acceptance criteria
1. W-1: met. `A094_TheClipPictureFollowsTheBossPhase(held|played)`. The test asserts its premises (same frame count and fps, frames that differ between the phases, a non-zero frame, the clip still playing). After the phase change it checks `AreSame bank.Get("creature_bellcrab_p2_attack", frame)`. The clipkeyig mutant kills both cases.
2. W-2: met. `A094_TheBossPlaceholderFollowsThePhaseElement` plays a real fight through BossPhaseListener (electric -> fire), Settles, then Ticks, and checks `AreSame Placeholder(32, fire, 'B', null)`. The phelem mutant is killed. The commit message corrects the "unreachable" note in the 089 table.
3. W-3: met. `A094_AZIconFadedByTheRestIsReusedLikeANewOne` checks that the reused object is one of the faded objects, that it starts at alpha 1 with the emo_z sprite, and that it has the life alpha for a full ZLife. A089 now also asserts the z sprite.
4. Conventions: met. Ui.ScreenSize is set to 1280x720 through `Start`. Only W-03 asserts are used. Every test ends with `AssertRulesUnchanged`. The mutation table is in the commit message, and every row in it was actually run.

## Determinism
The tests are synchronous `[Test]` methods, and time advances only through explicit `Tick(Dt)`, `Press` and `Settle`. The z pool holds only the hero's two faded objects, so the reuse check does not depend on pool order.

## Findings (non-blocking)
- W1. `BoardFrameAllocTests.cs`, docstring of `A094_AZIconFadedByTheRestIsReusedLikeANewOne`: it says "FadeFrom, FadeAge and FadeFresh are reset", but the test can only observe the FadeFrom reset. The other two are equivalent survivors, as the commit message explains. Impact: the docstring claims a little more than the test checks. Fix (optional, next time the file is touched): change the wording to "no fade left over (FadeFrom reset; FadeAge/FadeFresh are only read with FadeFrom >= 0)".
- W2. A reused z that keeps its old sprite (`if (r.sprite == null) r.sprite = zs`) is not detected. This is effectively equivalent today, because a board gives a z only one picture (emo_z or the glyph). Impact: none for now. Fix: none required.

## Next status
The task has unity-compile and unity-playmode items but no qa item, so it goes to AWAITING_UNITY.
