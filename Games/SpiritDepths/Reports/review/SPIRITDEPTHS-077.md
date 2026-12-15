# Review SPIRITDEPTHS-077 — 065 follow-up: fx art at runtime, ice overlay order, z position, fx set test, move clip sorted by feet row

**RESULT: APPROVED_WITH_WARNINGS**

- Base `56894c1`. Reviewed commits `066d928` (code + tests) and `a4780c4` (task file). Branch `worktree-agent-a0a4f0c49b9d4b304`.
- `check_scope.py SpiritDepths SPIRITDEPTHS-077` → OK.
- `verify_core.sh SpiritDepths` → PASS (3593/3593; includes the new `ArtDataTests.P29_P31_TheFxSetIsComplete`).
- `check_meta.py Games/SpiritDepths/Unity` → OK (`FxArtTests.cs.meta` present).
- `git merge-tree` against `claude/blissful-albattani-jbtdzm` (4af936d) → clean.
- PlayMode was not run here (no Unity). The PlayMode claims below come from reading the code. Unity CI must confirm them (unity-compile/editmode/playmode/build).

## Acceptance criteria

| AC | Verdict | Evidence |
|---|---|---|
| W-1 ice overlay above tint/glow, event + sync paths, ComposeRegion test | Met (see W-A for the side effect) | `IceOverlayZ = -0.002` vs `Child` −0.001, with the same sortingOrder. Both cameras are orthographic (Bootstrap.cs:25, CameraRig.cs:51). The project is on the built-in pipeline (no URP in manifest). No custom `transparencySortMode` is set in Scripts or ProjectSettings, so the default orthographic sort by view-axis distance applies, and inside one order the nearer z (more negative, camera looking +z) is drawn last. Overlay over tint is therefore well defined in Unity. `W1_…_AppliedAsAnEvent` pins it with ComposeRegion. |
| W-2 sparkle/heart art, code fallback, spike frame 1 at peak, tests | Met | `ParticlePool.Draw`: the art path uses `StartSize >= 3`, `SparkleFrameAt` (0 / 1 / 2 by u 0.5 / 0.65 / 0.8), and the heart only while `Size >= 3`. The tint comes from `r.color`, i.e. the use colour or `WithColor`. With clip-less art the code patterns stay. The frame meanings follow the DECISIONS 2026-12-14 ruling. Spike: `h >= 0.9`, or the first frame at or after the rise. Tests: injected-art frame/colour test, heart + WithColor, fallback, shipped art, board-level sparkle, and the spike art/fallback cases. |
| W-6 z bottom on EmoAnchor, test | Met | `Start = EmoAnchor + half sprite height` (2.5 ap for the 5×5 icon). `W6_TheSleepZStandsOneApAboveThePicture` checks pixels for both art and fallback. |
| W-4/W-5 fx set complete; art vs fallback for icebound + emo | Met, weak for emo (W-B) | `P29_P31_TheFxSetIsComplete`: 14 ids, `MissingInSet` empty, sparkle 3 frames, spike 2 frames. Icebound: `IceOverlayShown` plus glow colour on both paths. Emo: checked through the tint only. |
| Completion report lists new public members | Partly (W-E) | The task note names `IceOverlayShown`/`EmoTint`, but not `ParticlePool.SparkleFrameAt`. |
| 066 W2-1 feet-row order during the move, copied to overlays, PlayMode ComposeRegion test | Met, with wording caveats (W-C, W-D) | `FeetRowOrder` is applied in `ApplyTransform` while moving, in `EndMoves`, and in the sync through `SetActorOrder`. `SetActorOrder` copies the order to Tint/Glow/Ice/Outline/Recruit. It does not touch the HP bar (its own `Front-3..-1` orders) or the shadow (`CreatureShadow`). Bosses are excluded (BossOrder is kept). The test checks no cover at t = 0.5 and full leaf cover at t ≥ 0.9. Optional W2-2 is not done: `BoardView.Layers.cs` is outside the scope. |

