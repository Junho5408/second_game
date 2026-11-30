using System;

namespace Origami.Core.Economy
{
    /// <summary>
    /// Economy and run rule numbers (C-330, GAME_RULES "기본 수치" v3). The only place these values live (the quota table is
    /// <c>Run.RunCalendar</c>); other modules hold their own constants (FoldPlanner, DropSnap, Grading, RoomLayout).
    /// </summary>
    public static class RuleConstants
    {
        /// <summary>START_MONEY, PAPER_COST.</summary>
        public const int StartMoney = 20, PaperCost = 2;

        /// <summary>DAILY_SHEETS of days 1..12 (free tutorial sheet included; v2 5 → v3 6, D2).</summary>
        public const int DailySheets = 6;

        /// <summary>GRADE_PCT (%) per grade.</summary>
        public const int GradePctStar3 = 150, GradePctStar2 = 100, GradePctStar1 = 60;

        /// <summary>Demand percent (popular book / normal) and the price divisor (100 × 100).</summary>
        public const int PopularPct = 150, NormalPct = 100, PriceDivisor = 10000;

        /// <summary>v3 run length: 12 work days (4 chapters × 3 days, R-005) and the boss night on day 13.</summary>
        public const int WorkDays = 12, BossDay = 13, ChapterDays = 3, ChapterCount = 4;

        /// <summary>R-015 saturation percent for the 1st / 2nd / 3rd-or-later copy of the same model in one night, and its divisor.</summary>
        public const int SaturationPct1 = 100, SaturationPct2 = 60, SaturationPct3 = 30, SaturationDivisor = 100;

        /// <summary>R-022: total of the four quotas (30 + 100 + 260 + 610, checked against <c>RunCalendar.Quotas</c> in tests).</summary>
        public const int DebtTotal = 1000;

        /// <summary>R-026 lamp oil: price, max one per run, boss sheets it adds.</summary>
        public const int LampOilPrice = 100, LampOilMax = 1, LampOilBossSheets = 2;

        /// <summary>R-025 boss night: guest HP, lamps, boss sheets (without oil), demand list size.</summary>
        public const int BossHp = 12, BossLamps = 3, BossSheets = 9, BossDemandCount = 4;

        /// <summary>R-018 v3: GOOD/TRUE with final money ≥ this get the epilogue line.</summary>
        public const int EpilogueMoney = 300;

        /// <summary>[shim T5→T11] v2 run length, now = <see cref="WorkDays"/> (Runtime calendar / debug hooks only).</summary>
        [Obsolete("v3 shim — T11에서 삭제: WorkDays, BossDay")]
        public const int TotalDays = WorkDays;
    }
}
