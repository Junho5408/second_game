using System;
using Origami.Core.Economy;
using Origami.Core.Recognition;

namespace Origami.Core.Endings
{
    /// <summary>R-018 v3 ending decision (C-335). Pure function of its inputs.</summary>
    public static class EndingRules
    {
        // Books B1..B6 (Endings does not reference Catalog, ARCHITECTURE §15.2; T5 cross-checks against BookCatalog).
        private const int AllBooks = 6;

        /// <summary>
        /// First match in priority order: 1 QuotaFailed ∨ Bankrupt → BAD-1 · 2 BossLost → BAD-2 ·
        /// 3 BossWon ∧ dragon ★3 ∧ ownedBookCount == 6 → TRUE · 4 BossWon → GOOD.
        /// Epilogue = (TRUE ∨ GOOD) ∧ finalMoney ≥ <see cref="RuleConstants.EpilogueMoney"/>.
        /// <paramref name="lampsLost"/> is validated but never changes the result (F-012 AC-02, result screen only).
        /// <paramref name="dragonGrade"/> is ignored unless the reason is BossWon (pass <see cref="Grade.None"/> = "없음").
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// reason None, Completed or undefined; finalMoney &lt; 0; ownedBookCount ∉ 1..6; lampsLost ∉ 0..3; dragonGrade not a defined grade.
        /// </exception>
        /// <exception cref="ArgumentException">reason BossWon with dragonGrade below ★2 (R-018, R-025).</exception>
        public static EndingResult Evaluate(RunEndReason reason, int finalMoney, int ownedBookCount, Grade dragonGrade, int lampsLost)
        {
            if (reason != RunEndReason.QuotaFailed && reason != RunEndReason.Bankrupt && reason != RunEndReason.BossLost &&
                reason != RunEndReason.BossWon)
                throw new ArgumentOutOfRangeException(nameof(reason), reason, "not a v3 run end reason");
            if (finalMoney < 0) throw new ArgumentOutOfRangeException(nameof(finalMoney), finalMoney, "money < 0");
            if (ownedBookCount < 1 || ownedBookCount > AllBooks)
                throw new ArgumentOutOfRangeException(nameof(ownedBookCount), ownedBookCount, "owned books 1..6");
            if (lampsLost < 0 || lampsLost > RuleConstants.BossLamps)
                throw new ArgumentOutOfRangeException(nameof(lampsLost), lampsLost, "lamps lost 0..3");
            if (dragonGrade != Grade.None && dragonGrade != Grade.Star1 && dragonGrade != Grade.Star2 && dragonGrade != Grade.Star3)
                throw new ArgumentOutOfRangeException(nameof(dragonGrade), dragonGrade, "undefined grade");

            switch (reason)
            {
                case RunEndReason.QuotaFailed:
                case RunEndReason.Bankrupt:
                    return new EndingResult(EndingIds.Debt, false);
                case RunEndReason.BossLost:
                    return new EndingResult(EndingIds.FoldedNight, false);
                default: // BossWon
                    if (dragonGrade != Grade.Star2 && dragonGrade != Grade.Star3)
                        throw new ArgumentException("BossWon needs a dragon of ★2 or better", nameof(dragonGrade));
                    bool epilogue = finalMoney >= RuleConstants.EpilogueMoney;
                    bool trueEnding = dragonGrade == Grade.Star3 && ownedBookCount == AllBooks;
                    return new EndingResult(trueEnding ? EndingIds.RisingDragon : EndingIds.Dawn, epilogue);
            }
        }
    }
}
