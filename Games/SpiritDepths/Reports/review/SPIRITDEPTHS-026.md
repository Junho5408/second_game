# Review — SPIRITDEPTHS-026 (계약 동기화 4: P05·P07·P12·PathBuffer·AD-35 후속)

- Reviewer: code-reviewer
- Base commit: 13a7dc478a34113d4839aafbf4454ce1daec167d
- Reviewed commits: b9152b8 (docs), f102435 (status)
- **Result: CHANGES_REQUESTED**

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-026` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (1812/1812) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

Diff: ARCHITECTURE.md (+/-28), CODING_CONVENTION.md (8), DATA_STRUCTURE.md (10), INTERFACE_CONTRACTS.md (+~540/-~140), task file. All within `Games/SpiritDepths/Docs/tech/`.

## Checked and correct
- Review 007 D-1..D-5 (P05): `AttackResolved` before its `HpChanged`, `HpAfter` = HP after the hit (CONV §1.8 exception, AD-36); no `AttackResolved` for self/ally/summon moves; power-0 → Effectiveness 100; `ValidateMove` order OnCooldown → NotSupported/NoTarget per effect → shape; `IStatusBehaviour` signatures with World; `HitRules` internal constants, `IsAlwaysHit` sleeping check wilds only; `StatusRules` ctor/`Behaviour`/`Has`; `ResolveFaint` details; install orders 100/600/700; MoveShapes.
- Review 009 (P07): `GenerationFailedException` (message, Floor, Attempts), PaintContext helpers and exceptions, entrance/exit `room_empty`, DeckKeys strings, boss floors Attempts = 1, RespawnPhase whole-time behaviour, FloorConstraints door/8-dir rules.
- Review 014 r1/r2 (P12): IC-17/IC-18 public members match the code (InputFrame, GameKey, InputMapper, GameApp, AppOptions, AppServices, UiRoot, WindowHost, FileSaveStore, SoundBoard, SpriteBank, ContentBoot, EventPlayer, BoardView, CameraRig, CellShade, ShotTour/ShotPose); Boot and frame order match `GameApp.Init`/`ProcessFrame`.
- Review 024 W-1 `World.PathBuffer`; QA 006 OBS-2 / AD-42 vs `RespawnPhase.IsCheckTime`; review 021 W-01/W-02 (DS-20 nullable fields, decoder exceptions); review 025 stale AD-35 "아직 코드에 없음" notes removed.
- Cross-references (CONV §1.8/§1.9/§3, ARCH §5/§6.1/§11/§14.3, IC numbers) hold.
- Independent probes (by the checker, scratch copy): moving the AttackResolved emit after `ApplyDamage` fails 1 test; removing the `t.IsWhole` guard in RespawnPhase fails 8 tests — both new contract claims are pinned.

## Findings

### F-1 (must fix) — IC-09c QA 025 O-1 note states the wrong rule for arrived steps
- **Where**: `Games/SpiritDepths/Docs/tech/INTERFACE_CONTRACTS.md` line 1487 (new in b9152b8).
- **Problem**: The note says the automation is dropped silently when the run ends during a step "(도착하지 않음)", and "도착한 걸음에서 끝나면 `AutoStopped(Arrived)` 뒤에 `RunEnded`". The code (`Core/Session/GameSession.cs` `EvaluateAutomation`, lines ~268-279) drops `_auto` with no event whenever `TurnEngine.Advance` returns `AdvanceStop.RunEnded`, **regardless of arrival** — `CheckStop` (and so `Arrived`) is evaluated only when the Advance returned `HeroTurn`. Example: Travel reaches its target, then a wild kills the hero in the same Advance → no `AutoStopped(Arrived)`, `AutoStop == null`, `State == RunEnded`. The only path that yields `AutoStopped(Arrived)` followed by `RunEnded` is Travel arriving on an item cell where the Advance inside `AutoPickUp` (line ~298) ends the run (`StopAutomation` emits after `AutoPickUp`, `Finish` then adds `RunEnded`).
- **Impact**: Acceptance criterion 1 requires exact semantics. P13/P14 Runtime or QA authors following this contract would expect an `AutoStopped(Arrived)` event on an arrive-then-die step and write wrong presentation code or failing tests.
- **Fix**: Drop "(도착하지 않음)"; state that any step whose Advance ends the run drops the automation silently (arrived or not), and that `AutoStopped(Arrived)` → `RunEnded` happens only on the Travel auto-pickup path (arrival on an item cell, the pickup's Advance ends the run).

### F-2 (fix in the same pass) — IC-18 FileSaveStore write step ③ trigger is over-broad
- **Where**: INTERFACE_CONTRACTS.md ~line 2460 ("③ ②가 IOException·PlatformNotSupportedException이면 .bak 경유").
- **Problem**: In `FileSaveStore.Write` the `.bak` fallback runs only when the target existed (the Replace branch) and the exception is not `UnauthorizedAccessException`; a failed Move (no target) or an UnauthorizedAccessException gives up immediately (tmp deleted, `write` warning).
- **Impact**: Tests written from the contract (via `ISaveFileSystem` injection) could expect a fallback that never happens.
- **Fix**: "③ 대상이 있었고 ②의 Replace가 IOException·PlatformNotSupportedException(UnauthorizedAccess 제외)이면 .bak 경유; 그 밖의 ② 실패는 .tmp 지우고 포기".

### F-3 (minor) — IC-18 warning kinds omit `rollback`
- **Where**: INTERFACE_CONTRACTS.md ~line 2457 (`WarningCount` comment: 만들기·복구·읽기·쓰기·지우기·정리).
- **Problem**: Code also warns with kind `"rollback"` (`RollBack`). Seven kinds, not six.
- **Fix**: add 되돌리기(rollback) to the list.

### F-4 (minor) — IC-18 failed write: `.tmp` cleanup lost
- **Where**: INTERFACE_CONTRACTS.md ~line 2464 ("쓰기는 포기(이전 파일 그대로)").
- **Problem**: Every give-up path in `Write` also `TryDelete(tmp)`; the previous wording that a failed write tries to delete the `.tmp` was replaced.
- **Fix**: "쓰기는 .tmp를 지우려 한 뒤 포기(이전 파일 그대로)".

### Note for the Orchestrator (not a doc fault)
- AD-42 has no row in `Docs/DECISIONS.md` (AD-36/37/39 → 2026-12-06, AD-38/40/41 → 2026-12-05 do). ARCHITECTURE §13 leaves copying to the Orchestrator.

## Summary
The sync is thorough and otherwise accurate; one newly added contract sentence (F-1) contradicts the code and must be corrected. F-2..F-4 are small IC-18 accuracy fixes best folded into the same commit.
