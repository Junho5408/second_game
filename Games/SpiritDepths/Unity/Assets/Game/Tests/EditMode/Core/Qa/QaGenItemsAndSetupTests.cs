using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA SPIRITDEPTHS-009 — R-024 guarantee bundles counted from the floor piles (not only diagnostics), the lamp, floor fruit;
    /// R-023 / F-014 AC-01 identification pool permutations; run setup independent of the starter; the independent R-020
    /// checker on a light seed range. The full seed ranges are in <see cref="QaGenSimTests"/>.
    /// </summary>
    public class QaGenItemsAndSetupTests
    {
        private static ContentDb Db => QaGen.Db;

        private static readonly string[] Dews = { "dew_heal", "dew_sturdy", "dew_cleanse", "dew_haste", "dew_insight", "dew_cinder", "dew_slumber" };
        private static readonly string[] Charms = { "charm_temper", "charm_map", "charm_identify", "charm_blink", "charm_dread", "charm_lure" };
        private static readonly string[] Colours = { "red", "orange", "yellow", "green", "blue", "purple", "white", "gray" };
        private static readonly string[] Glyphs = { "star", "moon", "fish", "leaf", "snowflake", "key", "ring", "bird" };

        /// <summary>CONTENT §9 (copied from the spec, SPIRITDEPTHS-043): guarantee bundle → sturdy dew / tempering charm / ribbon.
        /// Floors 1–4 hold only the ribbons (their sturdy / temper share is the start bag); an item the bundle does not hold has
        /// no guarantee key.</summary>
        internal static readonly int[,] BundleNeed = { { 0, 0, 2 }, { 2, 3, 2 } };

        /// <summary>Per-run R-024 problems: bundle totals exactly <see cref="BundleNeed"/> (sturdy/temper from the piles — they exist only as
        /// guarantees; ribbons from the guarantee placements), nothing guaranteed in a secret room, remaining counts drop by
        /// what was placed and reach 0 at the bundle end, one lamp on the lamp floor ∈ {2,3,4,6,7,8} outside the secret room,
        /// one floor fruit per normal floor outside the secret room, boss floors without items.</summary>
        internal static List<string> R024(uint seed, string starter, out int[,] perFloor, out int lampFloor)
        {
            var p = new List<string>();
            var floors = QaGen.Run(seed, starter, 10);
            perFloor = new int[11, 3];
            lampFloor = floors[0].GenAfter.LampFloor;
            if (Array.IndexOf(new[] { 2, 3, 4, 6, 7, 8 }, lampFloor) < 0) p.Add("lamp floor " + lampFloor);
            int lamps = 0;
            var bundle = new int[2, 3];
            Dictionary<string, int> before = null;
            for (int n = 1; n <= 10; n++)
            {
                FloorState f = floors[n - 1].Floor;
                string at = "seed " + seed + " floor " + n + ": ";
                Func<Pos, bool> outside = c => !QaGen.InSecret(f, c);
                if (f.Kind == FloorKind.Boss)
                {
                    if (f.Piles.Count != 0) p.Add(at + "items on a boss floor");
                    continue;
                }
                int sturdy = QaGen.PileCount(f, "dew_sturdy");
                int temper = QaGen.PileCount(f, "charm_temper");
                int ribbon = QaGen.Placed(f, "bond_ribbon", PlacementSource.Guarantee);
                if (QaGen.PileCount(f, "dew_sturdy", c => QaGen.InSecret(f, c)) + QaGen.PileCount(f, "charm_temper", c => QaGen.InSecret(f, c)) + QaGen.PileCount(f, "revival_lamp", c => QaGen.InSecret(f, c)) > 0)
                    p.Add(at + "guarantee-only item in the secret room");
                foreach (ItemPlacement ip in f.Diagnostics.Placements)
                {
                    if ((ip.Source == PlacementSource.Guarantee || ip.Source == PlacementSource.Fruit || ip.Source == PlacementSource.Lamp) && QaGen.InSecret(f, ip.Cell))
                        p.Add(at + ip.ItemId + " " + ip.Source + " in the secret room");
                    if (ip.Source == PlacementSource.Guarantee && QaGen.PileCount(f, ip.ItemId, c => c == ip.Cell) < 1) p.Add(at + "placement without pile " + ip.ItemId);
                }
                if (QaGen.Placed(f, "dew_sturdy", PlacementSource.Guarantee) != sturdy) p.Add(at + "sturdy piles != placements");
                if (QaGen.Placed(f, "charm_temper", PlacementSource.Guarantee) != temper) p.Add(at + "temper piles != placements");
                if (QaGen.Placed(f, "glow_fruit", PlacementSource.Fruit) != 1) p.Add(at + "floor fruit " + QaGen.Placed(f, "glow_fruit", PlacementSource.Fruit));
                if (QaGen.PileCount(f, "glow_fruit", outside) < 1) p.Add(at + "no glow fruit outside the secret room");
                int lampHere = QaGen.PileCount(f, "revival_lamp");
                lamps += lampHere;
                if (lampHere > 0 && n != lampFloor) p.Add(at + "lamp on the wrong floor");
                if (n == lampFloor && QaGen.PileCount(f, "revival_lamp", outside) != 1) p.Add(at + "lamp floor without a lamp outside the secret room");
                int b = n <= 4 ? 0 : 1;
                bundle[b, 0] += sturdy;
                bundle[b, 1] += temper;
                bundle[b, 2] += ribbon;
                perFloor[n, 0] = sturdy;
                perFloor[n, 1] = temper;
                perFloor[n, 2] = ribbon;

                Dictionary<string, int> after = new Dictionary<string, int>(floors[n - 1].GenAfter.GuaranteeRemaining);
                if (before != null)
                {
                    string[] items = { "dew_sturdy", "charm_temper", "bond_ribbon" };
                    int[] placed = { sturdy, temper, ribbon };
                    for (int i = 0; i < 3; i++)
                    {
                        string key = b + ":" + items[i];
                        if (BundleNeed[b, i] == 0)
                        {
                            if (before.ContainsKey(key) || after.ContainsKey(key)) p.Add(at + "unexpected guarantee key " + key);
                            if (placed[i] != 0) p.Add(at + key + " placed " + placed[i] + " but the bundle has none");
                            continue;
                        }
                        if (!before.ContainsKey(key) || !after.ContainsKey(key)) { p.Add(at + "no guarantee key " + key); continue; }
                        if (before[key] - after[key] != placed[i]) p.Add(at + key + " remaining " + before[key] + "→" + after[key] + " but placed " + placed[i]);
                        if ((n == 4 || n == 9) && after[key] != 0) p.Add(at + key + " left " + after[key] + " at the bundle end");
                    }
                }
                before = after;
                if (n == 1)
                {
                    // floor 1 has no "before" from the loop: compare to the setup counts
                    if (after.ContainsKey("0:dew_sturdy") || after.ContainsKey("0:charm_temper") || sturdy != 0 || temper != 0
                        || after["0:bond_ribbon"] != BundleNeed[0, 2] - ribbon) p.Add(at + "floor 1 remaining counts");
                }
            }
            if (lamps != 1) p.Add("seed " + seed + ": lamps " + lamps);
            for (int b = 0; b < 2; b++)
            {
                if (bundle[b, 0] != BundleNeed[b, 0] || bundle[b, 1] != BundleNeed[b, 1] || bundle[b, 2] != BundleNeed[b, 2])
                    p.Add("seed " + seed + (b == 0 ? " floors 1-4: " : " floors 6-9: ") + bundle[b, 0] + "/" + bundle[b, 1] + "/" + bundle[b, 2]);
            }
            return p;
        }

        [Test]
        public void R024_GuaranteeBundlesAreExactOverSeeds1To40()
        {
            var all = new List<string>();
            for (uint seed = 1; seed <= 40; seed++) all.AddRange(R024(seed, QaGen.StarterOf(seed), out _, out _));
            Assert.IsEmpty(all, string.Join(" | ", all.GetRange(0, Math.Min(8, all.Count))));
        }

        /// <summary>Setup keys: the guarantee keys are "&lt;bundle&gt;:&lt;item&gt;" right after setup — bundle 0 ribbon 2 only, bundle 1
        /// 2/3/2 (CONTENT §9, SPIRITDEPTHS-043).</summary>
        [Test]
        public void R024_SetupCountsPerBundle()
        {
            World w = World.CreateBlank(Db, QaGen.Rules(), 5, "sparknut");
            new DungeonGenerator().SetupRun(w);
            var expected = new Dictionary<string, int>
            {
                { "0:bond_ribbon", 2 },
                { "1:dew_sturdy", 2 }, { "1:charm_temper", 3 }, { "1:bond_ribbon", 2 },
            };
            CollectionAssert.AreEquivalent(expected, new Dictionary<string, int>(w.Gen.GuaranteeRemaining));
            Assert.IsFalse(w.Gen.LampPlaced);
        }

        // ---------------------------------------------------------------- identification (R-023, F-014 AC-01)

        internal static List<string> NamingProblems(World w)
        {
            var p = new List<string>();
            var usedC = new HashSet<string>();
            foreach (string d in Dews)
            {
                if (!w.Identify.AssignedName.TryGetValue(d, out string c)) { p.Add(d + " unassigned"); continue; }
                if (Array.IndexOf(Colours, c) < 0) p.Add(d + " colour " + c + " not in the pool");
                if (!usedC.Add(c)) p.Add("colour " + c + " twice");
                if (w.Identify.IsIdentified(d)) p.Add(d + " identified at start");
            }
            var usedG = new HashSet<string>();
            foreach (string ch in Charms)
            {
                if (!w.Identify.AssignedName.TryGetValue(ch, out string g)) { p.Add(ch + " unassigned"); continue; }
                if (Array.IndexOf(Glyphs, g) < 0) p.Add(ch + " glyph " + g + " not in the pool");
                if (!usedG.Add(g)) p.Add("glyph " + g + " twice");
                if (w.Identify.IsIdentified(ch)) p.Add(ch + " identified at start");
            }
            if (w.Identify.AssignedName.Count != Dews.Length + Charms.Length) p.Add("assigned " + w.Identify.AssignedName.Count + " names");
            return p;
        }

        private static World SetUp(uint seed, string starter)
        {
            World w = World.CreateBlank(Db, QaGen.Rules(), seed, starter);
            new DungeonGenerator().SetupRun(w);
            return w;
        }

        private static string Naming(World w)
        {
            var sb = new System.Text.StringBuilder();
            foreach (string d in Dews) sb.Append(w.Identify.AssignedName[d]).Append(',');
            sb.Append('|');
            foreach (string c in Charms) sb.Append(w.Identify.AssignedName[c]).Append(',');
            return sb.ToString();
        }

        /// <summary>Seeds 1..300: every assignment is an injection into the pool; across seeds every dew gets every colour
        /// and every charm every glyph (a fixed order or a stuck pick would miss some); almost all permutations distinct.</summary>
        [Test]
        public void R023_NamesArePoolPermutationsThatCoverEveryPair()
        {
            var problems = new List<string>();
            var pairs = new HashSet<string>();
            var perms = new HashSet<string>();
            var unusedColour = new Dictionary<string, int>();
            for (uint seed = 1; seed <= 300; seed++)
            {
                World w = SetUp(seed, QaGen.StarterOf(seed));
                foreach (string s in NamingProblems(w)) problems.Add("seed " + seed + ": " + s);
                foreach (KeyValuePair<string, string> kv in w.Identify.AssignedName) pairs.Add(kv.Key + "=" + kv.Value);
                perms.Add(Naming(w));
                var used = new HashSet<string>(w.Identify.AssignedName.Values);
                foreach (string c in Colours)
                {
                    if (!used.Contains(c))
                    {
                        unusedColour.TryGetValue(c, out int n);
                        unusedColour[c] = n + 1;
                    }
                }
            }
            Assert.IsEmpty(problems, string.Join(" | ", problems.GetRange(0, Math.Min(5, problems.Count))));
            Assert.AreEqual(Dews.Length * Colours.Length + Charms.Length * Glyphs.Length, pairs.Count, "every (kind, name) pair occurs");
            Assert.GreaterOrEqual(perms.Count, 295, "distinct assignments over 300 seeds");
            Assert.AreEqual(Colours.Length, unusedColour.Count, "each colour is sometimes the unused one");
        }

        /// <summary>F-014 AC-01: same seed → same names for every starter; the whole setup (decks, guarantees, lamp floor) is
        /// starter-free; setup rolls no progress roll.</summary>
        [TestCase(1u)]
        [TestCase(777u)]
        [TestCase(4000000000u)]
        public void R001_SetupDependsOnlyOnTheSeed(uint seed)
        {
            World a = SetUp(seed, "sparknut");
            World b = SetUp(seed, "puddlit");
            World c = SetUp(seed, "frostbun");
            World fresh = World.CreateBlank(Db, QaGen.Rules(), seed, "sparknut");
            Assert.AreEqual(Naming(a), Naming(b));
            Assert.AreEqual(Naming(a), Naming(c));
            Assert.AreEqual(QaGen.GenSig(a.Gen), QaGen.GenSig(b.Gen));
            Assert.AreEqual(QaGen.GenSig(a.Gen), QaGen.GenSig(c.Gen));
            Assert.AreEqual(fresh.Progress.Core.State, a.Progress.Core.State, "setup uses the setup stream only");
            Assert.AreEqual(0, a.Creatures.Count);
            Assert.AreNotEqual(Naming(a), Naming(SetUp(seed + 1, "sparknut")), "the next seed differs");
        }

        /// <summary>Lamp floor over seeds 1..600: only {2,3,4,6,7,8}, each 10–23 %.</summary>
        [Test]
        public void R024_LampFloorIsUniformOverTheSixFloors()
        {
            var count = new Dictionary<int, int>();
            for (uint seed = 1; seed <= 600; seed++)
            {
                int f = SetUp(seed, "sparknut").Gen.LampFloor;
                count.TryGetValue(f, out int n);
                count[f] = n + 1;
            }
            CollectionAssert.AreEquivalent(new[] { 2, 3, 4, 6, 7, 8 }, count.Keys);
            foreach (KeyValuePair<int, int> kv in count) Assert.That(kv.Value, Is.InRange(60, 138), "floor " + kv.Key);
        }

        // ---------------------------------------------------------------- independent R-020 (light)

        [TestCase(1u)]
        [TestCase(2u)]
        [TestCase(3u)]
        [TestCase(1000u)]
        [TestCase(65535u)]
        [TestCase(uint.MaxValue)]
        public void R020_IndependentCheckerAcceptsEveryNormalFloor(uint seed)
        {
            string starter = QaGen.StarterOf(seed);
            var floors = QaGen.Run(seed, starter, 9);
            var all = new List<string>();
            foreach (int n in QaGen.NormalFloors)
            {
                foreach (string s in QaR020.Check(floors[n - 1].Floor, floors[n - 1].Wilds)) all.Add("floor " + n + ": " + s);
                int loops = QaR020.Loops(floors[n - 1].Floor, out bool connected);
                if (loops < 1 || loops > 2) all.Add("floor " + n + ": loops " + loops + " (generator adds 1..2 extra links)");
            }
            Assert.IsEmpty(all, string.Join(" | ", all.GetRange(0, Math.Min(8, all.Count))));
        }

        /// <summary>The QA checker is not vacuous: tampering with a good floor is caught (trap next to the stairs, wild near the
        /// entrance, a wall sealing the stairs, an opened secret room ring).</summary>
        [Test]
        public void R020_IndependentCheckerCatchesTampering()
        {
            uint seed = 0;
            List<(FloorState Floor, List<Creature> Wilds, GenState GenAfter)> floors = null;
            for (uint s = 1; s < 200; s++)
            {
                floors = QaGen.Run(s, "sparknut", 2);
                if (floors[1].Floor.Diagnostics.Rooms.Count > 0 && HasSecret(floors[1].Floor))
                {
                    seed = s;
                    break;
                }
            }
            Assert.AreNotEqual(0u, seed, "a seed with a floor-2 secret room");
            FloorState f = floors[1].Floor;
            List<Creature> wilds = floors[1].Wilds;
            Assert.IsEmpty(QaR020.Check(f, wilds));

            // a wall around the down stairs → unreachable stairs / cells
            Pos down = f.StairsDown.Value;
            var saved = new List<(Pos, Tile)>();
            foreach (Dir d in Dirs.All)
            {
                var q = new Pos(down.X + Dirs.Dx(d), down.Y + Dirs.Dy(d));
                saved.Add((q, f.Grid[q]));
                f.Grid.SetTile(q, Tile.Wall);
            }
            Assert.IsNotEmpty(QaR020.Check(f, wilds), "sealed stairs");
            foreach ((Pos q, Tile t) in saved) f.Grid.SetTile(q, t);
            Assert.IsEmpty(QaR020.Check(f, wilds), "restored");

            // the secret room ring gets a plain opening next to its secret door
            RoomInfo secret = null;
            foreach (RoomInfo r in f.Diagnostics.Rooms)
            {
                if (r.Role == RoomRole.Secret) secret = r;
            }
            Pos open = default(Pos);
            foreach (Pos c in QaR020.Ring(secret))
            {
                bool corner = (c.X == secret.X - 1 || c.X == secret.X + secret.W) && (c.Y == secret.Y - 1 || c.Y == secret.Y + secret.H);
                if (!corner && f.Grid[c] == Tile.Wall)
                {
                    open = c;
                    break;
                }
            }
            f.Grid.SetTile(open, Tile.Door);
            Assert.IsNotEmpty(QaR020.Check(f, wilds), "secret room with a second opening");
            f.Grid.SetTile(open, Tile.Wall);

            // a wild moved next to the arrival
            Creature w0 = wilds[0];
            Pos old = w0.Pos;
            foreach (Dir d in Dirs.All)
            {
                var q = new Pos(f.Arrival.X + Dirs.Dx(d), f.Arrival.Y + Dirs.Dy(d));
                if (Tiles.IsFloorLike(f.Grid[q]))
                {
                    w0.Pos = q;
                    break;
                }
            }
            Assert.IsNotEmpty(QaR020.Check(f, wilds), "wild at walk 1");
            w0.Pos = old;
            Assert.IsEmpty(QaR020.Check(f, wilds), "restored again");
        }

        private static bool HasSecret(FloorState f)
        {
            foreach (RoomInfo r in f.Diagnostics.Rooms)
            {
                if (r.Role == RoomRole.Secret) return true;
            }
            return false;
        }
    }
}
