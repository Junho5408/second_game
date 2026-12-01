namespace SpiritDepths.Core.Rules.Movement
{
    /// <summary>
    /// Base action costs in quarter turns (GAME_RULES "명령 목록", CODING_CONVENTION §1.6) and the R-002 speed constants.
    /// Lives in Rules/Movement (not Session) so that every rule module after P04 — which may reference Movement but not
    /// Session (ARCHITECTURE §2.1) — can spend the same costs through <see cref="ActionClock"/>.
    /// </summary>
    public static class RuleCosts
    {
        /// <summary>Move / swap (1.0).</summary>
        public const int Move = 4;

        /// <summary>Basic attack from a Move command (1.0).</summary>
        public const int Attack = 4;

        public const int UseMove = 4;
        public const int Wait = 4;
        public const int PickUp = 4;
        public const int UseItem = 4;
        public const int Throw = 4;
        public const int Drop = 4;
        public const int Equip = 4;

        /// <summary>Search (2.0).</summary>
        public const int Search = 8;

        /// <summary>Time-free commands (Descend, party orders, Release, LearnChoice, ChooseItemTarget).</summary>
        public const int Free = 0;

        /// <summary>R-002: a fast species pays 50 % for <c>ActionKind.Move</c> only.</summary>
        public const int FastMovePercent = 50;

        /// <summary>100 % = unchanged cost.</summary>
        public const int PercentBase = 100;
    }
}
