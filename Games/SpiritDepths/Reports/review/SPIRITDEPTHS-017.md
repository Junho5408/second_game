# Review — SPIRITDEPTHS-017 (P15 창·모달·커서·정보 패널·메뉴·설정·가이드 알림·보스 막대)

- Reviewer: code-reviewer
- Base: a8dfdbf0 → HEAD 807181d (branch worktree-agent-afe7a3359b9f8b307)
- **RESULT: CHANGES_REQUESTED**

## Verification run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-017` | OK |
| `verify_core.sh SpiritDepths` | PASS (3195 passed, 0 failed) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Stand-in PlayMode runner (fake UnityEngine), new fixture per test | 207 pass / 0 fail (developer and pre-review) |
| The same runner with **one fixture instance per class, tests in name order (NUnit semantics)**, forced rebuild | `InfoTests`: pass=3 **fail=2** (F020_AC05_Hovering…, F021_AC06_TwoGuides…) |

Unity is not available here. The judgement on Unity 6000.3 API use comes from reading the code: `Time.unscaledTime`, `Screen.fullScreen`, `Application.Quit`, `Mathf`, `Camera.WorldToScreenPoint`; no GUILayout, and no OnGUI outside UiRoot. The asmdefs fit: the new folders sit under `SpiritDepths.Runtime` / `SpiritDepths.Tests.PlayMode`, and no new asmdef is needed. The tests are synchronous `[Test]` methods in the PlayMode assembly, which works under UTF. Core does not change (no UnityEngine). The SoundBoard/EventPlayer/BoardView services are plain classes, so the `?.` null checks have no Unity-null problem. ItemInfo.ItemId and the real item id never appear as screen text: every display goes through `WindowTexts.ItemName` or `DisplayName`.

## Required fixes (blocking)

### R-1 [high] The InfoTests fake clock leaks state between tests, so the tests fail under Unity
- Location: `Tests/PlayMode/Windows/InfoTests.cs:19` (`private float _now;`), `:26` (FakeClock)
- Problem: NUnit (UTF) uses one fixture instance per class and runs the tests in name order. `_now` is never reset, so F018_AC14 leaves 1.5 behind. In F020_AC05_Hovering…, `_since = 1.5` then makes `now - _since < 0.5` at `_now = 0.5`, so the tooltip is null and the test fails. F021_AC06 inherits 2.2 the same way and fails ("then G02"). The developer's runner made a new fixture per test, which hid this. I reproduced it: with a shared instance and a forced rebuild I got fail=2.
- Impact: unity-playmode fails for certain.
- Fix: add `[SetUp] public void SetUp() => _now = 0f;`, or set `_now = 0f;` inside FakeClock.

### R-2 [high] The AC-1 test for the AD-23 install marker is missing (developer gap a)
- Location: no test anywhere under `Tests/PlayMode/`. The install is at `Scripts/UI/Windows/WindowsInstall.cs:17`.
- Problem: the first acceptance criterion requires a test that `InstalledModules` contains both `screens` and `windows`. The only assertion is for "screens" (ScreenFlowTests.cs:38). Deleting `MarkInstalled("windows")` leaves every test green (pre-review mutation). This is the silent partial install that AD-23 exists to catch.
- Fix: add e.g. `Windows/WindowsInstallTests.AD23_InstalledModulesHasScreensAndWindows`: after `AppRig.Boot()`, assert both "screens" and "windows". If possible, also assert `Windows.IsRegistered(...)` for every P15 WindowId and that WindowId.Log is still P14's LogWindow.

