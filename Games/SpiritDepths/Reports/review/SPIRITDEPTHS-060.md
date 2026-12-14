# Review SPIRITDEPTHS-060: WP2 impact feel

- Reviewer: code-reviewer
- Base: b02ae7b, reviewed head 82e207f (commits 862a52f, c5760d9, 82e207f)
- **RESULT: CHANGES_REQUESTED**

## Verification run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-060` | OK |
| `verify_core.sh SpiritDepths` | PASS (3503 passed, 0 failed) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff --name-only b02ae7b` | Core changes only in `Core/Media` and `Tests/EditMode/Core/Media`; Bot/Sim untouched (determinism kept) |
| DS-32/DS-34 limits | `AudioLibrary.MaxSoundSeconds = 3.5`, `MaxLoopSeconds = 120.0`, matching DATA_STRUCTURE sync 12 (1.5→3.5, 32→120). The renamed or rewritten old-rule tests are correct. |

A multi-lens pre-review ran before this one. I re-checked each of its findings against the code and the specs. All are kept, and the grading is mine.

## Findings

### H-1 (high): PlayMode test assembly does not compile in Unity (CS0104 `CursorMode`)
- Location: `Unity/Assets/Game/Tests/PlayMode/Board/HpBarFaintTests.cs:13,15,106`
- Problem: the file has both `using SpiritDepths.Runtime.UI;` and `using UnityEngine;` and uses a bare `CursorMode.Aim` at line 106. `UnityEngine.CursorMode` exists, so the name is ambiguous (CS0104). CODING_CONVENTION §3/§4 requires the alias here (review 017 W4-2). InfoTests, HudTests, InputRuleRuntimeTests and Qa059InputRuleRuntimeTests all have it.
- Impact: the whole PlayMode assembly fails to compile, so unity-compile and unity-playmode fail. The developer's stand-in harness has no `UnityEngine.CursorMode` stub and could not catch this.
- Fix: add `using CursorMode = SpiritDepths.Runtime.UI.CursorMode;` after `using UnityEngine;`. Also add a `UnityEngine.CursorMode` stub to the local harness.

### H-2 (high): P-17 run clips can never animate (FrameAt idle defaults, clock reset per step)
- Location: `Scripts/Gameplay/BoardView.Effects.cs:273-276` (run branch uses `clip.FrameAt`); `:79-83` (`DefaultClipFps("run")` is never reached); `EventPlayer.cs:280,383` (run restarted and ClipTime reset to 0..0.10 s on every move clip); also P-02 AC-07 continuous run.
- Problem:
  - `PixelSprite.FrameAt` applies the idle defaults. A missing fps becomes 2 fps, and a 2-frame clip without `seq` uses steps [0,0,0,1].
  - `PlayCreatureClip` resets `ClipTime = 0` on each move clip, which lasts only 0.10 s.
  - Results:
    - A 2-frame run at 12 fps first reaches frame 1 at 0.25 s, so it always shows frame 0.
    - The same holds for a boss run (2 frames at 8 fps).
    - A 4-frame run with no fps plays at 2 fps and also stays on frame 0.
    - At 10-16 fps only frames 0-1 are ever reached.
  - The spec breaches:
    - P-17 says run has 2~4 frames at 10~16 fps, loops during the move clip, and ties to P-02 continuous walking.
    - P-02 line 260 / AC-07 says the run does not restart when the next move clip starts within 0.05 s.
    - `MediaValidator` (~l.255) promises "fps may be absent, the Runtime then uses the table value", and it accepts exactly this data.
- Impact: 060 owns run playback (ARCHITECTURE P-17 row). The 063 content task will add run pictures that pass validation and then look frozen. No test covers run frames: CreatureClipTests checks only the run fallback.
- Fix:
  - For run, use `fps = clip.Fps > 0 ? clip.Fps : DefaultClipFps("run", boss)` and `steps = clip.Sequence ?? 0..n-1`, never the idle default, with `frame = steps[floor(t*fps) mod steps.Count]`.
  - Keep a per-actor run clock that carries across move clips starting within 0.05 s of the previous end.
  - Add PlayMode tests:
    - (a) An injected 2-frame/12 fps run and a 4-frame run with no fps both show frame 1 while walking.
    - (b) P-02 AC-07: during a 3-step hold-walk, the run frame index at the start frames of steps 2 and 3 is not 0.

### M-1 (medium): a self/summon clip takes in unrelated time-phase events, which then never show
- Location: `Scripts/Gameplay/ClipPlanner.cs:203-217` (`TakesAll`, l.359), `EventPlayer.cs` (~l.311 `when !combat`, ~l.418 impact only when `ImpactAt >= 0`).
- Problem: `TakesAll` absorbs every later HpChanged, Status or CreatureSpawned event in the step for any creature. Some time-phase events have no non-silent separator in front of them:
  - LightPhase `HpCause.Light` damage (after the silent LightChanged event);
  - RegenPhase `NaturalRegen`;
  - non-ticking status expiry (`StatusRemoved`);
  - RespawnPhase `CreatureSpawned`.

  These join the self/summon clip of a *hidden* wild. That clip is built as `(Blocking, "self", 0, -1)`, so ShowHp is skipped at the start and the impact never fires.

  The burn-tick example in the pre-review does not reproduce, because StatusTicked opens a new clip first. The light-out and regen paths are real.
- Impact: the hero's light-damage number, the HP-bar update and the P-12 red flash/shake are lost, and so is the regen number. The sound still plays. This contradicts PRESENTATION l.261 (non-attack HP change = 0 s overlay) and P-16, which covers only "this move's" events.
- Fix: limit TakesAll to this move's own effects: the user, its Ally target or summoned creatures, with move causes only. Alternatively, stop absorbing at the first event of another cause. Also, in a hidden combat clip (`ImpactAt < 0`), show Hp and Status events at the clip start. Add a PlayMode test: a hidden wild uses a self move, then a light-out tick (or regen) follows in the same step, and the hero's number and red flash appear.

### M-2 (medium): P-14 hover bar missing
- Location: `Scripts/Systems/GameApp.cs:329-341` (`AimTarget`).
- Problem: P-14 (PRESENTATION l.493/495) says the aim target is "커서 조준·마우스를 올린 생물" (the cursor-aimed creature or the creature under the mouse). `AimTarget` returns a creature only in `CursorMode.Aim`, so a full-HP creature under the mouse shows no 14×2 bar. Under the Orchestrator ruling, the design doc wins over the IC-21g wording.
- Fix: when there is no aim-cursor creature, fall back to the shown, non-fading creature under the hover cell (the same source InfoTooltipLayer uses). Add a test: hovering a full-HP wild shows the bar, and leaving removes it.

### M-3 (medium): P-16 burst ring and P-17 cast-fallback outline not drawn
- Location: `EventPlayer.cs:483-496` (ImpactEffects only tints cells); `BoardView.Effects.cs:232,395` (`Lifted` only).
- Problem: two pieces from PRESENTATION are missing:
  - P-16 l.524: the ring is a 1 ap border in the bright element colour that grows 0.06 s per Chebyshev ring. Only the timing exists; nothing is drawn.
  - P-17 l.551: the cast fallback is a 1 ap lift plus a 1 ap bright outline. The outline is missing.

  Both are 060 scope (P-16/P-17 playback) and are not in the developer's deferral list.
- Fix: implement the ring overlay (it grows per 0.06 s, scales with the fast factor and ends at the impact) and the outline while the fallback lift is active. Add state-level PlayMode assertions. The other option is an explicit Orchestrator deferral recorded in DECISIONS.

### M-4 (medium): P-09 pixel ACs not asserted on pixels; `ComposeRegion` untested
- Location: `Tests/PlayMode/Board/ImpactTests.cs:220-262`; `BoardView.Effects.cs:142` (`IsWhite` = timer flag), `:301` (`Silhouette(s) ?? s`), `:826` (`ComposeRegion`).
- Problem: AD-78 / CODING_CONVENTION §4 require [Play] pixel ACs to be asserted through `ComposeRegion`. The P-09 tests assert only the FlashOn timer, so a broken or null Silhouette would leave them green. `ComposeRegion` (IC-21g, which 066 relies on) has zero test uses.
- Fix: at the impact frame, assert that ComposeRegion over the target's 16×16 rect is #FFFFFF on every opaque pixel, and that it equals the idle frame at +0.06 s.

### M-5 (medium): BUG-059-1 accepted half untested
- Location: `Scripts/Gameplay/ResumeSlot.cs:56-57`; `Tests/PlayMode/Board/Fix059Tests.cs`.
- Problem: the AC says "the slot is emptied only by an accepted Travel/Approach/resume". Only the rejected half is tested. The pre-review deleted the clearing line and all 425 stand-in tests still passed, so F-028 can regress silently: R would resend a stale Travel.
- Fix: add a test where a Travel is stored, a new accepted Travel or Approach arrives, then `Resume.Pending == null` and R sends nothing.

### L-1 (low): W-2 arrivedAtStairs branch has no mutant-killing test
- Location: `Scripts/Gameplay/InputRouter.cs:354-355`; `Fix059Tests.cs:60`.
- Problem: W2_NoStairsHintWhenTheHeroDiesOnArrival covers only `steppedOnStairs`, and removing `&& !ended` from `arrivedAtStairs` is not caught. The AC's wording is still met, and the path is narrow: it needs the pick-up Advance on arrival to end the run.
- Fix: add the Travel+ThenDescend arrival-faint case, or note why it cannot be reached.

### L-2 (low): `??` on UnityEngine.Object in new code
- Location: `BoardView.cs:793`, `BoardView.Effects.cs:300-301`.
- Problem: this breaks CODING_CONVENTION §3 (review 046 W-6). Fake-null checks are bypassed.
- Fix: use `x != null ? x : y`.

### L-3 (low): NUnit asserts outside the W-03 allowlist in new Core tests
- Location: `SynthTests.cs:332-333,336` (`Is.LessThanOrEqualTo`); `MediaValidatorTests.cs:298-299` (`StringAssert.EndsWith/DoesNotContain`).
- Problem: CODING_CONVENTION §2 W-03 does not list these asserts. They compile on NUnit 3.5, so this is a convention breach only.
- Fix: use `Assert.LessOrEqual` and `Assert.IsTrue/IsFalse(str.EndsWith/Contains(..., StringComparison.Ordinal))`.

### L-4 (low): particle spec deviations (Fx/ is closed after 060)
- Location: `Scripts/Fx/ParticleSpec.cs:41,47,57`; `ParticlePool.cs:224-231`.
- Problem: Drip and WallDrip are drawn 1×1, but P-10 says 1×2. Leaf has a 360° arc, but P-10 says sideways. AtFloor has no defined fade. Spore is close enough and is dropped as negligible.
- Impact: ARCHITECTURE says 066 cannot change Fx/.
- Fix: fix these now, or record them as accepted deviations.

## Developer open points: judgement
1. PixelFont.Width(string) is missing because of a CS0102 clash with `const Width`. **Low**: nothing consumes it today, but 067 will need it. Add `public static int TextWidth(string s)` now, so that 067 does not have to touch Fx callers, or have the architect rename it. Listed under 계약 갱신 필요.
2. A 0-damage hit shows a grey "0" with `sfx_block`. **Correct** per PRESENTATION l.358/463/1559/1621.
3. `FloatingTextLayer.ShowAbove`: acceptable, but it is a public addition. Listed below.
4. A rejected R leaves the slot empty (R clears before resending). **Accepted**: this is consistent with the QA 059 test F028_ARejectedResumeIsNeverQuietEvenForAWallTravel, and the BUG-059-1 AC covers new Travel/Approach, not resume.
5. FinishAll ends motion effects only. **Correct** per INTERFACE_CONTRACTS l.3893: overlay objects are not cut by input.
6. One music AudioSource now, the second in 062. Accepted, since no 060 AC needs it.
7. Catalogue sfx ids with legacy fallback via `SoundBoard.Resolve`. Accepted. Public, so listed below.
10. Deferrals to 061/063/065/066 and P-29/P-38: accepted where no 060 AC exists. The P-16 ring, the P-17 cast outline and run playback are **not** deferrable (M-3, H-2).

## 계약 갱신 필요 (public additions / drift for the architect sync)
- IC-21h: `PixelFont.Width(string)` cannot coexist with `const Width`. Rename it (e.g. `TextWidth(string)`) or rename the const to `GlyphWidth`.
- IC-21g: the P-14 aim target includes the hover creature (design wins). Update the `SetMarkedIds` wording.
- IC-21d/BUG-059-1: the ResumeSlot is cleared in `OnResult` on an accepted Travel/Approach, not in `OnIssued`.
- New public types with no IC entry: `Fx.FxColors`, `Gameplay.ClipSounds`, `Gameplay.FloatTexts`.
- New public members with no IC entry: `FloatingTextLayer.ShowAbove(...)`, `BoardView.IsWhite(int)` (test hook), `SoundBoard.Resolve(string)`.

## Required fixes before re-review
H-1, H-2 (including the P-02 AC-07 continuous run), M-1, M-2, M-3 (or a recorded Orchestrator deferral), M-4 and M-5. L-1 to L-4 are recommended.
