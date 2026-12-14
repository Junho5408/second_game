# Review: SPIRITDEPTHS-073: 063 후속 시험 보강 (클립 세트 완비·클립 색 규칙·전 종 투어 장면·대체 경로 시험 전제) + 리뷰 062 W-9

- Reviewer: code-reviewer (round 1)
- Base: 3132a1b → HEAD 4ca19d8 (impl commit fba260c)
- **Result: CHANGES_REQUESTED** (one required fix, F-1; everything else passes or is a doc/contract sync)

## 검증

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-073` | OK |
| `verify_core.sh SpiritDepths` | PASS 3515/3515 (the new `P17_AC01_TheCreatureClipSetIsComplete` and the extended `CONTENT14_BodyColourIsTheElementColour` are included) |
| `check_meta.py Games/SpiritDepths/Unity` | OK (no new files) |
| Python probe: replayed `SpriteBank.Squash` on the shipped `creature_clodpup` frames | frame 0: opaque span 14, drawn at 70/75/80 % = 10/11/11. frame 1: span 13, drawn = 9/10/11. The test expects `RoundToInt(full·0.75)` = 10 ±1, so all of them pass (see F-1) |
| Unity | not available here. PlayMode/EditMode results come from the Unity CI items (`unity-*`) after the fix |

I also checked the following:
- **API existence:** every member that the diff uses exists with a compatible signature. Examples: `Banner.Showing/Queued/Kind/Lines/EndNow`, `BossBanners.DefeatKind`, `BoardView.ShownPictureKey/CurrentClip/IsFacingLeft (bool?)/CreatureSprite/IdleCycle/IdleFrame/HoldCreatureClip/SetFacing`, `SpriteBank.ArtFiles/ResourcesFolder/Squash`, `JsonValue.MakeObject/MakeArray`, `PixelArtLibrary.ParseNamed`, `AppOptions.Art`, `AppRig.Settle/Db`, `FxRig.Start(..., clipLessArt)`, `PutSpec.Phase`, `ClipPlanner.MeleeSeconds/MeleeImpact/FaintSeconds`, `EventPlayer.BossFaintSeconds`, `CameraRig.ZoomFor` and `UiZoom.BoardSafeArea`.
- **Name clashes (060 lesson):** the new `using SpiritDepths.Core.Media` / `Core.Json` lines add `MediaSet, MediaValidator, SpriteKeys, PixelSprite, PixelArtLibrary, JsonValue, JsonReader, JsonWriter, JsonKind, Tone, Waveform, …`. None of these names exists in `UnityEngine`, and no type name is defined in two game namespaces (I scanned all `.cs` files). `Rect` in CreatureClipTests is `UnityEngine.Rect`, and no Core type has that name.
- **`?.` on Unity objects (060/046 lesson):** `_s.Banner?.EndNow()`: `Banner` is `public sealed class Banner : IUiLayer` (Fx/Banner.cs:23), a plain C# class, not a `UnityEngine.Object`, so the `?.` is allowed. `app.Services.Player?.FinishAll()` and `Prepare?.Invoke` are also plain C# objects. I found no new `??`/`?.` on a `UnityEngine.Object`.
- **W-03 allowlist:** the diff uses `Assert.IsEmpty/AreEqual(+delta)/IsTrue/IsFalse/IsNull/IsNotNull/Greater`, `CollectionAssert.AreEquivalent/AreEqual/AreNotEqual`. All of these are on the list.
- **Fingerprint rule:** `P17_AC05_EveryPictureOnItsStrikeAndFaintFrames` ends with a `Fingerprint()` comparison. `P06_AC01_AC02`, `P15_AC05` (`AssertRulesUnchanged`) and `R2_…` (`AssertRulesUnchanged`) keep their checks.

## Spec checks

| Item | Spec | Verdict |
|---|---|---|
| (1) P-17 AC-01 / 063 AC-1 | the DS-33 set must be complete | Passes. Literal 68, then `MissingInSet` must be empty. The test fails if one clip is dropped. |
| (2) CONTENT §14 for the clips | element colour is the body colour in every frame | Passes. `AssertPictureColours` iterates `SpriteKeys.ClipNames` (idle + 4), and `Sprite(id)` fails on a missing id. Phase 2 is fire. |
| (3) P-15 AC-05 (clip-less) | 0.15 s → 75 % (16 → 12 ap) | The premises are right: clip-less art, two frames, no `_faint`, and the fainting creature is the clodpup. **The height check cannot detect a wrong ratio → F-1.** |
| (4) P-06 AC-01/02 | "기본 대기": [0,0,0,1] at 2 fps, a 2.0 s cycle | Passes. `DefaultIdleArt` strips `fps`/`seq` from the creature pictures and drops the DS-33 clips. The premises cover 2 frames, Fps 0, Sequence null and `IdleCycle` 2.0. The ACs explicitly cover the default idle, so the stripped art is the correct premise. |
| (5) P-17 AC-05 every picture | shot coverage of 063 AC-2 | Passes. There are 14 small species (7 per row, rows 1/3 strike, 11/13 faint) and 3 boss pictures (rows 5/9 at x 3/7/11). Corners are at dx²+dy² = 72, which is still inside the R-004 sight radius. The vertical extent at Z = 2 is ±208 px, inside the 600 px safe area, and the bosses' 32 px half-cell overhang leaves free rows. The test compares each picture pixel-exactly with the bank frame (attack 1, faint last), checks facing right, checks 17 strike and 17 faint pictures, and runs through `ShotTour.PreparePose` and then 10 frames. |
| ShotTour bug (HoldsClips) | P-17 AC-05 shot shows the held clips | This is a real bug fix. Before 073 the tour's `FinishAll` ended the clips that `HoldCreatureClip` held. `P17_AC05_TheCreatureClipsScene` now goes through `PreparePose` and asserts `HoldsClips`, so it would fail without the flag. Both clip scenes call `FinishAll` themselves before they hold. |
| W-9 (P-22/P-23) | no boss banner over the P-23 curtain or big line | Passes against the task AC. `EndNow` in `StartDefeat` removes `_big`, `_old` and `_queued` (stage banners are not affected; a stage banner cannot be up at a defeat). The test adds a premise (the moundmother defeat banner is still showing when the hero falls), checks `!Showing && !Queued && Lines.Count == 0` at the defeat start, and then runs `AssertNoMossNoBanner` on every frame (it no longer passes `noBanner = false`). The banner would still be up without the fix, so the test fails without it. The design wording is still open, see W-3. |

## Findings

### F-1 (medium, **required**): `P15_AC05_TheGeneratedSquash` cannot detect a wrong squash ratio, so task AC-1 is not met
- **Location:** `Unity/Assets/Game/Tests/PlayMode/Board/HpBarFaintTests.cs:456` and `:462`
- **Problem:** The test measures `DrawnHeightAp` (opaque-row span) on the clip-less clodpup and accepts `RoundToInt(full × 0.75) ± 1`. The clodpup does not fill the full 16-row height: its opaque span is 14 rows on frame 0 and 13 rows on frame 1. With the nearest-row squash (`SpriteBank.Squash`: `nh = Math.Round(h·p/100)`, `src = floor((y+0.5)·h/nh)`, bottom fixed), I measured:
  - frame 0: 70 % → 10, **75 % → 11**, 80 % → 11; expected 10 ± 1 → all three pass
  - frame 1: 70 % → 9, 75 % → 10, 80 % → 11; expected 10 ± 1 → all three pass

  The correct 75 % on frame 0 is already 1 ap off the expected value, so the tolerance cannot be removed as the test is written. The developer's own task note confirms that the 75→80 mutation survives. P-15 AC-05 states an exact value (16 ap → 12 ap), and that value is never checked.
- **Impact:** Task AC-1 says each new or changed test must fail when its rule is broken, and this test does not. A regression of the P-15 squash ratio (70 %, 80 %, wrong rounding) would pass CI. Item (3) exists precisely so that this test proves the generated squash.
- **Fix (one of):**
  1. *(preferred, the AC's literal case)* Run the test on a synthetic clip-less library where `creature_clodpup` (or the fainting species) has two 16×16 frames with **all 16 rows opaque** and no `_faint`. Build it the same way as `ClipTests.DefaultIdleArt` / `ShippedArt` and pass it through `AppOptions.Art`. Assert `DrawnHeightAp == 12` at 0.15 s and `== 8` at 0.25 s with **delta 0**, using spec literals. A 70 % squash gives 11 and an 80 % squash gives 13, so both mutations fail.
  2. Keep the clodpup, but compare the drawn sprite **pixel-exactly** with `bank.Squash(bank.Get("creature_clodpup", <idle frame shown at the faint start>), 75)` and `…, 50`. Sample outside the white-flash windows (0.00–0.05 s and 0.10–0.15 s) or compare the silhouette. An opaque-span comparison is not enough: 75 % and 80 % give the same span (11) on frame 0.

  Keep the existing premises in either case. In the completion report, add break-the-fix evidence that the 75→80 and 75→70 mutations now fail.

### W-1 (low, contract sync, architect): public additions beyond IC-18
- `ShotPose.HoldsClips` (ShotPose.cs:22) and `public static string ShotTour.PreparePose(GameApp, ShotPose)` (ShotTour.cs:163) are not in IC-18. 062's `KeepsStage` is also still missing there. IC-18 describes `Begin` only as "Prepare → 대기 → capture". IC-21j does not tell later scene authors (064 `tall_grass`, 066 `floor3`/`floor7`) that a clip-holding scene must set `HoldsClips` and must call `FinishAll` itself before it holds clips. ARCHITECTURE §14.4/§14.5 has no 073 row. This is not a code defect.

### W-2 (low, design and contract sync): the `creature_clips_all` scene is not in PRESENTATION §0.4 or IC-21j
- `BoardPoses.cs:28,47`. The task required this scene, and §0.4 lets implementation tasks add scenes, so the code is correct. But the screenshot eye check has no design row to judge it against. §0.4 and P-17 AC-05 name only `creature_clips`.

### W-3 (low, design gap → game-designer + DECISIONS): defeat start ends a boss banner with no fade
- `TransitionDirector.cs:577-580`. The task AC asks for this behaviour, and the code and test match it. But no design or contract text states the rule:
  - P-22 rule 1, §1.5, IC line 3893 and AD-85 say only window-opening input (after FinishAll) or a screen or floor change clears a boss banner.
  - PRESENTATION line 695 ("큰 배너는 한 번에 하나 … 이전 것은 0.20초 동안 사라진다") could also be read to mean that the earlier banner fades over 0.20 s when the P-23 big line arrives at 0.60 s.

  The game-designer should state the rule in P-23 (0.00 row) and P-22 rule 1. The Orchestrator should record it in DECISIONS. The architect then syncs the IC-21i defeat bullet, the `Banner.EndNow` comment and AD-85.

## Pre-review findings: disposition
- contract-1 → kept as W-1.
- contract-2 → kept as W-2.
- contract-3 → kept as W-3, including the verifier's point about line 695.
- correctness-1 and tests-unity-1 → **merged into F-1**. They describe the same defect. I reproduced both with my own probe.
- Nothing dropped. I found no additional defects: no compile risks (API, name-clash and `?.` checks above), no allowlist violations, and no scope issues.

## 계약 갱신 필요 (Orchestrator → architect / game-designer)
1. **IC-18 `ShotPose`:** add `public bool KeepsStage` (062) and `public bool HoldsClips` (073), with their tour semantics. `HoldsClips` means: no `FinishAll` after Prepare, the fader still settles, the app clock runs, and the Prepare must call FinishAll itself before it holds clips.
2. **IC-18 `ShotTour`:** add `public static string PreparePose(GameApp app, ShotPose pose)`. Order: Prepare → fade settle (≤ `SettleFrames`) unless KeepsStage → one `InputFrame.Empty` frame → FinishAll unless KeepsStage or HoldsClips → `Ui.Refresh` → returns `DescribeState`. It throws `InvalidOperationException` when app or Services is null and `ArgumentNullException` when pose is null. Update the `Begin` text to match.
3. **IC-21j:** add the `creature_clips_all` row (073, `Scripts/Gameplay/BoardPoses.cs`) and the scene-author rule from item 1. **PRESENTATION §0.4:** add a `creature_clips_all` row (13×13 known room, Z = 2, 17 pictures: attack frame 1 in the top half, faint last frame in the bottom half, facing right; P-17 AC-05 / 063 AC-2; task 073).
4. **P-22 rule 1 / P-23 0.00 row** (game-designer): at the defeat start, a leftover boss banner (shown or queued) ends on that frame with no fade, and small notifies stay until the result screen. Then sync IC-21i (defeat bullet), the IC `Banner.EndNow` comment ("also at the P-23 defeat start, 073") and AD-85.
5. **ARCHITECTURE §14.4:** add a SPIRITDEPTHS-073 row.

## Required for re-review
- F-1 only. W-1 to W-3 are doc and contract sync and do not block this task.
