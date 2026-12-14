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

        /// <summary>F-016 AC-05 (SPIRITDEPTHS-055 rule, rewritten by 059 — it used a sleeping wild, which the new R-010 accepts):
        /// Room(9,9), hero (1,1) HP 10, clodpup Lv1 (5,5) (d² 32, visible) AI hunting Next 100 → Rest rejected EnemyInSight, time 0.
        /// The same wild hunting and drowsy 3 is still awake → rejected.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void F016_AC05_RestIsRejectedWithAnAwakeWildInSight(bool drowsy)
        {
            var b = Builder().Room(9, 9);
            b.Hero("sparknut", 1, 1, 1).Hp(10);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5).Hunting(1, 1).Next(100);
            if (drowsy) wild.Status("asleep", 3); // 꾸벅잠
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(5, 5)), "d² 32: visible");

            AssertRejected(s, Command.Rest(), RejectReason.EnemyInSight);
            Assert.AreEqual(GameTime.Zero, s.World.Now);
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

        /// <summary>F-016 AC-14 configuration: Room(9,9), hero sparknut Lv1 HP 10 (max 24) at (1,1), light 500, a wild clodpup Lv1
        /// at <paramref name="x"/>,<paramref name="y"/> (visible) with the given AI and next action time.</summary>
        private static Creature TheWild(GameSession s)
        {
            foreach (Creature c in s.World.Creatures)
            {
                if (c.Side == Side.Wild) return c;
            }
            return null;
        }

        private static GameSession RestScene(int x, int y, WildAiState ai, double next, int heroHp = 10, params int[] rolls)
        {
            var b = Builder().Room(9, 9).Light(500);
            if (rolls.Length > 0) b.Roll(rolls);
            b.Hero("sparknut", 1, 1, 1).Hp(heroHp);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, x, y).Next(next);
            if (ai == WildAiState.Hunting) wild.Hunting(1, 1);
            else wild.Ai(ai);
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(x, y)), "the wild is visible");
            return s;
        }

        /// <summary>F-016 AC-14 (R-010, SPIRITDEPTHS-055): only a sleeping wild in sight → Rest is accepted and ends at time 140
        /// with the party full; light 360; the wild still sleeps at (5,5).</summary>
        [Test]
        public void F016_AC14_RestWithOnlyASleepingWildInSight()
        {
            GameSession s = RestScene(5, 5, WildAiState.Sleeping, 300);
            int wildId = TheWild(s).Id;

            StepResult first = s.Submit(Command.Rest());
            Assert.IsTrue(first.Accepted, "a sleeping wild two cells away does not block the rest");
            List<GameEvent> events = new List<GameEvent>(first.Events);
            if (s.State == SessionState.AutoActive) events.AddRange(s.RunAuto().Events);

            Assert.AreEqual(GameTime.FromTurns(140), s.World.Now);
            Assert.AreEqual(24, s.World.Hero.Hp);
            Assert.AreEqual(360, s.World.Light);
            List<AutoStoppedEvent> stops = Of<AutoStoppedEvent>(events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.RestFull, stops[0].Reason);
            Assert.AreEqual(new Pos(5, 5), s.World.Get(wildId).Pos);
            Assert.AreEqual(WildAiState.Sleeping, s.World.Get(wildId).Ai);
        }

        /// <summary>F-016 AC-15 (a): the wild wakes on its own turn at 0 (wake roll 10) → the rest ends at the hero's turn at 1
        /// with "깨어난 야생" (one stop, one log line), HP 10. Roll 11 keeps sleeping and the rest does not end at 1.</summary>
        [TestCase(10, true)]
        [TestCase(11, false)]
        public void F016_AC15a_AWakingWildEndsTheRest(int roll, bool wakes)
        {
            GameSession s = RestScene(5, 5, WildAiState.Sleeping, 0, 10, roll);

            StepResult r = s.Submit(Command.Rest());

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            List<AutoStoppedEvent> stops = Of<AutoStoppedEvent>(r.Events);
            if (wakes)
            {
                Assert.AreEqual(SessionState.AwaitingCommand, s.State);
                Assert.AreEqual(1, stops.Count);
                Assert.AreEqual(AutoStopReason.AwakeWild, stops[0].Reason);
                Assert.AreEqual(AutoStopReason.AwakeWild, r.AutoStop);
                Assert.AreEqual(1, CountLines(r.Events, "깨어 있는 야생 정령이 보여서 일어났다."), "CONTENT §16.7");
                Assert.AreEqual(10, s.World.Hero.Hp);
                Assert.AreEqual(WildAiState.Hunting, TheWild(s).Ai);
            }
            else
            {
                Assert.AreEqual(0, stops.Count, "roll 11 does not wake the wild");
                Assert.AreEqual(SessionState.AutoActive, s.State);
                Assert.AreEqual(WildAiState.Sleeping, TheWild(s).Ai);
            }
        }

        /// <summary>F-016 AC-15 (b): with the hero at max HP, "깨어난 야생" and "HP 최대" both hold at 1; the reason is the
        /// awake wild (R-010 order).</summary>
        [Test]
        public void F016_AC15b_TheAwakeWildComesBeforeFullHp()
        {
            GameSession s = RestScene(5, 5, WildAiState.Sleeping, 0, 24, 10);

            StepResult r = s.Submit(Command.Rest());

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(24, s.World.Hero.Hp);
            List<AutoStoppedEvent> stops = Of<AutoStoppedEvent>(r.Events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.AwakeWild, stops[0].Reason);
        }

        /// <summary>F-016 AC-16 (R-010 start reject (나)): a sleeping wild next to the hero (2,2) → Rest rejected EnemyInSight,
        /// time 0, state unchanged. At (3,3) (distance 2) the rest is accepted and ends at 140 with the party full.</summary>
        [Test]
        public void F016_AC16_ASleepingWildNextToTheHeroBlocksTheRest()
        {
            GameSession near = RestScene(2, 2, WildAiState.Sleeping, 300);
            AssertRejected(near, Command.Rest(), RejectReason.EnemyInSight);
            Assert.AreEqual(GameTime.Zero, near.World.Now);

            GameSession far = RestScene(3, 3, WildAiState.Sleeping, 300);
            List<GameEvent> events = Auto(far, Command.Rest());
            Assert.AreEqual(GameTime.FromTurns(140), far.World.Now);
            Assert.AreEqual(24, far.World.Hero.Hp);
            Assert.AreEqual(AutoStopReason.RestFull, Of<AutoStoppedEvent>(events)[0].Reason);
        }

        /// <summary>F-016 AC-17 (CONTENT §16.7): the Rest reject line is exactly the new text, both for a sleeping wild next to
        /// the hero and for a hunting wild in sight (R-010 (가)).</summary>
        [Test]
        public void F016_AC17_TheRestRejectText()
        {
            const string text = "적이 깨어 있거나 바로 옆에 있어서 쉴 수 없다.";
            Assert.AreEqual(text, Texts.Reject(RejectReason.EnemyInSight));

            GameSession near = RestScene(2, 2, WildAiState.Sleeping, 300);
            GameSession hunting = RestScene(5, 5, WildAiState.Hunting, 100);
            foreach (GameSession s in new[] { near, hunting })
            {
                StepResult r = s.Submit(Command.Rest());
                Assert.AreEqual(RejectReason.EnemyInSight, r.Reject);
                List<LogLineEvent> lines = Of<LogLineEvent>(r.Events);
                Assert.AreEqual(1, lines.Count);
                Assert.AreEqual(text, lines[0].Text);
            }
        }

        /// <summary>F-016 AC-17 (CONTENT §16 "길이"): every RejectReason text is at most 27 characters (spaces and periods
        /// included).</summary>
        [Test]
        public void F016_AC17_EveryRejectTextFitsTheLimit()
        {
            Assert.AreEqual(27, Texts.RejectMaxLength);
            foreach (RejectReason reason in System.Enum.GetValues(typeof(RejectReason)))
            {
                string t = Texts.Reject(reason);
                Assert.IsNotNull(t, reason.ToString());
                Assert.LessOrEqual(t.Length, Texts.RejectMaxLength, reason + ": " + t);
            }
        }
    }
}
