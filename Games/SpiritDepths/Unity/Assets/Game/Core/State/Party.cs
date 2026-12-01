using System.Collections.Generic;
using SpiritDepths.Core.Commands;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// Party membership and orders (IC-07, DS-20 "party"). Change membership through <see cref="World.AddCreature"/>,
    /// <see cref="World.RemoveCreature"/>, <see cref="World.SetSide"/> or <see cref="World.RestoreParty"/>, which also keep the
    /// creatures' sides consistent. The internal mutators below bump <see cref="Version"/>, from which World rebuilds
    /// <see cref="World.Allies"/>/<see cref="World.PartyOrder"/> and party vision on the next read, so even a direct call cannot
    /// leave those stale (review W1).
    /// </summary>
    public sealed class Party
    {
        private readonly List<int> _allyIds = new List<int>();
        private int _heroId;

        internal Party()
        {
            AllyIds = _allyIds.AsReadOnly();
            Mode = PartyMode.Follow;
        }

        /// <summary>0 = no hero (creature Ids start at 1).</summary>
        public int HeroId
        {
            get => _heroId;
            internal set
            {
                if (_heroId == value) return;
                _heroId = value;
                Version++;
            }
        }

        /// <summary>Recruit order.</summary>
        public IReadOnlyList<int> AllyIds { get; }

        public PartyMode Mode { get; internal set; }

        /// <summary>Focus target; null = none.</summary>
        public int? FocusId { get; internal set; }

        public int FocusUnseenTurns { get; internal set; }

        /// <summary>+1 on every membership change (hero or allies).</summary>
        internal int Version { get; private set; }

        internal void AddAlly(int id)
        {
            if (_allyIds.Contains(id)) return;
            _allyIds.Add(id);
            Version++;
        }

        internal bool RemoveAlly(int id)
        {
            if (!_allyIds.Remove(id)) return false;
            Version++;
            return true;
        }

        internal void ClearAllies()
        {
            if (_allyIds.Count == 0) return;
            _allyIds.Clear();
            Version++;
        }
    }
}
