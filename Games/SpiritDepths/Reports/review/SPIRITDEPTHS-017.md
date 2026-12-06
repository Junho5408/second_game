# Review — SPIRITDEPTHS-017 (P15 창·모달·커서·정보 패널·메뉴·설정·가이드 알림·보스 막대)

- Reviewer: code-reviewer
- Round 3 (re-review). Base: a8dfdbf0 → HEAD 2e0478f (fix commit 0257c44). Branch: worktree-agent-afe7a3359b9f8b307
- **RESULT: APPROVED_WITH_WARNINGS** (R2-1 and W2-1 are resolved. The remaining items are warnings and Orchestrator follow-ups.)

## History
- Round 1 (HEAD 807181d): CHANGES_REQUESTED with R-1…R-10 and W-1…W-8.
- Round 2 (HEAD 9173936, fixes ea898d5): CHANGES_REQUESTED. R-1…R-8, R-10 and W-1…W-5 were resolved. R-9 was partly resolved, which left R2-1 (the bolt preview line stopped on allies and ran to full range). W2-1 (the burst preview included cells behind pillars) and W2-2 (side column at odd aspect ratios) were warnings.
- Round 3 (this report, fixes 0257c44): R2-1 and W2-1 are resolved.

## Verification run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-017` | OK |
| `verify_core.sh SpiritDepths` | PASS (3195 passed, 0 failed) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Stand-in PlayMode runner (fake UnityEngine), NUnit semantics, forced rebuild, HEAD | 224 pass / 0 fail / 4 skip (including the 3 new CursorTests) |
| Mutation check: HEAD tests with the round 2 `CursorWindow.cs` (9173936) | 221 pass / **3 fail**. The failures are `R2_1_TheBoltLinePassesAnAllyToTheWild`, `R2_1_ABoltAtAnEmptyCellOneAwayIsExactlyThatCell` and `W2_1_TheBurstPreviewSkipsCellsBehindAPillar`, so the new tests catch the old behaviour |

Unity is not available here. The Unity-side code was judged by reading it. Round 3 adds no new Unity API calls; the change is Core queries only.

## Round 2 items: status
| Item | Status | Evidence |
|---|---|---|
| R2-1 (a) the bolt stops on allies | Resolved | `KnownLine` breaks only on a party-visible creature whose side is not Hero/Ally (`HostileToParty`). This equals `MoveShapes.Hostile(hero, c)`, because the hero is in the party. Test: ally at (3,2), wild at (5,2) → Valid, Path = (3,2) (4,2) (5,2) |
| R2-1 (b) bolt length | Resolved | For a bolt, `length = Math.Min(Pos.Chebyshev(hero, cell), move.Range)`. A beam keeps `move.Range`. This matches `Targeting.KnownHit` and `MoveShapes.Area`/`LineCells`; beyond the range the cell is invalid anyway. Test: an empty cell 1 away → Path = exactly that cell |
| W2-1 burst preview behind pillars | Resolved | `BurstArea` = `MoveShapes.Area(w, hero, burst, null)`, which is Core's own burst cells (`SeesFromMember(hero, p)`). The hero's own sight is party knowledge, so the preview reveals nothing new. Test: crackle_ring (radius 2) with a pillar → (5,3) is excluded, and the result is asserted equal to Core |
| W2-2 side column at small aspect ratios | Open (warning) | Unchanged. Check it in the CI screenshots |
| Round 1 R-1…R-10, W-1…W-5 | Resolved (round 2) | No regressions. The whole stand-in suite passes |
| W-6, W-7, W-8 | Open, out of scope | P14 follow-ups for the Orchestrator |

## Checker findings
- None were supplied for this round.

## Warnings (non-blocking)
- **W2-2 [info] Side column at small or odd aspect ratios.** `WindowLayout.SideColumn`/`Toast`/`CursorHint` clamp heights to `Mathf.Max(0, …)`. If the gap between the experience bar and the HUD log is small, the toast and hint shrink or clip. Confirm this visually in the CI screenshots (unity-playmode/build).
- **W3-1 [info] Seen wall cells in the burst preview.** Core's `BurstCells` keeps every cell the hero sees, including wall tiles, so the preview can tint walls inside the radius. This is identical to Core's `MoveUsedEvent.Area` and leaks nothing. If the tint looks odd, filter walls at draw time only.
- W-6, W-7, W-8 from round 1 remain open as Orchestrator follow-ups outside this file_scope.
- Unity behaviour (compile, EditMode, PlayMode, build) is still unverified. The task goes to AWAITING_UNITY for the `unity-*` items.