### R-3 [medium] AD-55 can be bypassed via the back button (`ShowTitle` resets ContinueFailed)
- Location: `Scripts/UI/Screens/ScreenFlow.cs:81`; StartRun `:135-145`
- Problem: failed continue → 새 런 → 뒤로 (btn-starter-back → ShowTitle) clears `ContinueFailed = false`. The title then shows 이어하기 again and the delete button and notice disappear. Picking a starter brings back the `modal-new-run` 포기 confirm. GameHost.NewRun writes no 포기 record for an undecodable or AD-57-refused save, so the confirm promises something false. IC-18 defines ContinueFailed as "마지막 이어하기가 실패함", and nothing requires ShowTitle to clear it. Pre-review probe P1 reproduced it. Developer gap (d).
- Fix: remove line 81. The flag is cleared by OnHostAttached (a run started or continued), DeleteSave and a successful ContinueRun. Add the path btn-starter-back → btn-new-run → btn-starter-0 to `AD55_AfterAFailedContinue…` and assert: no modal-new-run, no btn-continue on the title, TotalRuns unchanged.

### R-4 [medium] InfoPanel: the remembered-cell note appears twice, the Unknown-cell wording differs from the spec, and the IC-18 sync 8 rules have no test
- Location: `Scripts/UI/Info/InfoPanel.cs:92,98,100-101,135`
- Problem: (a) For a Remembered cell, `InfoQuery` already sets TerrainEffect = "지금은 보이지 않는다", and line 101 appends it again, so the note shows twice. (b) For an Unknown cell the panel uses its own text "아직 모르는 칸", but F-020 and InfoQuery's TerrainName say "아직 가 보지 않은 곳". This also breaks the IC-18 rule that the panel draws only the Inspect result. (c) No test covers Unknown → placeholder text, or remembered Count 0 → "개수 모름". Both mutations stay green.
- Fix: delete line 101. For Unknown, return `info.TerrainName` (or make UnknownCell match the spec wording). Add two InfoTests cases: a never-seen cell (exact text, no terrain name), and a remembered item cell (contains `CountUnknown`, no "×0", the note appears once).

### R-5 [medium] Settings: the volume part of the test is not checked (IC-18 설정 적용)
- Location: `Tests/PlayMode/Windows/MenuTests.cs:192-198`; code under test `Scripts/UI/Menus/SettingsWindow.cs:134`
- Problem: the test name says it checks that volumes are applied, but it only reads the profile values. Deleting `Sound?.SetVolumes(...)` leaves the test green. Move speed and fullscreen are checked against their targets.
- Fix: check through `SoundBoard.OneShots`/`PlayCount` (in game, SFX 0 → an effect command → PlayCount grows and OneShots does not; reverse after raising the volume), or give SettingsWindow a volume applier seam like FullscreenApplier. Requesting a read-only volume getter through a contract change is also possible.

### R-6 [medium] KeyTests does not actually check the R (쉬기) key (F-024 AC-01)
- Location: `Tests/PlayMode/Windows/KeyTests.cs:64-69`
- Problem: `t` is taken before F (Search, 2.0 turns), so `w.Now > t + 1` already holds before R is pressed. The assertion passes even if R does nothing.
- Fix: set `t = w.Now` again right before R. Then assert exactly one of: AutoActive entered or time advanced, or `RejectedKind == Rest`. Building the scenario so the rest outcome is known is better.

### R-7 [medium] Bag icons deviate from CONTENT §14 and F-026 (developer gap c, extended)
- Location: `Scripts/UI/Windows/ItemIcons.cs:25-28`; the test `BagWindowTests` AC01 locks in the uncoloured template
- Problem: (1) Once a kind is identified, Key returns `item_<realId>`, but items.json has no `item_dew_*` or `item_charm_*` sprites. Identified dews and charms therefore switch to IconResolver's grey placeholder, which also breaks §14 "식별 후에도 같은 아이콘을 쓴다". (2) An unidentified dew uses the uncoloured template, which misses "배정 색". (3) A charm shows only the glyph, without the charm paper (the shape is the category). The board (`BoardView.ItemSprite`) uses a different picture.
- Fix: branch on `def.Unidentified` only (keep the same icon after identification). For the colour and paper, open a contract change request for a run-item icon hook (UiItem Sprite, or IconResolver resolving through BoardView.ItemSprite). At minimum fix (1) in this task, and change the AC01 assertion to the correct expectation.

