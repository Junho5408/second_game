using SpiritDepths.Core.Content;

namespace SpiritDepths.Core.State
{
    /// <summary>Test "Stats(HP,ATK,DEF,AGI)": replaces the R-005 stage 1–3 result of every non-null stat (stages 4–7 still apply).</summary>
    public sealed class StatOverride
    {
        internal StatOverride(int? hp, int? atk, int? def, int? agi)
        {
            Hp = hp;
            Atk = atk;
            Def = def;
            Agi = agi;
        }

        public int? Hp { get; }

        public int? Atk { get; }

        public int? Def { get; }

        public int? Agi { get; }

        /// <summary>The override of <paramref name="stat"/>; null = not overridden.</summary>
        public int? Get(StatKind stat)
        {
            switch (stat)
            {
                case StatKind.Hp: return Hp;
                case StatKind.Atk: return Atk;
                case StatKind.Def: return Def;
                default: return Agi;
            }
        }
    }
}
