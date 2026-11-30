# Review ORIGAMI-045 (round 1): v3 Core run calendar, quotas, saturation, night settle, endings, story table

**Result: APPROVED_WITH_WARNINGS**

Base: b4b3dc1 · Commits: d3265d4, 20245c4 (`ORIGAMI-045:`)

## Verification
- `python3 studio/scripts/check_scope.py Origami ORIGAMI-045` → OK
- `python3 studio/scripts/check_meta.py Games/Origami/Unity` → OK
- `bash studio/scripts/verify_core.sh Origami` → PASS, 840/840 (0 failed)
- Independent check (script): the 24 x 18 price table in `SaturationPricingTests.Table` matches CONTENT_SPECS §5 cell by cell (ids, books, base prices, all 432 values).
- Independent check: the 9 non-empty `StoryCatalog` texts add up to 339 characters (F-015 AC-01). `LastPageTitle` is 9 characters (see W-1).

## Checklist
1. **Spec/contract**: The C-330 additions match the contract: the constants, `SaturationPct`, the saturated `SalePrice` overload (same formula: floor of the v2 price times saturation / 100) and `RunEndReason` 3..5 at the end of the enum. C-331 `RunCalendar`, `QuotaInfo`, `SaleItem`, `PricedSale`, `QuotaStatus`, `QuotaOutcome`, `NightOutcome` and `NightRules` match exactly. `Settle` follows R-016 steps 1-4: on Failed the money is not taken and NextDay = day; night 12 goes to day 13 with no bankruptcy check; on other nights NextDay = day + 1 and money < 2 → Bankrupt. All C-331 expected values are tested. C-335 IDs, priorities, texts (= CONTENT §8), Retry kinds and Evaluate order/epilogue/exceptions match. C-340 has 11 rows (ID, trigger, number, book, kind, text, rereadable) matching R-024. `Fire` returns table order, skips already-fired beats, ignores arguments for boss triggers and throws on a null log.
2. **Conventions**: No UnityEngine. Namespaces are `Origami.Core.Run/Endings/Story`. Run, Endings and Story do not reference Catalog (ARCHITECTURE §15.2: B3 and 6 books are literals, cross-checked in T5). Types are immutable, constructors internal (SaleItem public per contract), and collections are exposed as ReadOnlyCollection.
3. **Add-only A3-2**: No existing public member's value, signature or behaviour changed: v2 `SalePrice`, `TotalDays` 7, `DailySheets` 5, v2 `EndingRules` and Completed are untouched. The only existing test file edited is `EconomySurfaceTests.cs`, which is a listed surface file, and that edit only adds the new members and enum values.
4. **Null/invalid states**: All contract exceptions are present. `Fire` ignores null log entries.
5. **Performance**: The static tables are allocated once. `Price` and `Fire` allocate small lists per call, which is fine.
6. **Duplication**: None. The saturated overload reuses the v2 overload.
7. **Regression risk**: Low. The changes are additions only and all 735 pre-existing tests still pass.
8. **Tests**: The tests are meaningful and use spec values: the full price table, F-010 AC-06 [12,10,2], F-011 AC-02/AC-03 order values, F-001 AC-03/08/09/10/11/12, F-012 AC-01/AC-02, F-013 AC-02 NextQuota, R-024 table and Fire cases, and surface pins.

## Findings

### W-1 (Low, doc): LastPageTitle length 8 vs 9
- Location: `Games/Origami/Unity/Assets/Game/Core/Story/StoryCatalog.cs` (`LastPageTitle` XML comment: "8 characters, part of the 535-character text budget"). The same claim is in INTERFACE_CONTRACTS C-340 and GAME_RULES R-024.
- Problem: The literal `"마지막 쪽 — 용"` (dictated by C-340 and R-024) is 9 characters, so the text total is 536, not 535. The test correctly pins length 9, so the code comment contradicts both the code and the test.
- Impact: Documentation only. The budget is still within 600. No behaviour impact.
- Fix: game-designer/architect should correct R-024/C-340 to 9 / 536 (as the developer already noted in the task). The code comment should be corrected in the next task that touches StoryCatalog (T5). This does not block.

### I-1 (Info): extra validation in EndingRules.Evaluate
- Location: `Games/Origami/Unity/Assets/Game/Core/Endings/EndingRules.cs`, `Evaluate`.
- Problem: An undefined `dragonGrade` value (not None/Star1..3) throws ArgumentOutOfRangeException for every reason. C-335 does not list this exception.
- Impact: It is stricter than the contract only for enum values outside the defined range, which callers cannot produce legitimately. It is documented in the XML comment.
- Fix: Optional. The architect may add it to C-335 for completeness. No code change required.

## Status
APPROVED_WITH_WARNINGS → task set to QA (review=pass).