### R-8 [medium] The guide toast and cursor hint block board mouse input (F-021 "입력을 막지 않음")
- Location: `Scripts/UI/Info/GuideToastLayer.cs:98`; `Scripts/UI/Cursor/CursorWindow.cs` (cursor-hint Panel)
- Problem: a Panel counts as a hit in `UiRoot.HitTest`. For the 6 s a guide shows (12 s for two), clicks, hover, Travel and right-clicks are dropped in the 640×60 band at the top of the board. While aiming, a target under the hint cannot be clicked (F-022 대상 클릭). Developer gap (e). The hover tooltip is also a Panel: when it is clamped at a screen edge it can land under the mouse, take away the hover cell and flicker.
- Fix: draw the toast, hint and tooltip as Labels (which pass clicks through) with a background style, or move them outside BoardSafeArea. If neither is possible, record the trade-off in IC-18 through a contract change request. Add a test that clicks a board cell under the toast while a guide shows and checks that the command is issued.

### R-9 [medium] Aim mode has no range, area or line preview (F-022 expected behaviour)
- Location: `Scripts/UI/Cursor/CursorWindow.cs` Evaluate, `case CursorMode.Aim`
- Problem: only Valid is set, and Path and Area stay empty. A Burst skill does "범위 미리보기 후 확정" without showing any area (pre-review probe P6: area=0 path=0).
- Fix: for Burst, fill `_area` with the area around the hero from MoveDef. For bolts and beams, fill `_path` with the party-known straight line. Assert the Area/Path counts in CursorTests.

### R-10 [medium] No test for the "previews use only party knowledge" filters
- Location: `InfoTooltipLayer.cs:60` (`IsPartyVisible`), `CursorWindow.cs:318` (throw Valid), `:418` (WildAt)
- Problem: every test uses RoomKnown, where everything is visible. Removing any of these filters leaves the suite green (pre-review mutations). This is the area of the QA 013 O-2 information-leak rule.
- Fix: add cases with an unseen creature or cell (a dark room or behind a wall): hover → no tooltip; throw cursor → Valid=false; focus click → FocusId unchanged and the message is `CursorNoWild`.

## Warnings (do not block on their own; fix together with the above if possible)
- W-1 [low] `SettingsWindow.Adjust` `default: Press(row)`: ←/→ on row 5 resets the guides and on row 6 closes the window. Fix: Adjust should handle only rows 0-4.
- W-2 [low] InfoPanel is not modal, but its text is computed only in OnOpen and on right-click. After a HUD button or a Travel step it keeps showing stale HP and AI state. Recompute the text in Make, or close the panel on a step change.
- W-3 [low] ShotTour: the bag → info poses attach a new host on the same Game screen, so ScreenFlow.Changed does not fire and the bag window stays open in the info screenshot (probe P3). WindowPoses.PrepareBag/PrepareInfo should close the windows first.
- W-4 [low] Fullscreen: the saved value is never applied at boot, and the row shows the profile value instead of `Screen.fullScreen`. After Alt+Enter the toggle can show a stale state. Apply the saved value once in WindowsInstall, or record in IC-18 that Unity's own persisted value is authoritative.
- W-5 [low] AD-55 test: the AD-57 TryResume-refused save variant (e.g. a finished run) is missing, and `flow.StartRun(id) == true` is not asserted directly. The behaviour is the same code path, so adding a [TestCase] variant is enough.
- W-6 [low, out of scope → Orchestrator follow-up] TitleScreen (P14) buttons stay enabled under the settings modal on the title. With IMGUI, the button drawn first takes the MouseDown, so a click can go to the title button underneath (including 저장 삭제). AD-45 ⑤ covers only the HUD. This needs a P14 follow-up task: add AnyModalOpen gating to TitleScreen and StarterScreen, plus a test (developer gap b).
- W-7 [low, out of scope] HudLayer's move button (P14) still submits `UseMove(n)` directly. The keyboard goes through the aim cursor, so mouse and keyboard behave differently (F-024 mouse column "하단 기술 버튼 → 대상 클릭"). Follow-up: when `NeedsAim`, the button should call `Cursor.BeginAim(n)`.
- W-8 [info] `BoardInputTests.F024_WindowKeysAreNotCommands` (P14) now ends with Assert.Ignore when P15 is installed. That is not a failure, but the CI report will show it as Ignored. The same behaviour is covered by KeyTests, so this is acceptable. The Orchestrator should know about it.

