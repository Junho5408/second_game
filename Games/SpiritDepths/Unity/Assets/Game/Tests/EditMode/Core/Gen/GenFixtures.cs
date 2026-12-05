using System;
using System.Collections.Generic;
using System.Text;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>Shared helpers of the P07 generation tests (real content, TestContent.Db).</summary>
    internal static class GenFixtures
    {
        internal static ContentDb Db => TestContent.Db;

        internal static readonly int[] NormalFloors = { 1, 2, 3, 4, 6, 7, 8, 9 };

        /// <summary>
        /// Session install + the generator and the respawn phase only (frozen). Turn-engine tests use it so that later modules
        /// (AI, combat, light) cannot change what a respawn/arrival test observes — the same classes the gen install puts into
        /// RuleSetFactory.CreateDefault (IC-08: partial rule sets come from CreateSessionOnly).
        /// </summary>
        internal static RuleSet GenRules()
        {
            RuleSet r = RuleSetFactory.CreateSessionOnly();
            r.Floors = new DungeonGenerator();
            r.TimePhases.Add(new RespawnPhase());
            r.Freeze();
            return r;
        }

        /// <summary>A blank world (internal World.CreateBlank, AD-21) after rules.Floors.SetupRun — no floor yet.</summary>
        internal static World BlankWorld(uint seed, string starter)
        {
            RuleSet r = GenRules();
            World w = World.CreateBlank(Db, r, seed, starter);
            r.Floors.SetupRun(w);
            return w;
        }

        /// <summary>Starter by seed (the Sim spreads the three starters).</summary>
        internal static string StarterFor(uint seed) => Db.Starters[(int)(seed % (uint)Db.Starters.Count)].Id;

        /// <summary>
        /// Floors 1..upTo of (seed, starter) generated in a row like GenPreview, recording for each floor what the Sim needs:
        /// the R-020 check right after generation (FloorConstraints.Check on the world that holds the floor's wilds), the
        /// wilds, and the guarantee counts before/after. Uses the internal World.CreateBlank (AD-21: the public preview does
        /// not expose the world that FloorConstraints.Check needs).
        /// </summary>
        internal static List<FloorTrace> Trace(uint seed, string starter, int upTo, RuleSet rules = null, ContentDb db = null)
        {
            RuleSet r = rules ?? GenRules();
            World w = World.CreateBlank(db ?? Db, r, seed, starter);
            r.Floors.SetupRun(w);
            var result = new List<FloorTrace>(upTo);
            for (int n = 1; n <= upTo; n++)
            {
                for (int i = w.Creatures.Count - 1; i >= 0; i--)
                {
                    if (w.Creatures[i].Side == Side.Wild) w.RemoveCreature(w.Creatures[i], RemovalReason.Released);
                }
                var before = new Dictionary<string, int>(w.Gen.GuaranteeRemaining, StringComparer.Ordinal);
                bool lampPlacedBefore = w.Gen.LampPlaced;
                GenState genBefore = w.Gen; // the generator never mutates it (it works on clones, AD-03)
                FloorState f = r.Floors.Build(w, n);
                w.SetFloor(f);
                var t = new FloorTrace
                {
                    Floor = f,
                    Violations = FloorConstraints.Check(w, f),
                    Wilds = WildsOf(w),
                    GuaranteeBefore = before,
                    GuaranteeAfter = new Dictionary<string, int>(w.Gen.GuaranteeRemaining, StringComparer.Ordinal),
                    LampFloor = w.Gen.LampFloor,
                    LampPlacedBefore = lampPlacedBefore,
                    TrapDeckAfter = w.Gen.TrapDecks[f.RegionId].Clone(),
                    World = w,
                    GenBefore = genBefore,
                    GenAfter = w.Gen,
                };
                result.Add(t);
            }
            return result;
        }

        /// <summary>Tiles as text rows (DS-20 tile letters).</summary>
        internal static string Tiles(FloorState f)
        {
            var sb = new StringBuilder();
            for (int y = 0; y < f.Grid.Height; y++)
            {
                for (int x = 0; x < f.Grid.Width; x++) sb.Append(WorldJson.TileChar(f.Grid[new Pos(x, y)]));
                sb.Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>F-011 AC-02 signature: tiles, traps (cell, kind, hidden), items (cell, kind), wilds (species, Lv, cell, AI).</summary>
        internal static string Signature(FloorState f, IEnumerable<Creature> wilds)
        {
            var sb = new StringBuilder(Tiles(f));
            for (int i = 0; i < f.Traps.Count; i++) sb.Append("trap ").Append(f.Traps[i].Cell).Append(' ').Append(f.Traps[i].TrapId).Append(' ').Append(f.Traps[i].Hidden).Append('\n');
            for (int i = 0; i < f.Piles.Count; i++)
            {
                for (int k = 0; k < f.Piles[i].Stacks.Count; k++)
                    sb.Append("item ").Append(f.Piles[i].Cell).Append(' ').Append(f.Piles[i].Stacks[k].ItemId).Append(' ').Append(f.Piles[i].Stacks[k].Count).Append('\n');
            }
            foreach (Creature c in wilds)
                sb.Append("wild ").Append(c.SpeciesId).Append(" Lv").Append(c.Level).Append(' ').Append(c.Pos).Append(' ').Append(c.Ai).Append('\n');
            return sb.ToString();
        }

        internal static List<Creature> WildsOf(World w)
        {
            var list = new List<Creature>();
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                if (w.Creatures[i].Side == Side.Wild) list.Add(w.Creatures[i]);
            }
            return list;
        }

        /// <summary>The room of a cell (diagnostics), null outside every room interior.</summary>
        internal static RoomInfo RoomAt(FloorState f, Pos p)
        {
            IReadOnlyList<RoomInfo> rooms = f.Diagnostics.Rooms;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomInfo r = rooms[i];
                if (p.X >= r.X && p.X < r.X + r.W && p.Y >= r.Y && p.Y < r.Y + r.H) return r;
            }
            return null;
        }

        internal static RoomInfo RoomAtList(IReadOnlyList<RoomInfo> rooms, Pos p)
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomInfo r = rooms[i];
                if (p.X >= r.X && p.X < r.X + r.W && p.Y >= r.Y && p.Y < r.Y + r.H) return r;
            }
            return null;
        }

        internal static bool InSecret(FloorState f, Pos p)
        {
            RoomInfo r = RoomAt(f, p);
            return r != null && r.Role == RoomRole.Secret;
        }

        internal static int CountRole(FloorState f, RoomRole role)
        {
            int n = 0;
            for (int i = 0; i < f.Diagnostics.Rooms.Count; i++)
            {
                if (f.Diagnostics.Rooms[i].Role == role) n++;
            }
            return n;
        }

        internal static int DeckDraws(FloorState f, string key) => f.Diagnostics.DeckDraws.TryGetValue(key, out int n) ? n : 0;

        /// <summary>Real content with one JSON edit (e.g. rooms.json layout.minStairsWalk) — the real files stay untouched.</summary>
        internal static ContentDb DbWith(string file, string path, string rawValue) =>
            ContentLoader.Load(new EditedSource(file, path, rawValue));

        private sealed class EditedSource : IContentSource
        {
            private readonly string _file;
            private readonly string _path;
            private readonly string _value;

            internal EditedSource(string file, string path, string value)
            {
                _file = file;
                _path = path;
                _value = value;
            }

            public string Read(string fileName)
            {
                string text = TestContent.ReadContent(fileName);
                if (text == null || !string.Equals(fileName, _file, StringComparison.Ordinal)) return text;
                return JsonEdit.Set(text, _path, _value);
            }
        }
    }

    /// <summary>One generated floor of <see cref="GenFixtures.Trace"/>.</summary>
    internal sealed class FloorTrace
    {
        internal FloorState Floor { get; set; }

        internal IReadOnlyList<string> Violations { get; set; }

        /// <summary>Id order = initial → nest → vault.</summary>
        internal List<Creature> Wilds { get; set; }

        internal Dictionary<string, int> GuaranteeBefore { get; set; }

        internal Dictionary<string, int> GuaranteeAfter { get; set; }

        internal int LampFloor { get; set; }

        internal bool LampPlacedBefore { get; set; }

        /// <summary>The world of the run (it moves on to later floors).</summary>
        internal World World { get; set; }

        /// <summary>The run's generation state at the start / end of this floor (objects the generator no longer changes).</summary>
        internal GenState GenBefore { get; set; }

        internal GenState GenAfter { get; set; }

        /// <summary>The region trap deck right after this floor (a copy).</summary>
        internal Deck TrapDeckAfter { get; set; }

        internal int CountPlaced(string itemId, PlacementSource source)
        {
            int n = 0;
            IReadOnlyList<ItemPlacement> list = Floor.Diagnostics.Placements;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Source == source && string.Equals(list[i].ItemId, itemId, StringComparison.Ordinal)) n++;
            }
            return n;
        }
    }
}
