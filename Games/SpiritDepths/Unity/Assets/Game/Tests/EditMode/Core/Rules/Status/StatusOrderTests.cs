using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Rules.Combat;

namespace SpiritDepths.Tests.Rules.Status
{
    /// <summary>
    /// Review 007 T-4 (R-009 re-application of action statuses and the equal-duration case) and T-5 (R-002 ① (a): party before
    /// wilds, burn before regrowth within one creature). The re-application tests call the status slot on a built world and
    /// read its return value (rule-direct, AD-21).
    /// </summary>
    public class StatusOrderTests
    {
        [Test]
        public void R009_ActionStatusReapplyKeepsTheLarger()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 4).Status("asleep", 2);
            World w = b.BuildWithoutStart().World;
            Creature c = w.Get(wild.Id);
            Assert.AreEqual(StatusApplyResult.Restarted, w.Rules.Status.Apply(w, c, "asleep", 4, null));
            Assert.AreEqual(4, c.FindStatus("asleep").ActionsLeft, "max(2, 4)");
            Assert.AreEqual(StatusApplyResult.IgnoredWeaker, w.Rules.Status.Apply(w, c, "asleep", 1, null));
            Assert.AreEqual(4, c.FindStatus("asleep").ActionsLeft, "max(4, 1): a smaller count never shortens it");
            Assert.AreEqual(StatusApplyResult.IgnoredWeaker, w.Rules.Status.Apply(w, c, "asleep", 4, null));
            Assert.AreEqual(4, c.FindStatus("asleep").ActionsLeft);
            Assert.AreEqual(1, c.Statuses.Count, "one instance per status");
        }

        [Test]
        public void R009_AnEqualDurationReapplyChangesNothing()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("frostbun", 1, 1, 1).Status("burn", 3);
            World w = b.BuildWithoutStart().World;
            Creature h = w.Get(hero.Id);
            Assert.AreEqual(StatusApplyResult.IgnoredWeaker, w.Rules.Status.Apply(w, h, "burn", 3, null), "d′ = remaining 3");
            StatusInstance burn = h.FindStatus("burn");
            Assert.AreEqual(GameTime.Zero, burn.AppliedAt, "tick phase unchanged");
            Assert.AreEqual(3, burn.Duration);
            Assert.AreEqual(StatusApplyResult.Restarted, w.Rules.Status.Apply(w, h, "burn", 4, null), "d′ > remaining");
        }

        [Test]
        public void R002_StatusTicksPartyBeforeWilds()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("puddlit", 1, 1, 1).Hp(1).Status("burn", 3);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 4).Hp(1).Status("burn", 3); // Id 2, created after the hero
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual(1, s.World.Get(wild.Id).Hp, "the wild's tick at 1 was not processed");
            foreach (StatusTickedEvent t in BattleFixtures.Events<StatusTickedEvent>(r.Events)) Assert.AreNotEqual(wild.Id, t.Id);

            // the same with the wild created first: party order still comes before wilds
            ScenarioBuilder b2 = BattleFixtures.Builder();
            b2.Room(5, 5);
            PutSpec wild2 = b2.Put("clodpup", 1, Side.Wild, 4, 4).Hp(1).Status("burn", 3); // Id 1
            b2.Hero("puddlit", 1, 1, 1).Hp(1).Status("burn", 3);
            GameSession s2 = b2.Build();
            s2.Submit(Command.Wait());
            Assert.AreEqual(RunResult.Defeat, s2.World.Run.Result);
            Assert.IsNotNull(s2.World.Get(wild2.Id));
            Assert.AreEqual(1, s2.World.Get(wild2.Id).Hp);
        }

        [Test]
        public void R002_BurnTicksBeforeRegrowth()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            // regrowth applied first: the order is the R-002 one (burn → regrowth), not application order
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 3).Next(50).Hp(1).Status("regrowth", 3).Status("burn", 3);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            Assert.IsNull(s.World.Get(ally.Id), "the burn tick brought HP 1 to 0 before regrowth could heal");
            CreatureFaintedEvent f = BattleFixtures.Events<CreatureFaintedEvent>(r.Events)[0];
            Assert.AreEqual(HpCause.Burn, f.Cause);
            Assert.AreEqual(GameTime.FromTurns(1), f.Time);
        }
    }
}
