# Review SPIRITDEPTHS-081: 077/069 review follow-up (overlay z inside the ActorZ step, emo/spike/order tests, palette-independent P46_AC04)

**RESULT: APPROVED_WITH_WARNINGS**

- Base `28bb38f`. Reviewed commits `71b4839` (code and tests), `c506471` and `8b0f592` (task file). Branch `worktree-agent-af94f6180fb30618f`.
- `check_scope.py SpiritDepths SPIRITDEPTHS-081` → OK.
- `verify_core.sh SpiritDepths` → PASS (3593/3593).
- `check_meta.py Games/SpiritDepths/Unity` → OK. No new files.
- PlayMode was not run here (no Unity). The PlayMode statements below come from reading the code. Unity CI (unity-compile, unity-playmode) must confirm them.

## Acceptance criteria

| AC | Verdict | Evidence |
|---|---|---|
| 069 R-2: P46_AC04 / LeafArt do not depend on the palette | Met, checked against 069's file | `SolidColour` reads each injected one-colour picture back through `RenderPixels`, `DrawsColour` checks the premise, and no hex literal remains. I checked this against `tiles.json` on branch `worktree-agent-a2b55f0bcfeec4de9`. Its root palette is z=#3E8A3E, c=#57695A, Q=#7A4A34, so red≠blue holds. The 069 moss `grass_tall` draws only #2F6E3A/#323E36/#414F44/#4A9A4A/#4C5C4E/#6A9A4A/#C8F08A, which does not include #7A4A34, so the premise holds. 069's own `grass_tall_1`/`grass_front_0/1` belong to the DS-33 region-piece set (`SpriteKeys` line 80), so `ShippedArt.ClipLess` drops them and the injected ids do not clash. FxArtTests `RedLeaves`/`Cover` now use `LeafColour` (read from the parsed palette). sparknut draws no #3E8A3E, so the cover check still sees every leaf pixel with 069's green z. No palette hex literal is left under Tests/PlayMode. |
| 069 W-3: P40_AC02 doc comment | Met | The comment now describes the drawn result for both the shipped pieces without a baked edge and the board stripping the edge. |
| 077 W-A: overlays strictly inside ActorZ(id)…ActorZ(id+1); ComposeRegion lunge test | Met (side effect: W-1) | `OverlayZ = -0.00002` (Child: tint, glow, recruit), `IceOverlayZ = -0.00004`, and the lift outline goes through `KeepOverlayDepth` to OverlayZ. Depth check: the cameras are orthographic at z = −10, so the world z magnitude is at most about 1.64 (`ActorZ` = −(id & 0x3FFF)·1e-4, board root at 0), and the camera-space depth is about 8.4 to 10. Float ulp is about 1.2e-7 at 1.64 and about 9.5e-7 at depth 8 to 16. The 2e-5 gap between overlays and the 6e-5 gap from ice to the next actor are 20+ ulps, so they resolve. `WA_ALargerIdLungingIntoAnIceboundTintedCreatureStaysInFront`: ids are 1 to 19 apart (the old −0.002 ice would have won inside that range). The code lunge is +5 ap at t = 0.5 with no attack picture (`SolidAttacker` drops the creature-clip set and keeps fx, which is a premise). `overIce`/`overTint` > 0 shows that a wrong order would be visible. |
| 077 W-B: emo sprite asserted; "!" then "?" on one board | Met | `AssertEmoPicture`: with art, `sprite == bank.Get(EmoAlert/EmoLost)`; without art, an 8×8 glyph. `WB_AlertThenLostOnOneBoardDrawTheirOwnPictures` runs both art cases. It checks `!SamePixels(alert, lost)`, that the "!" keeps its sprite while the "?" is shown, and the replacement. |
| 077 W-C: tinted hero + lift outline order = FeetRowOrder at t ≥ 0.9 | Met | `WC_DuringAMoveTheTintAndTheOutlinesTakeTheFeetRowOrder` (soaked hero, lift and recruit outline). It also pins the `SetActorOrder` copy right after `SetMoveProgress(0.95)` with no Tick in between, which is a real check of the copy. `SetMoveProgress` → `ApplyTransform` → `SetActorOrder`. |
| 077 W-D: docstring / test name say "at once, ~t = 0.81" | Met | The `FeetRowOrder` docstring is updated (1 − 3/16). The test is renamed `…CoverTheFeetAtOnceNearTheClipEnd` and adds a check on the switch frame: none covered on the frame before, all covered on the switch frame, and t < 0.9. This matches the DECISIONS W-D entry. |
| 077 W-F: spike at dt = 1/30 | Met | Math: rise 0.05 s, life 0.15 s. Age 1/30 gives h 0.67, below the rise (frame 0). Age 2/30 gives h 0.83 < 0.9, at or past the rise, with `!peakShown`, so frame 1. Ages 3/30 and 4/30 give h 0.5 and 0.17 (frame 0, still enabled). Age 5/30 ≥ 0.15, so the spike is gone. If the spawn frame adds up to 1 ms of age, the results are the same. The test ends with Settle + `AssertRulesUnchanged`. |
| 077 W-G: particle view SizeAp = drawn size on the art path | Met | `SparkleArtFrame`/`DrawnSize` (private) reuse the draw's frame choice, so Draw and Live cannot disagree. Tests: 3/3/1 on injected art, 3/1 on the code path, 3/1 on shipped frames 1/2. `HeightOf(size)` uses the drawn size. Contract note below. |
| 077 W-H: ice local z < tint local z directly | Met | `AssertOverlayOutlinesOverTheTint` checks equal order plus local z and world z. |
| 077 W-I: icebound boss uses the boss ice art | Met | `WI_…`: the boss sprite `== bank.Get(FxStatusIceboundBoss)` at 32×32, and the wild's `== bank.Get(FxStatusIcebound)` at 16×16, on one board. |
| Completion report lists public changes | Met | The task note says there are no new public members and states the `ParticleView.SizeAp` meaning change. I confirmed that every new member is private (`OverlayZ`, `IceOverlayZ`, `KeepOverlayDepth`, `SparkleArtFrame`, `DrawnSize`, test helpers). |

