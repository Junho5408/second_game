using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Survival
{
    /// <summary>R-010 natural regeneration (IC-10g RegenPhase 200) and rest with regeneration installed (F-016 AC-03~10).</summary>
    public class RegenAndRestTests
    {
        [Test]
        public void F016_AC03_MaxHp20RegensOneEveryTenTurns()
        {
            var b = Builder().Room(5, 5);
            // AC-03 is written for max HP 20 (floor(20 × 6 / 100) = 1); sparknut Lv1 has 24 since SPIRITDEPTHS-043.
            b.Hero("sparknut", 1, 1, 1).Stats(20, null, null, null).Hp(10);
            GameSession s = b.Build();

            s.Testing.Repeat(Command.Wait(), 9);
            Assert.AreEqual(10, s.World.Hero.Hp, "nothing before time 10");
            StepResult r = s.Submit(Command.Wait());
            Assert.AreEqual(11, s.World.Hero.Hp, "time 10");
            HpChangedEvent e = Of<HpChangedEvent>(r.Events)[0];
            Assert.AreEqual(HpCause.NaturalRegen, e.Cause);
            Assert.AreEqual(1, e.Delta);
            s.Testing.Repeat(Command.Wait(), 10);
            Assert.AreEqual(12, s.World.Hero.Hp, "time 20");
        }

        [Test]
        public void F016_AC03_MaxHp44RegensTwoEveryTenTurns()
        {
            var b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Stats(44, null, null, null).Hp(10);
            GameSession s = b.Build();

            s.Testing.Repeat(Command.Wait(), 10);
            Assert.AreEqual(12, s.World.Hero.Hp);
            s.Testing.Repeat(Command.Wait(), 10);
            Assert.AreEqual(14, s.World.Hero.Hp);
        }

        /// <summary>F-016 AC-04: allies regenerate by the same rule, wilds never.</summary>
        [Test]
        public void F016_AC04_AlliesRegenWildsDoNot()
        {
            var b = Builder().Room(15, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 2, 1).Hp(5).Next(1000);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 14, 5).Hp(3).Ai(WildAiState.Sleeping).Next(1000);
            GameSession s = b.Build();

            s.Testing.Repeat(Command.Wait(), 10);

            Assert.AreEqual(6, s.World.Get(ally.Id).Hp);
            Assert.AreEqual(3, s.World.Get(wild.Id).Hp);
        }

        [Test]
        public void RegenAtMaxHpSendsNothingAndTheHeroIsSkippedWhileTheLightIsOut()
        {
            var b = Builder().Room(5, 5).Light(0).Time(9);
            b.Hero("sparknut", 1, 1, 1).Hp(10);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 2, 1).Hp(5).Next(1000);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            List<HpChangedEvent> hp = Of<HpChangedEvent>(r.Events);
            Assert.AreEqual(GameTime.FromTurns(10), s.World.Now);
            Assert.AreEqual(9, s.World.Hero.Hp, "only the light-out damage (time 10)");
            Assert.AreEqual(6, s.World.Get(ally.Id).Hp, "the ally still regenerates");
            Assert.AreEqual(2, hp.Count);
            Assert.AreEqual(HpCause.NaturalRegen, hp[0].Cause, "regen (200) before light (300)");
            Assert.AreEqual(ally.Id, hp[0].Id);
            Assert.AreEqual(HpCause.Light, hp[1].Cause);
        }

        [Test]
        public void F016_AC05_RestIsRejectedWithAWildInSight()
        {
            var b = Builder().Room(9, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(10);
            b.Put("clodpup", 1, Side.Wild, 5, 3).Ai(WildAiState.Sleeping).Next(1000);
            GameSession s = b.Build();

            AssertRejected(s, Command.Rest(), RejectReason.EnemyInSight);
        }

        /// <summary>F-016 AC-06: the rest ends after the wait at which the whole party reached max HP.</summary>
        [Test]
        public void F016_AC06_RestEndsWhenThePartyIsFull()
        {
            var b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(22);
            b.Put("puddlit", 1, Side.Ally, 2, 1).Hp(22).Next(0.5);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Rest());

            // regenPct 6 (SPIRITDEPTHS-043): sparknut max 24 → +1, puddlit max 23 → +1 every 10 turns.
            Assert.AreEqual(GameTime.FromTurns(20), s.World.Now, "22 → 23 (t10) → 24 (t20); ally 22 → 23 (t10)");
            Assert.AreEqual(24, s.World.Hero.Hp);
            Assert.AreEqual(s.World.Allies[0].MaxHp, s.World.Allies[0].Hp);
            Assert.AreEqual(AutoStopReason.RestFull, Of<AutoStoppedEvent>(events)[0].Reason);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        /// <summary>F-016 AC-07: a wild walking into sight stops the rest after that action (condition 1).</summary>
        [Test]
        public void F016_AC07_AWildComingIntoSightStopsTheRest()
        {
            var b = Builder().Room(15, 3);
            b.Hero("sparknut", 1, 1, 2).Hp(5);
            b.Put("clodpup", 1, Side.Wild, 15, 2).Wandering(1, 2);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Rest());

            List<AutoStoppedEvent> stops = Of<AutoStoppedEvent>(events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.NewWildSeen, stops[0].Reason);
            Assert.IsTrue(s.World.Now < GameTime.FromTurns(200), "well before the 200-turn limit");
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        /// <summary>F-016 AC-08: the light reaching 150 (lightDim, SPIRITDEPTHS-043) during a rest stops it (dim warning); 151
        /// does not (the rest goes on through 154…151).</summary>
        [Test]
        public void F016_AC08_LightReaching150StopsTheRest()
        {
            var b = Builder().Room(5, 5).Light(155);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Rest());

            Assert.AreEqual(GameTime.FromTurns(5), s.World.Now);
            Assert.AreEqual(150, s.World.Light);
            Assert.AreEqual(AutoStopReason.LightBand, Of<AutoStoppedEvent>(events)[0].Reason);
            Assert.AreEqual(1, CountLines(events, "빛이 희미해졌다"));
        }

        [Test]
        public void F016_AC09_RestAtFullHpWaitsOnce()
        {
            var b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            Auto(s, Command.Rest());

            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        /// <summary>F-016 AC-10: Stats(49,7,4,6) HP 1 → the rest ends at time 200 (200 waits), HP 41 (floor(49 × 6 / 100) = 2
        /// every 10 turns), light 300.</summary>
        [Test]
        public void F016_AC10_RestStopsAtTheTwoHundredTurnLimit()
        {
            var b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Stats(49, 7, 4, 6).Hp(1);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Rest());

            Assert.AreEqual(GameTime.FromTurns(200), s.World.Now);
            Assert.AreEqual(41, s.World.Hero.Hp);
            Assert.AreEqual(300, s.World.Light);
            Assert.AreEqual(AutoStopReason.RestLimit, Of<AutoStoppedEvent>(events)[0].Reason);
        }
    }
}
