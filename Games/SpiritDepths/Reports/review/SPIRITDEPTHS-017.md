# Review — SPIRITDEPTHS-017 (P15 창·모달·커서·정보 패널·메뉴·설정·가이드 알림·보스 막대)

- Reviewer: code-reviewer
- Round 2 (re-review). Base: a8dfdbf0 → HEAD 9173936 (fix commit ea898d5). Branch: worktree-agent-afe7a3359b9f8b307
- **RESULT: CHANGES_REQUESTED** (one narrow required fix, R2-1. Every round 1 item is resolved.)

## History
- Round 1 (HEAD 807181d): CHANGES_REQUESTED with R-1…R-10 and W-1…W-8 (summarised in the table below).
- Round 2 (this report): R-1…R-8 and R-10 are resolved. R-9 is only partly resolved: the bolt preview contradicts F-022 and Core (R2-1).

## Verification run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-017` | OK |
| `verify_core.sh SpiritDepths` | PASS (3195 passed, 0 failed) |
| `check_meta.py Games/SpiritDepths/Unity` | OK (the new WindowsInstallTests.cs.meta has a fresh GUID) |
| Stand-in PlayMode runner (fake UnityEngine), NUnit semantics (one fixture per class, name order). The mirror of HEAD differs only by the probe file. | 221 pass / 0 fail / 4 skip |
| Probes P1–P3 (`ZzProbeTests`, stand-in runner) | They reproduce X-1 and X-2 (output below) |

Unity is not available here. Unity API use was judged by reading the code. New Unity-side calls: `Rect.Overlaps`, `UiRoot.HitTest`, `Vector2Int` (test only).

## Round 1 required items: status
| Item | Status | Evidence |
|---|---|---|
| R-1 InfoTests clock leaks between tests | Resolved | `[SetUp] _now = 0f` (InfoTests.cs). The runner passes in shared-fixture mode. |
| R-2 AD-23 `windows` marker test | Resolved | New `WindowsInstallTests.AD23_…`: checks screens and windows, all 10 P15 WindowIds, that Log stays P14's LogWindow, and the context layers |
| R-3 ShowTitle clears ContinueFailed | Resolved | ScreenFlow.cs: the line is removed and the doc lists what clears the flag. The AD55 test now covers 새 런 → 뒤로: flag kept, no 이어하기, delete stays, `StartRun` true, no modal, TotalRuns unchanged |
| R-4 InfoPanel note twice, Unknown wording, no tests | Resolved | The duplicate line is removed. Unknown → `info.TerrainName`. `IC18_AnUnknownCell…` and `IC18_ARememberedPile…` added (exact text, `개수 모름`, no `×0`, note once) |
| R-5 volume not checked | Resolved | `IC18_SettingsEffectVolumeIsAppliedToTheSoundBoard`: SFX 0 → requested but not played; raised → OneShots +1 |
| R-6 R key not checked | Resolved | `t` is reset before R and asserts `RejectedKind == Rest` with time unchanged; new `R6_RKeyRestsUntilAKeyStopsIt` (rest takes time, a key stops it) |
| R-7 bag icons | Resolved within this task | Branches on `def.Unidentified` only. `R7_AnIdentifiedKindKeepsItsIcon` added. The colour and paper need a contract hook (item 6 below) |
| R-8 toast, hint and tooltip block board input | Resolved | Toast and hint moved to `WindowLayout.SideColumn` (outside BoardSafeArea). The tooltip is drawn as Labels. `R8_…` checks no overlap, HitTest free over the board, and a board click under a showing guide confirms the aim and moves the hero |
| R-9 aim preview | **Partly resolved, see R2-1** | Burst area and bolt/beam lines are filled and tested. The bolt line does not follow the bolt rule. The burst area overstates (W2-1) |
| R-10 party-knowledge filters untested | Resolved | `R10_PreviewsUseOnlyWhatThePartySees`: hover on an unseen wild → no tooltip; throw at an unseen cell → Valid=false; focus click → no focus, `CursorNoWild` |
| W-1 ←/→ on rows 5 and 6 | Resolved | `case 2..4` only; `W1_…` test |
| W-2 stale InfoPanel | Resolved | `Refresh()` in Make (runs on a cache-key change, not every frame); `W2_…` test |
| W-3 ShotTour bag stays open | Resolved | `PrepareBag` and `PrepareInfo` call `ctx.CloseAll()` |
| W-4 saved fullscreen | Resolved | `ApplySavedFullscreen` runs once when `AutoUpdate` is set, and skips a first boot with no profile; `W4_…` test |
| W-5 AD-57 variant | Resolved | `[TestCase("finished")]` (result none → victory), `StartRun` true asserted |
| W-6, W-7, W-8 | Open, out of scope | P14 follow-ups for the Orchestrator (unchanged from round 1) |

