# Review — SPIRITDEPTHS-075 (계약 동기화 13)

- Reviewer: code-reviewer
- Round 2 (re-review after fix round 1): fix diff ad4ea1a → b429110 (branch worktree-agent-a35317b18cb6c64e8)
- Result: **APPROVED_WITH_WARNINGS** (round 1: CHANGES_REQUESTED, kept below)

## Round 2 — verification run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-075` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (3515/3515). Doc-only change. |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff ad4ea1a HEAD --stat` | `Docs/tech/ARCHITECTURE.md`, `Docs/tech/INTERFACE_CONTRACTS.md`, own task file only |
| name grep of the new IC-21n "그 밖의 상수·시험 도우미" row vs `Scripts/` | every name exists and is public. Several are second or later names in multi-declarations: `Banner.cs:31/34`, `ClipPlanner.cs:53`, `ScreenFlash.cs:19`, `EventPlayer.cs:49`, `BoardView.Effects.cs:67/74`, `FloatingText.cs:81`, `UiNames.cs:86`, `SfxTable.cs:76/180`. `Ease.BackS`, `ShakeState.Active` and `FloatingText.StackAp` are also confirmed. |

## Round 2 — previous findings re-checked against the code
| id | verdict | evidence |
|---|---|---|
| R-1 | resolved | IC-09c (:1565) now gives the order ① `StopAutomation(Arrived)` → ② `AutoPickUp()` → ③ `ArrivalDescend()` only if ThenDescend and ② returned HeroTurn. This matches `GameSession.EvaluateAutomation` (Core/Session/GameSession.cs:329-333). It names both paths, drops "하나뿐", points to IC-19c 2 and withdraws the pre-059 order. `StepResult.AutoStop`/`State` exist (StepResult.cs:34/37). |
| R-2 | resolved | IC-21i (:4481) defines F as the frame whose step-4 `Player.Tick` brings the defeat clip to its length. Step 6 of F still draws 0/m at alpha 1, and the bar is gone from F+1. This matches the `ProcessFrame` order and `EventPlayer` EndClip→NextClip/StepFinished inside the same Tick. It agrees with P-28 AC-04 (b)/(d), and the FinishAll case (AC-04 (e)) is its own bullet. |
| R-3 | resolved | The IC-21n SpriteBank row lists `Silhouette(Sprite)`, `Pattern(string,int,int,string)`, `static PixelsOf(Sprite,out int,out int)` and `Squash(Sprite,int)`. The Squash semantics match SpriteBank.cs:277-293 exactly: same canvas, `nh = max(1, Math.Round(h*p/100))`, `dst = h-nh+y` (bottom-anchored), `src = min(h-1, floor((y+0.5)*h/nh))`, cache per (source, percent), `>=100` → source, null/unreadable → null. The IC-21g faint line and the ARCH §15.5 P-15 row are added. |
| W-1 | resolved | The test surface is `Ui.Find(BossBarLayer.HpLabel).Text`, `Ui.Find(BossBarLayer.Name).Fill`, `UiItems.FillRect(bar.Rect, bar.Fill).width` and `Find(Name) == null`, which are all real public names. The IC-21m 068 row uses `Router.CommandsIssued`, `Player.StepsFinished` and `Player.ClipsStarted`. |
| W-2 | resolved | IC-21b and IC-21n give the same `DefeatedKind` rule: keep it, delete it later only after a grep, and record that. |
| W-3 | resolved | NoticeBoard → 059 (AD-82). The Settings zoom/KeySlots constants moved to the 058 row (380560b). |
| W-4 | resolved | The ARCH §14.5 note cites the Orchestrator commit 32bbc48 (g1–g3). |
| W-5 | resolved | The IC-21d step 0 matches GameApp.cs:101-106 (dt sanitize, stall cap, `FramesProcessed++`, `FxTime += dt*TimeScale`). The stale step-2 sentence is removed. |

Independent checker results: I accept all of them (R-1..W-5 resolved; N-1..N-3 below). I dropped none of them. I checked R-1, R-3, W-5 and the N-1 name list myself against the code.

## Round 2 — warnings (non-blocking; fix in the next contract sync)
- **N-1 IC-21n catch-all row** (`INTERFACE_CONTRACTS.md:4553`):
  - (a) The group shorthands (`BoltCast…`, `PartyStrongShake…`, `BarWidthAp…`, `FlinchHoldSeconds…`, `GhostSeconds…`, `WindowTexts.Cursor*Hint`) are patterns, not exact names. The first name of each group exists, and the full sets are in the code.
  - (b) The owner "058~062" does not fit `WindowTexts.Cursor*Hint`: those constants date from 017 (5cbf2d2), and 059 only changed their text.
  - (c) "값은 PRESENTATION의 표 값 그대로 … 값을 바꾸는 것은 기획 변경" overclaims for technical constants that are not in the design, such as `FloatingTextLayer.InkOrder`/`EdgeOrder` (901/900) and `ShakeState.RedrawSeconds`.
  - Impact: low. An implementer can resolve each name by grep.
  - Fix: say "PRESENTATION이 값을 정한 것은 …", and mark the Cursor hints as 017 (text changed by 059).
