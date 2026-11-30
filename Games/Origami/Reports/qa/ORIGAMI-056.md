# QA ORIGAMI-056 — v3 Docs/tech sync

**Result: PASS → COMPLETED**

QA: qa-engineer · Branch: claude/serene-fermat-4bwjlo · Base: 6d1ddfe · Implementer commits: fcb6778, 46f4ddd · Review: 55912f3 (APPROVED_WITH_WARNINGS)
Verification items: `review` (pass). There are no `unity-*` items, so CI is not needed.

## Commands
- `bash studio/scripts/verify_core.sh Origami` → PASS, 1214/1214 (1165 before this run + 49 new QA cases)
- `python3 studio/scripts/check_meta.py Games/Origami/Unity` → OK
- `python3 studio/scripts/check_scope.py Origami ORIGAMI-056 --role qa` → OK
- `git diff --stat 6d1ddfe HEAD`: only `Docs/tech/{ARCHITECTURE,CODING_CONVENTION,DATA_STRUCTURE,INTERFACE_CONTRACTS}.md`, the task file, and the review report changed.

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | C-120/C-350/C-351/C-371 and ARCHITECTURE §15.6 no longer list the deleted shims as current members | PASS | INTERFACE_CONTRACTS:450 marks C-120 as a "v2 기록 — 현재 표면 아님" record, and :47 of C-120 changes `BookLayout` to a deleted comment. C-350 :1854, C-371 :2073 (`OpenBook()`, `BuyPage`), C-351 :1951 (`PopularModelId`), C-330 :1689/:1699 and C-321 :1653/:1656 are now `[T11 삭제됨]` comments that name the replacement. `grep "\[shim"` finds only the explanatory notes at :5/:1524. ARCHITECTURE:644 gives §15.6 a "현재 상태" header that says the table is history. Code: `grep -rn Obsolete Core Scripts` → 0. `PagePrice|BuyPage|PopularModelId|TotalDays|BookLayout|OpenBook()` in Core/Scripts → 0. |
| 2 | C-340 LastPageTitle 9 chars, total 536; evening band = 1 − used/DailySheets | PASS | `StoryCatalog.cs:14` `"마지막 쪽 — 용"` (9 chars). INTERFACE_CONTRACTS:1817/:1825 give 339+188+9 = 536. Existing tests `StoryCatalogTests.R024_LastPageTitle` and `CrossModuleTests.Story_LastPageTitle_IsNineCharacters` pass. ARCHITECTURE:212 = `1 − used/RuleConstants.DailySheets`, used = clamp(DailySheets − SheetsLeft, 0, DailySheets). This matches `WorkshopView.cs` (`Mathf.Clamp(RuleConstants.DailySheets - snapshot.SheetsLeft, 0, …)`; `SetDusk(1f - used / (float)RuleConstants.DailySheets)`). |
| 3 | W-2/W-3 decisions recorded; the contract text matches the UI or a follow-up is named | PASS | A3-19 (ARCHITECTURE:683): no Core flag, `"빚 "` prefix. C-370 format invariant at INTERFACE_CONTRACTS:2051, C-394 at :2134. A3-20 (ARCHITECTURE:684) covers the Runtime-only `WorkshopTexts` labels and the button `"기름 사기(100)"`. C-394 :2133/:2136 match the labels. The task notes name the game-designer follow-up (GAME_RULES R-024 and R-026). QA added tests (below) that make the new C-370 invariant executable. |

## Tests added
`Unity/Assets/Game/Tests/EditMode/Core/Qa/QuotaLinePrefixInvariantQaTests.cs` (+ .meta). Before this, no test pinned the C-370 "quota line format invariant" (A3-19) that the Runtime emphasis relies on. The new tests check the following:
- `EveryNight_PoorExactRich_QuotaPrefixOnlyOnQuotaLine`: nights 1..12 × money {0, 2, 30, 100000} (48 cases). The number of `SettlementLines` lines that start with Ordinal `"빚 "` is 1 when `Quota.Status ≠ None` and 0 otherwise. That line starts with `빚 {Q}원 `, Paid lines contain ` 냄 → 남은 돈 `, and Failed lines contain ` — 모자람 `. This also covers the Failed and Bankrupt endings (`빚을 갚지 못했어요` has no space, so it does not match).
- `FullRunWithSales_QuotaPrefixOnlyOnQuotaLine`: a 12-night run with sales lines on every night. Same invariant, and at least one quota night is covered.
All 49 pass.

## Bugs
None.

## Observations (not defects of this task)
- O-1 (already the reviewer's W-1): GAME_RULES.md:327 still says "8자 — 합계 535자", and :356 still says "등불 기름 100". A game-designer follow-up is needed (named in the task notes).
- O-2 (already the reviewer's W-2): A3-19/A3-20 are not yet in `Docs/DECISIONS.md`. The Orchestrator copies them.
- O-3 (Low, documentation): v2 C-192 (INTERFACE_CONTRACTS:1113, `IBookHost.BuyPage`/`ClickBuy(string)`) has no "replaced by C-392" marker. Header line 3 still lists C-190~C-198 as valid in v3. C-392 says "v3로 교체", so the current surface can be worked out. C-192 is outside this task's acceptance list. A one-line marker could be added in a future architect doc pass.

## Untested
- Runtime behaviour (quota-line emphasis, dusk band, labels) was checked only against the code by reading it. PlayMode/CI already covered it in ORIGAMI-052 (CI 46392863716). This task changes no code, so there was no Unity run.
