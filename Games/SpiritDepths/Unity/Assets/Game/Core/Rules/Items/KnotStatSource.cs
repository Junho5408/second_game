using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Items
{
    /// <summary>
    /// R-005 stage 4 (IC-10g, Order <see cref="RuleOrder.Knot"/>): the worn knot's flat bonus — items.json params "hp", "atk",
    /// "def", "agi" of the creature's <see cref="Creature.KnotId"/> (sturdy_knot def 3, nimble_knot agi 3). The resonance knot's
    /// "stab" is read by the combat rules (R-007 S), not here. No knot, an unknown knot or a missing key → 0; no percentages
    /// (PercentFor = 100). Stateless.
    /// </summary>
    public sealed class KnotStatSource : IStatModifierSource
    {
        public int Order => RuleOrder.Knot;

        public StatStage Stage => StatStage.Knot;

        public int AddFor(World w, Creature c, StatKind stat)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (c.KnotId == null || !w.Content.TryGetItem(c.KnotId, out ItemDef knot)) return 0;
            return knot.Params.TryGetValue(ParamOf(stat), out int v) ? v : 0;
        }

        /// <summary>Knots add only: 100 % (= <see cref="RuleCosts.PercentBase"/>, unchanged).</summary>
        public int PercentFor(World w, Creature c, StatKind stat) => RuleCosts.PercentBase;

        private static string ParamOf(StatKind stat)
        {
            switch (stat)
            {
                case StatKind.Hp: return "hp";
                case StatKind.Atk: return "atk";
                case StatKind.Def: return "def";
                default: return "agi";
            }
        }
    }
}
