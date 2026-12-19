# Review — SPIRITDEPTHS-086 (계약 동기화 14)

- Reviewer: code-reviewer
- Round 1. Diff: base 992c584 → dccf18f (commit 2e80e52 holds the docs; dccf18f is the status change). Branch: worktree-agent-a16d243ca1c3fa4e0
- Result: **CHANGES_REQUESTED** (one required fix, R-1. The other findings are small and should be fixed in the same round.)

## Verification run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-086` | OK |
| `git diff 992c584 --stat` | only `Docs/tech/{ARCHITECTURE,CODING_CONVENTION,DATA_STRUCTURE,INTERFACE_CONTRACTS}.md` and the task's own file. **No design doc was changed.** |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (3614/3614). The change is docs only. |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff c0c0148..HEAD -U0 -- Scripts Core`: every added `public`/`internal`/`protected` declaration (773 lines) grepped by name against INTERFACE_CONTRACTS.md | Every new public name is in the contracts. Unlisted: the fields of private nested types (not contract, as the doc says), protected overrides (`AlwaysRebuild`, `CanOpen`), and four HudLayer internals (`Services`, `ModalOpen`, `Num`, `Number` — W-4). |
| Removed or changed declarations since c0c0148 (`^-\s*public`) | All are in IC-21o "지운·바뀐 멤버" (grep: 0 callers left; 12 `HandleWindowInput` overrides). Two exceptions: `HudLayer.Key.Of`, which is private (W-3), and `WindowLayout.SideColumn`, which keeps its signature but changed its meaning (W-9). |

