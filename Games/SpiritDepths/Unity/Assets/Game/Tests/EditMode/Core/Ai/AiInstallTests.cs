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
    /// <summary>AD-23: the AI install partial. Asserts only P06's own entries (IC-08 — later modules change the rest).</summary>
    public sealed class AiInstallTests
    {
        [Test]
        public void IC08_DefaultRuleSetMarksAiInstalled()
        {
            CollectionAssert.Contains(RuleSetFactory.CreateDefault().InstalledModules, "ai");
        }

        [Test]
        public void IC11_DefaultRuleSetHoldsTheAiObjects()
        {
            RuleSet r = RuleSetFactory.CreateDefault();
            Assert.IsTrue(r.Brains["wild"] is WildBrain);
            Assert.IsTrue(r.Brains["ally"] is AllyBrain);
            Assert.IsTrue(r.Brains["boss"] is BossBrain);
            Assert.IsTrue(r.CommandHandlers[CommandKind.SetPartyMode] is SetPartyModeHandler);
            Assert.IsTrue(r.CommandHandlers[CommandKind.Focus] is FocusHandler);

            int listeners = 0;
            foreach (IDamageListener l in r.DamageListeners)
            {
                if (l is AiOnDamageListener)
                {
                    listeners++;
                    Assert.AreEqual(RuleOrder.AiOnDamage, l.Order);
                }
            }
            Assert.AreEqual(1, listeners);
            int phases = 0;
            foreach (ITimePhase p in r.TimePhases)
            {
                if (p is FocusPhase)
                {
                    phases++;
                    Assert.AreEqual(RuleOrder.FocusCount, p.Order);
                }
            }
            Assert.AreEqual(1, phases);
        }

        [Test]
        public void IC11_WithTheDefaultRuleSetAWanderingWildHuntsAndSteps()
        {
            // F-010 AC-03 through RuleSetFactory.CreateDefault (the install wiring, not the fixture copy).
            var b = new ScenarioBuilder(AiFixtures.Db);
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 6, 1).Ai(WildAiState.Wandering);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(WildAiState.Hunting, AiFixtures.C(s, pup).Ai);
            Assert.AreEqual(new Pos(5, 1), AiFixtures.C(s, pup).Pos);
            List<AiStateChangedEvent> changes = AiFixtures.Events<AiStateChangedEvent>(r.Events);
            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(WildAiState.Wandering, changes[0].From);
        }

        [TestCase(2u)]
        [TestCase(3u)]
        [TestCase(17u)] // seed 5 (SPIRITDEPTHS-044 data: 2 floor-1 wilds, 70 % asleep) never moved a wild in 300 steps
        public void R001_SameSeedSameCommands_SameStateWithTheAiActing(uint seed)
        {
            GameSession a = GameSession.NewRun(AiFixtures.Db, seed, "frostbun");
            GameSession b = GameSession.NewRun(AiFixtures.Db, seed, "frostbun");
            Dir[] walk = { Dir.E, Dir.E, Dir.S, Dir.W, Dir.N, Dir.SE, Dir.NE, Dir.SW };
            int wildMoves = 0;
            for (int i = 0; i < 300 && a.State == SessionState.AwaitingCommand; i++)
            {
                Command c = i % 3 == 2 ? Command.Wait() : Command.Move(walk[i % walk.Length]);
                StepResult ra = a.Submit(c);
                b.Submit(c);
                foreach (CreatureMovedEvent e in AiFixtures.Events<CreatureMovedEvent>(ra.Events))
                {
                    Creature mover = a.World.Get(e.Id);
                    if (mover != null && mover.Side == Side.Wild) wildMoves++;
                }
                if (i % 50 == 0) Assert.AreEqual(a.Fingerprint(), b.Fingerprint(), "step " + i);
            }
            Assert.AreEqual(a.Fingerprint(), b.Fingerprint());
            Assert.AreEqual(a.World.Now, b.World.Now);
            Assert.Greater(wildMoves, 0, "the wilds acted (the comparison covers AI decisions and wander-goal picks)");
        }

        [Test]
        public void R029_PartyCommandsAreRejectedAfterTheRunEnded_FocusOnlyWithATarget()
        {
            var b = AiFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Moves();
            b.Roll(1, 100);
            GameSession s = b.Build();
            s.Submit(Command.Wait());
            Assert.AreEqual(SessionState.RunEnded, s.State);

            AiFixtures.AssertRejected(s, Command.SetPartyMode(PartyMode.Fight), RejectReason.RunEnded);
            AiFixtures.AssertRejected(s, Command.Focus(pup.Id), RejectReason.RunEnded);
        }
    }
}
