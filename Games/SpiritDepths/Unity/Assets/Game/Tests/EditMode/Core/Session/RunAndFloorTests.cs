using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Session
{
    /// <summary>RuleSetFactory (IC-08), FallbackFloorBuilder (IC-09c), NewRun and Descend (R-001, R-019) with session-only rules
    /// (the real generator's results are P07's — IC-08: no install results asserted).</summary>
    public class RunAndFloorTests
    {
        [Test]
        public void IC08_CreateDefaultIsFrozenAndMarksSession()
        {
            RuleSet a = RuleSetFactory.CreateDefault();
            RuleSet b = RuleSetFactory.CreateDefault();

            Assert.IsTrue(a.Frozen);
            CollectionAssert.Contains(a.InstalledModules, "session");
            Assert.AreNotSame(a, b, "a new RuleSet per call");
        }

        [Test]
        public void IC08_CreateSessionOnlyInstallsTheSessionAndStaysOpen()
        {
            RuleSet r = RuleSetFactory.CreateSessionOnly();

            Assert.IsFalse(r.Frozen);
            CollectionAssert.AreEqual(new[] { "session" }, r.InstalledModules);
            foreach (CommandKind k in new[] { CommandKind.Move, CommandKind.Wait, CommandKind.Rest, CommandKind.Descend, CommandKind.Travel })
                Assert.IsTrue(r.CommandHandlers.ContainsKey(k), k.ToString());
            Assert.IsTrue(r.Floors is FallbackFloorBuilder);
            Assert.AreEqual(1, r.StatSources.Count);
            Assert.IsTrue(r.StatSources[0] is TerrainStatSource);
            Assert.Throws<InvalidOperationException>(() => r.MarkInstalled("session"), "AD-23: same marker twice");
            r.Freeze();
            Assert.Throws<InvalidOperationException>(() => r.MarkInstalled("combat"), "frozen");
        }

        [Test]
        public void IC09c_FallbackFloorBuilderBuildsANineByNineRoom()
        {
            World w = GameSession.NewRun(SessionFixtures.Db, 1, "sparknut", SessionFixtures.Rules()).World;
            var builder = new FallbackFloorBuilder();

            FloorState f = builder.Build(w, 2);

            Assert.AreEqual(11, f.Grid.Width);
            Assert.AreEqual(11, f.Grid.Height);
            Assert.AreEqual(2, f.Number);
            Assert.AreEqual(new Pos(1, 1), f.Arrival);
            Assert.AreEqual(Tile.StairsUp, f.Grid[new Pos(1, 1)]);
            Assert.AreEqual(new Pos(9, 9), f.StairsDown);
            Assert.AreEqual(Tile.StairsDown, f.Grid[new Pos(9, 9)]);
            Assert.AreEqual(Tile.Floor, f.Grid[new Pos(5, 5)]);
            Assert.AreEqual(Tile.Wall, f.Grid[new Pos(0, 5)]);
            Assert.AreEqual(Tile.Wall, f.Grid[new Pos(10, 10)]);
            Assert.AreEqual(SessionFixtures.Db.Floor(2).RegionId, f.RegionId);
            CollectionAssert.IsEmpty(f.Traps);
            CollectionAssert.IsEmpty(f.Piles);
            Assert.IsFalse(f.RespawnEnabled);
            int creatures = w.Creatures.Count;
            Assert.AreEqual(1, creatures, "no wilds");
        }

        [Test]
        public void R019_FallbackHasNoStairsOnTheLastFloor()
        {
            World w = GameSession.NewRun(SessionFixtures.Db, 1, "sparknut", SessionFixtures.Rules()).World;
            int last = SessionFixtures.Db.Floors[SessionFixtures.Db.Floors.Count - 1].Floor;

            FloorState f = new FallbackFloorBuilder().Build(w, last);

            Assert.IsNull(f.StairsDown);
            Assert.AreEqual(FloorKind.Boss, f.Kind);
        }

        [Test]
        public void R001_NewRunSetsUpTheHeroBagFloorAndEvents()
        {
            ContentDb db = SessionFixtures.Db;
            GameSession s = GameSession.NewRun(db, 7, "puddlit", SessionFixtures.Rules());
            World w = s.World;

            Assert.AreEqual(1, w.Hero.Id);
            Assert.AreEqual("puddlit", w.Hero.SpeciesId);
            Assert.AreEqual(1, w.Hero.Level);
            Assert.AreEqual(w.Hero.MaxHp, w.Hero.Hp);
            Assert.AreEqual(GameTime.Zero, w.Now);
            Assert.AreEqual(1, w.Floor.Number);
            Assert.AreEqual(w.Floor.Arrival, w.Hero.Pos, "the hero arrives on the entrance");
            Assert.AreEqual(db.Balance.Get("lightStart"), w.Light);
            foreach (ItemCount ic in db.ItemDecks.StartBag) Assert.AreEqual(ic.Count, w.Bag.Count(ic.ItemId), ic.ItemId);
            Assert.AreEqual(7u, w.Run.Seed);
            Assert.AreEqual("puddlit", w.Run.StarterId);
            Assert.AreEqual(1, w.Run.MaxFloorReached);
            Assert.IsFalse(w.Run.Ended);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);

            List<EventKind> kinds = SessionFixtures.RuleKinds(s.LastResult.Events);
            Assert.AreEqual(EventKind.RunStarted, kinds[0]);
            Assert.AreEqual(EventKind.FloorEntered, kinds[kinds.Count - 1], "FloorEntered is the last rule event");
            Assert.IsTrue(w.IsRemembered(w.Hero.Pos), "arrival vision is remembered");
            Assert.Greater(w.Log.Lines.Count, 0, "start lines are logged");
        }

        [Test]
        public void R001_NewRunNeedsAStarter()
        {
            Assert.Throws<ArgumentException>(() => GameSession.NewRun(SessionFixtures.Db, 1, "clodpup", SessionFixtures.Rules()));
        }

        [Test]
        public void R001_SameSeedSameCommandsSameState()
        {
            string Play()
            {
                GameSession s = GameSession.NewRun(SessionFixtures.Db, 3, "sparknut", SessionFixtures.Rules());
                s.Submit(Command.Move(Dir.E));
                s.Submit(Command.Move(Dir.SE));
                s.Submit(Command.Wait());
                return s.Fingerprint();
            }

            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void R019_DescendOnlyOnTheStairsAndAtTimeZero()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(5, 5).Stairs(5, 5).Time(12.5);
            b.Hero("sparknut", 1, 4, 4);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 1).Next(20);
            PutSpec wild = b.Put("frostcap", 1, Side.Wild, 1, 5).Next(20);
            GameSession s = b.Build();
            s.World.Party.FocusId = wild.Id; // focus has no public construction API (P06 sets it)

            Assert.AreEqual(RejectReason.NotOnStairs, s.Submit(Command.Descend()).Reject);
            s.Submit(Command.Move(Dir.SE)); // onto the stairs, now 13.5
            StepResult r = s.Submit(Command.Descend());

            World w = s.World;
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(2, w.Floor.Number);
            Assert.AreEqual(2, w.Run.MaxFloorReached);
            Assert.AreEqual(GameTime.FromDouble(13.5), w.Now, "Descend uses no time");
            Assert.AreEqual(GameTime.FromDouble(13.5), w.Hero.NextTime);
            Assert.AreEqual(new Pos(1, 1), w.Hero.Pos);
            Assert.AreEqual(new Pos(2, 1), w.Get(ally.Id).Pos, "R-019: walk 1, d² 1, smallest y");
            Assert.IsNull(w.Get(wild.Id), "the wilds of the old floor stay behind");
            Assert.IsNull(w.Party.FocusId);
            Assert.AreEqual(1, SessionFixtures.Events<FocusChangedEvent>(r.Events).Count);
            List<EventKind> kinds = SessionFixtures.RuleKinds(r.Events);
            Assert.AreEqual(EventKind.FloorEntered, kinds[kinds.Count - 1]);
            var entered = SessionFixtures.Events<FloorEnteredEvent>(r.Events)[0];
            Assert.AreEqual(2, entered.Floor);
            Assert.AreEqual(new Pos(1, 1), entered.Arrival);
        }
    }
}