## What I checked against the code (file:line, all match unless stated)
- **IC-13 `StepOf`**: SessionTestHooks.cs:33-42. Accepted/Reject/AutoStop/State and the copied events match. The exception order is ambiguous (W-6).
- **IC-20a Autotile**: Autotile.cs:15-30 constants. :105-128 FloorVariant/FloorDecoration/Alt/GrassVariant/WallDecoration (the 40/80/95 thresholds, `>>12 %4`, `>>20 &1`, `>>8 %100 ≥ 8`, `>>24 %2`). :135-172 HasBakedEdge (luma `<` check = "darkest or equal") and WithoutBakedEdges.
- **IC-20b rule 6**: MediaValidator.cs:451-458 has the 26 names, in the documented order. 12 + floor_2 + 4 deco + spring_stone + 2 grass + 6 door = 26. RegionPalettes (:150-161) dedupes by palette in definition order. One error per tile id (`break`, :481). The error text matches :480-481 exactly. The rule runs last in the art checks (:83). The frame index base is not stated (W-5).
- **IC-21d**: step 0 = GameApp.cs:106-111. 3c = InputRouter.cs:303-312 plus `HandleScreen` :271-275 plus `BareReleaseToModal` :687-688. 3e = :676-688. 3g falls through to h/i = :340-343, `ZoomInput` :252-259, `StepZoom` save :262-268, `IsZoomKey` :757-763. Drag = `Process` :148-168, `ArmDrag`/`UpdateDrag` :176-243, `DragThreshold` :245 (8 × max(1, zoom), `> threshold + 1e-3`). F4 = :830-846. `SfxReject` :897. Search pulse = :880-894, 923. The W-2 `Player.Tick(0f)` is :820-826. Step 6 = GameApp.cs:130-140 and `SetMapSize` :397.
- **IC-21g CameraRig**: CameraRig.cs:69-251. The `ZoomOffset` set clamps to −1..+1 and snaps (:124-132). StepZoom rules :140-156. The transition animates only with a target and a screen (:164). Pan clamp is [−4, W+4] × [−H−4, 4] (:208-228). `EndPan` touches only `Panning`. `WorldPerPixel`, `CellAt` (pixel-rounded position, no shake), `FocusAt`. InputReader.cs:60 uses `CameraRig.CellAt`.
- **IC-21g depth**: BoardLayers.cs:3-11. BossOrder = Item−5 (Ambience.cs:46), shadow BossOrder−1 (:218). FeetRowOrder BoardView.cs:423-428. SetActorOrder :432-441. KeepOverlayDepth :409 and Status.cs:614-620. OverlayZ −0.00002, IceOverlayZ −0.00004, internal LiftOutlineZ −0.00001 (Status.cs:591-605). LeafOrder/LeafZ −2 (Terrain.cs:623-626). Spike frame logic (Terrain.cs:358-379, SpikePeakFrom 0.9 :408). The order agrees with the merged 084 design (PRESENTATION:1240): body < cast-fallback outline < tint/glow/recruit < ice. P-37 in ARCH §15.5 uses the same wording as 084 (PRESENTATION:136).
- **IC-21h**: the HudLayer.Pool.cs:28-58 reset list has exactly 20 fields, which equals the 20 fields of `UiItem`. SkillInfoWindow Order 360 / non-modal / `Lines` null when closed (:39-55). TooltipLayer Order 950, constants, `Shown` (:29-61). WindowBase.cs:78-95. ModalChrome. The LogLayout, ChromePiece/UiChrome/NineSlice signatures match their files. `HoldRestButton` = `UiNames.HudBtnRest` "hud-btn-rest". The IC-18 "항목 수명" list of Refresh callers matches a grep (GameApp :138/:172/:287, UiRoot :213/:273, ShotTour and pose files).
- **IC-21i**: BossBarLayer.cs `ShownHp` :131-139. The cut is `FrameNumber + 1`, or the same frame under FinishAll (:254-272). The no-defeat-clip case is :254-260. `AppServices.FrameNumber`/`Frame` have `internal set` (AppServices.cs:134-138).
- **IC-21o**: ScreenFlow :80-106 and :282-375. `PresetStarter` is internal and does not touch the greeting, sound or crossfade. TitleScreen constants, art ids and fallbacks (6×6 #FFD98A diamond :448/:258, logo `UiFont.Banner` = 16 up). StarterScreen `BrightnessAt`/`HopAt`/`BottomColour` (:95-117). ScreenPoses :38-73 (internal static class). ParticlePool `SparkleFrameAt` :89-93. ParticleSpec has 9 statics plus `WithSpeed`/`Named`.
- **075 N-1/N-2**: the catch-all row names every group in full, and the names exist (WindowTexts.cs:88-92, ClipPlanner.cs:82-86, EventPlayer.cs:45-46/:70-72, BoardView.Effects.cs:52/:62-69). The AppServices owner includes 059. IC-21i has "(보통 속도 1.00초)" and the FinishAll exception.

## AC coverage
| AC | Verdict |
|---|---|
| 1 (075 N-1/N-2) | met |
| 2 (066) | met, except that the DS-33 "고르는 규칙" is wrong next to springs (R-1). The E-4 and Front contents from review 066 were not carried over (W-10). |
| 3 (077/081) | met |
| 4 (076/079) | met (W-5, W-6 are wording) |
| 5 (080) | met |
| 6 (068) | met |
| 7 (completeness and code match, no design edit) | Not fully met. R-1 is a new statement that does not match the code or the design. W-3 and W-4 are self-contradictions and omissions in the completeness list. No design doc was edited. |

## Required fix

### R-1 (medium) — DS-33 "고르는 규칙" and the FloorVariant(Pos) comments leave out the spring-stone override
- **Where**: DATA_STRUCTURE.md:655 (DS-33 "고르는 규칙"). Also INTERFACE_CONTRACTS.md:3174 (IC-18 `BoardView.FloorVariant`) and :4393 (IC-21g `FloorVariant`).
- **Problem**: The new rule says that every floor cell draws `floor_0/1/2`, or `floor_0` + `floor_deco_<i>`, according to `FloorVariant(h)`. The code does something else (BoardView.Layers.cs:589-595). A `Tile.Floor` cell whose 8 neighbours include a **known** `Spring`/`SpringDry` (`SpringNear`, :704-715) draws `spring_stone` (missing → floor_0), with no variant and no decoration. `FloorVariant(Pos)` (:161-165) still returns the hash value 0..3 there. The design says the same as the code: PRESENTATION P-46 "샘 둘레 … 샘돌 바닥", AC-03 (PRESENTATION:1187/1192).
- **Impact**: The new tech statement contradicts both the code and PRESENTATION P-46. The IC-21 header says that when the tech docs differ from the design, the tech docs are wrong, so the implementer must stop. A test that maps `FloorVariant(p)` → `TilePieceAt(p, …)` (P-46 tests) fails next to a spring.
- **Fix**: In DS-33, state the order. (1) A floor cell with a known spring or dry spring at Chebyshev distance 1 → `spring_stone` (missing → floor_0), no variant and no decoration. (2) Otherwise `FloorVariant(h)` as written. In both `FloorVariant(Pos)` comments, add that the value is the hash variant and is not what is drawn on spring-stone cells. Alternatively, change the code in a developer task, but the docs follow the code here.

## Warnings (small — fix them in the same round where you can)

- **W-1 (low, consistency-1)** — IC-18 "P15 계약 메모" Order table, INTERFACE_CONTRACTS.md:3473-3491. The table says that values between bands are contract too, but it has no rows for 360 `SkillInfoWindow`, 895 `TransitionDirector` or 950 `TooltipLayer`. All three are in the code (SkillInfoWindow.cs:39, TransitionDirector.cs `LayerOrder`, TooltipLayer.cs:56). 950 is above the P12 error screen (900, ErrorScreenLayer.cs), and nothing says whether that is intended. **Fix**: add the three rows. For 950, state whether it is meant to be above the error screen.
- **W-2 (low, consistency-2)** — ARCHITECTURE.md:230 §6.1 still says the decoration stream is "Runtime만 사용(타일 변형)". DS-33, IC-21a and IC-21o say it is no longer used (grep: no `Cosmetic` under Scripts). **Fix**: mark the stream as reserved: "Core defines it, Runtime has not used it since 066 (`Autotile.CellHash`)".
- **W-3 (low, consistency-3 + testability-07)** — IC-21o. ① The HudLayer row and "지운·바뀐 멤버" list `HudLayer.Key.Of(...)` as a changed member, but `Key` is a `private readonly struct` (HudLayer.cs:481, also private at c0c0148). That breaks the section's own rule that private nested types are not contract. ② The not-contract list names nested types that do not exist: `FlightState`, `Beam` and `Ring`. The real names are `Flight` (Moments.cs:799), `BeamFx` (:812) and `BoxRing` (Terrain.cs:892). **Fix**: drop `Key.Of` from both places, or mark it "private, 참고만", and correct the three names.
- **W-4 (low, AC 7)** — The HudLayer internals `Services` (HudLayer.cs:88), `ModalOpen` (:158 — private at c0c0148), `Num(int)` (:397) and `Number(...)` (:420) appear neither in the IC-21o table nor in its "internal 도우미 … 계약 아님" list, and the task notes do not list them as omitted. **Fix**: add them to the exclusion list.
- **W-5 (low, testability-04)** — IC-20b rule 6 error text. `frame <n>` does not say whether n counts from 0 or 1. The code uses the 0-based frame index (MediaValidator.cs:474-481). **Fix**: write "`<n>` = 0-based frame index". I do not take the DS-33 summary-wording part of the pre-review finding: DS-33 cites IC-20b 6, and both IC-20b ("세트가 완전한지와 상관없이") and IC-20a ("이하") are exact.
- **W-6 (low, consistency-7)** — IC-13 `StepOf` comment, INTERFACE_CONTRACTS.md:2170-2171. The list reads as if the element check comes before the state check. The code checks in this order: null array → `ArgumentNullException`, then undefined state → `ArgumentOutOfRangeException`, then the first null element → `ArgumentException("event <i> is null")` (SessionTestHooks.cs:35-40). **Fix**: state that order.
- **W-7 (low, consistency-6)** — IC-21g "같은 줄 안의 깊이", AD-89 and CONV §3 use the names "들어올림 외곽선" and "동료 맞이 외곽선". The 084 design (PRESENTATION:131/:1240) calls them "시전 대체 외곽선(P-17)" and "영입 외곽선", and IC-21g itself uses "들어올림" for the P-49 lift. **Fix**: use the design names and keep the code names in brackets, for example "시전 대체 외곽선(P-17, `CastOutlineShown`; 코드 `LiftOutlineZ`)" and "영입 외곽선(`RecruitOutlineAlpha`)".
- **W-8 (low, consistency-5)** — The ARCHITECTURE.md §14.4 SPIRITDEPTHS-075 row (:581) still says "REVIEW(1회차 수정)". 075 is COMPLETED (task file, IC-21 header "075 병합 c0c0148"), and the rows around it were updated in this change. **Fix**: set it to "COMPLETED(086 기준)". Note: the 084 row says "ASSIGNED(086 기준)". That is true on this branch, but 084 is now merged and COMPLETED, so the Orchestrator should update it when merging.
- **W-9 (low, new)** — `WindowLayout.SideColumn(w, h)` kept its signature, but 067 changed what it means. It now returns `UiLayout.Hud(w, h)[UiNames.HudGuide]` (WindowLayout.cs:135), the P-60 guide column. The IC-18 comment (INTERFACE_CONTRACTS.md:3443) and AD-61 still say "경험치 막대 아래 ~ HUD 로그 위". **Fix**: add it to IC-21o "지운·바뀐 멤버" and correct the IC-18 comment.
- **W-10 (low, coverage-2)** — Two items from review 066's "계약 갱신 필요" list were not carried over, and the task notes give no reason. ① E-4: an unknown cell below a wall counts as a wall for face/top pieces, the top mask and the face-fog rule. Eaves and P-41 contact shadows use only known walls (BoardView.Layers.cs:469/:689; 084 PRESENTATION:1118/:1137). The IC-21g fog paragraph (:4424) states the face rule without this. ② What stays in `Front`: eaves and door lintels, and the overhead HP bars at `Front−3/−2/−1` (BoardView.Effects.cs:730-732). The BoardLayers comment now describes the Creature band and the leaves only. **Fix**: add one note after the fog paragraph and extend the BoardLayers comment.
- **W-11 (low, testability-06)** — The IC-21o header calls the listed members, internals included, "시험이 기대도 되는 표면". But the Runtime assembly has no `InternalsVisibleTo` (the only ones are in Core/AssemblyInfo.cs). So `PresetStarter`, `LiftOutlineZ`, `ScreenPoses`/`BoardPoses` and the internal setters cannot be reached from the test assemblies. The IC-21n BoardPoses row's "같은 어셈블리의 시험만" is also wrong for the same reason. AD-89 depth can in practice only be tested through the child GameObject names `StatusTint`, `StatusGlow`, `IceOverlay`, `Outline`, `RecruitOutline` and `spike` (FxArtTests.cs:303-324), and no contract names them. **Fix**: say that Runtime internals are not test-reachable (tests go through public reads or `ShotTour.PreparePose`). List those child names in IC-21g as the observable surface.
- **W-12 (low, testability-05)** — IC-21o, TitleScreen/StarterScreen. The pure test functions are listed without their edge conventions. `DropProgress` returns −1 when no drop falls, and drop k ≥ 1 falls during [1.6k − 0.40, 1.6k), so the first lands at 1.6 s. `SinceLanding` is +∞ before 1.6 s. `LayerOffset` returns 0 for a bad layer or height. `HopAt` is 0 outside [0, 0.15) and for ±∞ (StarterScreen.cs:107); the formula as written would go negative after 0.15 s. **Fix**: add one clause per function. I drop the BottomColour part: the element colour × 0.35 can be derived from PRESENTATION §1.3 and the CONTENT element colours.
- **W-13 (low, testability-08)** — IC-21g "확대·끌기" ②. The transition plays only when the rig has a target and a screen size (CameraRig.cs:164). `Snap` ends a running transition (:343-349), and so does a changed `SetScreen` (:259-272). **Fix**: add one sentence.
- **W-14 (low, consistency-4)** — The IC-18 `InputFrame` comment (:2916) still names `BoardView.ScreenToCell` as the source of the cell. Since 068 the cell comes from `CameraRig.CellAt`, with `ScreenToCell` only as the fallback when there is no rig (InputReader.cs:60-64). IC-21a has no superseding row. **Fix**: add an IC-21a row or a note on that line.
- **W-15 (low, consistency-8)** — In CODING_CONVENTION.md:145, "그 파일을 작업 범위에 넣는다" sits right after the test name, so "그 파일" can be read as the test file. **Fix**: name `Scripts/UI/Hud/HudLayer.Pool.cs`, as IC-21h does.

## Pre-review findings — my verdict
I checked every pre-review finding against the code.
- I confirmed all of them. testability-01 is R-1 (I raised it to required: it contradicts the design and breaks AC 7).
- For testability-04 I accept only the frame-index part.
- For testability-05 I drop the BottomColour part.
- consistency-3 and testability-07 overlap, so I merged them into W-3. I added the missing `Services` and `Number` to W-4.
- New findings from this review: W-9 (`SideColumn` meaning) and the IC-21n BoardPoses part of W-11.

## Checklist
1. Spec/AC: R-1 is the only statement that does not match. Everything else I checked matches the code (see above).
2. Conventions: the change is docs only and stays inside `Docs/tech/`. No design doc was touched.
3. Boundaries: n/a.
4-6. n/a (docs).
7. Could it break something? A developer or tester who follows DS-33 next to springs would get it wrong (R-1). Nothing else misleads.
8. Tests: n/a. Some test-surface edge cases are thin (W-11, W-12, W-13).
9. Can the next task work without guessing? Yes, except for floor cells next to a spring (R-1). The other gaps are low.

---

# Round 2 (re-review after fix round 1)

- Reviewer: code-reviewer
- Diff: `git diff 569fecd HEAD`: cd4acfd (the docs fix) and 6b9a2d9 (status). Only `Docs/tech/{ARCHITECTURE,CODING_CONVENTION,DATA_STRUCTURE,INTERFACE_CONTRACTS}.md` and the task file changed.
- Result: **APPROVED_WITH_WARNINGS**

## Verification run (round 2)
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-086` | OK |
| `git diff --stat 992c584 HEAD -- Games/SpiritDepths/Docs/design` | empty: no design doc was changed |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (3614/3614). The change is docs only. |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

## Round-1 items: checked against the fix diff and the code
| Item | Status | Evidence |
|---|---|---|
| R-1 | resolved | DS-33 (DATA_STRUCTURE.md:655) gives the order: ① spring stone first, ② FloorVariant otherwise. This matches BoardView.Layers.cs:589-601 (case Tile.Floor → `SpringNear` → `spring_stone` ?? floor_0, break before FloorVariant) and SpringNear :704-715 (8 neighbours, centre excluded, `Known(q)`, Spring/SpringDry). The FloorVariant(Pos) comments in IC-18 and IC-21g now say "hash variant, not the drawn piece", and that matches :161-165. |
| W-1 | resolved | Order rows 360 SkillInfoWindow, 895 TransitionDirector (TransitionDirector.cs:48) and 950 TooltipLayer (TooltipLayer.cs:56) are in. I checked the claim that no tooltip shows over the error screen. ErrorScreenLayer.Build (:30-39) adds one full-screen Panel with no Tooltip and no ClickThrough. TooltipLayer.TargetAt (:154-165) scans from the top and returns the first non-pass-through hit, which is that panel, so the tooltip text is null. Only 950 is above 900. The claim is correct. |
| W-2 | resolved | Cosmetic row: Core defines it (StreamKind `Cosmetic = 4`). It is a reserved stream that Runtime has not used since 066. Grep finds no use under Scripts. |
| W-3 | resolved | `Key.Of` is removed. The private `Key` is in the not-contract list. Nested names checked: Flight (Moments.cs:799), BeamFx (:812), BoxRing (Terrain.cs:892). |
| W-4 | resolved | `Services`, `ModalOpen`, `Num` and `Number` are listed as internal helpers that are not contract. |
| W-5 | resolved | `<n>` is 0-based (MediaValidator.cs:474-481). |
| W-6 | resolved | StepOf order is null array → undefined state → first null element ("event <i> is null"). This matches Core/Testing/SessionTestHooks.cs:36-40 exactly. |
| W-7 | resolved | "시전 대체 외곽선(P-17)" and "영입 외곽선" are used, with the code names in brackets, in IC-21g, AD-89 and CONV §3. The order matches. Note: the "PRESENTATION P-49 — 084" citation resolves only once this branch sits on a main that contains 084 (see W2-3). |
| W-8 | resolved | The 075 row is COMPLETED(086 기준). The 084 row is COMPLETED (main). |
| W-9 | resolved | The new SideColumn meaning (UiLayout.Hud[HudGuide], ClickThrough) is in IC-18, AD-61, the P15 paragraph and IC-21o. It matches WindowLayout.cs:131-135. The neighbouring lines are W2-1. |
| W-10 | resolved | The E-4 note matches ShapeWall/KnownWall/IsEave (Layers.cs:686-699). The Front contents are listed. |
| W-11 | resolved | The only InternalsVisibleTo is in Core/AssemblyInfo.cs:5-6 (grep). IC-21o, the BoardPoses row and the new IC-21g bullet "test-observable surface" (child names, `"Fx " + tag`, `FxCount`) are correct. |
| W-12 | resolved | The edge conventions for LayerOffset, DropProgress, SinceLanding, BrightnessAt and HopAt match TitleScreen.cs:133-157 and StarterScreen.cs:95-109. |
| W-13 | resolved | Zoom transition: it runs only with a target and a screen. Snap ends it, and so does a changed SetScreen. |
| W-14 | resolved | The InputFrame cell comes from `CameraRig.CellAt(gui)`, with ScreenToCell used only when there is no rig (InputReader.cs:58-64). |
| W-15 | resolved | CONV §3 names `Unity/Assets/Game/Scripts/UI/Hud/HudLayer.Pool.cs` for the file_scope. |

I agree with the independent checker on every round-1 item. I found no new contradiction between the tech docs, and none between the tech docs and the design docs, which are unchanged.

## New findings (warnings only, none blocks)
### W2-1 (low): IC-18 WindowLayout `Toast` / `CursorHint` comments are stale (checker N-1)
- Location: INTERFACE_CONTRACTS.md:3447-3448 ("높이 ≤ Px(150), 열의 절반 이하" / "높이 ≤ Px(130)").
- Problem: since 067 the code works in up on `HudUp[HudGuide]` (WindowLayout.cs:137-152). Toast = (col.x, col.y, col.w, min(60, col.h/2)) up. CursorHint top = col.y + min(60, col.h/2) + 4, height min(60, max(0, col.bottom − top)) up. The SideColumn line just above them was corrected; these two were not, and IC-21o "지운·바뀐 멤버" does not mention them.
- Impact: low. **I do not rate this as a contradiction.** `Px(r)` = max(1, round(r/2)) up (UiLayout.cs:266-270), so Px(150) = 75 up ≥ 60 up and Px(130) = 65 up ≥ 60 up. The documented bounds still hold for the code. They are only loose, and a test written against them would pass. The problem existed before this task and the fix did not introduce it.
- Fix (next contract sync): rewrite the two comments with the 60-up / 4-up values above and add them to the SideColumn entry in IC-21o.

### W2-2 (nit): BoardLayers comment lists the HP bars under "Front(600)에 남은 것" (checker N-2)
- Location: INTERFACE_CONTRACTS.md:4371-4372. The comment gives the values explicitly (Front − 3..−1 = 597..599, BoardView.Effects.cs:730-732), so a reader can see they are below 600. Optional rewording: "Front 렌더러(600): 처마·상인방; HP 바는 Front 바로 아래 597~599".

### W2-3 (nit / Orchestrator): line ranges and merge-time references (checker N-3, N-4)
- The spring-stone branch is cited as :589-595 / :597-600 (DS-33) and as :591-596 (IC-18). The code is :589-601. The content agrees in both places; only the ranges differ.
- ARCHITECTURE §14.4 still has the 085 row at "ASSIGNED(086 기준)", while the 084 row now shows the main-branch state. Update the 085 row when merging. W-7's P-49/"영입 외곽선" citation needs the 084 PRESENTATION, which this branch does not contain: merge onto the current main, which does.

## Checklist (round 2)
1. Spec / AC: met. R-1 is fixed and every AC statement checked matches the code.
2. Conventions: met. Docs only, in tech-doc scope.
3. Boundaries: met. No design doc was changed.
4.–7. Not applicable / no regression. The fix only corrected doc statements.
8. Tests: not applicable (docs). verify_core passes.
9. Doc implementability: the next task can implement and test without guessing. W2-1 is loose, but its bounds are still true, so it is not a gap that forces guessing.
