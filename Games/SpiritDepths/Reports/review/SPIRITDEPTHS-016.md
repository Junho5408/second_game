# Review: SPIRITDEPTHS-016 (P14 IMGUI 화면: 스킨·배치·타이틀·스타터 선택·결과·HUD·로그), round 2 (re-review)

**Result: APPROVED_WITH_WARNINGS**

Fix pass `9248a84` → `669de67` (fix commit `e965fa9`, branch worktree-agent-abe534a8ddfa22311). Base `13a7dc4`.

## History
- **Round 1 (`9248a84`): CHANGES_REQUESTED.** R-1: the AC-06 new-run confirm did not delete the save, and the test carried the full AC ID. R-2: the arrival step was never played. R-3: HUD buttons reacted under the modal log. R-4: the full log could clip its newest lines. R-5: there were no tests for HUD cooldown, knot or region. Plus W-1..W-6 and the 계약 갱신 필요 list below.
- **Round 2 (this report):** R-1..R-5 are resolved. W-1, W-2, W-3, W-5 and W-6 are fixed. W-4 remains open (contract). One checker finding (X-1, documentation) has been added to 계약 갱신 필요 #1.

## Verification
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-016` | OK |
| `verify_core.sh SpiritDepths` | PASS, 1812/1812 (Core untouched) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Unity compile / EditMode / PlayMode / build | not run (CI only). The developer reports a fake-engine PlayMode run with 137 pass, 0 fail and 3 ignored (P12 temporary entry). That is not CI evidence |
| Screenshot check (`player/title.png`, `player/game.png`, Korean glyphs without □; W-5 text fit) | **pending.** The Orchestrator must check both PNGs from the `screenshots` job when it settles the unity-* items |

## Round 1 required items
| ID | Status | Evidence |
|---|---|---|
| R-1 confirm deletes the save; `_Part` test names | resolved | ScreenFlow.cs: `RequestNewRun` → starter screen. `StartRun` opens the confirm (`PendingStarterId`) when `SaveStatus == Resumable`. `ConfirmNewRun(true)` → `BeginRun` → `GameHost.NewRun` records 포기 and deletes the save at the confirm. Cancel or back keeps the save. StarterScreen.cs draws `modal-new-run`, `btn-new-run-ok/cancel` and disables the buttons underneath. The player text no longer says "(스타터를 고를 때 적용돼요)". Tests: `F019_AC06_Part_NewRunWithASaveAsksWhenAStarterIsPickedAndDeletesOnConfirm` (back keeps the save; cancel keeps it with Abandons 0; ok → `!store.HasRun`, Abandons 1, picked starter used) and `F019_AC07_Part_…`, with comments naming what is missing and that P15 owns it. `F001_WithoutASaveAStarterStartsAtOnce` covers the no-save path. The spec wording does not match the new order (X-1, 계약 갱신 필요 #1) |
| R-2 arrival / continue step is played | resolved | `BeginRun`: `StepResult arrival = host.NewRun(…); ShowHostRun(host); Play(arrival);`. `ContinueRun`: `Play(host.Session?.LastResult)`, which is the `Session.Start` result (GameHost.ContinueRun). Each is enqueued after AttachHost's `Player.Clear()`. Tests: `R2_TheArrivalStepOfANewRunIsPlayed` (StepPlayed once, contains FloorEntered) and `R2_TheContinueStepIsPlayed` |
| R-3 HUD disabled under a modal | resolved | HudLayer.cs: `Open()` returns early when `AnyModalOpen`. Every HUD button (moves, wait/rest/search/bag/menu, portraits, hud-log) gets `free`. The modal state is part of `Key`. Test `R3_HudButtonsDoNotReactUnderTheModalLog` checks that Scroll stays 5, time does not move, every visible button except `btn-log-close` is disabled, and the buttons are enabled again after Esc |
| R-4 newest log lines never clipped | resolved | New `UiStyles.LogBody` (LowerLeft, no wrap, padding `LogBodyPadding`), `LogLineHeight` = Px(24), and `PageLines` subtracts the padding. Test `R4_…` at five sizes checks line height ≥ 1.4 × font, page × lineH + padding ≤ body height, and the style is LowerLeft without wrap |
| R-5 HUD cooldown, knot, region, mode tests | resolved | `F024_MoveSlotsShowTheCooldownTurnsLeft` (readyAt 1.5 → "2턴" at 0, "1턴" after one Wait, ready after the next; a floor instead of ceil would fail) and `F024_HudShowsTheKnotRegionAndPartyMode` (knot line only on the member with a knot, "모드: 싸워", `hud-floor` = "1층 · <region>" from `FromNewRun`) |

## Round 1 warnings
| ID | Status |
|---|---|
| W-1 IconSource assert | fixed (`IconSource.Target is IconResolver`) |
| W-2 tautological continue assert | fixed. `AreNotSame` on the session, plus a `WorldJson` fingerprint taken at encode time. The fake-codec departure is documented in the test section comment |
| W-3 LogWindow order | fixed (`Order => 400`) |
| W-4 `UiItems.FillRect` copies UiRoot's 2 px inset | **open**. This is a contract matter (계약 갱신 필요 #6) |
| W-5 move slot / mode text at 1024×720 | fixed in code: bar height Px(66), and the second line is now "위력 N · 거리 N" (element shown by the colour icon, which still covers F-024 "속성 색"). Confirm on `player/game.png` |
| W-6 ScreenPoses public | fixed (`internal` class, `private` Prepare methods) |

## Checker findings: disposition
| ID | Disposition |
|---|---|
| X-1 (doc: AC-06 wording and IC-18 modal owner vs. the new confirm order) | **confirmed, kept as W-7.** FEATURE_SPECS.md:413 still reads "저장이 있는데 '새 런' → 확인 창 → 확인 시 저장 삭제". The IC-18 name table (INTERFACE_CONTRACTS.md:2320) does not list `modal-new-run` or its owner. The code meets "확인 시 저장 삭제" with the confirm placed on the starter screen. Only the documents and P15's expectations need to follow. See 계약 갱신 필요 #1 |

## Remaining warnings (non-blocking)
- **W-4 (low):** see above. Track it through 계약 갱신 필요 #6.
- **W-7 (low, documentation) = X-1.** Location: Docs/design/FEATURE_SPECS.md:413 (F-019 AC-06), R-028, Docs/tech/INTERFACE_CONTRACTS.md:2320 (IC-18 UI names). Problem: the documents describe "새 런 → 확인 창". The implementation is "새 런 → 스타터 화면 → 스타터 선택 → 확인 창 (`modal-new-run` on the starter screen) → 확인 시 포기 기록 + 저장 삭제". Impact: a P15 test written to the spec wording (click `btn-new-run`, expect `modal-new-run`) would fail. Correction: the Orchestrator records the decision in DECISIONS.md. The game-designer/architect then amend F-019 AC-06/R-028 and the IC-18 name table, and the Orchestrator passes the order to P15.
- **W-8 (low, cosmetic):** LogWindow.cs / UiSkin `LogBody` sets `wordWrap = false` with `Clip`, so a log line wider than the body (about 630 px at 1024×720) is cut on the right instead of wrapping. This is the accepted trade-off for R-4 (the newest lines are always visible). If long combat lines get cut in the screenshots or the playtest, shorten them or wrap per line in separate rectangles.

## 계약 갱신 필요 (architect / game-designer, via the Orchestrator)
1. **F-019 AC-06/AC-09, R-028, IC-18 IScreenFlow and UI name table (updated, X-1 / W-7).** The chosen order: "새 런" always opens the starter screen. With `SaveStatus == Resumable`, picking a starter (`btn-starter-i`) opens `modal-new-run` on the starter screen (`UiLayout.Starter` holds `modal-new-run`, `btn-new-run-ok` and `btn-new-run-cancel`; `UiLayout.Title` no longer does). `btn-new-run-ok` → `GameHost.NewRun` with the picked starter: the old run is recorded as 포기 and the save is deleted at that moment. `btn-new-run-cancel` stays on the starter screen and keeps the save. `btn-starter-back` keeps the save. Without a resumable save, a starter starts at once. Record this in DECISIONS.md and pass it to P15, whose full AC-06 test must follow this order.
2. **IC-18 IScreenFlow semantics:** `ShowTitle()` saves a run in progress (`SaveNow`), closes it (`CloseRun`), clears the board and playback, closes Log and stops the music. P15's "저장하고 타이틀로" (F-026 AC-07) calls it and does not save on its own. `OnHostAttached` with no session → title. A run started or continued from the UI plays its first step (arrival / `Session.Start`) through the EventPlayer. In the `GameApp.AttachHost` doc, widen "시험·ShotTour용" to also cover new or continued runs (ScreenFlow.ShowHostRun).
3. **WindowId ownership:** P14 registers `WindowId.Log` (LogWindow, `log-full`, `btn-log-close`). The title "기록" is a P14 panel (`title-records`), not a `WindowId.Records` window. State in IC-18 / §14.2 who owns `Records`, so P15's WindowsInstall does not register a duplicate Log (WindowHost.Register throws on a duplicate id → Boot fails).
4. **IC-18 UiLayout block:** `ParentOf` also maps `hud-btn-*` → `hud-bar`. New public members: `MinScale`, `HudLogLines`, `HudButtons`, `Starter(w,h)` (including the confirm modal), `LogFull(w,h)`, `LogLineHeight(w,h)` (now Px(24)), `LogBodyPadding`, `Px(ref,w,h)`. `Hud(w,h)` also returns the five `hud-btn-*` rectangles. The bottom bar height is now Px(66).
5. **IC-18 UI item name table:** add `title-logo`, `title-sub`, `title-message`, `title-records`, `title-footer`, `modal-new-run`, `btn-new-run-ok`, `btn-new-run-cancel` (the last three on the starter screen, see #1), `starter-heading`, `starter-card-i`, `starter-name-i`, `starter-info-i`, `btn-starter-i`, `btn-starter-back`, `hud-btn-wait/rest/search/bag/menu` (children of `hud-bar`), `result-panel`, `btn-log-close`. Rule: every HUD button is disabled while a modal window is open.
6. **IUiSkin / UiRoot bar fill (W-4):** either extend IUiSkin so UiRoot draws a Bar's fill colour and text with the skin, or document the meter convention (Bar frame + fill Panel + Label, with UiRoot's 2 px inset as a contract constant).
7. **LogWindow order:** now 400 (modal), matching the IC-18 order table. This only needs to be recorded. New style id `UiStyles.LogBody` = 18.
8. **PlayMode test rule:** a fake `IRunPersistence` on an attached host is accepted until P10 lands. After that, the F-019 tests (P15) use real `WriteRun` + `Boot`.