- **N-2 IC-21i frame rule wording** (`:4481`):
  - (a) "(1.00초)" holds at normal speed only. With the fast setting, `FxSettings.BlockingSeconds` halves it. P-28 AC-04 fixes normal speed, so the tests are unaffected.
  - (b) The rule is labelled "하나뿐", yet a literal reading of its implementation hint would keep the bar visible in a FinishAll frame. The next bullet (AC-04 (e)) overrides it explicitly.
  - Fix: write "(보통 속도 1.00초)" and add "FinishAll 프레임은 아래 예외".
- **N-3 Housekeeping**:
  - The task file has two near-duplicate "fix round 1" notes.
  - The IC-21n `AppServices` row (:4535) still lists its owners as "058·060·062", although it includes `Notices`, which came from 059 (2d7fc5d).
  - Both are cosmetic.

## Round 2 — checklist
1. Spec/AC: met. AC-1 is met now that R-1 and R-3 are fixed and the names have been checked by grep. AC-2 (ARCH rows 064–075) was already met in round 1 and is unchanged.
2–3. Conventions and boundaries: doc-only; scope OK.
4–6. N/A for a doc task. No new duplication.
7. No code is touched, and no contradiction with `Docs/design` (P-28 AC-04, P-15 AC-05, §14.1 40) or with the other tech docs was found.
9. Next-task implementability: 068 now has one rule for the boss-bar frame and real assertion names, and Squash is pinned. No remaining gap forces a guess.

---

# Round 1 (history)


- Reviewer: code-reviewer
- Base: 21e9915 → head 1dcda7d (branch worktree-agent-a35317b18cb6c64e8)
- Result (round 1): **CHANGES_REQUESTED**

## Verification run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-075` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (3515/3515) — doc-only change, code untouched |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 21e9915 --stat` | only `Docs/tech/` (ARCH, CONV, DS, IC) + own task file |
| identifier grep (all backticked and dotted names in the added lines vs `Scripts/`, `Core/`, `Tests/`) | all present. Exceptions are names the text itself marks as removed, planned or private (`AnimFrameSeconds`, `NumberRise`, `NumberSeconds`, `PhaseName`, `LogLayout` (067), `Pan` (068), `pendingStepPickup` = private `_pendingStepPickup`) |

I spot-checked against the code: `NoticeBoard.Show(string, bool)`, `IsReject`, `Version`; `SoundBoard.PlayCount`; `Texts.Reject(NoTarget)` = "노릴 대상이 없다."; `SfxTable.BossFaintPitch` 0.70; `Banner.ReplaceOutSeconds` 0.20; `HudTexts.RepeatMark`; `GameApp.StallFrameSeconds`; `InputRouter.IceboundAllyLine`/`StairsHintText`; `ResumeSlot.OnIssued` only records `LastIssued`; the R path calls `Resume.Clear()`; the F4 path is `Focus(Target.Id ?? LastHeroTargetId)`; the frame order and the `TimeScale` exception in `GameApp.ProcessFrame`; `BossBarLayer.Name`/`HpLabel`; `EventPlayer.StepsFinished`/`ClipsStarted`. All match the [본선] text.

ARCH §14.4/§14.5: rows exist for 064–075. Deps, scopes and statuses match the task files on main (068 deps 066·067·074 and the `BossBarLayer.cs` scope, 072 no deps, 073 seven-path scope, 064 ASSIGNED).

Design agreement: P-22·P-23 0.00 (EndNow, no fade), P-38 AC-05/§9.3 tail rule (DS-34 matches the L-3 definition word for word), F-028 AC-21 (g)/AC-22 (rejected new command keeps the slot), CONTENT §16.7 strings, the P-26 FadeIn and missing-id rules, the P-01 exception, and §14.1 30–42 all agree. The exceptions are R-2 and R-3 below.

## Required fixes (CHANGES_REQUESTED)

