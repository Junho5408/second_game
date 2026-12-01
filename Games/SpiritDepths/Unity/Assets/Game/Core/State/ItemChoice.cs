using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>Pending item target choice (R-022: tempering / appraisal charm).</summary>
    public sealed class ItemChoice
    {
        internal ItemChoice(string itemId, IEnumerable<ChoiceRef> candidates, GameTime readAt)
        {
            ItemId = itemId ?? throw new ArgumentNullException(nameof(itemId));
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            Candidates = new List<ChoiceRef>(candidates).AsReadOnly();
            ReadAt = readAt;
        }

        public string ItemId { get; }

        /// <summary>Party order (tempering) or bag slot order (appraisal).</summary>
        public IReadOnlyList<ChoiceRef> Candidates { get; }

        /// <summary>Time the charm was read (the hero's next time = ReadAt + 1.0 × speed).</summary>
        public GameTime ReadAt { get; }
    }
}