## Checker findings
- **X-1: accepted, becomes R2-1 (required).** Confirmed by reading `MoveShapes.Area`/`LineCells` (bolt length = `Chebyshev(user, target)`, stops only when `Hostile`) and `Targeting.KnownHit`. Probe output:
  - P1, ally at (3,2) and wild at (5,2): `valid=True path=(3,2)`. Core area is `(3,2) (4,2) (5,2)`.
  - P2, cursor on the empty cell (3,2): `path=(3,2) (4,2) (5,2) (6,2)`. Core area is `(3,2)`.
- **X-2: accepted as a warning (W2-1).** Confirmed: `BurstCells` keeps only cells where `w.SeesFromMember(user, p)`. Probe P3 (wall at (4,3), hero at (3,3), radius 3): the preview has `(6,2) (5,3) (6,3) (6,4)` behind the pillar, and Core does not hit them. The difference is a cosmetic overstatement and leaks no hidden state, so it is low severity. Fix it in the same pass.

## Required fixes (blocking)

### R2-1 [medium] The bolt preview line contradicts F-022 and R-008 (ally in the line, line length)
- Location: `Scripts/UI/Cursor/CursorWindow.cs` `KnownLine` (the `StraightLine.Cells(hero, cell, move.Range)` call and `if (move.Shape == MoveShape.Bolt && w.IsPartyVisible(p) && w.CreatureAt(p) != null) break;`)
- Problem:
  - (a) A bolt ends at **any** creature the party sees, allies included. The real bolt passes the party and stops at the first hostile (F-022 "탄은 직선의 첫 적대 생물", `MoveShapes.LineCells` `Hostile`, `Targeting.KnownHit`).
  - (b) The line always runs to `move.Range`. A bolt travels only to the target cell (length = Chebyshev(hero, target)).
- Impact:
  - (a) Allies follow the hero, so an ally between the hero and the target is common. The cell is green (Valid), the real bolt hits the wild, yet the line stops on the ally and suggests a friendly hit. The player may then skip a valid shot. This is the misleading preview R-9 was meant to remove.
  - (b) On an empty or red cell, the line runs past the cursor to full range.
  - The current tests cover only a lone wild aimed at its own cell, so both cases stay green.
- Fix:
  - Mirror `Targeting.KnownHit`/`MoveShapes.Area`: for a bolt use `length = Math.Min(Pos.Chebyshev(hero, cell), move.Range)`; a beam keeps `move.Range`.
  - For a bolt, break only on a party-visible creature that is hostile to the hero (`MoveShapes.Hostile` is internal, so test `c.Side == Side.Wild` for the hero, or the IsParty equivalent).
  - Add CursorTests: (1) an ally between the hero and the wild → Path = hero+1 … wild cell, Valid true; (2) a bolt with the cursor moved to an empty cell at distance 1 → Path is exactly that cell.