### R-1 IC-09c still describes the pre-059 arrival order — contradicts code (task item "IC-19c 2 / IC-09c")
- Location: `Docs/tech/INTERFACE_CONTRACTS.md:1565` (IC-09c, last sentence of the "자동 행동 걸음의 `TurnEngine.Advance`가 런을 끝내면" bullet). 075 did not touch it.
- Problem: it says the Advance after the arrival pickup ends the run, then `StopAutomation` emits `AutoStopped(Arrived)`, then `Finish` appends `RunEnded`. It also says this is the only path where `RunEnded` follows `AutoStopped(Arrived)`. Since 059, `GameSession.EvaluateAutomation` (GameSession.cs:329-333) calls `StopAutomation(Arrived)` first, then `AutoPickUp()`, then `ArrivalDescend()` when ThenDescend; `ArrivalDescend` ends with `TurnEngine.Advance`. So `AutoStopped(Arrived)` comes before the pickup and its Advance, and the arrival-descend Advance is a second path. The new IC-19c 2 bullet (:3560) states the new order, so the two sections contradict each other. The task file names both IC-19c 2 and IC-09c; only the IC-19c half was done.
- Impact: a QA or Runtime reader of IC-09c (the Core session contract) asserts the old event order.
- Fix: rewrite the sentence to the 059 order. `AutoStopped(Arrived)` is emitted first, then the arrival `PickUp` (and for ThenDescend the `Descend`) runs its Advance. If that Advance ends the run, `Finish` appends `RunEnded` after `AutoStopped(Arrived)`. Name both paths (pickup, arrival descend) or drop "하나뿐", and point to IC-19c 2.

### R-2 IC-21i boss bar: the "clip ends" frame rule has a reading one frame off the design (P-28 AC-04 (b)/(d))
- Location: `INTERFACE_CONTRACTS.md:4479` (IC-21i "보스 바가 보이는 HP", 격파한 걸음 bullet).
- Problem: the text says the bar disappears "the frame after the defeat clip ends". It then defines "clip ends" as the first frame where `Player.Current` is no longer that clip, with the parenthetical "if the step ended in that clip, the frame after `StepFinished`". `EventPlayer.Advance` ends the clip (`EndClip`) and, in the same `Tick`, calls `NextClip`, which starts the next clip or fires `StepFinished` (EventPlayer.cs:216-263). Let F be the frame whose step-4 `Tick` ends the defeat clip. The main definition, read after the Tick, gives end = F and hide = F+1, which is the design. The parenthetical reads naturally as end = F+1 and hide = F+2, which breaks AC-04 (d). A literal "draw while `Current` is the defeat clip" check in frame F's `Build` hides one frame early, which breaks (b). The P-28 AC-04 setup is exactly the last-clip case.
- Impact: 068's frame-exact PlayMode test passes or fails depending on which reading the implementer picks. The contract's job is to remove that guess.
- Fix: one rule written against the code's order. F = the frame whose step-4 `Player.Tick` brings the defeat clip to its length; in that Tick `Current` leaves the clip, and if it was the step's last clip `StepFinished` fires. Frame F's step-6 `Ui.Refresh` still draws "0/m" (alpha 1, fill 0). From frame F+1 the bar is not built. Remove the "`StepFinished` 뒤의 프레임" parenthetical.

