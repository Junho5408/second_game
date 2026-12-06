using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using BagState = SpiritDepths.Core.State.Bag;

namespace SpiritDepths.Core.Testing
{
    /// <summary>
    /// Test scenario builder = FEATURE_SPECS "공통 표기" (IC-13 table). Records the description, then <see cref="Build"/> makes the
    /// world through the internal State API (AD-21) and starts a session. Two bases:
    /// <list type="bullet">
    /// <item><b>Room</b> (<see cref="Room"/>/<see cref="RoomKnown"/>): blank world → rules.Floors.SetupRun (unidentified names,
    /// decks from <see cref="Seed"/>) → a test room on floor <see cref="Floor"/> (region/kind from floors.json) → terrain,
    /// traps, items → creatures in Put order (Id = call order, from 1) → run state → memory.</item>
    /// <item><b>FromNewRun</b>: a real new run walked down to the floor (no play, R-019 arrival), then Put/Modify/MoveHero/…;
    /// Room, Seed, Starter, Floor, Time, Respawn and Spawning are not allowed there (InvalidOperationException).</item>
    /// </list>
    /// Defaults (FEATURE_SPECS): time 0, light = balance.lightStart (500), no memory, respawn off, every Put's next time = the
    /// start time, HP = max, R-021 moves, AI wandering. A builder builds once. Errors in the description (overlap, creature on a
    /// wall or outside the grid — checked for every creature after all steps —, not exactly one hero, a trap off a floor-like
    /// cell, an item on an impassable cell) → <see cref="InvalidOperationException"/> at Build. Floors beyond floors.json →
    /// <see cref="ArgumentOutOfRangeException"/>.
    /// </summary>
    public sealed class ScenarioBuilder
    {
        private readonly ContentDb _db;
        private readonly RuleSet _rules;
        private readonly World _base;
        private readonly List<TerrainEdit> _terrain = new List<TerrainEdit>();
        private readonly List<TrapSpec> _traps = new List<TrapSpec>();
        private readonly List<ItemSpec> _items = new List<ItemSpec>();
        private readonly List<ItemSpec> _bagOps = new List<ItemSpec>();
        private readonly List<string> _identified = new List<string>();
        private readonly List<int> _rolls = new List<int>();
        private readonly List<ApplyAtSpec> _applyAts = new List<ApplyAtSpec>();
        private readonly List<PutSpec> _puts = new List<PutSpec>();
        private readonly List<PutSpec> _mods = new List<PutSpec>();
        private readonly List<KeyValuePair<int, Pos>> _moves = new List<KeyValuePair<int, Pos>>();
        private int _roomW;
        private int _roomH;
        private bool _roomSet;
        private bool _known;
        private uint _seed = 1;
        private string _starter;
        private int _floor = 1;
        private GameTime _time = GameTime.Zero;
        private int? _light;
        private PartyMode? _mode;
        private bool _respawn;
        private int? _spawnInitial;
        private GameTime? _spawnArrival;
        private int _nextId;
        private bool _built;

        /// <summary>rules null → <see cref="RuleSetFactory.CreateDefault"/>.</summary>
        public ScenarioBuilder(ContentDb db, RuleSet rules = null)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _rules = rules ?? RuleSetFactory.CreateDefault();
            _nextId = 1;
        }

        private ScenarioBuilder(ContentDb db, RuleSet rules, World baseWorld)
        {
            _db = db;
            _rules = rules;
            _base = baseWorld;
            _nextId = baseWorld.NextCreatureIdPeek;
        }

        // ---- terrain ----

        /// <summary>Room(w, h): interior w×h floor (1,1)..(w,h) inside a ring of walls; no traps, items, memory; respawn off.</summary>
        public ScenarioBuilder Room(int w, int h)
        {
            RoomOnly(nameof(Room));
            if (w < 1 || h < 1) throw new ArgumentOutOfRangeException(nameof(w), "room size must be >= 1");
            _roomW = w;
            _roomH = h;
            _roomSet = true;
            _known = false;
            return this;
        }

