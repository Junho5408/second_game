# Review SPIRITDEPTHS-060: WP2 impact feel (re-review after fix round 1)

- Reviewer: code-reviewer
- Base: b02ae7b. Round 2 reviewed head 558658d. The fix commits are e1230d6, d92ceb8, 83e95da and 657247e.
- **RESULT: APPROVED_WITH_WARNINGS**

## History
- Round 1 (head 82e207f): **CHANGES_REQUESTED**. Findings:
  - H-1: CS0104 `CursorMode` in HpBarFaintTests.
  - H-2: run clips frozen; P-02 AC-07 continuous run missing.
  - M-1: hidden self/summon clips swallowed time-phase events.
  - M-2: no P-14 hover bar.
  - M-3: P-16 ring and P-17 cast outline not drawn.
  - M-4: P-09 pixels not asserted through ComposeRegion.
  - M-5: the accepted half of BUG-059-1 was not tested.
  - Low: L-1 (W-2 arrival branch), L-2 (`??` on Unity objects), L-3 (non-allowlisted asserts), L-4 (particle shape deviations).
- Round 2 (this report): every required and recommended item is resolved, see the table. Two warnings remain, both outside the developer's control.

## Verification run (round 2)
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-060` | OK |
| `verify_core.sh SpiritDepths` | PASS (3503 passed, 0 failed) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff --stat 82e207f..HEAD` | Only Scripts/, Tests/PlayMode/, Tests/EditMode/Core/Media/, the task file and this report. Bot/Sim and other Core untouched. |

## Round 1 items: resolution
| Item | Status | Evidence |
|---|---|---|
| H-1 CursorMode CS0104 | Resolved | `HpBarFaintTests.cs` now has `using CursorMode = SpiritDepths.Runtime.UI.CursorMode;` after `using UnityEngine;`. |
| H-2 run playback / P-02 AC-07 | Resolved | `BoardView.RunFrame` uses clip fps, else the table value (12, boss 8). Steps are `seq`, else 0..n-1, never the idle default. The per-actor `RunBase` clock carries across move clips. `EndRun` lingers `RunContinueSeconds = 0.05` and then goes idle. Tests: `P17_RunFramesAnimateWithinAMoveClip` (2f/12fps and 4f/no fps reach frame 1 at 0.09 s), `P17_RunFrameUsesTheRunTable` (boss 8 fps, seq, loop), `P02_AC07_TheRunContinuesAcrossConsecutiveSteps` (3 steps carry, restart after >0.05 s). |
| M-1 self clip swallowing | Resolved | `Builder.Takes` takes only events at the MoveUsed time that belong to `Owned`: the user, the Ally target and creatures spawned by the summon at that time. TurnEngine runs TimePhases before actors at equal time (tEvt <= tAct), so a later phase event always has a later Time and is never taken. A hidden combat clip (`ImpactAt < 0`) shows Hp/Status at its start. Test: `M1_AHiddenSelfMoveDoesNotSwallowTheLightOutTick` checks the number, the bar, the red flash, and that the self clip excludes the tick but keeps its own status. |
| M-2 P-14 hover bar | Resolved | `GameApp.AimTarget` falls back to the shown, party-visible, non-fainting creature under `InfoTooltipLayer.HoverCell`, which is the tooltip's own source, and only when no modal is open. Test: `P14_TheHoveredCreatureGetsTheBigBar` (14x2 full bar, then none on an empty cell, back again, none off the board). |
| M-3 burst ring / cast outline | Resolved | `SetBurstRing`/`HideBurstRing` draw four 1 ap sides at `Decal+60`. The EventPlayer shows radius 1 at cast end, grows one ring per 0.06 s (both times scaled by fast) and hides the ring at the impact, at clip end, on FinishAll and on a new floor. The cast outline is `SpriteBank.OutlineOf`, a cached 1 px outline with centre pivot (so it aligns), drawn in the creature's light element colour while lifted. Tests: `P16_TheBurstRingGrowsOneCellPer0_06sAndEndsAtTheImpact` (normal and fast, including ComposeRegion pixels) and `P17_TheCastFallbackOutline`. |
| M-4 P-09 pixels via ComposeRegion | Resolved | `P09_AC01` and `P09_AC02` now assert every opaque texel is #FFFFFF on the composed board in the white windows, and equals the picture outside them. `P09_ComposeRegionDrawsTheCreatureAndItsWhiteFlash` tests ComposeRegion directly. |
| M-5 accepted Travel/Approach empties slot | Resolved | `BUG059_1_AnAcceptedNewTravelOrApproachEmptiesTheSlot` (Q and click): `Resume.Pending == null`, and R sends nothing with no time passing. |
| L-1 W-2 arrival branch | Resolved | `W2_NoStairsHintWhenTheHeroDiesOnATravelArrival`: HP 1, the light tick at arrival ends the run, and no hint is shown. The HP 2 control shows the hint. |
| L-2 `??` on Unity objects | Resolved | `BoardView.cs:793` and `DecorateSprite` use explicit `!= null`. No `??` on Sprite or Renderer remains in the changed Scripts. |
| L-3 allowlist | Resolved | SynthTests uses `Assert.LessOrEqual`. MediaValidatorTests uses `Assert.IsTrue/IsFalse(...EndsWith/Contains(..., Ordinal))`. The remaining `StringAssert.Contains/StartsWith` calls are allowlisted under W-03. |
| L-4 particle deviations | Resolved | Drip and WallDrip use `ParticleShape.Tall` (1x2, `HeightOf`). Leaf uses ±20° with `BothSides` (east or west). `AtFloor` keeps full alpha and the particle is removed at end of life. Tests: `P10_DripsAre1x2AndVanishAtTheFloor` (2 px in one column via ComposeRegion) and `P10_LeavesFlySideways`. |
| Open point 1: PixelFont width | Resolved | `PixelFont.TextWidth(string)` = n*(3+1)-1. Tested by `IC21h_PixelFontTextWidth`. |

