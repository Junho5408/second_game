using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// Id → (species, side) of every creature at the start of a step (review F2). LogWriter walks the step's events on a copy
    /// and updates it (Evolved → new species, successful RecruitAttempted → ally, CreatureSpawned/Fainted → known), so a line
    /// names a creature as it was at that point — even when it left the World later in the step (released ally, dismissed
    /// summon). Session-only, never saved.
    /// </summary>
    internal sealed class CreatureNames
    {
        private readonly Dictionary<int, Entry> _map = new Dictionary<int, Entry>();

        private CreatureNames()
        {
        }

        /// <summary>Every creature of <paramref name="w"/> now.</summary>
        internal static CreatureNames Take(World w)
        {
            var n = new CreatureNames();
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                n._map[c.Id] = new Entry(c.SpeciesId, c.Side);
            }
            return n;
        }

        internal CreatureNames Copy()
        {
            var n = new CreatureNames();
            foreach (KeyValuePair<int, Entry> kv in _map) n._map[kv.Key] = kv.Value;
            return n;
        }

        internal bool TryGet(int id, out string speciesId, out Side side)
        {
            if (_map.TryGetValue(id, out Entry e))
            {
                speciesId = e.SpeciesId;
                side = e.Side;
                return true;
            }
            speciesId = null;
            side = Side.Wild;
            return false;
        }

        /// <summary>Applies the identity change an event describes (after its own line was written).</summary>
        internal void After(GameEvent e)
        {
            switch (e)
            {
                case EvolvedEvent ev:
                    _map[ev.Id] = new Entry(ev.ToSpeciesId, _map.TryGetValue(ev.Id, out Entry old) ? old.Side : Side.Hero);
                    break;
                case RecruitAttemptedEvent r when r.Success:
                    if (_map.TryGetValue(r.TargetId, out Entry t)) _map[r.TargetId] = new Entry(t.SpeciesId, Side.Ally);
                    break;
                case CreatureSpawnedEvent s:
                    _map[s.Id] = new Entry(s.SpeciesId, s.Side);
                    break;
                case CreatureFaintedEvent f:
                    _map[f.Id] = new Entry(f.SpeciesId, f.Side);
                    break;
            }
        }

        private readonly struct Entry
        {
            internal Entry(string speciesId, Side side)
            {
                SpeciesId = speciesId;
                Side = side;
            }

            internal string SpeciesId { get; }
            internal Side Side { get; }
        }
    }
}
