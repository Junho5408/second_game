using System.Collections.Generic;
using SpiritDepths.Core.Commands;

namespace SpiritDepths.Core.State
{
    /// <summary>Party membership and orders (IC-07, DS-20 "party"). Membership is kept in sync by <see cref="World.AddCreature"/>,
    /// <see cref="World.RemoveCreature"/> and <see cref="World.SetSide"/>.</summary>
    public sealed class Party
    {
        private readonly List<int> _allyIds = new List<int>();

        internal Party()
        {
            AllyIds = _allyIds.AsReadOnly();
            Mode = PartyMode.Follow;
        }

        /// <summary>0 = no hero (creature Ids start at 1).</summary>
        public int HeroId { get; internal set; }

        /// <summary>Recruit order.</summary>
        public IReadOnlyList<int> AllyIds { get; }

        public PartyMode Mode { get; internal set; }

        /// <summary>Focus target; null = none.</summary>
        public int? FocusId { get; internal set; }

        public int FocusUnseenTurns { get; internal set; }

        internal void AddAlly(int id)
        {
            if (!_allyIds.Contains(id)) _allyIds.Add(id);
        }

        internal bool RemoveAlly(int id) => _allyIds.Remove(id);
    }
}
