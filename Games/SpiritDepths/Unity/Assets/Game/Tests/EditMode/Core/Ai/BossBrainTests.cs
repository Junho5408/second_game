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
    /// <summary>Boss brain (R-017 보스 줄): F-010 AC-11, F-018 AC-11·13 (M4 — brain only; scripts, phases and rewards are P10's).</summary>
    public sealed class BossBrainTests
    {
        [Test]
        public void F010_AC11_SleepingBossThatSeesThePartyHuntsWithoutARoll_ThatTurnIsAWait()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 1, 3);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 6, 3).Ai(WildAiState.Sleeping);
            b.Roll(100); // must stay unused
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, boss);
            Assert.AreEqual("boss", c.BrainId);

            s.Submit(Command.Wait());

            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "no roll");
            Assert.AreEqual(new Pos(6, 3), c.Pos, "the waking turn is a wait");
            Assert.AreEqual(new Pos(1, 3), c.LastSeen);
        }

        [Test]
        public void F018_AC11_BossThatLostThePartyGoesToTheLastSeenCellAndWaitsThereStillHunting()
        {
            var b = AiFixtures.Builder();
            b.Room(11, 5);
            b.Wall((6, 1), (6, 2), (6, 3), (6, 4));
            b.Hero("sparknut", 1, 2, 1);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 9, 1).Hunting(7, 1);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, boss);
            Assert.IsFalse(s.World.Sees(c, s.World.Hero));

            Pos[] expected = { new Pos(8, 1), new Pos(7, 1), new Pos(7, 1), new Pos(7, 1), new Pos(7, 1) };
            for (int i = 0; i < expected.Length; i++)
            {
                StepResult r = s.Submit(Command.Wait());
                Assert.AreEqual(expected[i], c.Pos, "boss turn at " + i);
                Assert.AreEqual(WildAiState.Hunting, c.Ai, "never 살핌/돌아다님");
                Assert.AreEqual(0, AiFixtures.Events<AiStateChangedEvent>(r.Events).Count);
                Assert.AreEqual(AiFixtures.T(i + 1), c.NextTime, "one action (step or wait 1.0) per turn");
            }
        }

        [Test]
        public void F018_AC13_SleepingBossSeesTheParty_HuntsInPlace_NextActionPlusOne()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 2, 3);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 7, 3).Ai(WildAiState.Sleeping).Next(2);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, boss);

            s.Testing.WaitUntil(2);
            Assert.AreEqual(WildAiState.Sleeping, c.Ai);
            StepResult r = s.Submit(Command.Wait()); // the boss's turn at 2.0

            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(new Pos(7, 3), c.Pos);
            Assert.AreEqual(AiFixtures.T(3), c.NextTime);
            Assert.AreEqual(0, AiFixtures.Events<MoveUsedEvent>(r.Events).Count);
        }

        [Test]
        public void R017_BossIgnoresAlarmsAndIsImmuneToScared()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Hero("sparknut", 1, 1, 3);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 7, 3).Ai(WildAiState.Sleeping);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 9, 5).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = AiFixtures.C(s, boss);

            AlarmRules.Raise(w, new Pos(5, 5), new Pos(5, 5));
            Assert.AreEqual(WildAiState.Sleeping, c.Ai, "alarm ignored");
            Assert.AreEqual(WildAiState.Investigating, AiFixtures.C(s, pup).Ai);

            AlarmRules.Scare(w, c, 8);
            Assert.IsFalse(c.HasStatus("scared"));
            Assert.AreEqual(WildAiState.Sleeping, c.Ai);
        }

        [Test]
        public void R017_DamageWakesASleepingBossAtOnce()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 5);
            b.Grass((4, 3));
            b.Hero("sparknut", 1, 1, 3);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 7, 3).Ai(WildAiState.Sleeping).Next(5);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, boss);

            s.World.Rules.Combat.ApplyDamage(s.World, c, 1, HpCause.Attack, s.World.Hero, "bump", false);

            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(AiFixtures.T(5), c.NextTime);
            Assert.AreEqual(new Pos(1, 3), c.LastSeen, "R-017 ②: the unseen attacker's cell");
        }
    }
}