## Checklist (round 3 delta)
- Spec/AC: all ACs are covered. The bolt, beam and burst previews now follow F-022/R-008 and the Core geometry.
- Architecture: the Runtime uses the public `MoveShapes.Area` (Core.Rules.Combat) and `StraightLine`. The duplicated hostility check is a single line, because the Core one is internal; this is documented. There is no Core change, no new asmdef and no package.
- Null and invalid states: `Evaluate` runs only with a hero, and `MoveShapes.Area` validates its arguments.
- Performance: one small list per Evaluate (on a cursor change), which is fine.
- Regressions: `BurstArea`/`KnownLine` have no other callers. Their static signatures changed (they now take a `Creature`), which affects contract item 2 below.
- Tests: the three new cases cover both parts of R2-1 and W2-1. The mutation run proves that they catch the old code.

## 계약 갱신 필요 (to the Orchestrator → architect contract sync), kept from rounds 1–2 and updated
1. **CursorWindow as an always-open listener**: `IsOpen => AwaitingCommand`, `IsModal => Mode != None`. Alpha1-3 are intercepted before `InputMapper.Map`. `WindowHost.AnyOpen` is always true during play, and `Close(WindowId.Cursor)` does not close it. Record this in IC-18 IWindow/WindowHost/InputMapper, or provide a sanctioned pre-map hook.
2. **Public additions**: `CursorMode`, `CursorWindow.BeginAim/BeginThrow/BeginRibbon/NeedsAim/Mode/Cell/Valid/Candidates/Path/Area/Landing/Message/MarksShown`, plus the static `CursorWindow.BurstArea(World, Creature, MoveDef)` and `KnownLine(World, Creature, Pos, MoveDef)` (round 3 signatures; BurstArea = `MoveShapes.Area`). Also: `WindowContext` (public Submit/CloseAll/Clock setter, window references); `WindowBase.Context/Rebuilds`; `InfoTooltipLayer.HoverSource/Shown`; `SettingsWindow.FullscreenApplier/Adjust/Press/Apply/Selected/ApplySavedFullscreen`; `EscMenuWindow.QuitAction`; `GuideToastLayer.Current/Queue/TextOf/Clear`; `ItemAction`/`ItemActions`/`ItemIcons`/`WindowLayout` (+ `SideColumn`)/`WindowTexts`; `InfoPanel.Describe/CountUnknown/Text/Shown`; `WindowPoses.Register(AppServices, WindowContext)`.
3. **UI names beyond the contract**: tooltip-info, cursor-hint, hud-boss, hud-boss-phase, bag-detail, bag-hint, choice-n, btn-esc-*, btn-set-*, btn-party-*, settings-hint.
4. **Layer orders** 210 / 320 / 350 / 450 sit between the IUiLayer bands (HUD 200, 창 300, 모달 400, 알림 500). Record them, or mark them 구현 재량.
5. **Hover path**: InfoTooltipLayer calls `InputReader.Read(app)` itself inside Ui.Refresh, which differs from the IC-18 InputFrame.Hover design. Decide whether a UI tick or hover contract replaces WindowContext.Clock and this call.
6. **Run-item icon hook** (the rest of R-7): the bag still cannot show the assigned dew colour or the charm paper. It needs a UiItem sprite field, or an IconResolver that resolves through `BoardView.ItemSprite`.
7. Text cleanup: INTERFACE_CONTRACTS.md:2313 "AD-55, 아직 구현 안 됨" → implemented. Record that ShowTitle does **not** clear ContinueFailed.
8. **Placement of the toast and cursor hint**: IC-18/F-021 place the guide toast at the "top of the screen". It is now in the HUD's left side column outside `BoardSafeArea`, and the hover tooltip is drawn as Labels, so none of them takes board input. Record the new placement in IC-18 and F-021, or add a label-background style that would let the toast return to the top.
9. (Round 3) **Aim preview = Core geometry**: record in IC-18/F-022 that the bolt/beam preview follows `Targeting.KnownHit` (party knowledge, bolt length = Chebyshev to the aimed cell, stops only on a seen hostile) and the burst preview is `MoveShapes.Area`. Optionally expose a public `MoveShapes.Hostile`/`IsParty` so the Runtime does not duplicate the side rule.