Other checks:
- Allocations: no new per-frame allocation. Particle, ice and emo sprites are cached (Unity `== null` refetches them), and sprite/order are assigned only when they change. The spike closure and `Get(key, frame)` run once per burst, not per frame.
- Unity pitfalls: no `?.`/`??` on UnityEngine.Object in the new code (`sprites ?? new SpriteBank` is a plain C# class, and the line is pre-existing). The new `using SpiritDepths.Core.Media` brings in no type that clashes with a UnityEngine name used in ParticlePool. Fingerprint (`AssertRulesUnchanged`) is called in the board-level tests. Clip-less premises are asserted (`Has`/`FrameCount`). The pixel ACs use ComposeRegion. The tests use spec literals (#DDF4FF, #FFE36A, #BFE3FF, #FF9EC8, 0.60 s, 5 ap).

## Pre-review findings: verdicts

| ID | Verdict | Note |
|---|---|---|
| contract-1 / correctness-1 (overlay z bleeds across ActorZ steps, P-49) | **Agree, medium → W-A** | Merged: both describe the same problem. |
| contract-2 / tests-unity-1 (emo tests check only the tint) | **Agree, medium → W-B** | Merged: both describe the same problem. |
| contract-4 / tests-unity-3 (copy to overlays not tested) | Agree, low → W-C | RefreshStatusLook re-copies tint/glow/ice every frame, so the real exposure is Outline/Recruit. |
| correctness-2 (switching the order is a snap, not "progressive") | Agree, low → W-D | The mechanism is the one review 066 prescribed. The docstring and AC wording overstate it. |
| contract-5 (spike long-frame branch not tested) | Agree, low → W-F | |
| contract-6 (SparkleFrameAt and the 0.65 boundary not listed) | Agree, low → W-E | |
| correctness-3 (ParticleView SizeAp=1 while frame 1 draws 3×3) | Agree, low → W-G | Only the test-facing view is wrong. |
| tests-unity-2 (sync-path W-1 test passes through the ComposeRegion hierarchy tie-break) | Agree, low → W-H | |
| tests-unity-4 (boss ice cache slot not tested) | Agree, low → W-I | The code is correct today. |

No finding was dropped.

## Warnings (follow-up task recommended; none blocks Unity CI)

**W-A (medium) — attached overlays bleed over higher-id neighbours in the same row (P-49).**
`BoardView.Status.cs:586` (`IceOverlayZ = -0.002f`), `:592` (`Child` −0.001), and `BoardView.Ambience.cs:206` (`ActorZ` = −id·0.0001).
- Problem: an overlay's world z is ActorZ(id) − 0.002 = ActorZ(id + 20). At equal sortingOrder, an icebound creature's opaque #1B1426 overlay outline therefore draws over the body of any same-row creature whose id is 1–19 higher, whenever their pictures overlap. That happens in a P-08 lunge, and now also in the last ~0.19 of a move into a row, since FeetRowOrder makes the mover share that row's order. P-49 says "같은 줄이면 id가 큰 쪽이 앞". Tint and glow at −0.001 already leaked over 10 ids; 077 doubles the reach and adds an opaque layer.
- Impact: transient wrong layering, visible as dark ice corners over the attacker's body during a lunge.
- Fix: keep every attached child strictly inside one ActorZ step. For example, tint/glow/recruit at −0.00002 and ice at −0.00004 (float resolution near |z| = 1.64 is about 1.2e-7, and LeafZ −2 still wins). Add a ComposeRegion test: a larger-id attacker lunging at an icebound smaller-id target, where the attacker's body texels must win.

**W-B (medium) — the emo art/fallback tests do not check the sprite.**
`FxArtTests.cs:202-253`, production `BoardView.Status.cs:714`.
- Problem: `EmoTint` reads only the colour. These mutations stay green: always using `EmoGlyph` with a white tint, swapping the alert/lost keys, and sharing one `CachedArt` slot between "!" and "?". The two-slot cache is new in 077.
- Fix: in the art cases, assert `EmoR`'s sprite == `bank.Get(SpriteKeys.EmoAlert/EmoLost)`, or compose the icon and compare its pixels. Add one board case that shows "!" and then "?" on the same board.

**W-C (low) — "copied to its overlays" is not tested.**
`BoardView.cs:430-439`.
- Problem: `W2_1` moves a hero with no tint and no outline. Deleting the overlay copies in `SetActorOrder`, or the `SetActorOrder` call in `EndMoves`, stays green.
- Fix: repeat W2_1 with a tinted hero (for example burn or soaked) and with the lift outline on, and assert at t ≥ 0.9 that the StatusTint/Outline sortingOrder equals the body's.

**W-D (low) — "progressive" cover is really an earlier snap.**
`BoardView.cs:414-426` docstring; AC wording.
- Problem: at t ≈ 0.81 the 8-ap leaf band covers picture rows 0–7 at once, and the cover then shrinks to rows 0–4 by t = 1. The test cannot tell this from a progressive cover.
- Fix: correct the docstring, and have the Orchestrator record in DECISIONS that a per-row order switch gives "covered during the clip's last frames", not a row-by-row reveal. Optionally assert the behaviour on the switch frame.

**W-E (low) — contract sync list is incomplete.**
- Problem: `ParticlePool.SparkleFrameAt` and its 0.5/0.65/0.8 thresholds are not in the task note. The 0.65 boundary comes from the 065 review proposal, not from PRESENTATION or DECISIONS. See "계약 갱신 필요" below.

**W-F (low) — the spike's long-frame branch is not tested.**
`BoardView.Terrain.cs:375`.
- Problem: the `t >= SpikeRiseSeconds && !peakShown` branch is never reached with the test's 0.01 s steps.
- Fix: add a dt = 1/30 case that asserts frame 1 on exactly one frame.

**W-G (low) — ParticleView reports the wrong size on the art path.**
`ParticlePool.cs:113` (view) vs `:327-333` (draw).
- Problem: on the art path at 0.5 ≤ u < 0.65, the view reports `SizeAp = 1` while frame 1 is drawn 3×3.
- Fix: report the drawn size, or document in IC-21b that the view gives the code-pattern size.

**W-H (low) — the sync-path W-1 test does not pin the mechanism.**
- Problem: `W1_…_AtTheSync` passes even with `IceOverlayZ = -0.001`, because ComposeRegion breaks ties by hierarchy order and Unity has no such tie-break.
- Fix: in `AssertOverlayOutlinesOverTheTint`, also assert the same sortingOrder and `ice.z < tint.z`.

**W-I (low) — the boss ice slot is not tested.**
`BoardView.Status.cs:509`.
- Problem: no test has an icebound boss next to an icebound wild, so a single shared cache slot would go unnoticed.
- Fix: put both on one board and assert the boss sprite is the 32×32 `FxStatusIceboundBoss` and the wild sprite is the 16×16 overlay.

## 계약 갱신 필요 (public additions beyond INTERFACE_CONTRACTS)

- `ParticlePool.SparkleFrameAt(ParticleFade fade, float u) : int` (public static). Record the thresholds: u < 0.5 → 0, < 0.65 → 1, otherwise 2 (the particle ends at 0.8).
- `BoardView.IceOverlayShown(int creatureId) : bool`.
- `BoardView.EmoTint(int creatureId) : Color32?`.
- Also record the art-path rules in IC (ParticlePool / P-29): fx_spike frame 1 when h ≥ 0.9 or on the first frame after the rise; the ice overlay is nearer than the tint and glow (after W-A, inside one ActorZ step); during a move clip a creature's order is FeetRowOrder.

## Required fixes
None blocking. Recommended follow-up task (developer): W-A and W-B first, then W-C/W-F/W-H/W-I tests, W-D docstring, and W-G.
