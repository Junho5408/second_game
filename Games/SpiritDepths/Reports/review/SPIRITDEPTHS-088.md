# Review SPIRITDEPTHS-088: BoardView.Tick per-frame allocation removal

- Reviewer: code-reviewer
- Base: 4a29b82 · Head: 5f60594 (implementation commit 0d793e7)
- **RESULT: APPROVED_WITH_WARNINGS**

## Verification run

| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-088` | OK |
| `verify_core.sh SpiritDepths` | PASS (3614 passed, 0 failed) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Fake-engine PlayMode harness (pre-review copy, identical to HEAD), filter `Board` | pass 67 / fail 13 / skip 2. The 13 failures are the harness-stub failures that also fail at base (BoardLayerTests P40-P44, Wp3GapTests.P23_AC06). |
| Same harness, filter `BoardTickAlloc` at HEAD | 5/5 pass |

The real Unity GC.Alloc result is still unverified. Only the `unity-playmode` CI run can verify it (see W-5).

## Cache correctness (checked first)

I checked each cache by reading the code. I found no case where the cached result differs from what the old code drew.

- **The sprite bank is fixed for one BoardView.** `_sprites` is `readonly` and set in the constructor. `AppServices.Sprites` is assigned in one place only, `GameApp.Init` (GameApp.cs:232), right before `new BoardView(...)` (GameApp.cs:242). `PixelArtLibrary` cannot be changed after parsing: its constructor is private and sprites are added only inside `ParseFile`. ShotTour/BoardPoses only read the bank. Settings apply never reassigns it. 070 art loading (`SpriteBank.FromResources`) runs only in Init. `Has(key)` and `FrameCount(key)` therefore never change for a given key under one board. The developer's claim holds.
- **BaseKey/ArtKey.** The key depends only on SpeciesId and on `Boss && Phase >= 2`, plus `Has(p2)`, which is fixed per bank. I listed every place these inputs change: SyncCreatures (BoardView.cs:721-725), SetBossPhase (:198), SetSpecies (Moments.cs:444), Acquire/Release (the pool). All of them are covered by the species and phase2 comparisons. When the key is rebuilt, `ArtFrames` is reset.
- **IdlePicture.** The `Sprite[]` is sized by `FrameCount(key)`, which equals `s.Frames.Count`, the same count `SpriteBank.Wrap` uses. The wrap (`%`, made non-negative) is identical. Slot f holds `Get(key, f)`, which is what `Get(key, frame)` returned before. A missing key gives `Array.Empty`, so `_sprites.Get(key, frame)` still runs every frame. The "missing key recorded" behaviour is therefore unchanged: `NoteMissing` runs, and the `HashSet.Add` of a key already present allocates nothing. A sprite destroyed by `SpriteBank.Destroy` is Unity-null, so the `frames[f] == null` check fetches it again.
- **PlaceholderOf.** It checks all inputs of the old code: World (Content gives the element colour), ElementId, SpeciesId (the letter), Boss (the size) and Party (the outline). `PartyOutline` is `static readonly`. The `kept != null` check is Unity-null aware.
- **CachedLeafSprite.** `LeafSprite`'s name, and so the sprite cached by `FromPixels` (where the first call for a name wins), depends only on (palette, variant, frame). The old code returned the same sprite object for the same name, so slots keyed by palette and (variant, frame) are equivalent. A null result is not cached, so it is retried every frame, as before. Values outside 0..1 fall back to the uncached path.
- **TickTerrainFx lists.** They are cleared before use and after use. Re-entrancy is not possible: nothing in these loops calls back into TickTerrainFx.

## Mutation table (reviewer runs on the fake-engine harness + pre-review runs)

| Mutant | Killed by |
|---|---|
| `DotPixel()` → `Pixel()` (085 W-1, AC-3) | A088_ASteadyBoardTickAllocatesNothing(False, True) |
| `_fxCells` → `new List<Pos>()` | all 3 A088 alloc cases |
| `_doorsDone` → `new List<Pos>()` | all 3 A088 alloc cases |
| BaseKey cache disabled | all 3 A088 alloc cases |
| IdlePicture → `_sprites.Get(BaseKey(a), a.Frame)` | A088_ASteady(False), A088_APhaseTwoBoss |
| PlaceholderOf without the cache (`kept = null`) | A088_ASteady(True) |
| `CachedLeafSprite` → `LeafSprite` | all 3 A088 alloc cases |
| ArtFrames reset removed (pre-review) | A088_TheKeptPictureFollowsTheBossPhase |
| Species check removed from BaseKey (pre-review) | MomentTests.P33_AC01_AC02_Evolve |
| Palette check removed from the leaf cache (pre-review) | A088_TheKeptLeafPicturesFollowThePalette |
| **IdlePicture slot filled with frame 0** (`Get(key, 0)`) | **survives** (W-2) |
| **PlaceholderOf never remade** (`kept != null \|\| ...`) | **survives** (W-3) |
| Party or ElementId check removed from PlaceholderOf (pre-review) | **survives** (W-3) |

AC-3 and AC-4 (reverting any fix fails a test) are met in the harness. AC-5 ("existing tests stay green") is met literally, but the two cache-content mutants survive.

## Findings

### W-1 (medium): AC-2 is met only for the idle path; the clip path still builds strings per frame
- Location: `BoardView.Effects.cs:331` (HasClip), `:337` (ClipSprite: `SpriteKeys.CreatureClip(BaseKey(a), a.ClipName)`), `:355`; callers `BoardView.cs:442` (LungeAp), `:466` (ApplyTransform hop window), `:761` (ApplyActorSprite).
- Problem: on every frame of a run, attack, cast or faint clip, ClipSprite builds the clip key and `SpriteBank.Get` builds `key + "#" + f`. HasClip builds the key again in the hop window and on lunge frames. AC-2 names ApplyActorSprite and does not limit it to idle frames.
- Why this is not CHANGES_REQUESTED: `BoardView.Effects.cs` is outside this task's file_scope, so the developer could not fix it here. The task description (the 085 figure of about 850 B/frame) and AC-4 are about a steady idle board. The allocation existed before 088, so this is not a regression.
- Impact: CODING_CONVENTION §3 is still violated during clips (short-lived, but on every move).
- Fix: the Orchestrator opens a follow-up task with `BoardView.Effects.cs` in scope. Keep the clip key, the PixelSprite, the `Sprite[]` frames and the HasClip results per actor, keyed on (ArtKey, ClipName). Add a GC.Alloc test over a held run/attack clip (`HoldCreatureClip`). Alternatively, record in DECISIONS that AC-2 meant idle frames only.

### W-2 (medium): no test checks which idle frame the frame cache draws
- Location: `BoardView.cs:250` (IdlePicture slot fill); `BoardTickAllocTests.cs:195-199` (AssertDrawn runs only at IdleFrame 0).
- Problem: `frames[f] = _sprites.Get(key, 0)` freezes every creature's idle animation, and the whole suite still passes. I reproduced this: filter Board, only the 13 base stub failures. The tests count changes of `IdleFrame` (an int), not of the drawn sprite. Before 088, the drawn sprite came straight from `Get(key, a.Frame)`. The cache adds a new place where this can break.
- Impact: a regression that visibly breaks the "No visible change" AC would go undetected.
- Fix (in `Tests/PlayMode/Board/`, outside the alloc window): tick through at least one full idle cycle. After each tick, for each undecorated shown creature (the clodpup at (7,4), the hero, the phase-2 boss), assert `Assert.AreSame(bank.Get(board.ShownPictureKey(id), board.IdleFrame(id)), board.CreatureSprite(id))`. Also assert that a frame other than 0 was seen, so the check cannot pass vacuously.

### W-3 (medium): placeholder invalidation is untested (merges pre-review contract-04, correctness-1 and tests-unity-2)
- Location: `BoardView.cs:259-278` (PlaceholderOf).
- Problem: no test changes Party, ElementId, SpeciesId or Boss while art is missing. I reproduced that `kept != null || ...` (the placeholder is never remade) survives. Pre-review runs show the same for removing the Party check and for removing the Element check. These inputs do change on a live actor: a recruit sets `a.Party` (BoardView.cs:725), and SetSpecies sets SpeciesId and ElementId (Moments.cs:444-445). The code is correct by inspection. Every shipped species has art, so only missing or failed art reaches this path.
- Impact: a later edit could draw a stale outline, colour or letter, and no test would notice.
- Fix: add a test on the noArt rig (`art: db => PixelArtLibrary.Parse()`). Assert that `CreatureSprite(id)` is AreSame as `bank.Placeholder(14, SpriteBank.ColorOf(element.ColorHex), letter, null)`. Then (a) sync a world where the creature is on the party side → expect the `PartyOutline` placeholder; (b) call `SetSpecies(id, <species with another element and letter>)` → expect the new placeholder; (c) optionally, the boss flag (size 32). End the test with `AssertRulesUnchanged`.

### W-4 (low): pooled actors keep the last placeholder's World (pre-review contract-06)
- Location: `BoardView.cs:798-810` (Release); fields at `:957-963`.
- Problem: Release does not clear `Placeholder` or `PlaceholderWorld`, so the previous run's World stays reachable until the actor is reused. Correctness is unaffected, because the reference check misses and the placeholder is redrawn. This only happens when art is missing.
- Fix: in Release, set `a.Placeholder = null; a.PlaceholderWorld = null;`. This is a single-line fix to include in the W-2/W-3 follow-up.

### W-5 (low, Orchestrator action at settle): Ignored is not a pass (pre-review contract-02)
- Location: `BoardTickAllocTests.cs:133-134`, `:165-166`.
- Problem: if the recorder records nothing, the test calls `Assert.Ignore`, and the PlayMode job still passes. AC-3 requires the result to be "Passed, not Ignored". This first full `BoardView.Tick` zero-allocation test in Unity also measures real engine-side code (SpriteRenderer setters, transforms, ParticlePool) that the fake harness cannot see. A real-Unity allocation would make the test fail every time rather than intermittently. The scenario is deterministic: seeded FxRandom, fixed dt, no ambient emitter (a premise the test asserts), and the idle and leaf frame changes are asserted.
- Fix: when settling `unity-playmode`, confirm in the test-results XML or the log that `A088_ASteadyBoardTickAllocatesNothing(False)`, `(True)` and `A088_APhaseTwoBossTickAllocatesNothing` are `Passed`, and record that in the task note with the run URL. If any of them is Ignored → FIX_REQUIRED.

### W-6 (low): the mutation table was in neither the commit nor the task file (pre-review contract-05)
- Location: commit 0d793e7 message; task notes[0] ("10 mutants killed").
- Problem: the brief says the mutation table is in the report and the commit. It is in neither. Review 085 I-2 asked for the mutant list. My table above (reviewer and pre-review runs) now gives the audit trail for this task, so no further fix is needed here. Future developer reports should list the mutants and the tests that kill them.

## Test file conformance
- `Ui.ScreenSize` = 1280×720 is set in `Start`, before any frame. Asserts used: AreEqual, AreSame, Greater, IsTrue, IsFalse, IsNotNull, Fail, Ignore, CollectionAssert.AreEqual, StringAssert.Contains. All are on the W-03 allow list. Every test ends with `rig.AssertRulesUnchanged()`.
- The premises are asserted, not assumed: the shown count, the status displays, the 3 dots, the 2 front leaves, the lamp glow, no ambient spawn during warm-up, the phase-picture key, idle and leaf frame changes inside the measured window, both grass variants and nine kiln leaves.
- The tests stay robust under real Unity. String and `.name` access (`Leaves()`, `sprite.name`) and `GetComponentsInChildren` run only outside the measured windows. In the palette test, the old kiln renderers whose `Destroy` is deferred are excluded through the `kiln` set.
- The `AllocSamples` recorder pattern is the same as in HudFollowUpTests W8 and StatusLookAllocTests.
- The choice of dazed + empowered instead of the AC's "e.g. dazed + asleep" is justified, because asleep creates its Z icons as new objects by design. Empowered draws only a glow (`OutlineOf`, a cache keyed by sprite) and bursts once when added, not every frame. The dazed dots are asserted to be drawn throughout.

## 계약 갱신 필요
None. Every new member is private: `CachedLeafSprite`, `IdlePicture` and `PlaceholderOf`, plus the fields of the private nested class `Actor`. No public API changed.

## Required follow-up (Orchestrator)
1. Follow-up developer task (scope: `BoardView.Effects.cs`, `BoardView.cs`, `Tests/PlayMode/Board/`): W-1 clip-path caching plus a held-clip alloc test; W-2 and W-3 cache-content tests; W-4 Release clear.
2. At settle: the W-5 check of the results XML for the 3 measuring cases.