        /// <summary>Room*(w, h): like <see cref="Room"/>, every cell remembered from the start.</summary>
        public ScenarioBuilder RoomKnown(int w, int h)
        {
            Room(w, h);
            _known = true;
            return this;
        }

        public ScenarioBuilder Wall(params (int x, int y)[] cells) => Terrain(Tile.Wall, cells);

        /// <summary>Tall grass.</summary>
        public ScenarioBuilder Grass(params (int x, int y)[] cells) => Terrain(Tile.TallGrass, cells);

        public ScenarioBuilder Water(params (int x, int y)[] cells) => Terrain(Tile.Water, cells);

        public ScenarioBuilder Door(params (int x, int y)[] cells) => Terrain(Tile.Door, cells);

        /// <summary>Hidden secret doors.</summary>
        public ScenarioBuilder SecretDoor(params (int x, int y)[] cells) => Terrain(Tile.SecretDoor, cells);

        /// <summary>Spring((x,y), …): unused shrine springs (<see cref="Tile.Spring"/>, CONTENT §8, AD-52). Same checks as the
        /// other terrain setters (Build: a cell outside the grid → <see cref="InvalidOperationException"/>). Putting a creature on
        /// a spring is not entering it (the shrine does not fire).</summary>
        public ScenarioBuilder Spring(params (int x, int y)[] cells) => Terrain(Tile.Spring, cells);

        /// <summary>Down stairs (also <see cref="FloorState.StairsDown"/>).</summary>
        public ScenarioBuilder Stairs(int x, int y)
        {
            _terrain.Add(new TerrainEdit(new Pos(x, y), Tile.StairsDown));
            return this;
        }

        /// <summary>Trap(종류, (x,y), 숨김|드러남).</summary>
        public ScenarioBuilder Trap(string trapId, int x, int y, bool hidden)
        {
            _db.Trap(trapId); // unknown → KeyNotFoundException
            _traps.Add(new TrapSpec(new Pos(x, y), trapId, hidden));
            return this;
        }

        /// <summary>Items on top of the cell's pile.</summary>
        public ScenarioBuilder Item(int x, int y, string itemId, int count = 1)
        {
            _db.Item(itemId);
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            _items.Add(new ItemSpec(itemId, count, new Pos(x, y)));
            return this;
        }

        // ---- run state ----

        /// <summary>Run seed (unidentified names, progress stream). Default 1.</summary>
        public ScenarioBuilder Seed(uint seed)
        {
            RoomOnly(nameof(Seed));
            _seed = seed;
            return this;
        }

        /// <summary>The run's starter (spawn deck "@unchosen"). Default: the hero's species if it is a starter, else the first starter.</summary>
        public ScenarioBuilder Starter(string speciesId)
        {
            RoomOnly(nameof(Starter));
            if (!_db.Species(speciesId).IsStarter) throw new ArgumentException("'" + speciesId + "' is not a starter", nameof(speciesId));
            _starter = speciesId;
            return this;
        }

        /// <summary>Floor number (region, next floor). Default 1.</summary>
        public ScenarioBuilder Floor(int number)
        {
            RoomOnly(nameof(Floor));
            if (number < 1 || number > LastFloor(_db)) throw new ArgumentOutOfRangeException(nameof(number), "floors.json has floors 1.." + LastFloor(_db));
            _floor = number;
            return this;
        }

        /// <summary>Start time (its time events count as done, AD-19). Default 0.</summary>
        public ScenarioBuilder Time(double t)
        {
            RoomOnly(nameof(Time));
            _time = GameTime.FromDouble(t);
            if (_time < GameTime.Zero) throw new ArgumentOutOfRangeException(nameof(t));
            return this;
        }

