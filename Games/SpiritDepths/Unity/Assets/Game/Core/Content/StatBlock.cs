using System;

namespace SpiritDepths.Core.Content
{
    /// <summary>Base stats (species.json base).</summary>
    public sealed class StatBlock
    {
        public StatBlock(int hp, int atk, int def, int agi)
        {
            Hp = hp;
            Atk = atk;
            Def = def;
            Agi = agi;
        }

        public int Get(StatKind k)
        {
            switch (k)
            {
                case StatKind.Hp: return Hp;
                case StatKind.Atk: return Atk;
                case StatKind.Def: return Def;
                case StatKind.Agi: return Agi;
                default: throw new ArgumentOutOfRangeException(nameof(k));
            }
        }

        public int Hp { get; }

        public int Atk { get; }

        public int Def { get; }

        public int Agi { get; }
    }
}
