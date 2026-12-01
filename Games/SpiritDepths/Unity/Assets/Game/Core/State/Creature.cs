using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// A creature on the current floor (IC-07, DS-20 CREATURE). Read-only outside Core; rules change it through the internal
    /// setters and methods below (AD-21). Created only by <see cref="World.AddCreature"/>.
    /// </summary>
    public sealed class Creature
    {
        private readonly World _world;
        private readonly List<string> _moveSlots = new List<string>();
        private readonly List<StatusInstance> _statuses = new List<StatusInstance>();
        private readonly Dictionary<string, GameTime> _cooldowns = new Dictionary<string, GameTime>(StringComparer.Ordinal);
        private Pos _pos;
        private string _speciesId;

        internal Creature(World world, int id, CreatureInit init)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            if (init == null) throw new ArgumentNullException(nameof(init));
            SpeciesDef species = world.Content.Species(init.SpeciesId); // unknown species → KeyNotFoundException
            Id = id;
            _speciesId = species.Id;
            Side = init.Side;
            IsBoss = init.IsBoss ?? species.Stage == SpeciesStage.Boss;
            IsSummon = init.IsSummon;
            Level = init.Level;
            Exp = init.Exp;
            _pos = init.Pos;
            NextTime = init.NextTime;
            PermHp = init.PermHp;
            PermAtk = init.PermAtk;
            PermDef = init.PermDef;
            KnotId = init.KnotId;
            Override = init.Override;
            BossPhase = init.BossPhase > 0 ? init.BossPhase : (IsBoss ? 1 : 0);
            Ai = init.Ai;
            BossPhaseDef phase = CurrentPhaseDef(species);
            ElementId = init.ElementId ?? (phase != null && phase.ElementId != null ? phase.ElementId : species.ElementId);
            MoveSlots = _moveSlots.AsReadOnly();
            Statuses = _statuses.AsReadOnly();
            if (init.MoveSlots != null) SetMoveSlots(init.MoveSlots);
            else SetMoveSlots(DefaultMoves(world.Content, species, Level, IsBoss, phase));
        }

        public int Id { get; }

        /// <summary>Changes on evolution.</summary>
        public string SpeciesId
        {
            get => _speciesId;
            internal set => _speciesId = _world.Content.Species(value).Id;
        }

        public SpeciesDef Species => _world.Content.Species(_speciesId);

        /// <summary>Use <see cref="World.SetSide"/> to change (keeps the party lists in sync).</summary>
        public Side Side { get; private set; }

        public bool IsBoss { get; internal set; }

        public bool IsSummon { get; internal set; }

        /// <summary>Current element (a boss can change it in phase 2).</summary>
        public string ElementId { get; internal set; }

        public int Level { get; internal set; }

        public int Exp { get; internal set; }

        public int Hp { get; internal set; }

        /// <summary>R-005 stages 1–7 for HP — always computed, never cached.</summary>
        public int MaxHp => StatPipeline.Get(_world, this, StatKind.Hp);

        public Pos Pos
        {
            get => _pos;
            internal set
            {
                Pos old = _pos;
                _pos = value;
                if (old != value) _world.OnCreatureMoved(this, old, value);
            }
        }

        public GameTime NextTime { get; internal set; }

        /// <summary>Permanent bonuses (sturdy dew HP, tempering charm ATK/DEF).</summary>
        public int PermHp { get; internal set; }

        public int PermAtk { get; internal set; }

        public int PermDef { get; internal set; }

        /// <summary>Equipped knot item ID; null = none.</summary>
        public string KnotId { get; internal set; }

        /// <summary>Non-boss: always 3 entries, empty slots null. Boss: all moves of the current phase.</summary>
        public IReadOnlyList<string> MoveSlots { get; }

        /// <summary>Ready time of a move; none → <see cref="GameTime.Zero"/>.</summary>
        public GameTime CooldownReadyAt(string moveId)
        {
            if (moveId != null && _cooldowns.TryGetValue(moveId, out GameTime t)) return t;
            return GameTime.Zero;
        }

        /// <summary>In application order.</summary>
        public IReadOnlyList<StatusInstance> Statuses { get; }

        public bool HasStatus(string statusId) => FindStatus(statusId) != null;

        /// <summary>The instance of <paramref name="statusId"/>; none → null.</summary>
        public StatusInstance FindStatus(string statusId)
        {
            for (int i = 0; i < _statuses.Count; i++)
            {
                if (string.Equals(_statuses[i].StatusId, statusId, StringComparison.Ordinal)) return _statuses[i];
            }
            return null;
        }

        /// <summary>S: daze is ignored during [S, S+5). null = none.</summary>
        public GameTime? DazeImmuneFrom { get; internal set; }

        /// <summary>Test Stats(...) override; null = none.</summary>
        public StatOverride Override { get; internal set; }

        /// <summary>1 / 2 for bosses, 0 otherwise.</summary>
        public int BossPhase { get; internal set; }

        /// <summary>Forced next move (mound mother phase 2); null = none.</summary>
        public string ForcedMoveId { get; internal set; }

        public WildAiState Ai { get; internal set; }

        /// <summary>Wander / investigate goal; null = none.</summary>
        public Pos? AiGoal { get; internal set; }

        /// <summary>Hunting: last seen cell; null = none.</summary>
        public Pos? LastSeen { get; internal set; }

        /// <summary>Waits at the investigate goal (AD-08 included).</summary>
        public int InvestigateWaits { get; internal set; }

        /// <summary>End of the trait flee; null = none.</summary>
        public GameTime? FleeUntil { get; internal set; }

        public bool TraitFleeUsed { get; internal set; }

        /// <summary>"hero" | "ally" | "wild" | "boss" — always derived from <see cref="Side"/> and <see cref="IsBoss"/>
        /// (a wild boss uses "boss"), so it cannot go stale and needs no DS-20 key (review R1).</summary>
        public string BrainId => DefaultBrain(Side, IsBoss);

        // ---- internal mutation API (AD-21) ----

        internal void SetSideInternal(Side side) => Side = side;

        /// <summary>Replaces all move slots. Non-boss: at most 3 entries, padded with null to 3.</summary>
        internal void SetMoveSlots(IReadOnlyList<string> moves)
        {
            if (moves == null) throw new ArgumentNullException(nameof(moves));
            if (!IsBoss && moves.Count > NonBossSlots)
                throw new ArgumentException("a non-boss creature has at most " + NonBossSlots + " move slots", nameof(moves));
            _moveSlots.Clear();
            for (int i = 0; i < moves.Count; i++) _moveSlots.Add(moves[i]);
            if (!IsBoss)
            {
                while (_moveSlots.Count < NonBossSlots) _moveSlots.Add(null);
            }
        }

        /// <summary>Sets one slot (null = empty).</summary>
        internal void SetMoveSlot(int slot, string moveId)
        {
            if (slot < 0 || slot >= _moveSlots.Count) throw new ArgumentOutOfRangeException(nameof(slot));
            _moveSlots[slot] = moveId;
        }

        internal void SetCooldown(string moveId, GameTime readyAt)
        {
            if (moveId == null) throw new ArgumentNullException(nameof(moveId));
            _cooldowns[moveId] = readyAt;
        }

        internal void ClearCooldowns() => _cooldowns.Clear();

        /// <summary>All cooldown entries (any ready time), move ID ordinal order.</summary>
        internal List<KeyValuePair<string, GameTime>> CooldownsSorted()
        {
            var list = new List<KeyValuePair<string, GameTime>>(_cooldowns);
            list.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            return list;
        }

        /// <summary>Appends an instance (application order). The caller enforces "one instance per status".</summary>
        internal void AddStatus(StatusInstance s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            _statuses.Add(s);
        }

        /// <summary>Removes every instance of <paramref name="statusId"/>; true if one was removed.</summary>
        internal bool RemoveStatus(string statusId)
        {
            bool removed = false;
            for (int i = _statuses.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_statuses[i].StatusId, statusId, StringComparison.Ordinal))
                {
                    _statuses.RemoveAt(i);
                    removed = true;
                }
            }
            return removed;
        }

        internal void ClearStatuses() => _statuses.Clear();

        // ---- defaults ----

        private const int NonBossSlots = 3;

        private static string DefaultBrain(Side side, bool boss)
        {
            switch (side)
            {
                case Side.Hero: return "hero";
                case Side.Ally: return "ally";
                default: return boss ? "boss" : "wild";
            }
        }

        private BossPhaseDef CurrentPhaseDef(SpeciesDef species)
        {
            if (!IsBoss || species.BossPhases.Count == 0) return null;
            int index = Math.Min(Math.Max(BossPhase, 1), species.BossPhases.Count) - 1;
            return species.BossPhases[index];
        }

        /// <summary>
        /// R-021 known moves: lineage list (first-stage learnset, then the evolved form's, level ascending, stable) filtered to
        /// level ≤ Lv, last 3. A move appearing twice keeps its later position. Boss: all moves of the current phase.
        /// </summary>
        internal static IReadOnlyList<string> DefaultMoves(ContentDb db, SpeciesDef species, int level, bool boss, BossPhaseDef phase)
        {
            if (boss && phase != null) return phase.Moves;
            var lineage = new List<LearnEntry>();
            SpeciesDef first = species;
            if (species.EvolvesFromId != null && db.TryGetSpecies(species.EvolvesFromId, out SpeciesDef from)) first = from;
            lineage.AddRange(first.Learnset);
            if (first != species) lineage.AddRange(species.Learnset);
            else if (species.EvolvesToId != null && db.TryGetSpecies(species.EvolvesToId, out SpeciesDef to)) lineage.AddRange(to.Learnset);
            var indexed = new List<KeyValuePair<int, LearnEntry>>();
            for (int i = 0; i < lineage.Count; i++) indexed.Add(new KeyValuePair<int, LearnEntry>(i, lineage[i]));
            indexed.Sort((a, b) =>
            {
                int c = a.Value.Level.CompareTo(b.Value.Level);
                return c != 0 ? c : a.Key.CompareTo(b.Key);
            });
            var known = new List<string>();
            foreach (KeyValuePair<int, LearnEntry> e in indexed)
            {
                if (e.Value.Level > level) continue;
                known.Remove(e.Value.MoveId);
                known.Add(e.Value.MoveId);
            }
            int skip = Math.Max(0, known.Count - NonBossSlots);
            return known.GetRange(skip, known.Count - skip).AsReadOnly();
        }
    }
}
