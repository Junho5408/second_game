using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Stats
{
    /// <summary>
    /// R-005 stat stages (IC-09a). 1 level value → 2 wild correction (HP/ATK, wild non-boss only) → 3 permanent bonus
    /// (an override replaces 1–3) → 4 knot → 5 terrain → 6 status add (then ≥ 0) → 7 status multiply (all percents multiplied,
    /// one floor, AD-18). Stages 4–7 come from <see cref="RuleSet.StatSources"/>. Integer arithmetic only (AD-15).
    /// The computation itself lives in State (internal) so that <see cref="Creature.MaxHp"/> can use it without a reverse
    /// dependency; this class is the public entry point.
    /// </summary>
    public static class StatCalculator
    {
        /// <summary>Final stat (stages 1–7). <see cref="StatKind.Hp"/> = maximum HP.</summary>
        public static int Get(World w, Creature c, StatKind stat) => StatPipeline.Get(w, c, stat);

        /// <summary>floor((base×10 + growth10×(L−1)) / 10); bosses use the base value.</summary>
        public static int LevelValue(SpeciesDef s, StatKind stat, int level) => StatPipeline.LevelValue(s, stat, level);

        /// <summary>Stages 1–3 (the override value if the creature has one for this stat).</summary>
        public static int BaseBeforeModifiers(World w, Creature c, StatKind stat) => StatPipeline.BaseBeforeModifiers(w, c, stat);
    }
}
