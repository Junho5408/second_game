using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>
    /// <see cref="AlarmRules"/> (R-017 경보·부름·겁먹음) — the API P09's alarm trap and charms call. F-010 AC-07/AC-14 and
    /// F-018 AC-12 themselves are P09/P10's (they need the trap and the charms).
    /// </summary>
    public sealed class AlarmRulesTests
    {
        [Test]
        public void R017_AlarmTurnsSleepingWanderingInvestigatingWildsToInvestigating_HuntingAndFleeingUnchanged()
        {
            var b = AiFixtures.Builder();
            b.Room(15, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec sleeping = b.Put("clodpup", 1, Side.Wild, 15, 5).Ai(WildAiState.Sleeping).Next(100);
            PutSpec wandering = b.Put("clodpup", 1, Side.Wild, 14, 5).Wandering(10, 5).Next(100);
            PutSpec investigating = b.Put("clodpup", 1, Side.Wild, 13, 5).Investigating(12, 5).Next(100);
            PutSpec hunting = b.Put("clodpup", 1, Side.Wild, 12, 4).Hunting(1, 1).Next(100);
            PutSpec fleeing = b.Put("clodpup", 1, Side.Wild, 11, 4).Ai(WildAiState.Fleeing).Status("scared", 5).Next(100); // none of them acts during the test
            GameSession s = b.Build();
            World w = s.World;
            w.Get(investigating.Id).InvestigateWaits = 2; // internal (AD-21): a count the alarm must reset

            AlarmRules.Raise(w, new Pos(8, 3), new Pos(8, 3));

            foreach (PutSpec p in new[] { sleeping, wandering, investigating })
            {
                Creature c = w.Get(p.Id);
                Assert.AreEqual(WildAiState.Investigating, c.Ai);
                Assert.AreEqual(new Pos(8, 3), c.AiGoal);
                Assert.AreEqual(0, c.InvestigateWaits);
            }
            Assert.AreEqual(WildAiState.Hunting, w.Get(hunting.Id).Ai);
            Assert.AreEqual(WildAiState.Fleeing, w.Get(fleeing.Id).Ai);

            StepResult r = s.Submit(Command.Wait()); // the buffered events join the next step
            List<AlarmRaisedEvent> alarms = AiFixtures.Events<AlarmRaisedEvent>(r.Events);
            Assert.AreEqual(1, alarms.Count);
            Assert.AreEqual(new Pos(8, 3), alarms[0].Cell);
            CollectionAssert.AreEqual(new[] { sleeping.Id, wandering.Id, investigating.Id }, alarms[0].AffectedIds);
            Assert.AreEqual(2, AiFixtures.Events<AiStateChangedEvent>(r.Events).FindAll(e => e.To == WildAiState.Investigating).Count,
                "the investigating wild was already in that state");
        }

        [Test]
        public void R017_ScareMakesAWildFleeAtOnce_PartyMembersAreImmune()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 5, 3).Ai(WildAiState.Sleeping).Next(3);
            GameSession s = b.Build();
            World w = s.World;

            AlarmRules.Scare(w, w.Get(pup.Id), 8);
            Assert.AreEqual(WildAiState.Fleeing, w.Get(pup.Id).Ai);
            Assert.IsTrue(w.Get(pup.Id).HasStatus("scared"));
            Assert.AreEqual(AiFixtures.T(3), w.Get(pup.Id).NextTime);

            AlarmRules.Scare(w, w.Get(hero.Id), 8); // wild-only status
            Assert.IsFalse(w.Get(hero.Id).HasStatus("scared"));
        }
    }
}
