using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// The whole game state (IC-07, DS-20). Public members are read-only; Core changes state through the internal API below
    /// (the two test assemblies may use it too, AD-21). No static state: every session owns its own World.
    /// Vision (AD-14, R-004): symmetric shadowcasting with radius d² ≤ balance.sightRadiusSq; walls, hidden secret doors,
    /// tall grass and unoccupied doors block sight. Per-creature fields of view are cached and recomputed only when the
    /// creature's cell, the grid <see cref="TileGrid.Version"/>, the floor, door occupancy or party membership changes.
    /// </summary>
    public sealed class World
    {
        private readonly List<Creature> _creatures = new List<Creature>();
        private readonly Dictionary<int, Creature> _byId = new Dictionary<int, Creature>();
        private readonly List<GameEvent> _events = new List<GameEvent>();
        private readonly List<Creature> _allies = new List<Creature>();
        private readonly List<Creature> _partyOrder = new List<Creature>();
        private readonly IReadOnlyList<Creature> _alliesView;
        private readonly IReadOnlyList<Creature> _partyOrderView;
        private int _partyBuiltVersion = -1;
        private readonly Dictionary<int, FovCache> _fov = new Dictionary<int, FovCache>();
        private readonly DoorAwareBlocker _blocker;
        private int _nextCreatureId = FirstCreatureId;
        private int _visionVersion;
        private bool[] _partyVisible;
        private FloorState _partyVisibleFloor;
        private int _partyVisibleGridVersion = -1;
        private int _partyVisibleVision = -1;
        private DistanceField _pathBuffer;
        private readonly List<PendingFaint> _pendingFaints = new List<PendingFaint>();
        private readonly IReadOnlyList<PendingFaint> _pendingFaintsView;
        // Per-cell creature index (SPIRITDEPTHS-027, ARCHITECTURE §11): derived from _creatures, never saved, not in the
        // fingerprint. _cellFirst[i] = the lowest-Id creature on cell i, _cellCount[i] = how many stand there (2 only
        // mid-swap). Built for _indexFloor's grid; creatures outside that grid (e.g. allies still holding the previous
        // floor's coordinates before R-019 placement) are not indexed and CreatureAt falls back to the linear scan there.
        private Creature[] _cellFirst;
        private int[] _cellCount;
        private FloorState _indexFloor;
        // Test-only counter (W-01 of review 027): CreatureAt answers served by the index. Not state, never saved.
        private int _indexHits;

        /// <summary>Creature Ids start at 1 (0 = "no creature", e.g. <see cref="Party.HeroId"/>).</summary>
        internal const int FirstCreatureId = 1;

        /// <summary>
        /// Engine limit of the creature Id counter (SPIRITDEPTHS-041, DS-20 "nextCreatureId 상한"): 2^30. The last Id handed out
        /// is 2^30 − 1; at the limit <see cref="AddCreature"/> adds nothing and returns null, so the counter never passes the
        /// save decoder's bound (WorldDecoder.MaxNextCreatureId). Legal play stays far below (creature creation is bound by
        /// game time: fewer than 10^8 Ids a run).
        /// </summary>
        internal const int MaxNextCreatureId = 1 << 30;

        /// <summary>
        /// Engine limit of a creature's current HP (SPIRITDEPTHS-041, review 040 W-3): 2^30. Every rule that raises HP above
        /// what it was (level-up, evolution, the sturdy dew, <c>GrowthRules.SetLevel</c>) stops here, and the save decoder
        /// accepts <c>hp</c> up to this value, so an edited save at the limit stays re-savable. Legal HP is far below: max HP
        /// stays under 1.7·10^6 (see <see cref="MaxStatBoost"/>) and HP passes max HP only by the small max-HP drops of
        /// R-005 stages 4–6. Below 2^30, <c>hp + amount</c> of a heal (amount ≤ max HP) and <c>hp × 100</c> in long stay in
        /// range; heals clamp to max HP and never raise HP above it.
        /// </summary>
        internal const int HpLimit = 1 << 30;

        /// <summary>
        /// Engine limit of a permanent boost (<see cref="Creature.PermHp"/>, <see cref="Creature.PermAtk"/>,
        /// <see cref="Creature.PermDef"/>) and of a test-hook stat override (review 012 R-8c, SPIRITDEPTHS-040/041): 2^20. The
        /// sturdy dew and the tempering charm stop here, and the save decoder accepts perm/override up to it
        /// (WorldDecoder.MaxStatBoost). Legal boosts are at most 30 HP / 6 ATK / 6 DEF per run (the items are not in a random
        /// deck); see WorldDecoder.MaxStatBoost for why the stat arithmetic stays inside int at this limit.
        /// </summary>
        internal const int MaxStatBoost = 1 << 20;

        /// <summary><paramref name="value"/> + <paramref name="add"/>, at most <paramref name="limit"/> (long sum: no
        /// overflow). For counters and stats the engine saturates at a save-decoder limit (SPIRITDEPTHS-041).</summary>
        internal static int SaturatingAdd(int value, long add, int limit) => (int)Math.Min(limit, value + add);

        private World(ContentDb content, RuleSet rules, uint seed, string starterId)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            if (starterId == null) throw new ArgumentNullException(nameof(starterId));
            content.Species(starterId); // unknown starter → KeyNotFoundException
            Run = new RunInfo(seed, starterId);
            Progress = new RngStream(StreamKind.Progress, Seeds.Create(seed, StreamKind.Progress));
            Party = new Party();
            Bag = new Bag();
            Light = content.Balance.Get("lightStart");
            Identify = new IdentifyState(content);
            Gen = new GenState();
            DropDecks = new ItemDeckState();
            Pending = new PendingState();
            Log = new MessageLog();
            Creatures = _creatures.AsReadOnly();
            _alliesView = _allies.AsReadOnly();
            _partyOrderView = _partyOrder.AsReadOnly();
            _pendingFaintsView = _pendingFaints.AsReadOnly();
            _blocker = new DoorAwareBlocker(this);
        }

        public ContentDb Content { get; }

        public RuleSet Rules { get; }

        public RunInfo Run { get; }

        public GameTime Now { get; private set; }

        /// <summary>Time events (R-002 ①) are processed up to and including this time.</summary>
        public GameTime TimeEventsDoneAt { get; private set; }

        /// <summary>Progress roll stream (R-001).</summary>
        public RngStream Progress { get; internal set; }

        /// <summary>Current floor; null in a blank world.</summary>
        public FloorState Floor { get; private set; }

        public Party Party { get; }

        public Bag Bag { get; }

        public int Light { get; private set; }

        public IdentifyState Identify { get; }

        public GenState Gen { get; internal set; }

        public ItemDeckState DropDecks { get; internal set; }

        public PendingState Pending { get; }

        public MessageLog Log { get; }

        /// <summary>F-022 previous target (AD-27). Written only by MoveUse.Execute; never cleared. null = none.</summary>
        public int? LastHeroTargetId { get; internal set; }

        /// <summary>Living creatures of the current floor, Id ascending (= creation order).</summary>
        public IReadOnlyList<Creature> Creatures { get; }

        /// <summary>null when there is no hero.</summary>
        public Creature Hero => Party.HeroId == 0 ? null : Get(Party.HeroId);

        /// <summary>None → null.</summary>
        public Creature Get(int id) => _byId.TryGetValue(id, out Creature c) ? c : null;

        /// <summary>Creature standing on <paramref name="p"/>; none → null (lowest Id if two share a cell mid-swap).
        /// O(1) for cells of the current floor (per-cell index, SPIRITDEPTHS-027); other positions scan the creature list.</summary>
        public Creature CreatureAt(Pos p)
        {
            FloorState f = Floor;
            if (f != null && f == _indexFloor)
            {
                TileGrid g = f.Grid;
                if (p.X >= 0 && p.Y >= 0 && p.X < g.Width && p.Y < g.Height)
                {
                    unchecked { _indexHits++; }
                    return _cellFirst[p.Y * g.Width + p.X];
                }
            }
            return CreatureAtLinear(p, null);
        }

        /// <summary>Recruit order (rebuilt from <see cref="Party.AllyIds"/> whenever the party changed).</summary>
        public IReadOnlyList<Creature> Allies
        {
            get
            {
                EnsureParty();
                return _alliesView;
            }
        }

        /// <summary>Hero → allies in recruit order.</summary>
        public IReadOnlyList<Creature> PartyOrder
        {
            get
            {
                EnsureParty();
                return _partyOrderView;
            }
        }

        /// <summary>Party vision = union of the party members' fields of view (cached).</summary>
        public bool IsPartyVisible(Pos p)
        {
            if (Floor == null || !Floor.Grid.InBounds(p)) return false;
            bool[] vis = PartyVisibility();
            return vis[Floor.Grid.Index(p)];
        }

        /// <summary>Whether <paramref name="p"/> is in <paramref name="member"/>'s own field of view (any creature works).</summary>
        public bool SeesFromMember(Creature member, Pos p)
        {
            if (member == null) throw new ArgumentNullException(nameof(member));
            if (Floor == null || !Floor.Grid.InBounds(p) || !Floor.Grid.InBounds(member.Pos)) return false;
            return FovOf(member)[Floor.Grid.Index(p)];
        }

        /// <summary>AD-14: if one side is a party member, that member's field of view decides; otherwise a's.
        /// (Symmetric shadowcasting makes the choice irrelevant for non-blocking cells.)</summary>
        public bool Sees(Creature a, Creature b)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));
            if (IsPartySide(a)) return SeesFromMember(a, b.Pos);
            if (IsPartySide(b)) return SeesFromMember(b, a.Pos);
            return SeesFromMember(a, b.Pos);
        }

        public bool IsRemembered(Pos p) => Floor != null && Floor.IsRemembered(p);

        // =====================================================================================
        // internal construction / mutation API (IC-07, AD-21)
        // =====================================================================================

        /// <summary>
        /// Blank world: Run(seed, starter, None), Now = 0, TimeEventsDoneAt = 0, Progress = Seeds.Create(seed, Progress),
        /// Floor = null, no creatures, empty 16-slot bag, Light = balance.lightStart, empty Identify/Gen/DropDecks/Pending/Log.
        /// </summary>
        internal static World CreateBlank(ContentDb content, RuleSet rules, uint seed, string starterId) =>
            new World(content, rules, seed, starterId);

        /// <summary>Replaces the current floor (vision caches invalidated). Creatures are not touched.</summary>
        internal void SetFloor(FloorState floor)
        {
            Floor = floor;
            _fov.Clear();
            _visionVersion++;
            RebuildCreatureIndex();
        }

        /// <summary>Appends to the current step's event buffer.</summary>
        internal void Emit(GameEvent e) => _events.Add(e ?? throw new ArgumentNullException(nameof(e)));

        /// <summary>Events emitted since the last <see cref="TakeEvents"/>.</summary>
        internal IReadOnlyList<GameEvent> PendingEvents => _events;

        /// <summary>Returns the buffered events (time order) and clears the buffer.</summary>
        internal List<GameEvent> TakeEvents()
        {
            var list = new List<GameEvent>(_events);
            _events.Clear();
            return list;
        }

        /// <summary>
        /// Adds a creature with Id = NextCreatureId++ (party lists updated for Hero/Ally). HP defaults to the maximum.
        /// A second hero → <see cref="InvalidOperationException"/>. When the counter is at <see cref="MaxNextCreatureId"/>
        /// (only an edited save gets there) nothing is added and the result is <b>null</b> — callers that use the creature
        /// skip it (SPIRITDEPTHS-041: RespawnPhase skips the wild, SummonMoveEffect stops summoning, SessionTestHooks.Spawn
        /// throws InvalidOperationException, the save decoder refuses an id ≥ nextCreatureId before it gets here and treats
        /// null as Corrupt; DungeonGenerator, BossFloors and FloorTransition ignore the result, ScenarioBuilder only builds
        /// fresh worlds).
        /// </summary>
        internal Creature AddCreature(CreatureInit init)
        {
            if (init == null) throw new ArgumentNullException(nameof(init));
            if (init.Side == Side.Hero && Hero != null) throw new InvalidOperationException("the world already has a hero (#" + Party.HeroId + ")");
            if (_nextCreatureId >= MaxNextCreatureId) return null;
            var c = new Creature(this, _nextCreatureId, init);
            _nextCreatureId++;
            _creatures.Add(c);
            _byId.Add(c.Id, c);
            IndexAdd(c, c.Pos);
            c.Hp = init.Hp ?? c.MaxHp;
            if (c.Side == Side.Hero) Party.HeroId = c.Id;
            else if (c.Side == Side.Ally) Party.AddAlly(c.Id);
            EnsureParty();
            if (IsPartySide(c) || IsDoor(c.Pos)) _visionVersion++;
            return c;
        }

        /// <summary>Removes from the creature list and the party (events are the caller's job). Focus is left to the rules.</summary>
        internal void RemoveCreature(Creature c, RemovalReason reason)
        {
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (!_byId.Remove(c.Id)) return;
            _creatures.Remove(c);
            IndexRemove(c, c.Pos);
            _fov.Remove(c.Id);
            if (Party.HeroId == c.Id) Party.HeroId = 0;
            Party.RemoveAlly(c.Id);
            EnsureParty();
            if (IsPartySide(c) || IsDoor(c.Pos)) _visionVersion++;
        }

        /// <summary>Changes a creature's side and keeps the party lists in sync (recruit: Wild → Ally appends to the allies;
        /// release: Ally → Wild removes it). A second hero → <see cref="InvalidOperationException"/>.</summary>
        internal void SetSide(Creature c, Side side)
        {
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (c.Side == side) return;
            if (side == Side.Hero && Hero != null) throw new InvalidOperationException("the world already has a hero");
            if (Party.HeroId == c.Id) Party.HeroId = 0;
            Party.RemoveAlly(c.Id);
            c.SetSideInternal(side);
            if (side == Side.Hero) Party.HeroId = c.Id;
            else if (side == Side.Ally) Party.AddAlly(c.Id);
            EnsureParty();
            _visionVersion++;
        }

        /// <summary>
        /// Save decoder (P10): sets the hero and the allies' recruit order directly (it may differ from Id order).
        /// <paramref name="heroId"/> must be the hero-side creature (0 only if there is none); <paramref name="allyIds"/> must list
        /// every ally-side creature exactly once. Violations → <see cref="ArgumentException"/>. Rebuilds lists and party vision.
        /// </summary>
        internal void RestoreParty(int heroId, IReadOnlyList<int> allyIds)
        {
            if (allyIds == null) throw new ArgumentNullException(nameof(allyIds));
            int heroSide = 0;
            int allySide = 0;
            foreach (Creature c in _creatures)
            {
                if (c.Side == Side.Hero) heroSide = c.Id;
                else if (c.Side == Side.Ally) allySide++;
            }
            if (heroId != heroSide) throw new ArgumentException("hero id " + heroId + " is not the hero-side creature (" + heroSide + ")", nameof(heroId));
            var seen = new HashSet<int>();
            foreach (int id in allyIds)
            {
                Creature c = Get(id);
                if (c == null) throw new ArgumentException("ally #" + id + " does not exist", nameof(allyIds));
                if (c.Side != Side.Ally) throw new ArgumentException("#" + id + " is not on the ally side", nameof(allyIds));
                if (!seen.Add(id)) throw new ArgumentException("ally #" + id + " listed twice", nameof(allyIds));
            }
            if (seen.Count != allySide) throw new ArgumentException("every ally-side creature must be listed", nameof(allyIds));
            Party.HeroId = heroId;
            Party.ClearAllies();
            foreach (int id in allyIds) Party.AddAlly(id);
            EnsureParty();
        }


        internal void SetNow(GameTime t) => Now = t;

        internal void SetTimeEventsDoneAt(GameTime t) => TimeEventsDoneAt = t;

        internal void SetLight(int value) => Light = value;

        /// <summary>
        /// AD-35: hero defeat (R-027). Only P05's faint handling calls this, with the values of the damage that brought the hero's
        /// HP to 0. Already ended (<see cref="RunInfo.Ended"/>) → false and nothing changes (the first end wins — F-001 "승리가
        /// 먼저"). Otherwise Run.SetEnded(Defeat, record), the final allies (recruit order) and an empty deferred-faint list → true.
        /// Arguments are not checked (null = unknown). No event: the Session announces the end (IC-09c).
        /// </summary>
        internal bool EndInDefeat(HpCause cause, string sourceSpeciesId, string detailId) =>
            End(RunResult.Defeat, new DeathRecord(cause, sourceSpeciesId, detailId));

        /// <summary>AD-35: victory (R-027). Only P10's boss script calls this. Already ended → false; otherwise
        /// Run.SetEnded(Victory, null), the final allies and an empty deferred-faint list → true.</summary>
        internal bool EndInVictory() => End(RunResult.Victory, null);

        private bool End(RunResult result, DeathRecord death)
        {
            if (Run.Ended) return false;
            Run.SetEnded(result, death);
            IReadOnlyList<Creature> allies = Allies;
            var ids = new List<string>(allies.Count);
            for (int i = 0; i < allies.Count; i++) ids.Add(allies[i].SpeciesId);
            Run.SetFinalAllies(ids);
            _pendingFaints.Clear();
            return true;
        }

        // ---- deferred-faint list (AD-35, ARCHITECTURE §4.3 step 3): lives within one attack action. Not saved, not in the
        //      fingerprint (DS-20): between steps it is always empty. ----

        /// <summary>Insertion order (= target roll order). The buffer itself, not a copy.</summary>
        internal IReadOnlyList<PendingFaint> PendingFaints => _pendingFaintsView;

        /// <summary>Appends <paramref name="f"/>; an entry with the same TargetId already in the list → ignored (the damage that
        /// first brought HP to 0 is the cause). null → <see cref="ArgumentNullException"/>.</summary>
        internal void AddPendingFaint(PendingFaint f)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            for (int i = 0; i < _pendingFaints.Count; i++)
            {
                if (_pendingFaints[i].TargetId == f.TargetId) return;
            }
            _pendingFaints.Add(f);
        }

        /// <summary>Returns the list (insertion order) as a new List and empties it; empty → an empty List. ResolvePendingFaints
        /// calls this before processing, so an EndIn… emptying the list midway cannot disturb the taken copy.</summary>
        internal List<PendingFaint> TakePendingFaints()
        {
            var list = new List<PendingFaint>(_pendingFaints);
            _pendingFaints.Clear();
            return list;
        }

        /// <summary>Id the next <see cref="AddCreature"/> will use.</summary>
        internal int NextCreatureIdPeek => _nextCreatureId;

        /// <summary>For the save decoder: the next Id must be larger than every existing Id.</summary>
        internal void SetNextCreatureId(int next)
        {
            foreach (Creature c in _creatures)
            {
                if (c.Id >= next) throw new ArgumentOutOfRangeException(nameof(next), "next creature id must exceed #" + c.Id);
            }
            if (next < FirstCreatureId) throw new ArgumentOutOfRangeException(nameof(next));
            _nextCreatureId = next;
        }

        /// <summary>R-004 memory: every party-visible cell becomes remembered with its current top item (null = none).
        /// No event (VisionChanged is the caller's).</summary>
        internal void UpdateMemory()
        {
            if (Floor == null) return;
            bool[] vis = PartyVisibility();
            TileGrid g = Floor.Grid;
            for (int i = 0; i < vis.Length; i++)
            {
                if (!vis[i]) continue;
                Pos p = g.PosOf(i);
                Floor.SetRemembered(p, true);
                ItemPile pile = Floor.PileAt(p);
                Floor.SetRememberedTopItem(p, pile?.Top?.ItemId);
            }
        }

        /// <summary>Creature position hook: invalidates vision when a party member moved or door occupancy may have changed.</summary>
        internal void OnCreatureMoved(Creature c, Pos from, Pos to)
        {
            // Same object, not just the same Id: a removed creature's Id may be reused (SetNextCreatureId), and a stale
            // reference's Pos write must not touch the index then.
            if (!_byId.TryGetValue(c.Id, out Creature cur) || !ReferenceEquals(cur, c)) return;
            IndexRemove(c, from);
            IndexAdd(c, to);
            if (IsPartySide(c) || IsDoor(from) || IsDoor(to)) _visionVersion++;
        }

        /// <summary>The world's sight blocker (door occupancy included).</summary>
        internal ISightBlocker SightBlocker => _blocker;

        /// <summary>
        /// The world's reusable BFS buffer (ARCHITECTURE §11, IC-07), sized to the current floor's grid. Created on first use
        /// and reallocated only when the grid's width or height differs from the buffer's (same-size floors keep the
        /// instance). Scratch space only: it is not world state — never saved, not part of <see cref="WorldJson"/> /
        /// the fingerprint, and its contents are meaningless between calls.
        /// <para>Not re-entrant: a user computes into it and reads the result before calling anything else that may use it
        /// (MovementRules.Approach, MovementRules.PlaceArrivals). Policy/blocked callbacks running during a computation must
        /// not use it. No floor → <see cref="InvalidOperationException"/>.</para>
        /// </summary>
        internal DistanceField PathBuffer
        {
            get
            {
                if (Floor == null) throw new InvalidOperationException("the world has no floor");
                TileGrid g = Floor.Grid;
                if (_pathBuffer == null || _pathBuffer.Width != g.Width || _pathBuffer.Height != g.Height)
                {
                    _pathBuffer = new DistanceField(g.Width, g.Height);
                }
                return _pathBuffer;
            }
        }

        // ---- per-cell creature index (SPIRITDEPTHS-027) ----

        /// <summary>Test hook: true when the per-cell index is built for the current floor (so CreatureAt answers cells of
        /// the current grid from it instead of the linear fallback).</summary>
        internal bool CreatureIndexActiveForTests => Floor != null && _indexFloor == Floor;

        /// <summary>Test hook: how many <see cref="CreatureAt"/> calls were answered from the index (wraps; compare deltas).
        /// Guards the O(1) path: reverting CreatureAt to the linear scan leaves it unchanged.</summary>
        internal int CreatureIndexHitsForTests => _indexHits;

        /// <summary>Linear reference for <see cref="CreatureAt"/>: lowest-Id creature on <paramref name="p"/> other than
        /// <paramref name="except"/> (the list is in Id order).</summary>
        private Creature CreatureAtLinear(Pos p, Creature except)
        {
            for (int i = 0; i < _creatures.Count; i++)
            {
                Creature c = _creatures[i];
                if (c.Pos == p && c != except) return c;
            }
            return null;
        }

        /// <summary>Rebuilds the index for the current floor's grid from the creature list (SetFloor). No floor → no index.</summary>
        private void RebuildCreatureIndex()
        {
            _indexFloor = Floor;
            if (Floor == null)
            {
                _cellFirst = null;
                _cellCount = null;
                return;
            }
            TileGrid g = Floor.Grid;
            int cells = g.Width * g.Height;
            if (_cellFirst == null || _cellFirst.Length != cells)
            {
                _cellFirst = new Creature[cells];
                _cellCount = new int[cells];
            }
            else
            {
                Array.Clear(_cellFirst, 0, cells);
                Array.Clear(_cellCount, 0, cells);
            }
            for (int i = 0; i < _creatures.Count; i++) IndexAdd(_creatures[i], _creatures[i].Pos);
        }

        /// <summary>Index cell of <paramref name="p"/>; −1 when there is no index or <paramref name="p"/> is outside its grid.</summary>
        private int IndexCell(Pos p)
        {
            if (_indexFloor == null) return -1;
            TileGrid g = _indexFloor.Grid;
            if (p.X < 0 || p.Y < 0 || p.X >= g.Width || p.Y >= g.Height) return -1;
            return p.Y * g.Width + p.X;
        }

        /// <summary><paramref name="c"/> (a listed creature) now stands on <paramref name="p"/>.</summary>
        private void IndexAdd(Creature c, Pos p)
        {
            int i = IndexCell(p);
            if (i < 0) return;
            _cellCount[i]++;
            Creature first = _cellFirst[i];
            if (first == null || c.Id < first.Id) _cellFirst[i] = c;
        }

        /// <summary><paramref name="c"/> no longer stands on <paramref name="p"/> (moved away or removed from the list).</summary>
        private void IndexRemove(Creature c, Pos p)
        {
            int i = IndexCell(p);
            if (i < 0) return;
            _cellCount[i]--;
            if (_cellFirst[i] != c) return;
            // Only a shared cell (mid-swap) needs the scan for the next-lowest Id.
            _cellFirst[i] = _cellCount[i] == 0 ? null : CreatureAtLinear(p, c);
        }

        // ---- private ----

        private static bool IsPartySide(Creature c) => c.Side == Side.Hero || c.Side == Side.Ally;

        private bool IsDoor(Pos p) => Floor != null && Floor.Grid.InBounds(p) && Floor.Grid[p] == Tile.Door;

        /// <summary>Rebuilds Allies/PartyOrder when <see cref="Party.Version"/> moved (also invalidates party vision).</summary>
        private void EnsureParty()
        {
            if (_partyBuiltVersion == Party.Version) return;
            _partyBuiltVersion = Party.Version;
            _visionVersion++;
            _allies.Clear();
            for (int i = 0; i < Party.AllyIds.Count; i++)
            {
                Creature a = Get(Party.AllyIds[i]);
                if (a != null) _allies.Add(a);
            }
            _partyOrder.Clear();
            Creature hero = Hero;
            if (hero != null) _partyOrder.Add(hero);
            _partyOrder.AddRange(_allies);
        }

        private int SightRadiusSq => Content.Balance.Get("sightRadiusSq");

        private bool[] FovOf(Creature c)
        {
            TileGrid g = Floor.Grid;
            if (!_fov.TryGetValue(c.Id, out FovCache cache) || cache.Vis.Length != g.Width * g.Height)
            {
                cache = new FovCache(new bool[g.Width * g.Height]);
                _fov[c.Id] = cache;
            }
            else if (cache.Floor == Floor && cache.Origin == c.Pos && cache.GridVersion == g.Version && cache.VisionVersion == _visionVersion)
            {
                return cache.Vis;
            }
            Fov.Compute(g, _blocker, c.Pos, SightRadiusSq, cache.Vis);
            cache.Floor = Floor;
            cache.Origin = c.Pos;
            cache.GridVersion = g.Version;
            cache.VisionVersion = _visionVersion;
            return cache.Vis;
        }

        private bool[] PartyVisibility()
        {
            EnsureParty();
            TileGrid g = Floor.Grid;
            if (_partyVisible != null && _partyVisibleFloor == Floor && _partyVisibleGridVersion == g.Version
                && _partyVisibleVision == _visionVersion && _partyVisible.Length == g.Width * g.Height)
            {
                return _partyVisible;
            }
            if (_partyVisible == null || _partyVisible.Length != g.Width * g.Height) _partyVisible = new bool[g.Width * g.Height];
            else Array.Clear(_partyVisible, 0, _partyVisible.Length);
            for (int m = 0; m < _partyOrder.Count; m++)
            {
                Creature member = _partyOrder[m];
                if (!g.InBounds(member.Pos)) continue;
                bool[] vis = FovOf(member);
                for (int i = 0; i < vis.Length; i++)
                {
                    if (vis[i]) _partyVisible[i] = true;
                }
            }
            _partyVisibleFloor = Floor;
            _partyVisibleGridVersion = g.Version;
            _partyVisibleVision = _visionVersion;
            return _partyVisible;
        }

        private sealed class FovCache
        {
            internal FovCache(bool[] vis)
            {
                Vis = vis;
                GridVersion = -1;
                VisionVersion = -1;
            }

            internal bool[] Vis { get; }
            internal FloorState Floor { get; set; }
            internal Pos Origin { get; set; }
            internal int GridVersion { get; set; }
            internal int VisionVersion { get; set; }
        }

        /// <summary>Walls, hidden secret doors, tall grass block; a door blocks only while nobody stands on it (R-003).</summary>
        private sealed class DoorAwareBlocker : ISightBlocker
        {
            private readonly World _w;

            internal DoorAwareBlocker(World w)
            {
                _w = w;
            }

            public bool BlocksSight(Pos p)
            {
                Tile t = _w.Floor.Grid[p];
                if (t == Tile.Door) return _w.CreatureAt(p) == null;
                return Tiles.BlocksSightBase(t);
            }
        }
    }
}
