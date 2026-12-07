using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA SPIRITDEPTHS-009 — R-001 floor determinism across play paths (F-011 AC-02 beyond the developer's _Part test):
    /// floor N is the same however floors 1..N-1 were played (waits/times, kills, respawns, progress-stream rolls, drop deck
    /// draws, bag/light/identify changes, allies, creature id counter) and equals the no-play preview. The run generation
    /// state carried to later floors is the same too. A negative control shows the signature does see a changed GenState.
    /// </summary>
    public class QaGenDeterminismTests
    {
        private static ContentDb Db => QaGen.Db;

        /// <summary>One "play style" per floor before descending.</summary>
        private sealed class Style
        {
            internal int Waits;            // turns waited (with all wilds removed first when KillAll, so respawns happen)
            internal bool KillAll;
            internal int DropDraws;        // drop deck draws on the progress stream (as drops would)
            internal int ProgressRolls;    // extra progress rolls
            internal bool BagAndLight;     // bag items, light change, an identified kind
            internal bool Ally;            // an ally joins (creature ids and R-019 arrival change)
        }

        private static readonly Style Quiet = new Style();

        private static readonly Style Busy = new Style
        {
            Waits = 130, KillAll = true, DropDraws = 7, ProgressRolls = 13, BagAndLight = true, Ally = true,
        };

        private static readonly Style Other = new Style
        {
            Waits = 61, KillAll = false, DropDraws = 2, ProgressRolls = 40, BagAndLight = true, Ally = false,
        };

        private static GameSession Play(uint seed, string starter, int target, Style[] styles)
        {
            GameSession s = GameSession.NewRun(Db, seed, starter, QaGen.Rules());
            World w = s.World;
            int i = 0;
            while (w.Floor.Number < target)
            {
                Style st = styles[i++ % styles.Length];
                if (st.KillAll)
                {
                    foreach (Creature c in QaGen.Wilds(w)) s.Testing.Remove(c.Id);
                }
                else
                {
                    List<Creature> wilds = QaGen.Wilds(w);
                    if (wilds.Count > 0) s.Testing.Remove(wilds[wilds.Count - 1].Id); // one kill
                }
                if (st.Waits > 0) s.Testing.WaitUntil(w.Now.AsDouble + st.Waits);
                for (int k = 0; k < st.DropDraws; k++)
                {
                    string cat = w.DropDecks.Category.Draw(w.Progress);
                    foreach (KeyValuePair<ItemCategory, Deck> kv in w.DropDecks.Kinds)
                    {
                        if (string.Equals(kv.Key.ToString(), cat, System.StringComparison.OrdinalIgnoreCase)) kv.Value.Draw(w.Progress);
                    }
                }
                for (int k = 0; k < st.ProgressRolls; k++) w.Progress.D100();
                if (st.BagAndLight)
                {
                    w.Bag.Add("dew_heal", 3, 20);
                    w.Bag.Add("charm_map", 1, 20);
                    w.Identify.Identify("dew_heal");
                    w.SetLight(w.Light - 37);
                }
                if (st.Ally && w.Floor.Kind == FloorKind.Normal)
                {
                    Pos free = FreeNeighbour(w, w.Hero.Pos);
                    s.Testing.Spawn("clodpup", 2, Side.Ally, free.X, free.Y);
                }
                if (w.Floor.Kind == FloorKind.Normal)
                {
                    w.Hero.Pos = w.Floor.StairsDown.Value; // internal setter (AD-21): walking there is not the point
                    StepResult r = s.Submit(Command.Descend());
                    Assert.IsTrue(r.Accepted, "descend from floor " + w.Floor.Number);
                }
                else
                {
                    FloorTransition.Descend(w); // boss floor: the boss rules (P10) are not part of this test
                }
            }
            return s;
        }

        private static Pos FreeNeighbour(World w, Pos p)
        {
            foreach (Dir d in Dirs.All)
            {
                var q = new Pos(p.X + Dirs.Dx(d), p.Y + Dirs.Dy(d));
                if (w.Floor.Grid.InBounds(q) && SpiritDepths.Core.Util.Tiles.Passable(w.Floor.Grid[q]) && w.CreatureAt(q) == null && w.Floor.TrapAt(q) == null) return q;
            }
            Assert.Fail("no free cell next to " + p);
            return p;
        }

        [TestCase(7u, "puddlit", 3)]
        [TestCase(2024u, "sparknut", 4)]
        [TestCase(99u, "frostbun", 7)]
        [TestCase(31337u, "puddlit", 9)]
        public void R001_FloorNIsTheSameWhateverHappenedOnEarlierFloors(uint seed, string starter, int target)
        {
            var preview = QaGen.Run(seed, starter, target);
            string expected = QaGen.FloorSignature(preview[target - 1].Floor, preview[target - 1].Wilds);
            string expectedGen = QaGen.GenSig(preview[target - 1].GenAfter);

            GameSession quiet = Play(seed, starter, target, new[] { Quiet });
            GameSession busy = Play(seed, starter, target, new[] { Busy, Other });
            GameSession other = Play(seed, starter, target, new[] { Other, Other, Quiet });

            Assert.AreNotEqual(quiet.World.Now, busy.World.Now, "the paths took different times");
            Assert.AreNotEqual(quiet.World.Progress.Core.State, busy.World.Progress.Core.State, "the paths rolled differently");
            Assert.AreNotEqual(busy.World.Now, other.World.Now, "the busy and other paths took different times");
            foreach (GameSession s in new[] { quiet, busy, other })
            {
                World w = s.World;
                Assert.AreEqual(target, w.Floor.Number);
                Assert.AreEqual(expected, QaGen.FloorSignature(w.Floor, QaGen.Wilds(w)));
                Assert.AreEqual(expectedGen, QaGen.GenSig(w.Gen), "the run generation state after floor " + target);
                Assert.AreEqual(w.Now, w.Floor.ArrivalTime);
                foreach (Creature c in QaGen.Wilds(w)) Assert.AreEqual(w.Now + GameTime.FromTurns(1), c.NextTime, "R-002 first action");
            }
            Assert.IsTrue(busy.World.Allies.Count > 0, "the busy path really had allies");
        }

        /// <summary>Respawns on floor 1 draw the floor-1 spawn deck and progress rolls; floor 2 still gets a fresh deck and the
        /// same layout as the preview.</summary>
        [Test]
        public void R021_RespawnsOnFloorOneDoNotLeakIntoFloorTwo()
        {
            GameSession s = GameSession.NewRun(Db, 5, "sparknut", QaGen.Rules());
            World w = s.World;
            // Floor 1 has only 2 initial wilds since SPIRITDEPTHS-043 (respawns stop once 2 are alive, R-021), so the respawned
            // wilds are removed again after each check to keep the floor-1 deck and progress rolls going (4 respawns as before).
            foreach (Creature c in QaGen.Wilds(w)) s.Testing.Remove(c.Id);
            for (int t = 61; t < 250; t += 60)
            {
                s.Testing.WaitUntil(t);
                foreach (Creature c in QaGen.Wilds(w)) s.Testing.Remove(c.Id);
            }
            s.Testing.WaitUntil(250);
            Assert.IsTrue(w.Floor.RespawnsDone >= 4, "respawns happened on floor 1: " + w.Floor.RespawnsDone);
            w.Hero.Pos = w.Floor.StairsDown.Value;
            Assert.IsTrue(s.Submit(Command.Descend()).Accepted);

            var preview = QaGen.Run(5, "sparknut", 2);
            Assert.AreEqual(QaGen.FloorSignature(preview[1].Floor, preview[1].Wilds), QaGen.FloorSignature(w.Floor, QaGen.Wilds(w)));
            Assert.AreEqual(QaGen.Wilds(w).Count, w.Floor.SpawnDeck.DrawCount, "floor 2 deck: only its own generation draws");
            Assert.AreEqual(0, w.Floor.SpawnDeck.RefillCount);
        }

        /// <summary>Build floor N on two worlds that agree only in (seed, starter, GenState): everything else that a save
        /// would hold differs. Same floor. Then a negative control: one extra trap-deck draw in GenState changes floor N.</summary>
        [TestCase(3)]
        [TestCase(6)]
        [TestCase(8)]
        public void R001_FloorDependsOnlyOnSeedStarterAndGenerationState(int n)
        {
            RuleSet rules = QaGen.Rules();
            World a = World.CreateBlank(Db, rules, 4242, "frostbun");
            World b = World.CreateBlank(Db, rules, 4242, "frostbun");
            rules.Floors.SetupRun(a);
            rules.Floors.SetupRun(b);
            for (int k = 1; k < n; k++)
            {
                a.SetFloor(rules.Floors.Build(a, k));
                b.SetFloor(rules.Floors.Build(b, k));
                foreach (Creature c in QaGen.Wilds(a)) a.RemoveCreature(c, RemovalReason.Released);
                foreach (Creature c in QaGen.Wilds(b)) b.RemoveCreature(c, RemovalReason.Released);
            }
            // b differs in everything but the generation state
            b.SetNow(GameTime.FromDouble(1234.75));
            b.SetTimeEventsDoneAt(GameTime.FromTurns(1234));
            for (int k = 0; k < 17; k++) b.Progress.Below(1000);
            b.DropDecks.Category.Draw(b.Progress);
            b.Bag.Add("dew_slumber", 2, 20);
            b.Identify.Identify("charm_map");
            b.SetLight(17);
            b.AddCreature(new CreatureInit("frostbun", 3, Side.Hero, new Pos(1, 1), GameTime.Zero));
            for (int k = 0; k < 5; k++) b.RemoveCreature(b.AddCreature(new CreatureInit("clodpup", 1, Side.Wild, new Pos(2, 2), GameTime.Zero)), RemovalReason.Fainted);

            FloorState fa = rules.Floors.Build(a, n);
            a.SetFloor(fa);
            FloorState fb = rules.Floors.Build(b, n);
            b.SetFloor(fb);

            Assert.AreEqual(QaGen.FloorSignature(fa, QaGen.Wilds(a)), QaGen.FloorSignature(fb, QaGen.Wilds(b)));
            Assert.AreEqual(QaGen.GenSig(a.Gen), QaGen.GenSig(b.Gen));
            Assert.AreEqual(GameTime.FromDouble(1234.75), fb.ArrivalTime);

            // negative control: the generation state is what carries the run
            World c2 = World.CreateBlank(Db, rules, 4242, "frostbun");
            rules.Floors.SetupRun(c2);
            for (int k = 1; k < n; k++)
            {
                c2.SetFloor(rules.Floors.Build(c2, k));
                foreach (Creature c in QaGen.Wilds(c2)) c2.RemoveCreature(c, RemovalReason.Released);
            }
            GenState changed = c2.Gen.Clone();
            string region = Db.Floor(n).RegionId;
            changed.RoomDecks[region].Draw(new RngStream(StreamKind.Gen, Seeds.Create(1, StreamKind.Gen, 1, 0)));
            c2.Gen = changed;
            FloorState fc = rules.Floors.Build(c2, n);
            c2.SetFloor(fc);
            Assert.AreNotEqual(QaGen.FloorSignature(fa, QaGen.Wilds(a)), QaGen.FloorSignature(fc, QaGen.Wilds(c2)),
                "a different room deck state must give a different floor (the signature is sensitive)");
        }

        /// <summary>R-001: same seed + same starter + same commands → same state after a long play (incl. respawns).</summary>
        [Test]
        public void R001_SameSeedSameCommandsSameFingerprintWithRespawns()
        {
            string Run()
            {
                GameSession s = GameSession.NewRun(Db, 77, "puddlit", QaGen.Rules());
                foreach (Creature c in QaGen.Wilds(s.World)) s.Testing.Remove(c.Id);
                s.Testing.WaitUntil(200);
                s.World.Hero.Pos = s.World.Floor.StairsDown.Value;
                s.Submit(Command.Descend());
                s.Testing.WaitUntil(330);
                return s.Fingerprint();
            }

            Assert.AreEqual(Run(), Run());
        }
    }
}