### R-3 IC-21n "complete list" misses the SpriteBank members 060 made public, including the one the design names (P-15 AC-05)
- Location: `INTERFACE_CONTRACTS.md:4548` (IC-21n `SpriteBank` row, which lists only `OutlineOf`); also IC-21g faint text (:4434) and ARCH §15.5 P-15 row.
- Problem: IC-21n says it collects every public member 058–073 added outside the contract. 060 (c5760d9) also shipped public `Squash(Sprite, int percent)`, `Silhouette(Sprite)`, `Pattern(string, int, int, string)` and `static PixelsOf(Sprite, out int, out int)` (SpriteBank.cs:218/233/277/310); BoardView.Effects.cs:356/361 uses Squash and Silhouette. `grep Squash|Silhouette|PixelsOf Docs/tech` finds nothing. Design P-15 AC-05 (PRESENTATION:522) and §14.1 40 define the faint as the "**SpriteBank.Squash 대응**", with h = round(16 × ratio), bottom-anchored, source row min(15, floor((y+0.5)·16/h)). Task 075 requires "every shipped public member … documented" and check (3) names P-15 AC-05.
- Impact: later tasks with `Scripts/Systems/` in scope (064, 067, 068) see no contract that pins `Squash`, so they may rename it or change its mapping. Tests that build the P-15 AC-05 reference picture have no contracted helper.
- Fix: add to the SpriteBank row (owner 060):
  - `Squash(Sprite, int percent)`: same canvas; body height round(h·p/100) at the bottom; body row y ← source row min(h−1, floor((y+0.5)·h/nh)); transparent above; cached per (source, percent); 100 → source; unreadable → null. Say it is the P-15 AC-05 / §14.1 40 correspondence.
  - `Silhouette(Sprite)`: P-09/P-24 white silhouette.
  - `Pattern(…)`.
  - `PixelsOf(Sprite, out w, out h)`: the CPU-compose helper (CONV §4).
  - Add one line in IC-21g's faint text: "생성 기절의 주저앉기 = `SpriteBank.Squash` [본선 060]".
  - (`ColorOf`/`Pack`/`Unpack` date from 014 and are outside IC-21n's stated range, so they are not required here. This is one point where I disagree with pre-review testability-2.)

## Warnings (APPROVED-level, fix in the same pass if convenient)

- **W-1 Boss-bar assertion surface** (`IC:4483` IC-21i 시험(068), `:4524` IC-21m 068 row): "막대 채움 항목의 사각형 폭" points at an unnamed item. `UiItems.AddMeter` adds the fill as `Panel(null, …)` and only when fill > 0 (UiItems.cs:35), so at AC-04 (b) "채움 0 up" no such item exists. State the surface: `Ui.Find(BossBarLayer.Name).Fill` (0 = empty) with width `UiItems.FillRect(bar.Rect, bar.Fill).width`, absent bar = `Ui.Find(BossBarLayer.Name) == null`. Also in IC-21m replace "`Player` 걸음 0" with "`Player.StepsFinished`·`ClipsStarted` unchanged". (Pre-review consistency-4 and testability-3, merged.)
- **W-2 `BossBanners.DefeatedKind` — opposite instructions** (`IC:3919` vs `:4542`): IC-21b says removing the constant is the next editor's job; IC-21n says "지우지 않는다(덧붙임만 원칙)". 068 has `Scripts/Gameplay/` in scope. Pick one; keeping it fits the IC-21n add-only rule.
- **W-3 Owner attributions** (`IC:4534`; `ARCH:569`): `NoticeBoard` owner is 059 (2d7fc5d, AD-82, IC-21d header), not 058. The ARCH §14.4 059 row credits "설정 상수" (IC-19h) to 059, but IC-19h itself and git (380560b) say 058. Move it to the 058 row or drop it.
- **W-4 068 task text vs IC-21m** (Orchestrator note, outside architect scope): `SPIRITDEPTHS-068.json` H-2 acceptance says "PlayMode tests cover g1 and g2". IC-21m and ARCH §14.5 bind (g1)–(g3) (FEATURE:831). Add a sentence to the §14.5 "계약 동기화 13에서 바뀐 것" paragraph saying that the 068 acceptance must include g3 (resume slot kept, `Router.Resume.Pending` unchanged), so the Orchestrator updates the task file.
- **W-5 Frame step 2 wording** (IC-21d new frame order, step 2): "그 앞에 GameApp은 `TakePrewarmStall`… `FxTime += …`" — in code (GameApp.cs:104-106) this happens before step 1 (`RunPendingPress`). It is harmless because step 1 uses no dt; say "프레임 맨 앞".

## Pre-review findings — disposition
| id | verdict |
|---|---|
| consistency-1 | kept → R-1 |
| consistency-2, testability-1 | kept (merged) → R-2 |
| consistency-3, testability-2, coverage-1 | kept (merged) → R-3. Dropped the ColorOf/Pack/Unpack part (from 014, outside IC-21n's range) |
| consistency-4, testability-3 | kept → W-1 |
| consistency-5 | kept → W-2 |
| consistency-6 | kept → W-3 |
| testability-4 | kept → W-4 |
| (new) | W-5 |

## Items not reflected but acceptable
- 055 NEW-1/NEW-2, 071 NEW-A–D, the 057 P-60 U=1 question: these are design-tidy items, closed by 074 (PRESENTATION §14.1 39, P-50 observation item). The ARCH 071 row records "남은 NEW-A~D는 074가 닫음". They are not contract items.
- 061 "unity-playmode settle only from a run containing P66_AC03": an Orchestrator settlement note, not a contract item.
- 051 leak-probe diagnostics: recorded and declined with a reason (ARCH §11).

## Checklist
1. Spec and acceptance: not met yet. AC-1 fails on R-1 and R-3 (one listed item half done; one shipped member missing from the stated-complete list). AC-2 (ARCH rows) is met.
2. Conventions: doc-only; Core untouched.
3. Boundaries: only `Docs/tech/` plus the task file.
4–5. N/A (docs).
6. No duplicated contract text beyond the cross-references.
7. Breaks nothing in code. R-1 and R-2 could mislead 068 and QA.
8. N/A.
9. Next-task implementability: R-2 forces a guess on 068's frame-exact AC, so it is CHANGES_REQUESTED.
