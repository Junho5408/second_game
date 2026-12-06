# Review: SPIRITDEPTHS-016 (P14 IMGUI 화면: 스킨·배치·타이틀·스타터 선택·결과·HUD·로그)

**Result: CHANGES_REQUESTED**

Base `13a7dc4` → `9248a84` (branch worktree-agent-abe534a8ddfa22311). Spec: ARCHITECTURE §14.2 P14 row, AD-25/AD-32, IC-18, F-001 AC-11, F-019 (title part), F-024 (HUD list, AC-02, AC-03), R-028, CODING_CONVENTION §1.2/§2.

## Verification
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-016` | OK |
| `verify_core.sh SpiritDepths` | PASS, 1812/1812 (Core untouched) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Unity compile / EditMode / PlayMode / build | not run (CI only). The branch has not been pushed |
| Screenshot check (`player/title.png`, `player/game.png`, Korean glyphs without □) | **pending**. No `unity` run exists for this branch yet. The Orchestrator must open these two PNGs from the `screenshots` job when it settles the unity-* items |

## Acceptance criteria
| Item | Status | Evidence |
|---|---|---|
| ScreensInstall: `MarkInstalled("screens")`, `Ui.Skin = new UiSkin()`, `services.Screens`, scenes title/starter/game/result | met | ScreensInstall.cs, ScreenPoses.cs; `AD23_ScreensInstallMarksItselfAndWiresTheFlow` |
| UiSkin creates textures/styles in `Get` and destroys them in `Release` (AD-32) | met | UiSkin.cs (instance caches, no static state, `HideAndDontSave`, `Object.Destroy`); `AD32_*` tests, including UiRoot.OnDestroy → Release |
| Title (새 런, 이어하기 by SaveStatus, 기록, 설정 slot) | met, with a deviation | TitleScreen.cs. The new-run confirm flow deviates from R-028/F-019 AC-06 (R-1) |
| Starter selection | met | StarterScreen.cs, `F001_*` flow tests |
| Result screen, 7 items, retry → starter (F-001 AC-11) | met | `F001_AC11_ResultShowsTheSevenItemsAndRetryOpensTheStarterSelection` follows the AC recipe exactly (퐁당이 HP 1 + burn 3 → Wait → AttachHost → 7 items → btn-retry → screen-starter) |
| HUD (F-024 list) | implemented, partly tested | HudLayer.cs/HudTexts.cs cover every F-024 element. Cooldown turns, knot and region name have no test (R-5) |
| Log: last 4 lines / full 100 lines | met, with a display defect | `F024_HudLogShowsTheLastFourLines`, `F024_FullLogWindow…`. Newest lines can be clipped (R-4). Modal input leak (R-3) |
| F-024 AC-02 (`UiLayout.Hud` at 5 sizes) | met | UiLayoutTests `F024_AC02_HudIsOnScreenWithoutOverlaps` (in-screen, ParentOf-null no overlap, child inside parent), and HudTests checks that the layer draws exactly those rectangles |
| F-024 AC-03 (reject reason, time unchanged) | met | `F024_AC03_ARejectedCommandShowsItsReasonAndKeepsTheTime` |
| Korean visible in CI screenshots | pending | see Verification |

I checked the IMGUI/Unity API use against P12's UiRoot and AppRig. There is no `OnGUI` outside UiRoot, and no `GUI.skin` access outside OnGUI (UiSkin builds `new GUIStyle()` from scratch, which is legal outside OnGUI). Item rebuilds are keyed, so strings are not rebuilt every frame. Placeholder sprites are cached by SpriteBank. The PlayMode tests use `GameApp.Shutdown()` in TearDown, `[UnityTest]` + `yield return null` for the Destroy checks, and `LogAssert.Expect` for the SpriteBank warning. The seed comes from `AppOptions.Seed` (tests: 1).

## Required fixes (CHANGES_REQUESTED)

### R-1 (medium): the new-run confirm does not delete the save, and the test locks this in under the full AC ID
- **Location:** ScreenFlow.cs:106-112 (`ConfirmNewRun`), class doc lines 16-19; TitleScreen.cs:276 (`ConfirmText`); ScreenFlowTests.cs:288-315 (`F019_AC06_…`) and :318 (`F019_AC07_…`).
- **Problem:** R-028 ("삭제: 저장이 있는데 '새 런'을 확인했을 때"), F-019 AC-06 ("확인 시 저장 삭제") and AC-09 put the deletion and the 포기 record at the confirm. `ConfirmNewRun(true)` only opens the starter screen. `GameHost.NewRun` abandons and deletes later, and only if a starter is picked, so btn-new-run-ok → btn-starter-back keeps the save and the 이어하기 button. The player text "(스타터를 고를 때 적용돼요)" appears in no design doc. The test asserts `Abandons == 0` after btn-new-run-ok under the name `F019_AC06_…`, although F-019 AC-06/AC-07 belong to P15 (§14.2 P15 row). CODING_CONVENTION §2 and the §14 assignment rule (C-01) require `_Part` plus a comment that names the missing steps and the task that owns them.
- **Impact:** P15's full AC-06 test, written to the spec (`!store.HasRun` after confirm), would fail against this flow. A grep for `F019_AC06` already finds a green test that asserts the opposite of the AC.
- **Correction:**
  1. Rename both tests to `F019_AC06_Part_…` and `F019_AC07_Part_…`. In a comment, say what is missing (the menu "저장하고 타이틀로" path, and real persistence from a pre-filled MemorySaveStore + Boot) and that P15 owns it.
  2. Make the behaviour match "확인 시 저장 삭제" within P14 scope. For example, move the confirm to the moment a starter is picked when a resumable save exists: btn-starter-i → modal → ok → `host.NewRun`, so the abandon and delete happen at the confirm. Alternatively, the Orchestrator records the deferred flow as a decision and has the spec and contract amended (see 계약 갱신 필요 #1). In either case, the test must assert the chosen rule, and the player text must match it.

### R-2 (medium): the arrival step of a run started or continued from the UI is never played
- **Location:** ScreenFlow.cs:140 (`host.NewRun(seed, starterId);`, result ignored), :151-159 (ContinueRun), :186-197 (`ShowHostRun` → `GameApp.AttachHost` → `Player.Clear()`).
- **Problem:** the `StepResult` from `GameHost.NewRun` (observers have already run inside `AfterStep`) is dropped, and AttachHost clears the EventPlayer queue. No StepStarted/StepPlayed and no `sfx_stairs` play on arrival. Once P11's GuideTracker is installed, a guide that fires on arrival (G01/G02 — in a 50-seed probe an item pile was visible on arrival in 28 of 50 runs) is marked seen in the profile, but its `GuideTriggered` event never plays, so P15's toast can never show it. The loss is permanent. P12's temporary entry also drops the result, but it is a stop-gap. P14 builds the real path.
- **Correction:** after `ShowHostRun(host)`, enqueue the step: `StepResult r = host.NewRun(seed, starterId); ShowHostRun(host); _s.Player.Enqueue(r);`. For continue, enqueue `host.Session.LastResult`. Add a PlayMode test: subscribe to `Services.StepPlayed`, click `btn-starter-0`, finish the playback, and assert that the NewRun step was raised.

### R-3 (medium): HUD buttons react to clicks under the modal full-log window
- **Location:** HudLayer.cs:88-91 (`Open`), :130-139 (button construction), Key :179-222.
- **Problem:** UiRoot.OnGUI draws layers in order. The HUD (200) comes before LogWindow (300), the first `GUI.Button` that contains the MouseDown takes it, and the log's `GUI.Box` does not use the event. At 1280×720, `hud-log` (8,556,560,92) overlaps `log-full` (230,40,820,640). A click inside the log window there runs `Open(WindowId.Log)` → `LogWindow.Open` → `Scroll = 0`. Bag, menu and portrait would open P15 windows over the modal once P15 registers them. `Submit()` checks `AnyModalOpen`, but `Open()` does not. TitleScreen already solves this by disabling its buttons under its modal.
- **Correction:** return early from `Open()` when `_s.Windows.AnyModalOpen`. Add the modal state to `Key` and build every HUD button (moves, bottom bar, portrait, hud-log) with `Enabled = !anyModal`. Test: open the log, `ScrollBy(5)`, `Click("hud-log")` → false, and Scroll is still 5.

### R-4 (medium): the full log can clip the newest lines
- **Location:** LogWindow.cs:335-337 (PageLines), UiLayout.cs `LogLineHeight` (= Px(20)), UiSkin.cs:143-148 (Body style: UpperLeft, padding 4/4, wordWrap, Clip).
- **Problem:** the page assumes 20 reference px per line at font 16. Malgun Gothic (KoreanFont's first choice on the Windows player) has a line height of about 1.34 em, roughly 21.5 px. At 1280×720 the body is 520 px tall: PageLines = 26 lines → about 560 px of text + 8 px padding. The overflow is at the bottom, so the newest lines, which the window promises to show at the bottom, are cut off. Word wrap on long lines makes it worse. The item-model tests check strings only and cannot see this.
- **Correction:** anchor the body `LowerLeft`, so any overflow hides the oldest lines. Size the page from a conservative line height (for example Px(24); the real `GUIStyle.lineHeight` is only known inside OnGUI) after subtracting the vertical padding. Or draw one non-wrapping Label per line in its own rectangle.

### R-5 (medium): the logic-bearing F-024 HUD items have no tests
- **Location:** HudTests.cs:69-112; HudTexts.cs:93 (KnotText), :95-104 (FloorText region / boss), :110-135 (MoveText cooldown, CooldownTurns).
- **Problem:** the task AC requires "HUD(F-024 목록)", and F-024 names "재사용 남은 턴 숫자" explicitly. No test puts a move on cooldown. `CooldownTurns` (ceil of quarters / 4) can be changed to floor and the suite still passes. The knot text, the region name in `hud-floor`, and a non-default party mode are never asserted.
- **Correction:** add a HUD test: a wild in range, `UseMove(1, target)` (or a ScenarioBuilder cooldown), then assert `hud-move-1` contains "재사용까지 N턴" with N taken from the move's cooldown literal. After one Wait, assert that N drops. Put a knot on the hero and assert "매듭:" in the member card. Use `ScenarioBuilder.FromNewRun` so that `hud-floor` contains the region name. Optionally, set party mode Fight and assert "모드: 싸워".

## Warnings (fix if cheap, otherwise track)
- **W-1 (low) tests-unity-01:** HudTests.cs:327 `Assert.IsNotNull(app.Services.Ui.IconSource)` always passes, because GameApp.Init:210 sets IconSource before Install. Assert `app.Services.Ui.IconSource.Target is IconResolver`, or that `IconSource("creature_nope")` returns a placeholder.
- **W-2 (low) contract-10:** `F019_ContinueAppears…` cannot catch a wrong restore. `FakePersistence.DecodeRun` returns the same World instance that was encoded, so the Hero.Pos/Now asserts are tautological. Compare a `Fingerprint()` taken before leaving with a decoded copy, or assert AreNotSame on the session. Note the fake-codec approach (a departure from the IC-18 "WriteRun + Boot" rule while P10 is not installed) in the test doc.
- **W-3 (low) contract-08:** LogWindow is `IsModal = true` but `Order = 300`. IC-18 puts modals at 400. Use 400, or record the choice.
- **W-4 (low) contract-07:** `UiItems.FillRect` copies UiRoot.DrawBar's private 2 px inset and paints over its hard-coded green. If UiRoot changes, a green sliver shows. Also, each meter costs 3 items. Disclosed workaround. See 계약 갱신 필요 #6.
- **W-5 (low) correctness-5:** at 1024×720 (the CI player size), `hud-move-*` is 120×30 with an 11 px two-line Move style (needs about 32 px, and "불 · 위력 6 · 사거리 4" is wider than the 95 px text area). `hud-mode` is 36 px tall for about 42 px of text. Expect clipped text. Check `player/game.png`, and give the bar more height or shorten the second line.
- **W-6 (low) contract-06:** ScreenPoses' `PrepareGame`/`PrepareResult`/`EndedRun` are public and use `ScenarioBuilder`. CONV §1.2 allows Core.Testing in Runtime only for ShotPose.Prepare in the install file. No test calls them directly, so make them `internal`. The `if (s.Sprites != null)` line in ScreensInstall is trivial. (CONV §1.3 "no logic" is written for Core install files, so I do not count it as a violation.)

## Pre-review findings: disposition
| ID | Disposition |
|---|---|
| contract-01, correctness-2, tests-unity-02 | merged into R-1 (same root cause: AC-06 confirm timing + test name) |
| correctness-1 | R-2 (re-checked: GameApp.AttachHost:144 `Player.Clear()`, GameHost.NewRun → AfterStep observers) |
| correctness-3 | R-3 (re-checked: UiRoot.OnGUI draw order, no modal guard in RunPendingPress/Click). The impact today is the scroll reset. It becomes a real leak with P15 |
| correctness-4 | R-4 (agree with the arithmetic; Body style UpperLeft + Clip) |
| contract-09, tests-unity-03 | merged into R-5 |
| tests-unity-01 | W-1 |
| contract-10 | W-2 |
| contract-08 | W-3 |
| contract-07 | W-4 + 계약 갱신 필요 |
| correctness-5 | W-5 (cosmetic; confirm on the screenshot) |
| contract-06 | W-6. I disagree that the `if` breaks CONV §1.3, which is about Core install files |
| contract-02, -03, -04, -05 | 계약 갱신 필요 (documentation only, no code change required) |

No finding was dropped.

## 계약 갱신 필요 (architect / game-designer, via the Orchestrator)
1. **F-019 AC-06/AC-09, R-028, IC-18 IScreenFlow** — only if the Orchestrator keeps the deferred new-run flow (R-1 option b): the save is abandoned and deleted when the starter is picked, and backing out keeps it. Otherwise, no change.
2. **IC-18 IScreenFlow semantics:** `ShowTitle()` saves a run in progress (`SaveNow`), closes it (`CloseRun`), clears the board and playback, closes Log and stops the music. P15's "저장하고 타이틀로" (F-026 AC-07) calls it and does not save on its own. `OnHostAttached` with no session → title. `GameApp.AttachHost` doc: widen "시험·ShotTour용" to also cover new or continued runs (ScreenFlow.ShowHostRun).
3. **WindowId ownership:** P14 registers `WindowId.Log` (LogWindow, `log-full`, `btn-log-close`). The title "기록" is a P14 panel (`title-records`), not a `WindowId.Records` window. State in IC-18 / §14.2 who owns `Records`, so P15's WindowsInstall does not register a duplicate Log (WindowHost.Register throws on a duplicate id → Boot fails).
4. **IC-18 UiLayout block:** `ParentOf` also maps `hud-btn-*` → `hud-bar`. New public members: `MinScale`, `HudLogLines`, `HudButtons`, `Starter(w,h)`, `LogFull(w,h)`, `LogLineHeight(w,h)`, `Px(ref,w,h)`. `Hud(w,h)` also returns the five `hud-btn-*` rectangles.
5. **IC-18 UI item name table:** add `title-logo`, `title-sub`, `title-message`, `title-records`, `title-footer`, `modal-new-run`, `btn-new-run-ok`, `btn-new-run-cancel`, `starter-heading`, `starter-card-i`, `starter-name-i`, `starter-info-i`, `btn-starter-i`, `btn-starter-back`, `hud-btn-wait/rest/search/bag/menu` (children of `hud-bar`), `result-panel`, `btn-log-close`.
6. **IUiSkin / UiRoot bar fill:** either extend IUiSkin so UiRoot draws a Bar's fill colour and text with the skin, or document the meter convention (Bar frame + fill Panel + Label, with UiRoot's 2 px inset as a contract constant).
7. **LogWindow order:** modal at 300 versus the IC-18 order table (see W-3). Record the chosen value.
8. **PlayMode test rule:** fake `IRunPersistence` on an attached host is accepted until P10 lands. After that, the F-019 tests (P15) use real `WriteRun` + `Boot`.

## Notes for the fix
- Keep F-024 AC-02 untouched: R-3 changes `Enabled` only, not the rectangles.
- R-2 test: `Services.StepPlayed` fires when playback starts (IC-18), so `FinishAll()` + one `ProcessFrame(Empty, 0)` is enough.