## Re-check of the pre-review findings
- Accepted, merged into R-1…R-10 and W-1…W-7: tests-unity-01 (R-1, reproduced myself), contract-01, correctness-1 and tests-unity-02 (R-2, duplicates), contract-02 and correctness-2 (R-3), contract-06, correctness-7 and tests-unity-04 (R-4), contract-04, correctness-10 and tests-unity-03 (R-5), contract-05 (R-6), contract-03 and correctness-9 (R-7, raised to medium because an identified item turns into a placeholder), contract-09 and correctness-4 (R-8, medium because it breaks F-021), correctness-5 (R-9), tests-unity-05 (R-10), correctness-6 (W-1), correctness-8 (W-2), correctness-3 (W-3), contract-12 (W-4), contract-13 (W-5), contract-08 and correctness-11 (W-6, out of scope, so not a block reason for this task), contract-10 (W-7).
- Severity adjusted: contract-08 was marked medium. The fix lies in a P14 file outside this task's file_scope, so I recorded it as a warning that needs an Orchestrator follow-up.
- contract-07 and contract-11: contract sync items (below).

## 계약 갱신 필요 (to the Orchestrator → architect contract sync)
1. **CursorWindow as an always-open listener**: `IsOpen => AwaitingCommand`, `IsModal => Mode != None`; Alpha1-3 are intercepted before `InputMapper.Map` (behaviour per F-022). Today `WindowHost.AnyOpen` is always true during play and `Close(WindowId.Cursor)` does not close it. IC-18 IWindow/WindowHost/InputMapper should record this (or provide a sanctioned pre-map hook).
2. **Public additions**: `CursorMode`, `CursorWindow.BeginAim/BeginThrow/BeginRibbon/NeedsAim/Mode/Cell/Valid/Candidates/Path/Area/Landing/Message/MarksShown`, `WindowContext` (public Submit/CloseAll/Clock setter, window references), `WindowBase.Context/Rebuilds`, `InfoTooltipLayer.HoverSource/Shown`, `SettingsWindow.FullscreenApplier/Adjust/Press/Apply/Selected`, `EscMenuWindow.QuitAction`, `GuideToastLayer.Current/Queue/TextOf/Clear`, `ItemAction`/`ItemActions`/`ItemIcons`/`WindowLayout`/`WindowTexts`, `InfoPanel.Describe/UnknownCell/CountUnknown/Text/Shown`.
3. **UI names beyond the contract**: tooltip-info, cursor-hint, hud-boss, hud-boss-phase, bag-detail, bag-hint, choice-n, btn-esc-*, btn-set-*, btn-party-*, settings-hint.
4. **Layer orders** 210 / 320 / 350 / 450 sit between the IUiLayer bands (HUD 200, 창 300, 모달 400, 알림 500). Record them, or mark them 구현 재량.
5. **Hover path**: InfoTooltipLayer calls `InputReader.Read(app)` itself inside Ui.Refresh, which differs from the IC-18 InputFrame.Hover design. Decide whether a UI tick or hover contract replaces WindowContext.Clock and this call.
6. **Run-item icon hook** (needed for R-7): a way for the bag to show the assigned dew colour and the charm paper.
7. Text cleanup: INTERFACE_CONTRACTS.md:2313 "AD-55, 아직 구현 안 됨" → implemented. Also record that ShowTitle does not clear ContinueFailed (after R-3).
8. (Only if R-8 is not fixed) Record the click-blocking trade-off for the toast, hint and tooltip Panels.
