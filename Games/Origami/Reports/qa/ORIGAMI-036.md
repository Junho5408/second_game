# QA ORIGAMI-036: final sync of tech docs and Scripts READMEs

- QA: qa-engineer
- Base: d777dd6 → a785229 (8f0891d docs, f5a8324 status, a785229 review)
- Task type: docs only. Verification items: `review`, `core-tests`. There are no `unity-*` items.
- Result: **PASS**

## Regression commands
- `bash studio/scripts/verify_core.sh Origami` → `Passed: 735, Failed: 0` and `== Origami: PASS ==` (exit 0).
- `python3 studio/scripts/check_meta.py Games/Origami/Unity` → `OK`.
- `git diff --name-only d777dd6..HEAD` → `Docs/tech/{ARCHITECTURE,CODING_CONVENTION,INTERFACE_CONTRACTS}.md`, `Scripts/{Audio,Gameplay,Systems,World}/README.md`, the task file and the review report. No `.cs`, `.meta`, test or settings files changed.

## Acceptance criteria
QA did its own greps for these checks. It did not reuse the review table.

| # | Criterion | Evidence | Result |
|---|---|---|---|
| 1 | Every value and name cited in C-191/C-193/C-195/C-197 exists in code | `SoundBoard.Bind(ScreenFlow, FoldTable, Camera, Transform loopParent = null)` (SoundBoard.cs l.96). `FireObjectName = "FireSound"` (l.37). `MaxRequests = 4096` (l.50). `UseListener` (l.108) and `Rebaseline` (l.119). `PlayVariant` book open 1 / close 2 (l.189). Fire loop: `FireMinDistance = 1`, `FireMaxDistance = 8`, Linear, `dopplerLevel = 0` (l.47, 356-359). `SoundIds.ReferenceLevelDb = -20`; file levels −22 / −23.5 (SoundIds.cs l.17, 43-54). `FoldTable.IsAnimating` (l.118). No `ScreenPosition`/`AnimationEnd*` member in any `Scripts/` code (grep finds README text only). The app gives `_workshop.transform` as `loopParent`, and `SoundBoard` is an `AddComponent` on the app (OrigamiApp.cs l.486-487). `OrigamiApp.Sound` (l.93). `WorkshopView.WorldProps` (l.247): a child "WorldProps" (l.597), bound via `GetComponentInParent<OrigamiApp>` (l.478). `DebugApplyState(bool seated, bool sheet, int day, int displayPieces = 0)` (OrigamiApp.cs l.290). Loop lengths amb_room 12 s / amb_fire 24 s (Audio/CREDITS.md l.40-41) | PASS |
| 2 | CODING_CONVENTION GUI resolution and price-tag colour match the code | `GuiLayout.RefHeight = 720`, `MinWidth = 960`, `Scale = min(h/720, w/960)`, `BookFraction = 0.45` (GuiLayout.cs l.28, 41, 56). `WorldPalette.PopularRed = #C0301C`, `RedInk = #661710` (WorldPalette.cs l.16, 22). 2 px PopularRed underline (PriceTagsView.cs l.151-156). Centre dot 4/8 @1080 (OrigamiGui.cs l.64). No stale "1280×720 기준" rule is left in the tech docs. UI/README only describes the old rule as history | PASS |
| 3 | Systems README moon values and Gameplay README book-closing steps match code and DECISIONS | `MoonShaftAlpha = 0.035f, MoonPoolAlpha = 0.05f` (WorkshopView.cs l.206) = README 0.035 / 0.05. Book closing in `ScreenFlow.ProcessKeys`: Seated B → `ToggleBook`, no Escape case. Bookshelf Escape/Interact/Book → `CloseBook`. Walking Escape → `OpenPause` (ScreenFlow.cs l.121-160). GUI: Bookshelf "닫기" = `CloseBook` (OrigamiGui.cs l.492). Seated "책" = `ToggleBook` (l.509). Gameplay README step (8) order `UseListener → Observe → Tick` = OrigamiApp.cs l.222-223 | PASS (see note) |
| 4 | No file outside Docs/tech and the listed READMEs changed; verify_core passes | diff file list above; verify_core 735/735 | PASS |

Note on AC3: DECISIONS row 75 names a seated "닫기" button. The code has no seated "닫기" button, only the "책" toggle. The docs follow the code, which is correct. The fix belongs in DECISIONS, which the Orchestrator owns (review W-1). This is not a defect of this task.

## Bugs
None.

## Tests added
None (docs-only task, no logic to test).

## Untested areas
- Unity runtime behaviour described in the docs (audio audibility without focus, `runInBackground`). The docs themselves mark this as unverified and a playtest item.
- Out-of-scope leftovers from the review: `CONTENT_SPECS.md` §6.7 (design) still says `#661710` (W-2), and the `OrigamiApp.cs` l.31 comment omits `UseListener` (W-3).
