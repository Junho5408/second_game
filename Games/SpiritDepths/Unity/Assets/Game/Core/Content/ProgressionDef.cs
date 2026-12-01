using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>progression.json (DS-13). need(L) = NeedMul × (L + NeedAdd).</summary>
    public sealed class ProgressionDef
    {
        public ProgressionDef(int maxLevel, int evolveLevel, int needMul, int needAdd, int killExpBase, IReadOnlyList<(int? maxDiff, int pct)> decay)
        {
            MaxLevel = maxLevel;
            EvolveLevel = evolveLevel;
            NeedMul = needMul;
            NeedAdd = needAdd;
            KillExpBase = killExpBase;
            Decay = ContentLists.Of(decay);
        }

        public int MaxLevel { get; }

        public int EvolveLevel { get; }

        public int NeedMul { get; }

        public int NeedAdd { get; }

        public int KillExpBase { get; }

        /// <summary>First row with (receiver Lv − enemy Lv) ≤ maxDiff; the last row has maxDiff null.</summary>
        public IReadOnlyList<(int? maxDiff, int pct)> Decay { get; }
    }
}
