using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Combat
{
    /// <summary>R-006 hit chance, R-007 damage and resonance (IC-10a). Integer arithmetic only (AD-15).</summary>
    public static class HitRules
    {
        /// <summary>R-006 lower clamp (= balance.json hitMin; a test checks the two agree).</summary>
        internal const int HitMin = 20;

        /// <summary>R-006 upper clamp (= balance.json hitMax).</summary>
        internal const int HitMax = 100;

        /// <summary>R-006 AGI factor (= balance.json hitAgiFactor).</summary>
        internal const int AgiFactor = 3;

        // R-007 formula structure: (P + ATK) × 10 × V × E × S / ((10 + DEF) × 100 × 100 × 100).
        private const long PowerScale = 10;
        private const long DefBase = 10;
        private const long PercentBase = 100;

        /// <summary>Statuses that make attacks on their bearer always hit (R-006; Combat may not reference Rules/Status).</summary>
        private const string AsleepId = "asleep";
        private const string DazedId = "dazed";

        /// <summary>clamp(acc + 3 × (attacker AGI − defender AGI), 20, 100) with the R-006 default numbers. The rules' own roll
        /// uses balance.json (hitMin, hitMax, hitAgiFactor — a test checks they equal these defaults); a caller that must
        /// match a changed balance file should compare against the roll's AttackResolved result instead (review W-2).</summary>
        public static int HitChance(int moveAccuracy, int attackerAgi, int defenderAgi) =>
            IntMath.Clamp(moveAccuracy + AgiFactor * (attackerAgi - defenderAgi), HitMin, HitMax);

        /// <summary>No hit roll (R-006): the move's accuracy is "—" (null), or the target is asleep, a wild with AI "자는 중"
        /// (a wild-only state — R-017; an ally recruited while sleeping keeps its saved Ai value but is not "자는 중"), or dazed.</summary>
        public static bool IsAlwaysHit(World w, MoveDef move, Creature target)
        {
            if (move == null) throw new ArgumentNullException(nameof(move));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (!move.Accuracy.HasValue) return true;
            return target.HasStatus(AsleepId) || (target.Side == Side.Wild && target.Ai == WildAiState.Sleeping) || target.HasStatus(DazedId);
        }

        /// <summary>
        /// R-007: max(1, floor((P + ATK) × 10 × V × E × S / ((10 + DEF) × 100³))) with a long numerator, one floor.
        /// Power ≤ 0 → 0 (no damage, no minimum). DEF below 0 is treated as 0.
        /// </summary>
        public static int Damage(int power, int atk, int def, int variance, int effectiveness, int stab)
        {
            if (power <= 0) return 0;
            long numerator = checked((long)(power + atk) * PowerScale * variance * effectiveness * stab);
            long denominator = checked((DefBase + Math.Max(0, def)) * PercentBase * PercentBase * PercentBase);
            long damage = numerator / denominator;
            return damage < 1 ? 1 : checked((int)damage);
        }

        /// <summary>R-007 S: plain move → 100; move element = user's current element → the user's knot "stab" param
        /// (resonance knot 150) or balance stabPct (125); otherwise 100.</summary>
        public static int Stab(World w, Creature user, MoveDef move)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (move == null) throw new ArgumentNullException(nameof(move));
            if (move.ElementId == ElementDef.PlainId) return (int)PercentBase;
            if (!string.Equals(move.ElementId, user.ElementId, StringComparison.Ordinal)) return (int)PercentBase;
            if (user.KnotId != null && w.Content.TryGetItem(user.KnotId, out ItemDef knot) && knot.Params.TryGetValue(KnotStabParam, out int stab))
                return stab;
            return w.Content.Balance.Get("stabPct");
        }

        /// <summary>items.json knot param of the resonance knot (DS-5).</summary>
        private const string KnotStabParam = "stab";

        /// <summary>R-006 with the balance.json clamps (the rules' path).</summary>
        internal static int HitChance(BalanceDef b, int moveAccuracy, int attackerAgi, int defenderAgi) =>
            IntMath.Clamp(moveAccuracy + b.Get("hitAgiFactor") * (attackerAgi - defenderAgi), b.Get("hitMin"), b.Get("hitMax"));
    }
}
