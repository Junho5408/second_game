using System;
using System.Collections.Generic;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Gen
{
    /// <summary>One floor of <see cref="GenPreview.Generate"/> (IC-12, review 002 W-01): the floor and its generated wilds.</summary>
    public sealed class PreviewFloor
    {
        internal PreviewFloor(FloorState floor, IReadOnlyList<Creature> wilds)
        {
            Floor = floor ?? throw new ArgumentNullException(nameof(floor));
            Wilds = wilds ?? throw new ArgumentNullException(nameof(wilds));
        }

        public FloorState Floor { get; }

        /// <summary>The wilds right after generation, Id order = initial → nest → vault (boss floors: the boss).</summary>
        public IReadOnlyList<Creature> Wilds { get; }
    }
}
