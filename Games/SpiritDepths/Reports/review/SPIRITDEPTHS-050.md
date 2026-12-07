# Review — SPIRITDEPTHS-050 (계약 동기화 10: 045 봇 표면·049 봉인 탐색·lightDim 150)

- Reviewer: code-reviewer
- Branch: worktree-agent-aa68bc14f40fe1736. Base commit: cc51470.
- Round 1 reviewed aa4004b and 706afb6 and returned CHANGES_REQUESTED (R-1..R-5, W-1, W-2).
- Round 2 reviews the fix commits `git diff 064f6b2 HEAD`: bcdeedd (docs) and 0bd7c03 (task file).
- Implementation compared against, read-only: worktree-agent-a6a6301254508b85f, `Core/Bot/ReferenceBot.cs` (CoverSpots :435-470), `BotRunner.cs`.
- Specs used: CONTENT §13.2, FEATURE_SPECS F-025 AC-05..AC-08.

## Result: **APPROVED_WITH_WARNINGS**

All five required fixes (R-1..R-5) and both warnings (W-1, W-2) from round 1 are correctly applied and match the 045 code and the specs. I found no new contradictions. Three wording nits remain. None of them blocks this task, because the authoritative text is named next to each one.

## Verification run by the reviewer
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-050` | OK |
| `git diff 064f6b2 HEAD --stat` | Changes Docs/tech/{ARCHITECTURE,DATA_STRUCTURE,INTERFACE_CONTRACTS}.md and the task file only |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 3227/3227 (docs-only task, no code change) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

## Round-1 findings
| ID | Status | Evidence |
|---|---|---|
| R-1 | fixed | IC-16 lists the internal `CoverSpots(area, toCover, radius)`. The description matches ReferenceBot.cs:435-470: greedy cover, a strict `>` so the first cell wins ties, Chebyshev ≤ radius, the result sorted by (y, x), an empty result when `toCover` is empty, and the `best == 0` guard. |
| R-2 | fixed | DS-14 gives each bot-read key its own consequence. `searchRadius` → k·D·P and AC-07. `lightDim` → AC-05 boundaries and the `dim_no_fruit_rate` name. `stabPct` → the rule-1 score. |
| R-3 | fixed | Rule 1 now says 800 for "위력 0인 기술과 자신(Self)·아군(Ally) 기술 — 위력과 상관없이", which matches the code. |
| R-4 | fixed | The knot order is 단단 → 날쌘 → 공명, ids `sturdy_knot` → `nimble_knot` → `resonance_knot`. This matches items.json, CONTENT §5.1 and `KnotRank`. No 튼튼/울림 knot names remain in Docs/tech. |
| R-5 | fixed | `Run`: db null → ArgumentNullException; negative maxTime or maxCommands → ArgumentOutOfRangeException. `RecordCommands`: db null → ArgumentNullException, `count < 0` → ArgumentOutOfRangeException, rules null → default rules. All match BotRunner.cs:31-33 and :70-71. |
| W-1 | fixed | IC-16 names F-025 AC-08 as the authority for the scope and segment rules: streaks and segments do not cross floors, (a) counts all consecutive Search, and (b) is measured until the first decision after the segment. |
| W-2 | fixed | The §14.4 row for 046 now reads "COMPLETED(050 기준)", which matches Tasks/SPIRITDEPTHS-046.json. |
| (optional) | added | The stairs exclusion in rule 9 now explains why rule 8 already returns `Descend` on the stairs cell. |

## Warnings (non-blocking)

### W2-1: IC-16 summary of AC-08 (b) is narrower than the spec
- **Location:** Docs/tech/INTERFACE_CONTRACTS.md, the 보스 층 paragraph (~:2627), the sentence "(b) 구간은 다른 규칙의 명령이 끼면 끊기고".
- **Problem:** F-025 AC-08 (b) defines a segment as a run of sealed-search commands only (rule 9 with no target). A rule-9 command that has a target also ends the segment, for example after a found secret door creates a frontier. The contract mentions only "commands from other rules".
- **Impact:** Low. The same sentence names AC-08 as the authority, and QA asserts against AC-08. A reader of the contract alone could still split segments incorrectly.
- **Fix:** At the next contract sync, write "(b) 구간은 봉인 탐색이 아닌 명령(다른 규칙 또는 목표가 있는 9번)이 끼면 끊기고".

### W2-2: CoverSpots comment claims an iteration order that the method does not impose
- **Location:** INTERFACE_CONTRACTS.md, the IC-16 internal comment for `CoverSpots` ("area를 (y, x) 순으로 훑어"). The same wording is in the 045 XML doc.
- **Problem:** The method scans `area` in the order it receives it. Only its caller (the sealed-search branch) builds `area` in (y, x) order, so "the first cell on a tie" means the first in list order.
- **Impact:** Low. A direct test that passes `area` in another order would see list-order tie-breaking, not the documented order.
- **Fix:** At the next sync, write "area를 주어진 순서로 훑어(호출자는 (y, x) 순으로 만든다)".

### W2-3: DECISIONS.md still uses the old knot names (outside 050's scope)
- **Location:** Games/SpiritDepths/Docs/DECISIONS.md:93 ("튼튼 → 날쌘 → 울림").
- **Problem:** The entry contradicts the corrected IC-16 text, items.json and CONTENT §5.1, which all use 단단 → 날쌘 → 공명.
- **Impact:** Documentation drift only. The file is Orchestrator-owned, so 050 could not change it.
- **Fix:** The Orchestrator corrects it in an `orchestrator:` commit.

## Checklist
1. The spec and acceptance criteria are met: IC-16 covers LightDim, the Aggregate exception, the label, the dim rule, rule 9 sealed search, the boss-floor handling and rejected Move → Search → Wait. No "lightDim 100" remains, and every item from reviews 045 and 049 is addressed.
2. Conventions and boundaries: OK. The change is docs-only and within file_scope.
3. Dependencies and module boundaries: not applicable to a docs-only change.
4. Null and invalid inputs are now documented for `BotRunner`.
5. Performance: not applicable. The O(W·H) cost note for the sealed-search branch is kept.
6. Duplication: the contract points to §13.2 and AC-08 instead of copying them, except for the summaries noted in W2-1.
7. Regression: none; verify_core passes 3227/3227.
8. Tests: not applicable to a docs-only task.
9. The next task can implement and test from these documents without guessing. The remaining nits each sit next to the authoritative reference.