        /// <summary>Light gauge. Default balance.lightStart.</summary>
        public ScenarioBuilder Light(int value)
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
            _light = value;
            return this;
        }

        /// <summary>Bag contents; slot order = call order (R-022 stacking: up to stackMax per slot).</summary>
        public ScenarioBuilder Bag(string itemId, int count)
        {
            _db.Item(itemId);
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            _bagOps.Add(new ItemSpec(itemId, count, null));
            return this;
        }

        /// <summary>Every slot still empty gets <paramref name="fillerItemId"/> × its stackMax → 16 slots full.</summary>
        public ScenarioBuilder FillBag(string fillerItemId = "dew_heal")
        {
            _db.Item(fillerItemId);
            _bagOps.Add(new ItemSpec(fillerItemId, 0, null));
            return this;
        }

        public ScenarioBuilder Identified(params string[] itemIds)
        {
            if (itemIds == null) throw new ArgumentNullException(nameof(itemIds));
            for (int i = 0; i < itemIds.Length; i++)
            {
                _db.Item(itemIds[i]);
                _identified.Add(itemIds[i]);
            }
            return this;
        }

        /// <summary>Party order.</summary>
        public ScenarioBuilder Mode(PartyMode mode)
        {
            _mode = mode;
            return this;
        }

        /// <summary>
        /// Respawn on/off (default off). On: RespawnEnabled, RespawnsDone 0, SpawnDeck = a fresh deck of floors.json
        /// spawnDeck of <see cref="Floor"/> ("@unchosen" by <see cref="Starter"/>; boss floor / no deck → ArgumentException at
        /// Build), InitialWildCount = wild Puts that are not summons, ArrivalTime = start time.
        /// </summary>
        public ScenarioBuilder Respawn(bool on)
        {
            RoomOnly(nameof(Respawn));
            _respawn = on;
            if (!on)
            {
                _spawnInitial = null;
                _spawnArrival = null;
            }
            return this;
        }

        /// <summary>"도착 시각 a, 초기 n" (review 002 M-06): Respawn(true) with InitialWildCount = n and ArrivalTime = a.
        /// The living wilds are the Puts.</summary>
        public ScenarioBuilder Spawning(int initialWilds, double arrivalTime)
        {
            RoomOnly(nameof(Spawning));
            if (initialWilds < 0) throw new ArgumentOutOfRangeException(nameof(initialWilds));
            _respawn = true;
            _spawnInitial = initialWilds;
            _spawnArrival = GameTime.FromDouble(arrivalTime);
            return this;
        }

        /// <summary>Roll(a, b, …): forced progress d100/V values in order (AD-17).</summary>
        public ScenarioBuilder Roll(params int[] values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            _rolls.AddRange(values);
            return this;
        }

        /// <summary>C-06 "시각 t에 상태 n": R-009 apply right before the time events of t (at the start time → at the start).</summary>
        public ScenarioBuilder ApplyAt(double t, PutSpec who, string statusId, int amount)
        {
            if (who == null) throw new ArgumentNullException(nameof(who));
            _db.Status(statusId);
            _applyAts.Add(new ApplyAtSpec(GameTime.FromDouble(t), who.Id, statusId, amount));
            return this;
        }

        // ---- creatures ----

        /// <summary>Put(종, Lv, 편, (x,y)). Id = the next creature Id (Room: call order from 1).</summary>
        public PutSpec Put(string speciesId, int level, Side side, int x, int y)
        {
            CheckNotBuilt();
            _db.Species(speciesId);
            var spec = new PutSpec(_nextId++, speciesId, level, side, new Pos(x, y));
            _puts.Add(spec);
            return spec;
        }

        /// <summary>= Put(…, Side.Hero, …).</summary>
        public PutSpec Hero(string speciesId, int level, int x, int y) => Put(speciesId, level, Side.Hero, x, y);

        /// <summary>
        /// NewRun(seed, starter) then rules.Floors.Build down to <paramref name="floor"/> (no play; R-019 arrival each floor).
        /// rules null → <see cref="RuleSetFactory.CreateDefault"/>.
        /// </summary>
        public static ScenarioBuilder FromNewRun(ContentDb db, uint seed, string starterId, int floor = 1, RuleSet rules = null)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (floor < 1 || floor > LastFloor(db)) throw new ArgumentOutOfRangeException(nameof(floor), "floors.json has floors 1.." + LastFloor(db));
            RuleSet r = rules ?? RuleSetFactory.CreateDefault();
            GameSession run = GameSession.NewRun(db, seed, starterId, r);
            World w = run.World;
            while (w.Floor.Number < floor) FloorTransition.Descend(w);
            w.TakeEvents();
            return new ScenarioBuilder(db, r, w);
        }

        /// <summary>Changes an existing creature (FromNewRun) or a Put of this builder. Unknown Id → InvalidOperationException.</summary>
        public PutSpec Modify(int creatureId)
        {
            CheckNotBuilt();
            for (int i = 0; i < _puts.Count; i++)
            {
                if (_puts[i].Id == creatureId) return _puts[i];
            }
            if (_base == null || _base.Get(creatureId) == null) throw new InvalidOperationException("no creature #" + creatureId);
            for (int i = 0; i < _mods.Count; i++)
            {
                if (_mods[i].Id == creatureId) return _mods[i];
            }
            var spec = new PutSpec(creatureId, null);
            _mods.Add(spec);
            return spec;
        }

        /// <summary>The first creature of that species (existing creatures by Id, then Puts). None → InvalidOperationException.</summary>
        public PutSpec FindFirst(string speciesId)
        {
            if (_base != null)
            {
                for (int i = 0; i < _base.Creatures.Count; i++)
                {
                    if (string.Equals(_base.Creatures[i].SpeciesId, speciesId, StringComparison.Ordinal)) return Modify(_base.Creatures[i].Id);
                }
            }
            for (int i = 0; i < _puts.Count; i++)
            {
                if (string.Equals(_puts[i].SpeciesId, speciesId, StringComparison.Ordinal)) return _puts[i];
            }
            throw new InvalidOperationException("no creature of species '" + speciesId + "'");
        }

        /// <summary>Moves the hero (a Put hero, or the existing hero of FromNewRun).</summary>
        public ScenarioBuilder MoveHero(int x, int y)
        {
            for (int i = 0; i < _puts.Count; i++)
            {
                if (_puts[i].Side == Side.Hero) return MoveCreature(_puts[i].Id, x, y);
            }
            if (_base == null || _base.Hero == null) throw new InvalidOperationException("no hero to move");
            return MoveCreature(_base.Hero.Id, x, y);
        }

        /// <summary>Moves a creature (Put → its position; existing → moved at Build before new Puts are added).</summary>
        public ScenarioBuilder MoveCreature(int id, int x, int y)
        {
            CheckNotBuilt();
            for (int i = 0; i < _puts.Count; i++)
            {
                if (_puts[i].Id != id) continue;
                _puts[i].Pos = new Pos(x, y);
                return this;
            }
            if (_base == null || _base.Get(id) == null) throw new InvalidOperationException("no creature #" + id);
            _moves.Add(new KeyValuePair<int, Pos>(id, new Pos(x, y)));
            return this;
        }

        // ---- build ----

        /// <summary>Builds the world, checks it, then <see cref="GameSession.Start"/>. The start events are session.LastResult.</summary>
        public GameSession Build()
        {
            GameSession s = BuildWithoutStart();
            s.Start();
            return s;
        }

        /// <summary>Built but not started (turn engine tests).</summary>
        public GameSession BuildWithoutStart()
        {
            CheckNotBuilt();
            _built = true;
            World w = _base ?? BuildRoomWorld();
            GameTime start = w.Now;
            ApplyTerrain(w);
            if (_base != null) ApplyMoves(w);
            AddPuts(w, start);
            for (int i = 0; i < _mods.Count; i++) _mods[i].ApplyToExisting(w, Existing(w, _mods[i].Id), start);
            CheckCreatures(w);
            SetDefaultLastSeen(w);
            if (_base == null) SetRespawn(w);
            ApplyRunState(w);
            if (_known)
            {
                for (int i = 0; i < w.Floor.Grid.Width * w.Floor.Grid.Height; i++) w.Floor.SetRemembered(w.Floor.Grid.PosOf(i), true);
            }
            w.UpdateMemory(); // "시야 안 칸은 바로 기억됨"
            w.TakeEvents();
            GameSession s = GameSession.FromWorld(w);
            for (int i = 0; i < _applyAts.Count; i++)
            {
                ApplyAtSpec a = _applyAts[i];
                s.AddApplyAt(a.At, a.CreatureId, a.StatusId, a.Amount);
            }
            return s;
        }

        // =====================================================================================
        // private
        // =====================================================================================

        private World BuildRoomWorld()
        {
            if (!_roomSet) throw new InvalidOperationException("describe the room first (Room / RoomKnown) or use FromNewRun");
            string starter = _starter ?? DefaultStarter();
            World w = World.CreateBlank(_db, _rules, _seed, starter);
            _rules.Floors.SetupRun(w);
            if (w.NextCreatureIdPeek != 1) throw new InvalidOperationException("SetupRun added creatures: Put Ids would not match");
            FloorDef def = FindFloorDef(_floor);
            var grid = new TileGrid(_roomW + 2, _roomH + 2, Tile.Wall);
            for (int y = 1; y <= _roomH; y++)
            {
                for (int x = 1; x <= _roomW; x++) grid.SetTile(new Pos(x, y), Tile.Floor);
            }
            var floor = new FloorState(_floor, def != null ? def.RegionId : _db.Regions[0].Id, def != null ? def.Kind : FloorKind.Normal, grid)
            {
                IsTestRoom = true,
                ArrivalTime = _time,
                Arrival = HeroPos() ?? new Pos(1, 1),
            };
            w.SetFloor(floor);
            w.SetNow(_time);
            w.SetTimeEventsDoneAt(_time); // AD-19: the start time's events count as done
            w.Run.MaxFloorReached = _floor;
            return w;
        }

        private void ApplyTerrain(World w)
        {
            FloorState f = w.Floor;
            for (int i = 0; i < _terrain.Count; i++)
            {
                TerrainEdit e = _terrain[i];
                CheckInside(f, e.Cell, "terrain");
                f.Grid.SetTile(e.Cell, e.Tile);
                if (e.Tile == Tile.StairsDown) f.StairsDown = e.Cell;
            }
            for (int i = 0; i < _traps.Count; i++)
            {
                Pos cell = _traps[i].Cell;
                CheckInside(f, cell, "trap");
                // Review L5 / R-020: traps lie on floor-like cells only (not walls, doors, stairs, secret doors).
                if (!Tiles.IsFloorLike(f.Grid[cell])) throw new InvalidOperationException("trap at " + cell + " is on " + f.Grid[cell]);
                f.AddTrap(cell, _traps[i].TrapId, _traps[i].Hidden);
            }
            for (int i = 0; i < _items.Count; i++)
            {
                Pos cell = _items[i].Cell.Value;
                CheckInside(f, cell, "item");
                if (!Tiles.Passable(f.Grid[cell])) throw new InvalidOperationException("item at " + cell + " is on " + f.Grid[cell]);
                f.PutItem(_items[i].Cell.Value, _items[i].ItemId, _items[i].Count);
            }
        }

        private void ApplyMoves(World w)
        {
            for (int i = 0; i < _moves.Count; i++)
            {
                Creature c = Existing(w, _moves[i].Key);
                Pos to = _moves[i].Value;
                CheckInside(w.Floor, to, "creature #" + c.Id);
                Creature other = w.CreatureAt(to);
                if (other != null && other != c) throw new InvalidOperationException("creature #" + c.Id + " cannot move onto #" + other.Id + " at " + to);
                c.Pos = to;
            }
        }

        private void AddPuts(World w, GameTime start)
        {
            for (int i = 0; i < _puts.Count; i++)
            {
                PutSpec p = _puts[i];
                CheckInside(w.Floor, p.Pos, "Put #" + p.Id);
                if (!Tiles.Passable(w.Floor.Grid[p.Pos])) throw new InvalidOperationException("Put #" + p.Id + " stands on impassable " + w.Floor.Grid[p.Pos] + " at " + p.Pos);
                Creature other = w.CreatureAt(p.Pos);
                if (other != null) throw new InvalidOperationException("Put #" + p.Id + " overlaps #" + other.Id + " at " + p.Pos);
                Creature c = w.AddCreature(p.ToInit(start));
                if (c.Id != p.Id) throw new InvalidOperationException("Put #" + p.Id + " got Id " + c.Id);
                p.ApplyAfterCreate(w, c, start);
            }
        }

        /// <summary>After every base, move, terrain and Put step (review F1): each creature inside the grid, on passable terrain,
        /// alone on its cell; exactly one hero.</summary>
        private static void CheckCreatures(World w)
        {
            int heroes = 0;
            TileGrid g = w.Floor.Grid;
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                if (c.Side == Side.Hero) heroes++;
                if (!g.InBounds(c.Pos)) throw new InvalidOperationException("creature #" + c.Id + " is outside the grid at " + c.Pos);
                if (!Tiles.Passable(g[c.Pos])) throw new InvalidOperationException("creature #" + c.Id + " stands on impassable " + g[c.Pos] + " at " + c.Pos);
                for (int j = 0; j < i; j++)
                {
                    if (w.Creatures[j].Pos == c.Pos) throw new InvalidOperationException("creature #" + c.Id + " overlaps #" + w.Creatures[j].Id + " at " + c.Pos);
                }
            }
            if (heroes != 1) throw new InvalidOperationException("a scenario needs exactly one hero (found " + heroes + ")");
        }

        private void SetDefaultLastSeen(World w)
        {
            for (int i = 0; i < _puts.Count; i++)
            {
                if (_puts[i].NeedsDefaultLastSeen) PutSpec.SetDefaultLastSeen(w, w.Get(_puts[i].Id));
            }
            for (int i = 0; i < _mods.Count; i++)
            {
                if (_mods[i].NeedsDefaultLastSeen) PutSpec.SetDefaultLastSeen(w, w.Get(_mods[i].Id));
            }
        }

        private void SetRespawn(World w)
        {
            FloorState f = w.Floor;
            if (!_respawn)
            {
                f.RespawnEnabled = false;
                return;
            }
            FloorDef def = FindFloorDef(_floor);
            if (def == null || def.SpawnDeck.Count == 0) throw new ArgumentException("floor " + _floor + " has no spawn deck (boss floor?)");
            var cards = new List<DeckCard>();
            for (int i = 0; i < def.SpawnDeck.Count; i++) cards.Add(new DeckCard(ResolveDeckId(w.Run.StarterId, def.SpawnDeck[i].Id), def.SpawnDeck[i].Weight));
            int wilds = 0;
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                if (w.Creatures[i].Side == Side.Wild && !w.Creatures[i].IsSummon) wilds++;
            }
            f.RespawnEnabled = true;
            f.RespawnsDone = 0;
            f.SpawnDeck = new Deck(cards);
            f.InitialWildCount = _spawnInitial ?? wilds;
            f.ArrivalTime = _spawnArrival ?? _time;
        }

        private void ApplyRunState(World w)
        {
            if (_light.HasValue) w.SetLight(_light.Value);
            BagState bag = w.Bag;
            for (int i = 0; i < _bagOps.Count; i++)
            {
                ItemSpec op = _bagOps[i];
                int stackMax = _db.Item(op.ItemId).StackMax;
                if (op.Count == 0)
                {
                    for (int slot = 0; slot < BagState.Slots; slot++)
                    {
                        if (bag[slot] == null) bag.SetSlot(slot, op.ItemId, stackMax);
                    }
                    continue;
                }
                if (bag.Add(op.ItemId, op.Count, stackMax) != op.Count) throw new InvalidOperationException("Bag(" + op.ItemId + ", " + op.Count + ") does not fit");
            }
            for (int i = 0; i < _identified.Count; i++) w.Identify.Identify(_identified[i]);
            if (_mode.HasValue) w.Party.Mode = _mode.Value;
            if (_rolls.Count > 0) w.Progress.Force(_rolls.ToArray());
        }

        /// <summary>"@unchosen1/2" → the starters not chosen, in starter order.</summary>
        private string ResolveDeckId(string starter, string id)
        {
            int k;
            if (string.Equals(id, FloorDef.Unchosen1, StringComparison.Ordinal)) k = 0;
            else if (string.Equals(id, FloorDef.Unchosen2, StringComparison.Ordinal)) k = 1;
            else return id;
            for (int i = 0; i < _db.Starters.Count; i++)
            {
                if (string.Equals(_db.Starters[i].Id, starter, StringComparison.Ordinal)) continue;
                if (k == 0) return _db.Starters[i].Id;
                k--;
            }
            throw new InvalidOperationException("cannot resolve " + id + " for starter " + starter);
        }

        private string DefaultStarter()
        {
            for (int i = 0; i < _puts.Count; i++)
            {
                if (_puts[i].Side == Side.Hero && _db.Species(_puts[i].SpeciesId).IsStarter) return _puts[i].SpeciesId;
            }
            return _db.Starters[0].Id;
        }

        private Pos? HeroPos()
        {
            for (int i = 0; i < _puts.Count; i++)
            {
                if (_puts[i].Side == Side.Hero) return _puts[i].Pos;
            }
            return null;
        }

        private FloorDef FindFloorDef(int number)
        {
            for (int i = 0; i < _db.Floors.Count; i++)
            {
                if (_db.Floors[i].Floor == number) return _db.Floors[i];
            }
            return null;
        }

        /// <summary>Highest floor number of floors.json (review L4: no floor beyond it).</summary>
        private static int LastFloor(ContentDb db)
        {
            int last = 0;
            for (int i = 0; i < db.Floors.Count; i++)
            {
                if (db.Floors[i].Floor > last) last = db.Floors[i].Floor;
            }
            return last;
        }

        private static Creature Existing(World w, int id) =>
            w.Get(id) ?? throw new InvalidOperationException("no creature #" + id);

        private static void CheckInside(FloorState f, Pos p, string what)
        {
            if (!f.Grid.InBounds(p)) throw new InvalidOperationException(what + ": " + p + " is outside the " + f.Grid.Width + "x" + f.Grid.Height + " grid");
        }

        private ScenarioBuilder Terrain(Tile tile, (int x, int y)[] cells)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            for (int i = 0; i < cells.Length; i++) _terrain.Add(new TerrainEdit(new Pos(cells[i].x, cells[i].y), tile));
            return this;
        }

        private void RoomOnly(string what)
        {
            if (_base != null) throw new InvalidOperationException(what + " is not available on a FromNewRun scenario");
        }

        private void CheckNotBuilt()
        {
            if (_built) throw new InvalidOperationException("this ScenarioBuilder was already built");
        }

        private sealed class TerrainEdit
        {
            internal TerrainEdit(Pos cell, Tile tile)
            {
                Cell = cell;
                Tile = tile;
            }

            internal Pos Cell { get; }
            internal Tile Tile { get; }
        }

        private sealed class TrapSpec
        {
            internal TrapSpec(Pos cell, string trapId, bool hidden)
            {
                Cell = cell;
                TrapId = trapId;
                Hidden = hidden;
            }

            internal Pos Cell { get; }
            internal string TrapId { get; }
            internal bool Hidden { get; }
        }

        /// <summary>Floor item (Cell set) or bag operation (Cell null; Count 0 = FillBag).</summary>
        private sealed class ItemSpec
        {
            internal ItemSpec(string itemId, int count, Pos? cell)
            {
                ItemId = itemId;
                Count = count;
                Cell = cell;
            }

            internal string ItemId { get; }
            internal int Count { get; }
            internal Pos? Cell { get; }
        }

        private sealed class ApplyAtSpec
        {
            internal ApplyAtSpec(GameTime at, int creatureId, string statusId, int amount)
            {
                At = at;
                CreatureId = creatureId;
                StatusId = statusId;
                Amount = amount;
            }

            internal GameTime At { get; }
            internal int CreatureId { get; }
            internal string StatusId { get; }
            internal int Amount { get; }
        }
    }
}
