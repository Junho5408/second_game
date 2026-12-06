using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA helpers for SPIRITDEPTHS-009 (P07 generation). Written independently of the developer's Gen test helpers
    /// (GenFixtures/GenChecks): own signatures, own BFS, own copy of the CONTENT §7 table.
    /// </summary>
    internal static class QaGen
    {
        internal static ContentDb Db => TestContent.Db;

        internal static readonly int[] NormalFloors = { 1, 2, 3, 4, 6, 7, 8, 9 };

        /// <summary>CONTENT §7 (copied from the spec, not read from floors.json): floor → (normal rooms, initial wilds,
        /// level min, level max, traps, secret room %).</summary>
        internal static readonly Dictionary<int, int[]> Table = new Dictionary<int, int[]>
        {
            // SPIRITDEPTHS-043 (CONTENT §7): floor 1 wilds 2 · Lv 1–1, floor 2 Lv 1–2, floor 3 Lv 2–4, floors 6–9 wilds 7/8/8/9.
            { 1, new[] { 5, 2, 1, 1, 1, 0 } },
            { 2, new[] { 5, 5, 1, 2, 2, 35 } },
            { 3, new[] { 6, 5, 2, 4, 2, 35 } },
            { 4, new[] { 6, 6, 4, 5, 3, 35 } },
            { 6, new[] { 6, 7, 7, 8, 3, 35 } },
            { 7, new[] { 7, 8, 8, 9, 4, 35 } },
            { 8, new[] { 7, 8, 9, 10, 4, 35 } },
            { 9, new[] { 7, 9, 10, 11, 5, 35 } },
        };

        /// <summary>Session install + the P07 generator and respawn phase (+ optional extra phases), frozen.
        /// No install result is asserted (IC-08).</summary>
        internal static RuleSet Rules(params ITimePhase[] extraPhases)
        {
            RuleSet r = RuleSetFactory.CreateSessionOnly();
            r.Floors = new DungeonGenerator();
            r.TimePhases.Add(new RespawnPhase());
            foreach (ITimePhase p in extraPhases) r.TimePhases.Add(p);
            r.Freeze();
            return r;
        }

        internal static string StarterOf(uint seed) => Db.Starters[(int)(seed % (uint)Db.Starters.Count)].Id;

        internal static List<Creature> Wilds(World w)
        {
            var list = new List<Creature>();
            foreach (Creature c in w.Creatures)
            {
                if (c.Side == Side.Wild) list.Add(c);
            }
            return list;
        }

        /// <summary>Everything R-001 fixes for a floor: tiles, arrival, stairs, traps, piles, wilds (species, level, cell, AI,
        /// summon/boss flags), spawn deck, respawn flags, rooms, placements, attempts. Not ids or times.</summary>
        internal static string FloorSignature(FloorState f, IEnumerable<Creature> wilds)
        {
            var sb = new StringBuilder();
            sb.Append("floor ").Append(f.Number).Append(' ').Append(f.RegionId).Append(' ').Append(f.Kind).Append('\n');
            for (int y = 0; y < f.Grid.Height; y++)
            {
                for (int x = 0; x < f.Grid.Width; x++) sb.Append((char)('A' + (int)f.Grid[new Pos(x, y)]));
                sb.Append('\n');
            }
            sb.Append("arrival ").Append(f.Arrival).Append(" down ").Append(f.StairsDown).Append(" bossStairs ").Append(f.BossStairsCell).Append('\n');
            foreach (TrapState t in f.Traps) sb.Append("trap ").Append(t.Cell).Append(' ').Append(t.TrapId).Append(' ').Append(t.Hidden).Append('\n');
            foreach (ItemPile p in f.Piles)
            {
                sb.Append("pile ").Append(p.Cell);
                foreach (ItemStack s in p.Stacks) sb.Append(' ').Append(s.ItemId).Append('x').Append(s.Count);
                sb.Append('\n');
            }
            foreach (Creature c in wilds)
                sb.Append("wild ").Append(c.SpeciesId).Append(" Lv").Append(c.Level).Append(' ').Append(c.Pos).Append(' ').Append(c.Ai)
                  .Append(c.IsSummon ? " summon" : "").Append(c.IsBoss ? " boss" : "").Append('\n');
            sb.Append("spawnDeck ").Append(DeckSig(f.SpawnDeck)).Append(" initial ").Append(f.InitialWildCount)
              .Append(" respawn ").Append(f.RespawnEnabled).Append('\n');
            foreach (RoomInfo r in f.Diagnostics.Rooms)
                sb.Append("room ").Append(r.Role).Append(' ').Append(r.RoomTypeId).Append(' ').Append(r.X).Append(',').Append(r.Y).Append(' ').Append(r.W).Append('x').Append(r.H).Append('\n');
            foreach (ItemPlacement ip in f.Diagnostics.Placements) sb.Append("placed ").Append(ip.Cell).Append(' ').Append(ip.ItemId).Append(' ').Append(ip.Source).Append('\n');
            sb.Append("attempts ").Append(f.Diagnostics.Attempts).Append('\n');
            return sb.ToString();
        }

        internal static string DeckSig(Deck d)
        {
            if (d == null) return "-";
            var sb = new StringBuilder();
            foreach (DeckCard c in d.Cards) sb.Append(c.Id).Append(':').Append(c.Remaining).Append('/').Append(c.Weight).Append(',');
            sb.Append(" drawn ").Append(d.DrawCount).Append(" refills ").Append(d.RefillCount);
            return sb.ToString();
        }

        /// <summary>The whole run generation state (R-001 "생성 상태").</summary>
        internal static string GenSig(GenState g)
        {
            var sb = new StringBuilder();
            foreach (string k in g.RoomDecks.Keys.OrderBy(k => k, StringComparer.Ordinal)) sb.Append("room ").Append(k).Append(' ').Append(DeckSig(g.RoomDecks[k])).Append('\n');
            foreach (string k in g.TrapDecks.Keys.OrderBy(k => k, StringComparer.Ordinal)) sb.Append("trap ").Append(k).Append(' ').Append(DeckSig(g.TrapDecks[k])).Append('\n');
            sb.Append("special ").Append(DeckSig(g.SpecialRoomDeck)).Append('\n');
            sb.Append("category ").Append(DeckSig(g.GenDecks.Category)).Append('\n');
            foreach (ItemCategory k in g.GenDecks.Kinds.Keys.OrderBy(k => (int)k)) sb.Append("kind ").Append(k).Append(' ').Append(DeckSig(g.GenDecks.Kinds[k])).Append('\n');
            foreach (string k in g.GuaranteeRemaining.Keys.OrderBy(k => k, StringComparer.Ordinal)) sb.Append("guarantee ").Append(k).Append('=').Append(g.GuaranteeRemaining[k]).Append('\n');
            sb.Append("lamp ").Append(g.LampFloor).Append(' ').Append(g.LampPlaced).Append('\n');
            return sb.ToString();
        }

        /// <summary>Own BFS (공통 약속 "걸음 거리"): 8 directions, diagonal cost 1, only walls and hidden secret doors block
        /// (<paramref name="secretOpen"/> = treat hidden secret doors as passable). -1 = unreachable.</summary>
        internal static int[,] Walk(TileGrid g, Pos from, bool secretOpen = false)
        {
            var d = new int[g.Width, g.Height];
            for (int x = 0; x < g.Width; x++)
                for (int y = 0; y < g.Height; y++) d[x, y] = -1;
            var q = new Queue<Pos>();
            d[from.X, from.Y] = 0;
            q.Enqueue(from);
            while (q.Count > 0)
            {
                Pos p = q.Dequeue();
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = p.X + dx, ny = p.Y + dy;
                        if (nx < 0 || ny < 0 || nx >= g.Width || ny >= g.Height || d[nx, ny] >= 0) continue;
                        Tile t = g[new Pos(nx, ny)];
                        if (t == Tile.Wall || (t == Tile.SecretDoor && !secretOpen)) continue;
                        d[nx, ny] = d[p.X, p.Y] + 1;
                        q.Enqueue(new Pos(nx, ny));
                    }
                }
            }
            return d;
        }

        internal static bool In(RoomInfo r, Pos p) => p.X >= r.X && p.X < r.X + r.W && p.Y >= r.Y && p.Y < r.Y + r.H;

        internal static RoomInfo RoomOf(FloorState f, Pos p)
        {
            foreach (RoomInfo r in f.Diagnostics.Rooms)
            {
                if (In(r, p)) return r;
            }
            return null;
        }

        internal static bool InSecret(FloorState f, Pos p)
        {
            RoomInfo r = RoomOf(f, p);
            return r != null && r.Role == RoomRole.Secret;
        }

        internal static int Chebyshev(Pos a, Pos b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

        /// <summary>Item count on the floor's piles by item id (all stacks).</summary>
        internal static int PileCount(FloorState f, string itemId, Func<Pos, bool> where = null)
        {
            int n = 0;
            foreach (ItemPile p in f.Piles)
            {
                if (where != null && !where(p.Cell)) continue;
                foreach (ItemStack s in p.Stacks)
                {
                    if (s.ItemId == itemId) n += s.Count;
                }
            }
            return n;
        }

        internal static int Placed(FloorState f, string itemId, PlacementSource src)
        {
            int n = 0;
            foreach (ItemPlacement ip in f.Diagnostics.Placements)
            {
                if (ip.Source == src && ip.ItemId == itemId) n++;
            }
            return n;
        }

        /// <summary>Floors 1..upTo of (seed, starter) in a row on a blank world (no play), with the world after each floor's
        /// build: (floor, wilds, generation state signature after the floor).</summary>
        internal static List<(FloorState Floor, List<Creature> Wilds, GenState GenAfter)> Run(uint seed, string starter, int upTo, RuleSet rules = null)
        {
            RuleSet r = rules ?? Rules();
            World w = World.CreateBlank(Db, r, seed, starter);
            r.Floors.SetupRun(w);
            var list = new List<(FloorState, List<Creature>, GenState)>();
            for (int n = 1; n <= upTo; n++)
            {
                foreach (Creature c in Wilds(w)) w.RemoveCreature(c, RemovalReason.Released);
                FloorState f = r.Floors.Build(w, n);
                w.SetFloor(f);
                list.Add((f, Wilds(w), w.Gen));
            }
            return list;
        }
    }
}
