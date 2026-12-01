using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>species.json boss.phases entry.</summary>
    public sealed class BossPhaseDef
    {
        public BossPhaseDef(string elementId, IReadOnlyList<string> moves, int atkPct)
        {
            ElementId = elementId;
            Moves = ContentLists.Of(moves);
            AtkPct = atkPct;
        }

        public string ElementId { get; }

        public IReadOnlyList<string> Moves { get; }

        /// <summary>100 or 120.</summary>
        public int AtkPct { get; }
    }
}
