# Review ORIGAMI-036: final sync of tech docs and Scripts READMEs

- Reviewer: code-reviewer
- Base: d777dd6 → HEAD (8f0891d docs, f5a8324 status)
- Result: **APPROVED_WITH_WARNINGS**

## Scope and checks
- `check_scope.py Origami ORIGAMI-036` → `OK`. Changed files: `Docs/tech/{ARCHITECTURE,CODING_CONVENTION,INTERFACE_CONTRACTS}.md` and the READMEs of `Scripts/{Audio,Gameplay,Systems,World}/`, plus the task file. No code, test or `.meta` changes.
- `verify_core.sh Origami` → 735/735 passed, `== Origami: PASS ==`.
- `check_meta.py Games/Origami/Unity` → `OK`.

## Factual check (every concrete name/value grepped in code)
| Claim in the docs | Code evidence | OK |
|---|---|---|
| C-197 `Bind(flow, table, listenerCamera, Transform loopParent = null)`, `UseListener`, `ListenerCamera`, `Rebaseline`, `ClipKey`, `FireObjectName = "FireSound"`, `MaxRequests = 4096`, `TotalRequests` | `Audio/SoundBoard.cs` l.37, 50, 83, 89, 96, 108, 119, 307 | yes |
| `SoundIds.ReferenceLevelDb = -20f`, `IsLoop`, `FileLevelDb`, `PlayVolume = min(1, Volume·10^((ref−file)/20))`; file levels step/crumple/chime −22, coin −23.5 | `Audio/SoundIds.cs` l.17, 40-54, 70-85 | yes |
| PlayVolume values 0.441 / 0.755 / 0.629 / 0.898 | computed: 0.35·1.2589, 0.60·1.2589, 0.50·1.2589, 0.60·1.4962 | yes |
| Book variant fixed (open 1, close 2) via `PlayVariant` | SoundBoard l.189, 376 | yes |
| Fold/crease sound armed, flushed when `!IsAnimating`; no `AnimationEndSerial` | SoundBoard l.169-182; `FoldTable.IsAnimating` l.118; no `AnimationEnd*` anywhere | yes |
| Fire loop: Linear, min 1, max 8, `dopplerLevel` 0, under `loopParent` (app gives Workshop); room loop at Awake | SoundBoard l.45-47, 330-366 | yes |
| `Attenuation` handles Linear/Logarithmic/Custom + spatialBlend | SoundBoard l.282-304 | yes |
| Loop lengths amb_room 12 s, amb_fire 24 s | `Audio/CREDITS.md` l.40-41 | yes |
| `SoundBoard` is a component on the app GameObject; step 8 = `UseListener` → `Observe(WalkedLastFrame)` → `Tick` | `OrigamiApp.cs` l.221-224, 485-486 | yes |
| `WorldProps` is a child of `WorkshopView`; Bind via `GetComponentInParent`; `Refresh` → `Show`, `Tick` → `WorldProps.Refresh(LastPointer, rig camera, dt)`; props move while flicker frozen | `WorkshopView.cs` l.247, 424-495 | yes |
| `DebugApplyState(seated, sheet, day, displayPieces = 0)` | `OrigamiApp.cs` l.290 | yes |
| `FoldTable.LastPointer`, `TopLayer` internal; `PaperToWorld` formula; `TryGetPaperWorldBounds` sources (sheet + anim start + preview) | `FoldTable.cs` l.158-215 | yes |
| No `ScreenPosition` | grep: only doc mentions | yes |
| `GuiLayout.RefHeight` 720, `MinWidth` 960, `Scale = min(h/720, w/960)`, `BookFraction` 0.45 | `UI/GuiLayout.cs` l.28, 41, 53-56 | yes |
| Centre dot 4/8 × height/1080 | `OrigamiGui.cs` l.64 | yes |
| `WorldPalette.PopularRed #C0301C`, `RedInk #661710`, `Ink #2E170A`; 2 px underline | `World/WorldPalette.cs` l.14-22; `PriceTagsView.cs` l.31, 151 | yes |
| World view members (`HomeCentre` values, `Size`, `SlotCount`, `HasStar`, `Show`, `Tick`, `Offset`, `HomeFootprint`), `PropSlide.Target/Step` signatures, tag slots x 1.7+0.4i, y 1.0, z −2.05; tags rebuild on Display or Day change | `World/*.cs` | yes |
| Calendar 3.99; ShotPoses row 12 `calendar` day 4; `counter` display 3; `Pose.Display` | `ShotPoses.cs` l.38-40, 80, 90, 100 | yes |
| Moon 0.035 / 0.05 (`MoonShaftAlpha`/`MoonPoolAlpha`) | `WorkshopView.cs` l.206; Systems README table l.47 | yes |
| Seated: B and right-column "책" button = `ToggleBook`; Esc ignored by `ProcessKeys` in Seated; keys not passed while dragging; Bookshelf Esc/E/B and "닫기" = `CloseBook`; pause = walking Esc | `ScreenFlow.cs` l.121-160; `OrigamiGui.cs` l.490-509; `OrigamiApp.cs` l.190 | yes |
| `runInBackground` untouched, no `ProjectSettings.asset` | `Unity/ProjectSettings/` holds only `ProjectVersion.txt` | yes |
| SoundBoardTests 22 | 22 `[Test]/[UnityTest]` in `Tests/PlayMode/Audio/SoundBoardTests.cs` | yes |

Every gap listed in review 031 W-2..W-4 and review 034 W-4 (the tech-doc part) is covered. I found no stale "진행 중/아직 없음/1280×720 기준/AnimationEndSerial 구현 031" text in the tech docs or READMEs.

## Checklist
1. Spec/acceptance: all 4 AC are met (see table; diff is docs only; verify_core passes).
2. Conventions: docs keep the existing C-1xx structure and history rows (ARCHITECTURE header, CODING_CONVENTION owner line, INTERFACE_CONTRACTS change log row).
3. Boundaries: no file outside scope.
4-6. N/A (no code).
7. Regressions: none. Docs only.
8. Tests: N/A. Core tests are unchanged and pass.

## Warnings (non-blocking)
### W-1 (Info, Orchestrator): DECISIONS row 75 still names a "닫기" button for seated closing
- **Where:** `Games/Origami/Docs/DECISIONS.md`, row "책 닫기 정정: 앉아 있을 때는 B 또는 책 화면 '닫기' 버튼 …".
- **Problem:** In code, seated has no "닫기" button. It has the right-column "책" toggle (`OrigamiGui.cs` l.509). The docs correctly follow the code. The later correction row only fixes the Esc part, not the button name.
- **Impact:** Small. A later reader may think the docs contradict DECISIONS.
- **Fix:** Orchestrator adds a one-line correction to DECISIONS (seated close = B or the "책" button).

### W-2 (Info, out of scope): design doc still has the old price-tag colour
- **Where:** `Docs/design/CONTENT_SPECS.md` §6.7 (review 034 W-4, design part).
- **Problem:** It still says `#661710`. The tech docs now say `#C0301C` plus an underline.
- **Fix:** This belongs to the next game-designer doc pass, as DECISIONS already plans.

### W-3 (Info, code comment, out of scope)
- **Where:** `Scripts/Gameplay/OrigamiApp.cs` l.31, the XML summary of step (8).
- **Problem:** It omits `UseListener`. The docs describe the real order.
- **Fix:** Update the comment the next time a task has `OrigamiApp.cs` in scope.

## Status
QA (`review=pass`).
