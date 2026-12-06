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
using SpiritDepths.Tests.Rules.Combat;

namespace SpiritDepths.Tests.Rules.Status
{
    /// <summary>F-006 AC-01~12 (R-009). C-03: burn tests use non-fire species (서리토·퐁당이·흙강아지).</summary>
    public class StatusEffectTests
    {
        private static List<HpChangedEvent> HpChanges(StepResult r, int id)
        {
            var list = new List<HpChangedEvent>();
            foreach (HpChangedEvent e in BattleFixtures.Events<HpChangedEvent>(r.Events))
            {
                if (e.Id == id) list.Add(e);
            }
            return list;
        }

        private static bool Resisted(StepResult r, string statusId, ResistReason reason)
        {
            foreach (StatusResistedEvent e in BattleFixtures.Events<StatusResistedEvent>(r.Events))
            {
                if (e.StatusId == statusId && e.Reason == reason) return true;
            }
            return false;
        }

        [Test]
        public void F006_AC01_BurnTicksThreeTimesThenEnds()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("frostbun", 1, 1, 1).Status("burn", 3);
            GameSession s = b.Build();
            Creature h = s.World.Get(hero.Id);
            Assert.AreEqual(25, h.Hp);
            int[] expected = { 24, 23, 22, 22, 22 };
            for (int i = 0; i < expected.Length; i++)
            {
                s.Submit(Command.Wait());
                Assert.AreEqual(GameTime.FromTurns(i + 1), s.World.Now);
                Assert.AreEqual(expected[i], h.Hp, "HP at time " + (i + 1));
            }
            Assert.IsFalse(h.HasStatus("burn"));
        }

