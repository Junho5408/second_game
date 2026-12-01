using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// R-005 stages 1–7. Lives in State because <see cref="Creature.MaxHp"/> must always be computed and State may not reference
    /// Rules/Stats (dependency direction, ARCHITECTURE §3.1). The public entry point is Rules.Stats.StatCalculator (IC-09a),
    /// which delegates here.
    /// </summary>
    internal static class StatPipeline
    {
        private const int TenthsPerUnit = 10;
        private const int PercentBase = 100;

        /// <summary>Stage 1: floor((base×10 + growth10×(L−1)) / 10); bosses use the base value.</summary>
        internal static int LevelValue(SpeciesDef s, StatKind stat, int level)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (s.Stage == SpeciesStage.Boss) return s.Base.Get(stat);
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), "level must be >= 1");
            long tenths = (long)s.Base.Get(stat) * TenthsPerUnit + (long)s.Growth.GetTenths(stat) * (level - 1);
            return IntMath.FloorDiv(tenths, TenthsPerUnit);
        }

        /// <summary>Stages 1–3 (level value, wild correction HP/ATK, permanent bonus); an override value replaces them.</summary>
        internal static int BaseBeforeModifiers(World w, Creature c, StatKind stat)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            int? overridden = c.Override?.Get(stat);
            if (overridden.HasValue) return overridden.Value;
            int v = LevelValue(c.Species, stat, c.Level);
            if (c.Side == Side.Wild && !c.IsBoss)
            {
                // Stage 2 (R-005): wild correction, bosses / allies / hero excluded.
                if (stat == StatKind.Hp) v = IntMath.Pct(v, w.Content.Balance.Get("wildHpPct"));
                else if (stat == StatKind.Atk) v = IntMath.Pct(v, w.Content.Balance.Get("wildAtkPct"));
            }
            switch (stat)
            {
                case StatKind.Hp: v += c.PermHp; break;
                case StatKind.Atk: v += c.PermAtk; break;
                case StatKind.Def: v += c.PermDef; break;
            }
            return v;
        }

        /// <summary>
        /// Stages 1–7: stages 4 (Knot), 5 (Terrain), 6 (StatusAdd) add the sums of their sources' AddFor, then the value is at
        /// least 0; stage 7 multiplies every StatusMul source's PercentFor and floors once (AD-18).
        /// </summary>
        internal static int Get(World w, Creature c, StatKind stat)
        {
            int v = BaseBeforeModifiers(w, c, stat);
            IList<IStatModifierSource> sources = w.Rules.StatSources;
            long knot = 0, terrain = 0, statusAdd = 0;
            for (int i = 0; i < sources.Count; i++)
            {
                IStatModifierSource s = sources[i];
                switch (s.Stage)
                {
                    case StatStage.Knot: knot += s.AddFor(w, c, stat); break;
                    case StatStage.Terrain: terrain += s.AddFor(w, c, stat); break;
                    case StatStage.StatusAdd: statusAdd += s.AddFor(w, c, stat); break;
                }
            }
            long value = v + knot;          // stage 4
            value += terrain;               // stage 5
            value += statusAdd;             // stage 6
            if (value < 0) value = 0;       // "최소 0" after stage 6
            long numerator = value;
            long denominator = 1;
            for (int i = 0; i < sources.Count; i++)
            {
                IStatModifierSource s = sources[i];
                if (s.Stage != StatStage.StatusMul) continue;
                int pct = s.PercentFor(w, c, stat);
                if (pct < 0) throw new InvalidOperationException("stat percent must be >= 0 (was " + pct + ")");
                numerator = checked(numerator * pct);
                denominator = checked(denominator * PercentBase);
            }
            return checked((int)(numerator / denominator)); // stage 7: one floor after all multipliers (AD-18)
        }
    }
}
