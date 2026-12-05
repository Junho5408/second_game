using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Testing
{
    /// <summary>
    /// One creature of a test scenario (IC-13, FEATURE_SPECS 공통 표기 "Put(종, Lv, 편, (x,y))" and its suffixes). Three modes:
    /// a new creature of a <see cref="ScenarioBuilder"/> (created at Build), a change of an existing creature
    /// (<see cref="ScenarioBuilder.Modify"/>/<see cref="ScenarioBuilder.FindFirst"/>, applied at Build), and a live creature
    /// (<see cref="SessionTestHooks.Spawn"/> — every call applies at once). Setters return this for chaining.
    /// </summary>
    public sealed class PutSpec
    {
        private readonly World _live;
        private int? _hp;
        private string[] _moves;
        private WildAiState? _ai;
        private Pos? _lastSeen;
        private Pos? _goal;
        private StatOverride _stats;
        private GameTime? _next;
        private int? _exp;
        private readonly List<KeyValuePair<string, int>> _statuses = new List<KeyValuePair<string, int>>();
        private bool _knotSet;
        private string _knot;
        private int[] _perm;
        private readonly List<KeyValuePair<string, GameTime>> _cooldowns = new List<KeyValuePair<string, GameTime>>();
        private int? _phase;
        private bool _summon;
        private GameTime? _dazeImmune;

        /// <summary>New creature (builder).</summary>
        internal PutSpec(int id, string speciesId, int level, Side side, Pos pos)
        {
            Id = id;
            SpeciesId = speciesId ?? throw new ArgumentNullException(nameof(speciesId));
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), "level must be >= 1");
            Level = level;
            Side = side;
            Pos = pos;
            IsNew = true;
        }

        /// <summary>Change of an existing creature (builder: applied at Build; <paramref name="live"/> non-null: at once).</summary>
        internal PutSpec(int id, World live)
        {
            Id = id;
            _live = live;
        }

        /// <summary>Id of the creature (for a new one: the Id it will get).</summary>
        public int Id { get; }

        internal bool IsNew { get; }
        internal string SpeciesId { get; }
        internal int Level { get; }
        internal Side Side { get; }
        internal Pos Pos { get; set; }

        /// <summary>AI=쫓음 without a last-seen cell: set it after all Puts by R-017 ①·③.</summary>
        internal bool NeedsDefaultLastSeen => _ai == WildAiState.Hunting && !_lastSeen.HasValue;

        /// <summary>HP=n (1..max HP, checked at Build / at once).</summary>
        public PutSpec Hp(int hp)
        {
            _hp = hp;
            return Live(ApplyHp);
        }

        /// <summary>Moves[...]: the move slots; no argument = basic attack only. Not called = R-021 default moves.</summary>
        public PutSpec Moves(params string[] moveIds)
        {
            _moves = moveIds != null ? (string[])moveIds.Clone() : new string[0];
            return Live(ApplyMoves);
        }

        /// <summary>AI=상태. Hunting without a cell → last seen cell by R-017 ①·③ after all Puts (builder) / own cell (live).</summary>
        public PutSpec Ai(WildAiState state)
        {
            _ai = state;
            return Live(ApplyAi);
        }

        /// <summary>AI=쫓음(마지막 본 칸 (x,y)).</summary>
        public PutSpec Hunting(int lastSeenX, int lastSeenY)
        {
            _ai = WildAiState.Hunting;
            _lastSeen = new Pos(lastSeenX, lastSeenY);
            return Live(ApplyAi);
        }

        /// <summary>AI=살핌(목표 (x,y)).</summary>
        public PutSpec Investigating(int goalX, int goalY)
        {
            _ai = WildAiState.Investigating;
            _goal = new Pos(goalX, goalY);
            return Live(ApplyAi);
        }

        /// <summary>Wandering with a given goal.</summary>
        public PutSpec Wandering(int goalX, int goalY)
        {
            _ai = WildAiState.Wandering;
            _goal = new Pos(goalX, goalY);
            return Live(ApplyAi);
        }

        /// <summary>Stats(HP,ATK,DEF,AGI): final stage 1–3 values ("·" = null keeps the computed value). HP defaults to the new maximum.
        /// Live: an HP set earlier by <see cref="Hp"/> outside 1..the new maximum → <see cref="InvalidOperationException"/>
        /// (review 023 X-1).</summary>
        public PutSpec Stats(int? hp, int? atk, int? def, int? agi)
        {
            _stats = new StatOverride(hp, atk, def, agi);
            return Live(ApplyStatsChecked);
        }

        /// <summary>Next=t (must not be before the start time / now).</summary>
        public PutSpec Next(double t)
        {
            _next = GameTime.FromDouble(t);
            return Live(ApplyNext);
        }

        /// <summary>Starting experience value (not Exp(파티원, n) — that is <see cref="SessionTestHooks.GiveExp"/>).</summary>
        public PutSpec Exp(int exp)
        {
            if (exp < 0) throw new ArgumentOutOfRangeException(nameof(exp));
            _exp = exp;
            return Live(ApplyExp);
        }

        /// <summary>C-06 starting status: t0 = the start time (live: now); turns, or actions for dazed/asleep. Added directly
        /// (no immunity check, no event) — use ApplyAt for an R-009 application.</summary>
        public PutSpec Status(string statusId, int amount)
        {
            if (statusId == null) throw new ArgumentNullException(nameof(statusId));
            if (amount < 1) throw new ArgumentOutOfRangeException(nameof(amount), "amount must be >= 1");
            _statuses.Add(new KeyValuePair<string, int>(statusId, amount));
            if (_live != null) ApplyStatus(_live, Target(), statusId, amount, _live.Now);
            return this;
        }

        /// <summary>Equipped knot; null = none.</summary>
        public PutSpec Knot(string itemId)
        {
            _knotSet = true;
            _knot = itemId;
            return Live(ApplyKnot);
        }

        /// <summary>Permanent bonuses (sturdy dew HP, tempering charm ATK/DEF).</summary>
        public PutSpec Perm(int hp, int atk, int def)
        {
            _perm = new[] { hp, atk, def };
            return Live(ApplyPerm);
        }

        /// <summary>The move is ready again at <paramref name="readyAt"/>.</summary>
        public PutSpec Cooldown(string moveId, double readyAt)
        {
            if (moveId == null) throw new ArgumentNullException(nameof(moveId));
            GameTime t = GameTime.FromDouble(readyAt);
            _cooldowns.Add(new KeyValuePair<string, GameTime>(moveId, t));
            if (_live != null) Target().SetCooldown(moveId, t);
            return this;
        }

        /// <summary>Boss phase (2 = phase 2 state: that phase's element and moves). Script effects of the transition (guarded,
        /// forced burrow_call…) are not added — add them with Status if a test needs them. Non-boss → InvalidOperationException.</summary>
        public PutSpec Phase(int phase)
        {
            if (phase < 1) throw new ArgumentOutOfRangeException(nameof(phase));
            _phase = phase;
            return Live(ApplyPhase);
        }

        /// <summary>Marks a summoned creature.</summary>
        public PutSpec Summon()
        {
            _summon = true;
            return Live(ApplySummon);
        }

        /// <summary>Daze immunity window start S ([S, S+5)).</summary>
        public PutSpec DazeImmuneFrom(double s)
        {
            _dazeImmune = GameTime.FromDouble(s);
            return Live(ApplyDazeImmune);
        }

        // =====================================================================================
        // building
        // =====================================================================================

        /// <summary>CreatureInit of a new creature; HP is set afterwards (<see cref="ApplyAfterCreate"/>).</summary>
        internal CreatureInit ToInit(GameTime start)
        {
            var init = new CreatureInit(SpeciesId, Level, Side, Pos, _next ?? start)
            {
                Ai = _ai ?? WildAiState.Wandering,
                IsSummon = _summon,
                Exp = _exp ?? 0,
                KnotId = _knotSet ? _knot : null,
                Override = _stats,
                BossPhase = _phase ?? 0,
            };
            if (_moves != null) init.MoveSlots = _moves;
            if (_perm != null)
            {
                init.PermHp = _perm[0];
                init.PermAtk = _perm[1];
                init.PermDef = _perm[2];
            }
            if (_next.HasValue && _next.Value < start) throw new InvalidOperationException("Put #" + Id + ": Next " + _next.Value + " is before the start time " + start);
            return init;
        }

        /// <summary>After AddCreature: phase check, HP (default = maximum), AI cells, statuses, cooldowns, daze immunity.</summary>
        internal void ApplyAfterCreate(World w, Creature c, GameTime start)
        {
            if (_phase.HasValue && !c.IsBoss) throw new InvalidOperationException("Put #" + Id + ": Phase on a non-boss");
            c.Hp = _hp ?? c.MaxHp;
            CheckHp(c);
            if (_lastSeen.HasValue) c.LastSeen = _lastSeen;
            if (_goal.HasValue) c.AiGoal = _goal;
            for (int i = 0; i < _statuses.Count; i++) ApplyStatus(w, c, _statuses[i].Key, _statuses[i].Value, start);
            for (int i = 0; i < _cooldowns.Count; i++) c.SetCooldown(_cooldowns[i].Key, _cooldowns[i].Value);
            if (_dazeImmune.HasValue) c.DazeImmuneFrom = _dazeImmune;
        }

        /// <summary>Modify of an existing creature at Build: every recorded change in a fixed order.</summary>
        internal void ApplyToExisting(World w, Creature c, GameTime start)
        {
            if (_stats != null) ApplyStats(w, c);
            if (_perm != null) ApplyPerm(w, c);
            if (_knotSet) ApplyKnot(w, c);
            if (_phase.HasValue) ApplyPhase(w, c);
            if (_moves != null) ApplyMoves(w, c);
            if (_ai.HasValue) ApplyAi(w, c);
            if (_next.HasValue)
            {
                if (_next.Value < start) throw new InvalidOperationException("Modify #" + Id + ": Next " + _next.Value + " is before now " + start);
                c.NextTime = _next.Value;
            }
            if (_exp.HasValue) c.Exp = _exp.Value;
            if (_summon) c.IsSummon = true;
            for (int i = 0; i < _statuses.Count; i++) ApplyStatus(w, c, _statuses[i].Key, _statuses[i].Value, start);
            for (int i = 0; i < _cooldowns.Count; i++) c.SetCooldown(_cooldowns[i].Key, _cooldowns[i].Value);
            if (_dazeImmune.HasValue) c.DazeImmuneFrom = _dazeImmune;
            if (_hp.HasValue) ApplyHp(w, c);
            else if (c.Hp > c.MaxHp) c.Hp = c.MaxHp;
        }

        /// <summary>R-017 ①·③ for "AI=쫓음" without a cell: the closest visible party member's cell (ties: party order), else own cell.</summary>
        internal static void SetDefaultLastSeen(World w, Creature c)
        {
            Creature best = null;
            int bestDist = int.MaxValue;
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                if (!w.Sees(c, party[i])) continue;
                int d = Pos.Chebyshev(c.Pos, party[i].Pos);
                if (d < bestDist)
                {
                    best = party[i];
                    bestDist = d;
                }
            }
            c.LastSeen = best != null ? best.Pos : c.Pos;
        }

        // ---- per-attribute application (shared by the live mode) ----

        private PutSpec Live(Action<World, Creature> apply)
        {
            if (_live != null) apply(_live, Target());
            return this;
        }

        private Creature Target() =>
            _live.Get(Id) ?? throw new InvalidOperationException("creature #" + Id + " is not in the world");

        private void ApplyHp(World w, Creature c)
        {
            c.Hp = _hp.Value;
            CheckHp(c);
        }

        private void CheckHp(Creature c)
        {
            if (c.Hp < 1 || c.Hp > c.MaxHp)
                throw new InvalidOperationException("creature #" + c.Id + ": HP " + c.Hp + " is outside 1.." + c.MaxHp);
        }

        private void ApplyMoves(World w, Creature c) => c.SetMoveSlots(_moves);

        private void ApplyAi(World w, Creature c)
        {
            c.Ai = _ai.Value;
            c.LastSeen = _lastSeen;
            c.AiGoal = _goal;
            c.InvestigateWaits = 0;
            if (_live != null && NeedsDefaultLastSeen) SetDefaultLastSeen(w, c);
        }

        private void ApplyStats(World w, Creature c)
        {
            c.Override = _stats;
            if (!_hp.HasValue) c.Hp = c.MaxHp;
        }

        /// <summary>Live Stats: applied at once, so HP is checked against the new maximum at once. (The builder's Modify applies
        /// Hp after Stats and clamps otherwise, so it uses <see cref="ApplyStats"/> without the check.)</summary>
        private void ApplyStatsChecked(World w, Creature c)
        {
            ApplyStats(w, c);
            CheckHp(c);
        }

        private void ApplyNext(World w, Creature c)
        {
            if (_next.Value < w.Now) throw new InvalidOperationException("Next " + _next.Value + " is before now " + w.Now);
            c.NextTime = _next.Value;
        }

        private void ApplyExp(World w, Creature c) => c.Exp = _exp.Value;

        private void ApplyKnot(World w, Creature c) => c.KnotId = _knot;

        private void ApplyPerm(World w, Creature c)
        {
            c.PermHp = _perm[0];
            c.PermAtk = _perm[1];
            c.PermDef = _perm[2];
        }

        private void ApplyPhase(World w, Creature c)
        {
            if (!c.IsBoss) throw new InvalidOperationException("creature #" + c.Id + ": Phase on a non-boss");
            IReadOnlyList<BossPhaseDef> phases = c.Species.BossPhases;
            if (_phase.Value > phases.Count) throw new ArgumentOutOfRangeException(nameof(Phase), "the boss has " + phases.Count + " phases");
            BossPhaseDef def = phases[_phase.Value - 1];
            c.BossPhase = _phase.Value;
            c.ElementId = def.ElementId ?? c.Species.ElementId;
            if (_moves == null) c.SetMoveSlots(def.Moves);
        }

        private void ApplySummon(World w, Creature c) => c.IsSummon = true;

        private void ApplyDazeImmune(World w, Creature c) => c.DazeImmuneFrom = _dazeImmune;

        private static void ApplyStatus(World w, Creature c, string statusId, int amount, GameTime t0)
        {
            StatusDef def = w.Content.Status(statusId); // unknown → KeyNotFoundException
            c.RemoveStatus(statusId);
            bool actions = def.Timing == StatusTiming.Actions;
            c.AddStatus(new StatusInstance(statusId, t0, actions ? 0 : amount, actions ? amount : 0));
        }
    }
}