Independent checker findings for round 2: none were supplied (`[]`).

## Warnings (non-blocking)

### W-1: Contract drift awaits the architect sync
- Location: `Docs/tech/INTERFACE_CONTRACTS.md` (IC-21b/d/g/h) and `ARCHITECTURE.md` P-17 row.
- Problem: the public additions listed under 계약 갱신 필요 below have no IC entries yet. 060's scope does not include Docs/tech, so this is correct for this task.
- Impact: 061, 063, 066 and 067 could guess at names or behaviour.
- Fix: the Orchestrator schedules the architect contract sync using the list below.

### W-2: All new PlayMode behaviour so far verified only on the developer's stand-in harness
- Location: `Tests/PlayMode/Board/*` (448/0/4 per the task note).
- Problem: CS0104-type and Unity-API differences can only be caught by the `unity` workflow. Round 1's H-1 is an example.
- Fix: settle unity-compile, unity-editmode, unity-playmode and unity-build from a `unity (SpiritDepths)` run before COMPLETED. The task goes to AWAITING_UNITY.

## 계약 갱신 필요 (public additions / drift for the architect sync)
- IC-21h: `PixelFont.Width(string)` cannot coexist with `const Width` (CS0102). It is implemented as `PixelFont.TextWidth(string)`, which returns n*(Width+1)-1 and 0 for null or empty. Rename it in the contract.
- IC-21g: the P-14 aim target includes the hover creature (design wins). `SetMarkedIds` receives the aim-cursor creature, else the shown, party-visible, non-fainting creature under `InfoTooltipLayer.HoverCell` (new public getter), and nothing while a modal is open.
- IC-21d/BUG-059-1: the ResumeSlot is cleared in `OnResult` on an accepted Travel/Approach, not in `OnIssued`. A rejected new command leaves the slot unchanged.
- New public types with no IC entry: `Fx.FxColors`, `Gameplay.ClipSounds`, `Gameplay.FloatTexts`.
- New public members with no IC entry:
  - `FloatingTextLayer.ShowAbove(...)`
  - `BoardView.IsWhite(int)` (test hook)
  - `SoundBoard.Resolve(string)`
  - BoardView: `EndRun(int)`, `RunClock(int)`, `static RunFrame(PixelSprite, float, bool)`, `RunContinueSeconds`, `IsFainting(int)`
  - BoardView: `SetBurstRing(Pos, int, Color32)`, `HideBurstRing()`, `BurstRingRadius`, `BurstRingCentre`, `BurstRingColour`
  - BoardView: `CastOutlineShown(int)`, `CastOutlineColour(int)`
  - `SpriteBank.OutlineOf(Sprite)`
  - Fx: `ParticleShape.Tall`, `ParticleSpec.BothSides`, `ParticleSpec.HeightOf(int)`, `ParticleView.HeightAp` (and its 8-argument constructor)
  - `InfoTooltipLayer.HoverCell`
- ClipPlanner rule (ARCHITECTURE P-16/P-17): a self or summon clip takes only its own effects. These are events at the MoveUsed time for the user, the Ally target or creatures it summoned at that time. A hidden combat clip shows its Hp and Status events at its start.
- Assumption to confirm in PRESENTATION/IC: the cast-fallback outline uses the **creature's** element colour, while the ring and tint use the **move's** element colour.
