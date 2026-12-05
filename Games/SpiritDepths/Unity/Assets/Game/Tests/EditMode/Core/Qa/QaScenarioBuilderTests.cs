using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA pass SPIRITDEPTHS-006: IC-13 notation fidelity edge cases (FEATURE_SPECS 공통 표기) — R-017 last-seen tie,
    /// Put default times, pile order, respawn toggles, roll queue order, hook argument checks, early ApplyAt.
    /// </summary>
    public class QaScenarioBuilderTests
    {
        private static ContentDb Db => TestContent.Db;

        private static ScenarioBuilder B() => QaFixtures.SessionOnly();

        [Test]
        public void R017_HuntingWithoutACell_EqualDistanceGoesToTheHeroByPartyOrder()
        {
            var b = B();
            b.Room(7, 3);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 1);  // #1 — lower Id, same distance
            PutSpec hero = b.Hero("sparknut", 1, 3, 3);           // #2
            PutSpec hunter = b.Put("frostcap", 1, Side.Wild, 5, 2).Ai(WildAiState.Hunting);
            PutSpec nearAlly = b.Put("frostcap", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting); // ally at 1, hero at 2
            World w = b.Build().World;

            Assert.AreEqual(new Pos(3, 3), w.Get(hunter.Id).LastSeen, "R-017 ①: closest visible member, ties → party order (hero first)");
            Assert.AreEqual(new Pos(3, 1), w.Get(nearAlly.Id).LastSeen, "closest wins over party order");
            Assert.AreEqual(1, ally.Id);
            Assert.AreEqual(2, hero.Id);
        }

        [Test]
        public void IC13_PutsDefaultToTheStartTimeAndTheHeroStillActsFirst()
        {
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r =>
            {
                r.Brains["wild"] = new QaBrain("wild", log);
                r.Brains["ally"] = new QaBrain("ally", log);
            }).Time(7);
            b.Room(5, 5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5);
            PutSpec ally = b.Put("frostcap", 1, Side.Ally, 3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            Assert.AreEqual(GameTime.FromTurns(7), s.World.Get(wild.Id).NextTime);
            Assert.AreEqual(GameTime.FromTurns(7), s.World.Get(ally.Id).NextTime);
            CollectionAssert.IsEmpty(log);
            s.Submit(Command.Wait());
            CollectionAssert.AreEqual(new[] { "ally#2@7", "wild#1@7" }, log);
        }

        [Test]
        public void IC13_ItemsOnOneCellStackInCallOrder()
        {
            var b = B();
            b.Room(5, 5).Item(3, 3, "dew_heal", 2).Item(3, 3, "glow_fruit");
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;

            ItemPile pile = w.Floor.PileAt(new Pos(3, 3));
            Assert.AreEqual(2, pile.Stacks.Count);
            Assert.AreEqual("dew_heal", pile.Stacks[0].ItemId);
            Assert.AreEqual(2, pile.Stacks[0].Count);
            Assert.AreEqual("glow_fruit", pile.Top.ItemId, "the later Item is on top");
        }

        [Test]
        public void IC13_RespawnOffAfterOnOrSpawningTurnsRespawnOff()
        {
            var a = B().Respawn(true).Respawn(false);
            a.Room(5, 5);
            a.Hero("sparknut", 1, 1, 1);
            Assert.IsFalse(a.Build().World.Floor.RespawnEnabled);

            var c = B().Spawning(4, 12.5).Respawn(false);
            c.Room(5, 5);
            c.Hero("sparknut", 1, 1, 1);
            Assert.IsFalse(c.Build().World.Floor.RespawnEnabled);

            var d = B().Spawning(4, 12.5).Respawn(false).Respawn(true).Time(3);
            d.Room(5, 5);
            d.Hero("sparknut", 1, 1, 1);
            d.Put("clodpup", 1, Side.Wild, 5, 5);
            FloorState f = d.Build().World.Floor;
            Assert.IsTrue(f.RespawnEnabled);
            Assert.AreEqual(1, f.InitialWildCount, "Respawn(false) dropped the Spawning numbers");
            Assert.AreEqual(GameTime.FromTurns(3), f.ArrivalTime);
        }

        [Test]
        public void IC13_BuilderRollsComeBeforeRollsAddedDuringPlay()
        {
            var b = B().Roll(5).Roll(6);
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Testing.Roll(7, 8);
            World w = s.World;

            Assert.AreEqual(4, w.Progress.ForcedRemaining);
            Assert.AreEqual(5, w.Progress.D100());
            Assert.AreEqual(6, w.Progress.D100());
            Assert.AreEqual(7, w.Progress.D100());
            Assert.AreEqual(8, w.Progress.D100());
            Assert.AreEqual(0, w.Progress.ForcedRemaining);
        }

        [Test]
        public void IC13_ABagThatNoLongerFitsIsABuildError()
        {
            var b = B().FillBag().Bag("glow_fruit", 1);
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            Assert.Throws<InvalidOperationException>(() => b.Build());
        }

        [Test]
        public void IC13_ExpHookArgumentChecks()
        {
            var b = QaFixtures.SessionOnly(r => r.Growth = new QaGrowth(new List<string>()));
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5);
            GameSession s = b.Build();
            string fp = s.Fingerprint();

            Assert.Throws<ArgumentException>(() => s.Testing.GiveExp(wild.Id, 10), "Exp(파티원, n) is for party members");
            Assert.Throws<ArgumentException>(() => s.Testing.GiveExp(99, 10), "unknown creature");
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Testing.GiveExp(1, -1));
            Assert.AreEqual(fp, s.Fingerprint());
        }

        [Test]
        public void IC13_SpawnedAllyJoinsThePartyAtTheEndAndActsAtNowPlusOne()
        {
            var b = B();
            b.Room(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Ally, 2, 2).Next(10); // #2
            GameSession s = b.Build();
            s.Submit(Command.Wait());
            World w = s.World;
            Assert.IsFalse(w.IsRemembered(new Pos(15, 2)), "d² 196 from the hero, 169 from the ally");

            PutSpec spawned = s.Testing.Spawn("frostcap", 1, Side.Ally, 15, 2);

            CollectionAssert.AreEqual(new[] { 2, spawned.Id }, w.Party.AllyIds);
            Assert.AreEqual(GameTime.FromTurns(2), w.Get(spawned.Id).NextTime);
            Assert.IsTrue(w.IsRemembered(new Pos(15, 2)), "a spawned party member updates the party's memory");
        }

        [Test]
        public void IC13_WaitUntilAPastTimeDoesNothing()
        {
            var b = B();
            b.Room(3, 3).Time(4);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            StepResult last = s.LastResult;
            string fp = s.Fingerprint();

            Assert.AreSame(last, s.Testing.WaitUntil(4));
            Assert.AreSame(last, s.Testing.WaitUntil(1));
            Assert.AreEqual(fp, s.Fingerprint());
        }

        [Test]
        public void C06_ApplyAtBeforeTheStartTimeAppliesAtTheStart()
        {
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r => r.Status = new QaStatusRules(log)).Time(5);
            b.Room(3, 3);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            b.ApplyAt(3, hero, "burn", 2);
            b.ApplyAt(5, hero, "slowed", 1);
            GameSession s = b.BuildWithoutStart();
            CollectionAssert.IsEmpty(log, "nothing before Start");

            s.Start();

            CollectionAssert.AreEqual(new[] { "apply:burn#1@5", "apply:slowed#1@5" }, log);
        }

        [Test]
        public void IC13_DescriptionErrors()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => B().Room(0, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => B().Floor(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => B().Time(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => B().Light(-1));
            Assert.Throws<ArgumentException>(() => B().Starter("clodpup"), "not a starter");
            var b = B();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            Assert.Throws<InvalidOperationException>(() => b.Modify(42));
            Assert.Throws<InvalidOperationException>(() => b.FindFirst("bellcrab"));
            GameSession s = b.Build();
            Assert.Throws<InvalidOperationException>(() => s.Testing.Remove(1), "the hero cannot be removed");
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Testing.SetHp(1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Testing.SetHp(1, s.World.Hero.MaxHp + 1));
        }

        [Test]
        public void IC13_RemovingTheFocusedWildClearsTheFocus()
        {
            var b = B();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5);
            GameSession s = b.Build();
            s.World.Party.FocusId = wild.Id; // no public focus API before P06 (AD-21)

            s.Testing.Remove(wild.Id);

            Assert.IsNull(s.World.Get(wild.Id));
            Assert.IsNull(s.World.Party.FocusId);
        }
    }
}
