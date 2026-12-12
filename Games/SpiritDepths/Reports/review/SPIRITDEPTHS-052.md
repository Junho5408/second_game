# Review SPIRITDEPTHS-052 — 계약 동기화 11 (docs only)

**Result: APPROVED_WITH_WARNINGS**

Base commit: 8bbb682 · Reviewed commits: 8eee4e1, 7f236e6 · Branch: worktree-agent-a1a51df8b97a949b6

## Verification
- `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-052` → OK (only `Docs/tech/` + own task file)
- `bash studio/scripts/verify_core.sh SpiritDepths` → PASS (3307/3307)
- `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` → OK
- `grep -rn "047에서" Games/SpiritDepths/Docs/tech` → 0 hits

## Acceptance criteria
| Item | Result |
|---|---|
| 047 item 1: IC-18 `CursorWindow` close rule / AD-60 ① (`Close(WindowId.Cursor)` = `Cancel()` of the current choice, idle → no effect, `IsOpen => AwaitingCommand` unchanged, `CloseAll` keeps `Cursor?.Cancel()`) | matches `CursorWindow.cs`, `HudLayer.cs:104-105`, `WindowContext` |
| 047 item 2: `protected bool Opened { get; set; }` | matches `WindowBase.cs:47` (IC-18 :3305) |
| 047 item 3: `KnownLine`/`WalkLine` in IC-15, IC-18 `CursorWindow.KnownLine` removed | matches `Targeting.cs:180-308`; no Runtime `KnownLine` |
| 047 item 4: `UiRoot.IconOf` real-null normalisation | matches `UiRoot.cs:96-104`, `BagWindow` |
| 047 item 5: `SoundBoard` volumes get/private set, 0..100, default 80 | matches `SoundBoard.cs:87-101` |
| 047 item 6: DS-14/DS-16 `recruitMin <= recruitMax`, path `values.recruitMin` | matches `ContentValidator.cs:1104-1107`, tests in `ContentValidatorRuleTests` |
| 047 item 7: :15 header, markers removed | OK (grep 0) |
| 050 W2-1 (IC-16 AC-08 (b)) / W2-2 (`CoverSpots` order) | matches spec and `ReferenceBot.cs:383-392, 435-470` |
| §11 measurement column / AD-69 | matches QA 045 §3/§5 and DECISIONS AD-69 (480 s) |

## Findings

### W-1 (low) DS-20 overstates hp% clamping for `RecruitRules`
- Location: `Games/SpiritDepths/Docs/tech/DATA_STRUCTURE.md:469` (`creatures[].hp` row) and `:496` (`hp` known-limits row).
- Problem: both say every hp% computation, including `RecruitRules`, is "long + int.MaxValue 자르기". `RecruitRules.HpPercent` (`Core/Rules/Recruit/RecruitRules.cs:140-143`) returns an **unclamped long**; only `Targeting.HpPct` (`Targeting.cs:198`) and `AiActions.HpPct` (`AiActions.cs:119`) clamp to int.MaxValue.
- Impact: factual mismatch between contract and code. No observable difference (recruit chance is clamped to recruitMin..recruitMax and HP results saturate at `World.HpLimit`), and the "no overflow" conclusion is still right, so nobody is forced to guess behaviour — warning only.
- Fix: "영입 `RecruitRules`는 long 그대로(자르지 않음), `Targeting.HpPct`·AI `AiActions.HpPct`는 long + int.MaxValue 자르기".

### W-2 (low) Stale §14.4 row for SPIRITDEPTHS-041
- Location: `Games/SpiritDepths/Docs/tech/ARCHITECTURE.md:525`.
- Problem: still lists "남은 것: 리뷰 041 W-7(recruitMin ≤ recruitMax)·`AiActions.HpPct` int 넘침 → SPIRITDEPTHS-047" and status "AWAITING_UNITY(046 기준 …)". 047 closed both items and `Tasks/SPIRITDEPTHS-041.json` is COMPLETED. 052 refreshed the other §14.4 rows but not this one.
- Impact: misleading progress table; readers may think the items are still open.
- Fix: mark both items closed by SPIRITDEPTHS-047 and set the status to COMPLETED.

### N-1 (Orchestrator, out of 052 scope) DECISIONS row for 046 review W2-1
- Location: `Games/SpiritDepths/Docs/DECISIONS.md:111`.
- Problem: the "046 리뷰 W2-1" row ("protected 재설정", "Close(Cursor)는 현재 커서를 끝낸다") is not aligned with the final rule now documented in IC-18/AD-60 ① (047 review item 1, third bullet). Correctly left untouched by the architect (Orchestrator-owned file).
- Fix: Orchestrator updates the row wording.

## Open notes (not defects of 052)
- The IC-16 (a)/(b) frozen-ally exemption follows the unmerged SPIRITDEPTHS-054 wording; resync if 054's review changes it.
- The Qa013 AC-08 oracle does not include the frozen-ally exemption yet — needs a follow-up task (already recorded in the task notes).

W-1 and W-2 can go into the next contract-sync task; they do not block completion.
