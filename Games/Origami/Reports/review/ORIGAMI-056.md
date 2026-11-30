# Review ORIGAMI-056 — v3 Docs/tech sync (round 1)

**Result: APPROVED_WITH_WARNINGS**

Reviewer: code-reviewer · Branch: claude/serene-fermat-4bwjlo · Base: 6d1ddfe · Commits: fcb6778, 46f4ddd

## Verification
- `check_scope.py Origami ORIGAMI-056` → OK (changes: Docs/tech/{ARCHITECTURE,CODING_CONVENTION,DATA_STRUCTURE,INTERFACE_CONTRACTS}.md + own task file)
- `verify_core.sh Origami` → PASS, 1165/1165 (doc-only change, sanity run)
- `check_meta.py Games/Origami/Unity` → OK

## Acceptance criteria
1. **Shims no longer listed as current members** — PASS. C-120 is now marked "v2 record, not current surface", and the `BookLayout` block is replaced by a deleted-history comment. In C-321 (`BookPages.Get(int,…)`, `ContentsEntry.Owned/PagePrice`, `CoverInfo.PagePrice/Owned/Buyable`), C-330 (`TotalDays`, `Pricing.SalePrice(string,Grade,int)`), C-350 (`OpenBook()`, `BuyPage`), C-351 (`PopularModelId`) and C-371 (`OpenBook()`, `BuyPage`), the `[Obsolete]` lines became `[T11 삭제됨]` comments that name the replacement. ARCHITECTURE §15.0/§15.5 rows say "T11에서 삭제(완료)", and §15.6 has a header/history note that marks the table as historical. Checked against code: `grep -rn Obsolete Core` → 0 hits. `PagePrice|BuyPage|PopularModelId|TotalDays|BookLayout.` → 0 hits in Core/Scripts. The stale `BookPage.BookId` T3–T5 caveat was correctly simplified.
2. **C-340 / dusk band** — PASS. `StoryCatalog.LastPageTitle = "마지막 쪽 — 용"` is 9 chars (3+1+1+1+1+1+1). Total 339+188+9 = 536 matches `StoryCatalogTests.cs:70` and the code doc comment. ARCHITECTURE:212 now says `1 − used/RuleConstants.DailySheets` with used = clamp(DailySheets − SheetsLeft, 0, DailySheets). This matches `WorkshopView.cs:448-449` exactly.
3. **W-2 / W-3 decisions** — PASS.
   - A3-19 (no Core flag, prefix `"빚 "`) plus the new C-370 format invariant. Checked against `GameTexts.SettlementLines`: only the Paid/Failed quota lines start with `"빚 "`. `"빚을 갚지 못했어요"` has no space, and the other lines start with a day number, model name, "합계" or "정산 후". `OrigamiGui.QuotaLinePrefix = "빚 "` with Ordinal `StartsWith` gated on Status ≠ None (`OrigamiGui.cs:400,587`) matches C-394. `EmphasizedLines` exists.
   - A3-20 / C-394: the labels match `WorkshopTexts` (`LetterTitle` "편지", `GuestTitle` "밤손님", `ReceiptTitle(Q)` "영수증 · Q원", `LettersTitle`, `LetterLabel` "첫 편지"/"영수증 n", `BuyLampOil` = "기름 사기(" + LampOilPrice + ")"). They also match `OrigamiGui.StoryTitle` (S10 → `LastPageTitle`, receipts → quota amount of that number) and CONTENT_SPECS §6.8/§6.10 "기름 사기(100)". A follow-up is named in the task notes.

## Findings

### W-1 (warning, follow-up) — design docs still disagree with the synced tech docs
- Location: `Games/Origami/Docs/design/GAME_RULES.md` R-024 ("8자 / 535자") and R-026 ("등불 기름 100" wording). This is out of this task's scope and noted in INTERFACE_CONTRACTS C-340 and ARCHITECTURE A3-20.
- Impact: two sources of truth disagree until fixed. A future implementer reading GAME_RULES could "fix" correct code or tests back to 535 chars.
- Recommendation: the Orchestrator should create the game-designer follow-up task named in the task notes (R-024 → 9 / 536, R-026 wording consistent with A3-20).

### W-2 (warning, process) — A3-19 / A3-20 not yet in Docs/DECISIONS.md
- Location: ARCHITECTURE §15.7 rows A3-19, A3-20. Copying them is the Orchestrator's job (DECISIONS.md is outside the architect's scope).
- Impact: the decision log is incomplete until the rows are copied.
- Recommendation: the Orchestrator copies A3-19/A3-20 to `Games/Origami/Docs/DECISIONS.md` when it closes the task.

No blocking issues. The changes are documentation-only, accurate against the current code, and keep v2 history notes as the AC allows.