        [Test]
        public void F006_AC02_AFireHeroIsImmuneToBurn()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            b.ApplyAt(1, hero, "burn", 3);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            Assert.IsFalse(s.World.Get(hero.Id).HasStatus("burn"));
            Assert.IsTrue(Resisted(r, "burn", ResistReason.Immune));
            Assert.IsTrue(BattleFixtures.AnyLineContains(r, "면역"));
        }

        /// <summary>_Part (P05 rules only — no UseItem handler): Move blocked, UseMove allowed. Tested in full by P08
        /// (SPIRITDEPTHS-010): <c>InventoryTests.F006_AC03_IceboundBlocksMoveButNotUseMoveOrUseItem</c>, with "꽁꽁 중 UseItem
        /// 성공".</summary>
        [Test]
        public void F006_AC03_IceboundBlocksMoveUntilThreeButNotMoves_Part()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Status("icebound", 3);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 1).Stats(60, null, null, null);
            GameSession s = b.Build();
            s.Submit(Command.Wait());
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            BattleFixtures.AssertRejected(s, Command.Move(Dir.S), RejectReason.Icebound);
            s.Submit(Command.Wait());
            BattleFixtures.AssertRejected(s, Command.Move(Dir.S), RejectReason.Icebound);
            s.Testing.Roll(1, 100);
            StepResult used = s.Submit(Command.UseMove(1, new Pos(5, 1)));
            Assert.IsTrue(used.Accepted, "UseMove while icebound");
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Now);
            Assert.IsTrue(s.Submit(Command.Move(Dir.S)).Accepted, "time 3: icebound has ended");
            Assert.Less(s.World.Get(wild.Id).Hp, 60);
        }

        [Test]
        public void F006_AC03_AnIceHeroIsImmuneToIcebound()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("frostbun", 1, 1, 1);
            b.ApplyAt(1, hero, "icebound", 3);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            Assert.IsFalse(s.World.Get(hero.Id).HasStatus("icebound"));
            Assert.IsTrue(Resisted(r, "icebound", ResistReason.Immune));
            Assert.IsTrue(BattleFixtures.AnyLineContains(r, "면역"));
        }

        [Test]
        public void F006_AC04_SoakedLowersAgiByFourAndRemovesBurn()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 4, 4).Status("burn", 9);
            b.ApplyAt(0, hero, "soaked", 4);
            GameSession s = b.Build();
            World w = s.World;
            Assert.AreEqual(2, StatCalculator.Get(w, w.Get(hero.Id), StatKind.Agi));
            s.Testing.WaitUntil(4);
            Assert.IsFalse(w.Get(hero.Id).HasStatus("soaked"));
            Assert.AreEqual(6, StatCalculator.Get(w, w.Get(hero.Id), StatKind.Agi));

            s.Testing.ApplyAt(4, pup.Id, "soaked", 4); // now: applied at once
            Assert.IsFalse(w.Get(pup.Id).HasStatus("burn"));
            Assert.IsTrue(w.Get(pup.Id).HasStatus("soaked"));
            StepResult r = s.Submit(Command.Wait());
            StatusRemovedEvent removed = null;
            foreach (StatusRemovedEvent e in BattleFixtures.Events<StatusRemovedEvent>(r.Events))
            {
                if (e.Id == pup.Id && e.StatusId == "burn") removed = e;
            }
            Assert.IsNotNull(removed);
            Assert.AreEqual(RemoveReason.Soaked, removed.Reason);
        }

        [Test]
        public void F006_AC05_DazeImmunityRunsFromTheLastDazedActionForFiveTurns()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            b.ApplyAt(0, hero, "dazed", 2);
            b.ApplyAt(5.75, hero, "dazed", 1);
            b.ApplyAt(6, hero, "dazed", 1);
            GameSession s = b.Build();
            Creature h = s.World.Get(hero.Id);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now, "actions at 0 and 1 were waits");
            Assert.AreEqual(GameTime.FromTurns(1), h.DazeImmuneFrom, "S = 1");
            s.Testing.WaitUntil(5);
            StepResult r = s.Submit(Command.Wait()); // 5 → 6: the 5.75 hook, then the 6.0 hook and a forced wait at 6
            StatusResistedEvent resisted = BattleFixtures.Events<StatusResistedEvent>(r.Events)[0];
            Assert.AreEqual(ResistReason.DazeImmune, resisted.Reason);
            Assert.AreEqual(GameTime.FromDouble(5.75), resisted.Time);
            Assert.IsTrue(BattleFixtures.AnyLineContains(r, "면역"));
            StatusAppliedEvent applied = BattleFixtures.Events<StatusAppliedEvent>(r.Events)[0];
            Assert.AreEqual("dazed", applied.StatusId);
            Assert.AreEqual(GameTime.FromTurns(6), applied.Time);
            Assert.AreEqual(GameTime.FromTurns(7), s.World.Now, "the action at 6 was a forced wait");
        }

        [Test]
        public void F006_AC06_DamageWakesAnAsleepWild()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Status("asleep", 4);
            b.Roll(100); // always hit: V
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.IsFalse(s.World.Get(wild.Id).HasStatus("asleep"));
            StatusRemovedEvent removed = BattleFixtures.Events<StatusRemovedEvent>(r.Events)[0];
            Assert.AreEqual(RemoveReason.Damage, removed.Reason);
            Assert.AreEqual(GameTime.Zero, removed.Time, "at once, before the wild's turn");
        }

        [Test]
        public void F006_AC06_WithoutDamageAsleepEndsAfterFourActions()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5).Ai(WildAiState.Hunting).Status("asleep", 4);
            GameSession s = b.Build();
            s.Testing.WaitUntil(3); // wild actions at 0, 1, 2 were waits
            Creature c = s.World.Get(wild.Id);
            Assert.AreEqual(1, c.FindStatus("asleep").ActionsLeft);
            StepResult r = s.Submit(Command.Wait()); // the wild's 4th action at 3
            Assert.IsFalse(c.HasStatus("asleep"));
            StatusRemovedEvent removed = BattleFixtures.Events<StatusRemovedEvent>(r.Events)[0];
            Assert.AreEqual(RemoveReason.Expired, removed.Reason);
            Assert.AreEqual(GameTime.FromTurns(3), removed.Time);
            Assert.AreEqual(GameTime.FromTurns(4), c.NextTime);
        }

        [Test]
        public void F006_AC07_ReapplyRestartsOnlyWhenLonger()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("frostbun", 1, 1, 1).Status("burn", 3);
            GameSession s = b.Build();
            s.Testing.WaitUntil(2); // remaining 1
            s.Testing.ApplyAt(2, hero.Id, "burn", 3);
            StatusInstance burn = s.World.Get(hero.Id).FindStatus("burn");
            Assert.AreEqual(GameTime.FromTurns(2), burn.AppliedAt, "restarted");
            Assert.AreEqual(GameTime.FromTurns(3), burn.EndsAt - s.World.Now, "남은 3");

            ScenarioBuilder b2 = BattleFixtures.Builder();
            b2.Room(5, 5);
            PutSpec hero2 = b2.Hero("frostbun", 1, 1, 1).Status("burn", 5);
            b2.ApplyAt(0, hero2, "burn", 3);
            GameSession s2 = b2.Build();
            StatusInstance burn2 = s2.World.Get(hero2.Id).FindStatus("burn");
            Assert.AreEqual(GameTime.Zero, burn2.AppliedAt, "tick times unchanged");
            Assert.AreEqual(5, burn2.Duration, "남은 5");
            Assert.IsTrue(Resisted(s2.LastResult, "burn", ResistReason.Weaker));
            Assert.IsFalse(BattleFixtures.AnyLineContains(s2.LastResult, "면역"), "a weaker re-application has no log line");
        }

        [Test]
        public void F006_AC07_AReapplicationAtAFractionalTimeMovesTheTickPhase()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("frostbun", 1, 1, 1).Status("burn", 3);
            b.ApplyAt(1.5, hero, "burn", 3);
            GameSession s = b.Build();
            s.Submit(Command.Wait());
            Creature h = s.World.Get(hero.Id);
            Assert.AreEqual(24, h.Hp, "time 1");
            StepResult r = s.Testing.WaitUntil(7);
            List<HpChangedEvent> ticks = HpChanges(r, hero.Id);
            Assert.AreEqual(3, ticks.Count);
            Assert.AreEqual(GameTime.FromDouble(2.5), ticks[0].Time);
            Assert.AreEqual(GameTime.FromDouble(3.5), ticks[1].Time);
            Assert.AreEqual(GameTime.FromDouble(4.5), ticks[2].Time);
            Assert.AreEqual(23, ticks[0].HpAfter);
            Assert.AreEqual(22, ticks[1].HpAfter);
            Assert.AreEqual(21, ticks[2].HpAfter);
            Assert.AreEqual(21, h.Hp);
            Assert.IsFalse(h.HasStatus("burn"));
        }

        [Test]
        public void F006_AC08_BossesIgnoreSleepDazeFearAndHalveIceboundAndSlowed()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec boss = b.Put("moundmother", 8, Side.Wild, 4, 4);   // earth: not element-immune to the first four
            PutSpec crab = b.Put("bellcrab", 15, Side.Wild, 5, 5);     // electric: slowed (earth is immune to slowed)
            GameSession s = b.Build();
            foreach (string id in new[] { "asleep", "dazed", "scared" }) s.Testing.ApplyAt(0, boss.Id, id, 3);
            s.Testing.ApplyAt(0, boss.Id, "icebound", 3);
            s.Testing.ApplyAt(0, crab.Id, "slowed", 4);
            Creature c = s.World.Get(boss.Id);
            Assert.IsFalse(c.HasStatus("asleep"));
            Assert.IsFalse(c.HasStatus("dazed"));
            Assert.IsFalse(c.HasStatus("scared"));
            Assert.AreEqual(1, c.FindStatus("icebound").Duration);
            Assert.AreEqual(2, s.World.Get(crab.Id).FindStatus("slowed").Duration);
            StepResult r = s.Submit(Command.Wait());
            Assert.IsTrue(Resisted(r, "asleep", ResistReason.Immune));
            Assert.IsTrue(Resisted(r, "dazed", ResistReason.Immune));
            Assert.IsTrue(Resisted(r, "scared", ResistReason.Immune));
        }

        [Test]
        public void F006_AC09_RegrowthHealsTwoPerTickForSixTicksUpToMax()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Stats(40, null, null, null).Hp(20).Status("regrowth", 6);
            GameSession s = b.Build();
            StepResult r = s.Testing.WaitUntil(8);
            List<HpChangedEvent> heals = HpChanges(r, hero.Id);
            Assert.AreEqual(6, heals.Count);
            foreach (HpChangedEvent e in heals)
            {
                Assert.AreEqual(2, e.Delta);
                Assert.AreEqual(HpCause.Regrowth, e.Cause);
            }
            Assert.AreEqual(32, s.World.Get(hero.Id).Hp);

            ScenarioBuilder b2 = BattleFixtures.Builder();
            b2.Room(5, 5);
            PutSpec full = b2.Hero("sparknut", 1, 1, 1).Stats(40, null, null, null).Hp(39).Status("regrowth", 6);
            GameSession s2 = b2.Build();
            StepResult r2 = s2.Testing.WaitUntil(8);
            Assert.AreEqual(40, s2.World.Get(full.Id).Hp, "stops at max HP");
            Assert.AreEqual(1, HpChanges(r2, full.Id).Count);
            Assert.AreEqual(1, HpChanges(r2, full.Id)[0].Delta);
        }

        [Test]
        public void F006_AC10_BurnContinuesOnTheNextFloor()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Stairs(2, 1);
            PutSpec hero = b.Hero("puddlit", 1, 1, 1).Status("burn", 3);
            GameSession s = b.Build();
            s.Submit(Command.Move(Dir.E)); // time 1: tick (23 → 22), 2 left
            Creature h = s.World.Get(hero.Id);
            Assert.AreEqual(22, h.Hp);
            Assert.IsTrue(s.Submit(Command.Descend()).Accepted);
            Assert.AreEqual(2, s.World.Floor.Number);
            s.Submit(Command.Wait());
            Assert.AreEqual(21, h.Hp);
            s.Submit(Command.Wait());
            Assert.AreEqual(20, h.Hp);
            s.Submit(Command.Wait());
            Assert.AreEqual(20, h.Hp);
            Assert.IsFalse(h.HasStatus("burn"));
        }

        [Test]
        public void F006_AC11_BossBurnTicksUseTwoPercent()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(7, 7);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec mother = b.Put("moundmother", 8, Side.Wild, 5, 5);
            PutSpec crab = b.Put("bellcrab", 15, Side.Wild, 7, 7);
            GameSession s = b.Build();
            s.Testing.ApplyAt(0, mother.Id, "burn", 3);
            s.Testing.ApplyAt(0, crab.Id, "burn", 3);
            StepResult r = s.Testing.WaitUntil(4);
            List<HpChangedEvent> m = HpChanges(r, mother.Id);
            List<HpChangedEvent> c = HpChanges(r, crab.Id);
            Assert.AreEqual(3, m.Count);
            Assert.AreEqual(3, c.Count);
            foreach (HpChangedEvent e in m) Assert.AreEqual(-3, e.Delta);
            foreach (HpChangedEvent e in c) Assert.AreEqual(-7, e.Delta);
            Assert.AreEqual(180 - 9, s.World.Get(mother.Id).Hp);
            Assert.AreEqual(360 - 21, s.World.Get(crab.Id).Hp);
        }

        [Test]
        public void F006_AC12_TheHeroFallsFirstAndTheAllysTickIsNotProcessed()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("puddlit", 1, 1, 1).Hp(1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 1).Hp(1).Next(50);
            b.ApplyAt(9, hero, "burn", 3);
            b.ApplyAt(9, ally, "burn", 3);
            GameSession s = b.Build();
            StepResult r = s.Testing.WaitUntil(11);
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual(GameTime.FromTurns(10), s.World.Now);
            Assert.AreEqual(1, s.World.Get(ally.Id).Hp, "the ally's tick at 10 was not processed");
            CollectionAssert.AreEqual(new[] { "clodpup" }, s.World.Run.FinalAllySpeciesIds);
            Assert.AreEqual("그을음", s.World.Run.DeathCause);
            Assert.AreEqual(1, BattleFixtures.Events<RunEndedEvent>(r.Events).Count);
            Assert.AreEqual(SessionState.RunEnded, s.State);
        }

        // ---- IC-10b surface beyond the ACs ----

        [Test]
        public void IC10b_RemoveAllBadKeepsGoodStatusesAndRemovingDazeStartsImmunity()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("frostbun", 1, 1, 1).Next(5).Status("burn", 9).Status("empowered", 9).Status("dazed", 3).Status("slowed", 9);
            GameSession s = b.BuildWithoutStart();
            World w = s.World;
            Creature h = w.Get(hero.Id);
            w.Rules.Status.RemoveAllBad(w, h, RemoveReason.Item);
            Assert.AreEqual(1, h.Statuses.Count);
            Assert.AreEqual("empowered", h.Statuses[0].StatusId);
            Assert.AreEqual(GameTime.Zero, h.DazeImmuneFrom);
            Assert.IsTrue(w.Rules.Status.IsImmune(w, h, "dazed"), "inside [0, 5)");
            Assert.IsTrue(w.Rules.Status.IsImmune(w, h, "icebound"), "ice element");
            Assert.IsFalse(w.Rules.Status.IsImmune(w, h, "burn"));
            w.Rules.Status.RemoveAll(w, h, RemoveReason.Revive);
            Assert.AreEqual(0, h.Statuses.Count);
        }
    }
}