Other checks:
- **Lift outline at the old z on any frame?** No. `DrawOutline` (Effects.cs, outside scope) creates the outline at local 0, but it is created only when `Lifted` becomes true, and that happens only in `SetCastLift` (DrawOutline → ApplyTransform) and in `PlayCreatureClip`/`HoldCreatureClip` (ApplyActorSprite → DrawOutline, then ApplyTransform). Both run before the frame renders. A pooled actor keeps its outline at OverlayZ.
- **KeepOverlayDepth per frame**: Vector3 is a struct and the write happens only when z differs, so there is no allocation and no repeated transform write. The Unity `== null` check is cheap.
- **W-03 allowlist**: the new asserts are AreEqual/AreNotEqual/IsTrue/IsFalse/IsNotNull/Greater/Less/Fail/That+Is.InRange, all on the allowlist. No C# ≥ 10 syntax.
- **Unity compile risks (read only)**: every referenced API exists with the right signature (`BoardView.Lunge/LungeAp/SetMoveProgress/RecruitPulse/ShowEmo/SetCastLift/ComposeRegion`, `SpriteBank.RenderPixels/PixelsOf/Pack/Unpack/FrameCount`, `MediaValidator.CreatureClipsSet`, `ScenarioBuilder.Trap`, `PutSpec.Status`, `FxRig.Start(clipLessArt:)`). The new helper names (`IdOf`, `Body`, `Part`, `EmoOf`, `SolidAttacker`, `LeafColour`, `GrassAbove`, `WalkNorth`) are unique in FxArtTests, and the local `int body` vs method `Body` differ by case. No new `Random`/`Object` use under `using System` + `using UnityEngine`. No `?.`/`??` on UnityEngine.Object in the new code.
- **Fingerprint**: the step-playing tests (WF, W2_1, WC) end with `AssertRulesUnchanged`. WA/WB/WI play no step.
- **Clip-less premises / ComposeRegion / spec literals**: asserted (`Has`, `FrameCount == 2`, no attack picture, emo presence per case). The pixel AC (W-A) uses ComposeRegion. Spec numbers: 5 ap lunge, 60 % tint, 32×32 / 16×16, 0.05/0.15 s.

## Pre-review findings: verdicts

