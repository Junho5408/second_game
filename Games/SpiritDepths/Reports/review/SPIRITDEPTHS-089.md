# Review SPIRITDEPTHS-089: board frame allocations, round 2

- Reviewer: code-reviewer
- Base: e3e0149, Head: 3707109 (code commit 2f731c8)
- **RESULT: APPROVED_WITH_WARNINGS**

## Verification
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-089` | OK |
| `verify_core.sh SpiritDepths` | PASS (3618/3618) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Pre-review mutation probes (fake-engine harness, /tmp/claude-0/rv-SPIRITDEPTHS-089) | re-checked against the source; conclusions below |

Unity compile and PlayMode (including real GC.Alloc numbers) are not verified here. They come from the `unity-compile` and `unity-playmode` items. The A089 alloc cases must show **Passed** in CI. **Ignored** does not count as a pass.

## Is anything visibly different? No, as far as I can tell (checked item by item)
- **ParticlePool.NewParticle** sets all 16 `Particle` fields: Spec, Pos, Origin, Vel, Size, StartSize, Life, Age, Alpha, FadeOut, FadeLeft, Colour, Ambient, Fresh, Source and Renderer. Age and FadeOut/FadeLeft are new explicit resets that the old object initialiser left at their defaults. SizeAp and HeightAp come from `ParticleSpec`, which is immutable. The sparkle frame comes from `Age/Life`. So the 077/081 additions have no per-particle state to leak. `RemoveAt` nulls Renderer and Spec before adding the particle to `_spare`. `ParticleView` is a snapshot struct, so no view holds a reference to a pooled particle.
- **Z icons.** The `TakeZ` caller sets every `ZIcon` field (Tint, Start, Age, Fresh, FadeFrom, FadeAge, FadeFresh). `DrawZ` sets localPosition and colour (alpha) right away. No code changes a Z's scale or parent: it is always `_root`, and the grep shows only `localPosition`, `color` and `SetActive` are written. `TakeZ` drops pooled icons that were torn down (Unity null). Inactive pooled Zs are skipped by every `GetComponentsInChildren(false)` user. The only `(true)` user (FxArtTests CountSpikes) filters by name.
- **Clip cache.** It is invalidated on species change and on phase 2, because `BaseKey` builds a new `ArtKey` string whenever species or phase2 changes, and `ReferenceEquals` fails. The table lookup is by value, so this is also correct when the new key has the same value. It is invalidated on clip name through `string.Equals`. A destroyed frame sprite is fetched again (`frames[f] == null`, Unity null). `HasClip` keeps its old meaning: `Has` and `Library.TryGet` are the same, plus a harmless `clip != null` guard.
- **Fallback.** `IdlePicture(a, 0)` gives the same sprite as `_sprites.Get(BaseKey(a), 0)`. When the picture is missing (`frames.Length == 0`), it still calls `_sprites.Get(key, frame)` on every call, so `NoteMissing` still records the missing key.
- **Static to instance.** All `ClearZ`/`ResetStatus` callers (BoardView.cs:792 Acquire, :811 Release, Effects.cs:1085 ClearOverlays, Status.cs:267 ShowEmo, Status.cs:854) are instance methods. No other callers exist.
- **Ambience.** The only hunk is the `Emit` → `RippleAfterDrip` extraction. Its behaviour is the same: the ripple is still added only over water.

## Tests (BoardFrameAllocTests, 15 cases)
- `Ui.ScreenSize` is set to 1280x720 in both start paths. Every case ends with `AssertRulesUnchanged`. All assertions are on the W-03 allow list (AreEqual, AreSame, IsTrue/IsFalse, IsNull/IsNotNull, Greater, LessOrEqual, AreNotEqual, Fail, Ignore, CollectionAssert.AreEqual).
- The premises are sound: the clip picture is present or absent, the clip is still playing, frames changed or stayed the same, spores were spawned inside the window, the Z count rose, and the recruit succeeded in the same World.
- The pool pre-fill trick (Burst 40 ambient, then Clear) is valid. `Clear` → `RemoveAt` puts the particles in `_spare` and the renderers in `_free`. 40 is below AmbientCap 48. If the room ever kept more than 40 alive, the test would fail (allocation). It would not pass falsely.
- The recorder sanity check and `Assert.Ignore` follow the BoardTickAllocTests pattern.

## Findings

### W-1 (medium): the clip cache invalidation on picture-key change is untested
- Location: BoardView.Effects.cs `ClipArtOf` (`ReferenceEquals(a.ClipArtKey, art)`); BoardFrameAllocTests W-1 cases.
- Problem: phase 2 appears only as a fixed premise (BossRoom `.Phase(2)`), and no test changes species during a clip. A mutant that drops the key check survives the whole suite (pre-review probe). With that mutant, a bellcrab boss would keep drawing `creature_bellcrab_attack` after phase 2.
- Impact: the code is correct today, but the AC's "rebuilt only when either changes" is guarded only for the clip name.
- Fix: add a case on a bellcrab boss, played and held: phase 1 attack clip → `SetBossPhase(2)` (or a hit across Phase2HpPct) → `Tick` → `AreSame(bank.Get("creature_bellcrab_p2_attack", f))`. Optionally add `SetSpecies` during a clip (clodpup to puddlit).

### W-2 (medium): the surviving `PlaceholderOf` ElementId mutant is not equivalent, so it is not acceptable as a permanent survivor
(This merges the pre-review findings contract-01, correctness-1 and tests-unity-2.)
- Location: BoardView.cs:261-264 `PlaceholderOf`; commit 2f731c8 "Surviving" note.
- Problem: BossPhaseListener.cs:41 changes `ElementId` (bellcrab goes electric to fire) without changing the species, World, boss or party flag, and BoardView.cs:722 copies it to the actor. Only the ElementId comparison rebuilds the placeholder. The commit says this is "not reachable without a fight", but the file already plays commands through `rig.Submit`, and boss phase rigs exist (Wp3FixTests).
- Impact: low in production, because the placeholder only shows without art. The W-3 AC is met as written. But the guard is unprotected and the mutation table states a wrong reason.
- Fix: add a NoArt case: a phase-1 bellcrab with low HP, a hero hit that crosses phase 2 (fixed Roll), Settle and Tick, then `AreSame(bank.Placeholder(32, ColorOf(fire), 'B', null))`. Then update the mutation table.

### W-3 (low-medium): pooled Z reuse after a rest fade-out is untested, and a docstring claim is not asserted
(This merges correctness-3 and tests-unity-1.)
- Location: BoardView.Status.cs:704-710 (FadeFrom, FadeAge, FadeFresh resets); BoardFrameAllocTests `A089_APooledZIconStartsLikeANewOne`.
- Problem: the test reuses only icons that ended by age. Only `SetResting(false)` sets `FadeFrom`, and `_zPool` is shared across actors. So if the reset were dropped, a hero's faded icon could be reused by a sleeping wild creature and appear faded or vanish. The mutant that drops `icon.FadeFrom = -1f` survives. The docstring also says each Z is "drawn as the bank's z picture", but the sprite is never asserted.
- Fix: in the test, call `SetResting(true)`, tick until 2 Zs exist, call `SetResting(false)` and tick past RestFadeSeconds. Then tick the asleep wild until its Z comes, and assert alpha 1 and a full ZLife. Assert the sprite, or drop the claim from the docstring.

### Note (no action in this task)
- A wall drip that lands on water still allocates (`AddFx` and `Ripple`, outside scope). This is recorded in the task note and needs a follow-up.
- Pooled Z GameObjects live until `_root` is destroyed. They are bounded by MaxZ times the number of sleepers at once, which is acceptable.

The code is correct and nothing visible changes. The three warnings are test-strength gaps around invalidation and reset paths, not behaviour defects. None is high severity. I recommend one follow-up developer task (tests only, `Tests/PlayMode/Board/`) for W-1 to W-3.

## Notes for the orchestrator
- **BoardView.Ambience.cs LiftOf/PictureLift: unchanged.** The only Ambience.cs change is `Emit` → the new private `RippleAfterDrip` (around line 439). Task 093 can change LiftOf without a conflict.
- ARCHITECTURE §14 has no rows for 087 to 093 (the last row is 086, line 595). Add them at the next contract sync.

## 계약 갱신 필요
- None. Every addition is private: `ClipArt`, `ClipArtOf`, `ClipFrame`, `_clipArt`, `TakeZ`, `PutZ`, `ZGlyph`, `_zPool`, `NewParticle`, `_spare`, and the Actor fields `ClipArtNow`, `ClipArtKey`, `ClipArtName`. `ClearZ` and `ResetStatus` stay private (static changed to instance). IC-21b and the IC-21 addendum need no update. Only the ARCHITECTURE §14 bookkeeping rows above are missing.