## Warnings
- **W2-1 [low] The burst preview includes cells the hero cannot see** (X-2).
  - Location: `CursorWindow.BurstArea`. The preview filters only known blockers; Core's `BurstCells` filters with `SeesFromMember(user, p)`.
  - Impact: for range-2 and range-3 bursts (crackle_ring, mound_quake, bell_storm), cells behind pillars or corners are previewed as hit but are not hit. Range-1 bursts in open rooms are unaffected.
  - Fix: keep `p` only when `w.SeesFromMember(heroCreature, p)` (the hero's own sight is party knowledge). Optionally drop wall tiles from the drawing. Add a CursorTests case with a range ≥ 2 burst and a pillar. Change the signature to take the hero `Creature` if needed.
- **W2-2 [info] The side column at small or odd aspect ratios.**
  - Location: `WindowLayout.SideColumn`, `Toast`, `CursorHint`.
  - Problem: the heights clamp to `Mathf.Max(0, …)`. If the gap between the experience bar and the HUD log is small, the toast and hint shrink or clip instead of overlapping the board. This is acceptable as a trade-off. Confirm it visually in the CI screenshots.
- W-6, W-7, W-8 from round 1 remain open as Orchestrator follow-ups (outside this file_scope).

## Checklist (round 2 delta)
- Spec/AC: all ACs are covered. The only deviation is R2-1 (F-022 bolt preview).
- Architecture: no Core change. Runtime uses only public Core queries (`StraightLine`, `Tiles.BlocksLineBase`, `IsPartyVisible`/`IsRemembered`). No new asmdef or package.
- Null and invalid states: `ApplySavedFullscreen` guards host, profile and store. `Describe` handles a null TerrainName.
- Performance: `InfoPanel.Refresh()` runs only when the WindowBase cache key changes. The aim previews allocate small lists per Evaluate, which is fine.
- Regressions: ShowTitle no longer clears ContinueFailed. All clearing paths (OnHostAttached, DeleteSave, a successful ContinueRun) are intact and tested.
- Tests: the fixes are covered, and the developer reports a mutation run for each fix. The gap is R2-1, where the cases from X-1 are missing.

## 계약 갱신 필요 (to the Orchestrator → architect contract sync), kept from round 1 and updated
1. **CursorWindow as an always-open listener**: `IsOpen => AwaitingCommand`, `IsModal => Mode != None`. Alpha1-3 are intercepted before `InputMapper.Map`. `WindowHost.AnyOpen` is always true during play, and `Close(WindowId.Cursor)` does not close it. Record this in IC-18 IWindow/WindowHost/InputMapper, or provide a sanctioned pre-map hook.
2. **Public additions**: `CursorMode`, `CursorWindow.BeginAim/BeginThrow/BeginRibbon/NeedsAim/Mode/Cell/Valid/Candidates/Path/Area/Landing/Message/MarksShown` + (round 2) `CursorWindow.BurstArea/KnownLine` (static); `WindowContext` (public Submit/CloseAll/Clock setter, window references); `WindowBase.Context/Rebuilds`; `InfoTooltipLayer.HoverSource/Shown`; `SettingsWindow.FullscreenApplier/Adjust/Press/Apply/Selected` + (round 2) `ApplySavedFullscreen`; `EscMenuWindow.QuitAction`; `GuideToastLayer.Current/Queue/TextOf/Clear`; `ItemAction`/`ItemActions`/`ItemIcons`/`WindowLayout` (+ round 2 `SideColumn`)/`WindowTexts`; `InfoPanel.Describe/CountUnknown/Text/Shown` (round 2: `UnknownCell` removed); `WindowPoses.Register(AppServices, WindowContext)` (signature changed in round 2).
3. **UI names beyond the contract**: tooltip-info, cursor-hint, hud-boss, hud-boss-phase, bag-detail, bag-hint, choice-n, btn-esc-*, btn-set-*, btn-party-*, settings-hint.
4. **Layer orders** 210 / 320 / 350 / 450 sit between the IUiLayer bands (HUD 200, 창 300, 모달 400, 알림 500). Record them, or mark them 구현 재량.
5. **Hover path**: InfoTooltipLayer calls `InputReader.Read(app)` itself inside Ui.Refresh, which differs from the IC-18 InputFrame.Hover design. Decide whether a UI tick or hover contract replaces WindowContext.Clock and this call.
6. **Run-item icon hook** (the rest of R-7): the bag still cannot show the assigned dew colour or the charm paper. It needs a UiItem sprite field, or an IconResolver that resolves through `BoardView.ItemSprite`.
7. Text cleanup: INTERFACE_CONTRACTS.md:2313 "AD-55, 아직 구현 안 됨" → implemented. Record that ShowTitle does **not** clear ContinueFailed (done in round 2 per R-3).
8. (Round 2, replaces round 1 item 8) **Placement of the toast and cursor hint**: IC-18/F-021 place the guide toast at the "top of the screen". It is now in the HUD's left side column outside `BoardSafeArea`, and the hover tooltip is drawn as Labels, so none of them takes board input. Record the new placement in IC-18 and F-021, or add a label-background style that would let the toast return to the top.