| ID | Verdict | Note |
|---|---|---|
| correctness-1 (lift outline ties the glow/recruit on depth) | **Kept → W-1**, merged with tests-unity-1 | Confirmed in the code (details in W-1). I lowered the impact: every shipped species, the boss included, has a `_cast` picture (16 bases / 17 cast in creatures.json), and `SetCastLift` has no runtime caller. So with the shipped art the fallback lift outline appears only when clip art is missing. It is still a regression this task introduced, and the fix is small. |
| tests-unity-1 (same tie; ComposeRegion's hierarchy tie-break hides it) | **Kept, merged into W-1** | Same cause. Its correction holds: Glow vs Recruit was already tied at −0.001 before 081, so the new ties are Outline vs Glow and Outline vs Recruit. |

## Findings

### W-1 (medium, follow-up): the lift outline now ties the status glow and the recruit outline exactly on depth
- **Location**: `Scripts/Gameplay/BoardView.Status.cs:592` (`OverlayZ`), `:608-614` (`KeepOverlayDepth`), called from `BoardView.cs:409`. Test: `FxArtTests.AssertOverlaysInsideTheStep` (`:303-320`).
- **Problem**: before 081 the lift outline (`DrawOutline`, local z 0) sat farther than the glow and the recruit outline (`Child`, −0.001). All three draw `_sprites.OutlineOf(body)` (the same 1 ap ring), so on those pixels the glow and the recruit pulse were drawn over the outline. Now all three sit at `OverlayZ` with the same sortingOrder, so on the same pixels they are an exact tie on layer, order and depth. Unity does not define the draw order of such a tie, and it can depend on batching or creation order. `ComposeRegion` breaks the tie by hierarchy (the Outline is created later, so it is drawn on top), the reverse of the old result, so the pixel tests no longer match what Unity draws. No test asserts the order between overlays that share pixels.
- **Impact**: cosmetic. An empowered or guarded creature (translucent pulsing glow) in a cast fallback lift, or with a recruit pulse while lifted, may show the opaque element-coloured ring or the glow, with no defined choice. With the shipped art this is rare (see the verdict above).
- **Fix**: give the lift outline its own depth inside the step, farther than the glow and recruit, which restores the pre-081 order. For example `private const float LiftOutlineZ = -0.00001f;` used in `KeepOverlayDepth` (body 0 < outline −1e-5 < tint/glow/recruit −2e-5 < ice −4e-5, all inside the 1e-4 step and far above float resolution). Optionally move the recruit to −3e-5 to break the older Glow/Recruit tie. In `AssertOverlaysInsideTheStep`, assert `Outline` world z > `StatusGlow` and > `RecruitOutline` world z, so the tie cannot return unnoticed. Record the overlay depth order in DECISIONS (or have the architect add it to the P-49 depth notes).

### W-2 (low): some test lookups dereference `Part(...)` without a premise
- **Location**: `FxArtTests.WC_…` (`Part(rig, hero, name).sortingOrder` right after `SetMoveProgress(0.95f)`), `WI_…` (`Part(rig, boss, "IceOverlay").sprite`).
- **Problem / impact**: if the overlay were disabled, the test would fail with a NullReferenceException instead of a named assertion. This affects only CI diagnosis, not correctness.
- **Fix**: assign to a local and `Assert.IsNotNull(r, "premise: …")` first, as `AssertOverlaysInsideTheStep` already does. Do this with W-1.

## 계약 갱신 필요 (for the architect's next contract sync)
- **IC-21b `ParticleView.SizeAp` / `HeightAp` (through `ParticlePool.Live`)**: the meaning changes. They are now the **drawn** size. On the `fx_sparkle` art path (a Cross3 particle with StartSize ≥ 3 while the bank has the picture), SizeAp is 3 for frames 0 and 1 (the crosses) and 1 for frame 2 (the dot), and `HeightAp = HeightOf(SizeAp)`. Otherwise it is the particle's size as before. The signature is unchanged.
- **P-49 depth convention** (ARCHITECTURE / IC-21g notes): every actor overlay keeps its local z inside the creature's one `ActorZ` step (0.0001). Current values: tint/glow/recruit/lift outline −0.00002, ice −0.00004. After the W-1 fix the outline will be −0.00001.
- No new public members.

## Status
APPROVED_WITH_WARNINGS → `AWAITING_UNITY` (verification: review, unity-compile, unity-playmode; no qa). W-1 and W-2 should go into the next task that owns `BoardView.Status.cs` and `Tests/PlayMode/Board/` (068 is serial on the same files), or into a small follow-up.
