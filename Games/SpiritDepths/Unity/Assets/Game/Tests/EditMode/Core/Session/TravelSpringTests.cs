using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Session
{
    /// <summary>
    /// F-023 AC-14 / R-019 "샘터 피해 가기" (SPIRITDEPTHS-035): Travel treats an unused spring that is not its destination as a
    /// blocked cell (like a revealed trap) — it goes around it, enters it only as the destination (the shrine fires there),
    /// is NoPath at the start and stops with condition 7 on the way when the spring is the only way left. A dried spring is
    /// ordinary floor. Full default rules (the shrine listener must be installed).
    /// </summary>
    public class TravelSpringTests
    {
        private static readonly Pos SpringCell = new Pos(3, 2);

        /// <summary>F-023 AC-14 base: <c>Room*(5,3)</c>, <c>Spring((3,2))</c>, hero sparknut Lv1 <c>HP=hp</c> at (1,2).</summary>
        private static ScenarioBuilder Base(int hp)
        {
            var b = new ScenarioBuilder(TestContent.Db);
            b.RoomKnown(5, 3);
            b.Hero("sparknut", 1, 1, 2).Hp(hp);
            return b;
        }

        private static void Spring(GameSession s, Pos cell) => s.World.Floor.Grid.SetTile(cell, Tile.Spring);

        /// <summary>Runs a Travel to the end. Returns the hero's step cells; <paramref name="last"/> = the final result.</summary>
        private static List<Pos> Travel(GameSession s, Pos dest, out StepResult last)
        {
            var events = new List<GameEvent>();
            last = s.Submit(Command.Travel(dest));
            Assert.IsTrue(last.Accepted, "Travel(" + dest + ") should start");
            events.AddRange(last.Events);
            if (s.State == SessionState.AutoActive)
            {
                last = s.RunAuto();
                events.AddRange(last.Events);
            }
            var steps = new List<Pos>();
            foreach (GameEvent e in events)
            {
                if (e is CreatureMovedEvent m && m.Id == s.World.Hero.Id) steps.Add(m.To);
            }
            return steps;
        }

        private static int ShrineHeals(StepResult r)
        {
            int n = 0;
            foreach (GameEvent e in r.Events)
            {
                if (e is HpChangedEvent h && h.Cause == HpCause.Shrine) n++;
            }
            return n;
        }

        /// <summary>(a) Travel((5,2)) → 4 steps (2,2) → (3,1) → (4,2) → (5,2), "arrived", time 4, the spring at (3,2) still unused,
        /// HP 10. (d) the same with HP=20 (max): the same path — the rule does not depend on HP.</summary>
        [TestCase(10)]
        [TestCase(20)]
        public void F023_AC14_ad_TravelGoesAroundTheSpringWhateverTheHp(int hp)
        {
            GameSession s = Base(hp).Build();
            Spring(s, SpringCell);

            List<Pos> steps = Travel(s, new Pos(5, 2), out StepResult last);

            CollectionAssert.AreEqual(new[] { new Pos(2, 2), new Pos(3, 1), new Pos(4, 2), new Pos(5, 2) }, steps);
            Assert.AreEqual(AutoStopReason.Arrived, last.AutoStop);
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now);
            Assert.AreEqual(Tile.Spring, s.World.Floor.Grid[SpringCell], "the spring is unused");
            Assert.AreEqual(hp, s.World.Hero.Hp);
        }

        /// <summary>(b) Travel((3,2)) — the spring is the destination → 2 steps (2,2) → (3,2); the spring dries, HP 20, stop
        /// "arrived", time 2.</summary>
        [Test]
        public void F023_AC14_b_TheSpringAsTheDestinationIsEnteredAndUsed()
        {
            GameSession s = Base(10).Build();
            Spring(s, SpringCell);

            List<Pos> steps = Travel(s, SpringCell, out StepResult last);

            CollectionAssert.AreEqual(new[] { new Pos(2, 2), SpringCell }, steps);
            Assert.AreEqual(AutoStopReason.Arrived, last.AutoStop);
            Assert.AreEqual(Tile.SpringDry, s.World.Floor.Grid[SpringCell]);
            Assert.AreEqual(20, s.World.Hero.Hp);
            Assert.AreEqual(1, ShrineHeals(last));
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
        }

        /// <summary>(c) <c>Wall((3,1), (3,3))</c> — (5,2) is reachable only over the spring → Travel((5,2)) is rejected (NoPath),
        /// time 0, the spring unchanged.</summary>
        [Test]
        public void F023_AC14_c_OnlyOverTheSpringIsNoPath()
        {
            ScenarioBuilder b = Base(10).Wall((3, 1), (3, 3));
            GameSession s = b.Build();
            Spring(s, SpringCell);
            string before = s.Fingerprint();

            StepResult r = s.Submit(Command.Travel(new Pos(5, 2)));

            Assert.IsFalse(r.Accepted);
            Assert.AreEqual(RejectReason.NoPath, r.Reject);
            Assert.AreEqual(before, s.Fingerprint());
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Assert.AreEqual(Tile.Spring, s.World.Floor.Grid[SpringCell]);
        }

        /// <summary>(e) (3,2) is a dried spring → Travel((5,2)) walks straight: (2,2) → (3,2) → (4,2) → (5,2) (a dried spring is
        /// ordinary floor).</summary>
        [Test]
        public void F023_AC14_e_ADriedSpringIsOrdinaryFloor()
        {
            GameSession s = Base(10).Build();
            s.World.Floor.Grid.SetTile(SpringCell, Tile.SpringDry);

            List<Pos> steps = Travel(s, new Pos(5, 2), out StepResult last);

            CollectionAssert.AreEqual(new[] { new Pos(2, 2), SpringCell, new Pos(4, 2), new Pos(5, 2) }, steps);
            Assert.AreEqual(AutoStopReason.Arrived, last.AutoStop);
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now);
            Assert.AreEqual(10, s.World.Hero.Hp);
        }

        /// <summary>F-023 condition 7 on the way (R-019): <c>Room*(7,3)</c>, <c>Wall((4,3))</c>, <c>Spring((4,2))</c>, hero (1,2),
        /// Travel((7,2)) — the only way round the spring is (4,1). After the first step (2,2) a wild appears on (4,1) (visible,
        /// not adjacent): the rest of the way runs only over the spring → the next Continue stops with NoStep, the hero stays
        /// on (2,2) and the spring is unused.</summary>
        [Test]
        public void F023_AC14_Cond7_TheSpringAsTheOnlyWayLeftStopsTheTravel()
        {
            var b = new ScenarioBuilder(TestContent.Db);
            b.RoomKnown(7, 3).Wall((4, 3));
            b.Hero("sparknut", 1, 1, 2).Hp(10);
            GameSession s = b.Build();
            var spring = new Pos(4, 2);
            Spring(s, spring);

            StepResult first = s.Submit(Command.Travel(new Pos(7, 2)));
            Assert.IsTrue(first.Accepted);
            Assert.AreEqual(SessionState.AutoActive, s.State);
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos);
            s.Testing.Spawn("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100);
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(4, 1)), "precondition: the wild on (4,1) is seen");

            StepResult r = s.Continue();

            Assert.AreEqual(AutoStopReason.NoStep, r.AutoStop);
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "no step over the spring");
            Assert.AreEqual(Tile.Spring, s.World.Floor.Grid[spring]);
            Assert.AreEqual(10, s.World.Hero.Hp);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
        }
    }
}
