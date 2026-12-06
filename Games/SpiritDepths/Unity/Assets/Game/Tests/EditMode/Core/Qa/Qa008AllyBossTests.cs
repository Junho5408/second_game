using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 008: R-016 party modes (따라와 / 싸워 / 기다려 — R-016 has no "flee" order) and the focus lifecycle, and the R-017 boss
    /// line (자는 중 → 쫓음 only, the R-026 scripted-action hook) with the real default rule set.
    /// </summary>
    public sealed class Qa008AllyBossTests
    {
        // =====================================================================================
        // party modes
        // =====================================================================================

        [Test]
        public void R016_FollowBoundary_AWildAtDistance4FromTheHeroAndNotAdjacentToTheAlly_IsNotATarget()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(15, 9);
            b.Hero("sparknut", 1, 1, 5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 5).Moves();
            b.Put("clodpup", 1, Side.Wild, 5, 5).Ai(WildAiState.Sleeping).Next(100); // hero distance 4, ally distance 3
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(2, 5), Qa008.C(s, ally).Pos, "no candidate, hero within 2 → wait");
            Assert.AreEqual(0, Qa008.Of<AttackResolvedEvent>(r.Events).Count);
            Assert.AreEqual(Qa008.T(1), Qa008.C(s, ally).NextTime);
        }

        [TestCase(PartyMode.Follow, 3, true)]
        [TestCase(PartyMode.Follow, 2, false)]
        [TestCase(PartyMode.Fight, 3, true)]
        [TestCase(PartyMode.Fight, 2, false)]
        [TestCase(PartyMode.Hold, 6, false)]
        public void R016_Step5_NoCandidate_FollowAndFightCloseInOnTheHero_HoldWaits(PartyMode mode, int distance, bool steps)
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(15, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1 + distance, 1).Moves();
            b.Mode(mode);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Creature c = Qa008.C(s, ally);
            Assert.AreEqual(steps ? new Pos(distance, 1) : new Pos(1 + distance, 1), c.Pos);
            Assert.AreEqual(Qa008.T(1), c.NextTime, "one action");
            Assert.AreEqual(0, Qa008.Of<AttackResolvedEvent>(r.Events).Count);
        }

        [Test]
        public void R016_Fight_AWildOutsidePartyVisionIsNotACandidate()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 1).Moves();
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 12, 1).Ai(WildAiState.Sleeping).Next(100); // ally d² 100 > 72
            b.Mode(PartyMode.Fight);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsPartyVisible(Qa008.C(s, wild).Pos), "premise");

            s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(2, 1), Qa008.C(s, ally).Pos, "no visible candidate, hero adjacent → wait");
        }

        [Test]
        public void R016_DazedAllyNextToAWild_TheTurnIsAWait()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 2).Moves().Status("dazed", 1);
            b.Put("clodpup", 1, Side.Wild, 3, 2).Ai(WildAiState.Sleeping).Next(100);
            b.Roll(100); // a 자는 중 target is always hit: the only roll is V
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(0, Qa008.Of<AttackResolvedEvent>(r.Events).Count, "R-016 step 1");
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "a forced wait rolls nothing");
            r = s.Submit(Command.Wait());
            Assert.AreEqual(1, Qa008.Of<AttackResolvedEvent>(r.Events).Count, "attacks once dazed is over");
            Assert.AreEqual(ally.Id, Qa008.Of<AttackResolvedEvent>(r.Events)[0].UserId);
        }

        // =====================================================================================
        // focus lifecycle
        // =====================================================================================

        [Test]
        public void R016_Focus_RejectedForTheHeroAnAllyAnUnknownIdAndAnUnseenWild_NothingChanges()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 1).Moves();
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 15, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            foreach (int id in new[] { hero.Id, ally.Id, 999, far.Id })
            {
                string fp = s.Fingerprint();
                StepResult r = s.Submit(Command.Focus(id));
                Assert.IsFalse(r.Accepted, "#" + id);
                Assert.AreEqual(RejectReason.NoTarget, r.Reject, "#" + id);
                Assert.AreEqual(fp, s.Fingerprint(), "#" + id + " R-029");
                Assert.IsNull(s.World.Party.FocusId);
            }
        }

        [Test]
        public void R016_Focus_ReplacingTheTargetResetsTheCount_ModeChangesKeepIt_NoTimeSpent()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(15, 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 2, 1).Moves();
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 8, 1).Ai(WildAiState.Sleeping).Next(100);  // d² 49 from the hero
            PutSpec bb = b.Put("clodpup", 1, Side.Wild, 9, 1).Ai(WildAiState.Sleeping).Next(100); // d² 64 from the hero
            GameSession s = b.Build();
            Party p = s.World.Party;

            StepResult r = s.Submit(Command.Focus(a.Id));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(a.Id, p.FocusId);
            Assert.AreEqual(a.Id, Qa008.Of<FocusChangedEvent>(r.Events)[0].TargetId);

            r = s.Submit(Command.Focus(bb.Id));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(bb.Id, p.FocusId, "a new focus replaces the old one");
            Assert.AreEqual(0, p.FocusUnseenTurns);
            Assert.AreEqual(1, Qa008.Of<FocusChangedEvent>(r.Events).Count);

            foreach (PartyMode m in new[] { PartyMode.Fight, PartyMode.Hold, PartyMode.Hold, PartyMode.Follow })
            {
                r = s.Submit(Command.SetPartyMode(m));
                Assert.IsTrue(r.Accepted);
                Assert.AreEqual(m, p.Mode);
                Assert.AreEqual(bb.Id, p.FocusId, "changing the mode keeps the focus");
                Assert.AreEqual(1, Qa008.Of<PartyModeChangedEvent>(r.Events).Count, "also when it already was that mode");
            }
            Assert.AreEqual(GameTime.Zero, s.World.Now, "orders take no time");
            Assert.AreEqual(GameTime.Zero, s.World.Hero.NextTime);
        }

        [Test]
        public void R016_Hold_FocusOutOfSight_FallsBackToTheHoldCandidates()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 3);
            b.Hero("sparknut", 1, 2, 2);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 2).Moves();
            PutSpec near = b.Put("clodpup", 1, Side.Wild, 4, 2).Ai(WildAiState.Sleeping).Next(100);
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 10, 2).Ai(WildAiState.Sleeping).Next(100); // d² 49 from the ally
            b.Mode(PartyMode.Hold);
            b.Roll(100);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Focus(far.Id)).Accepted);
            // Move the focus out of party vision (internal, AD-21): (20,2) is d² 289 / 324 away.
            s.World.Get(far.Id).Pos = new Pos(20, 2);
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(20, 2)));

            StepResult r = s.Submit(Command.Wait());

            List<AttackResolvedEvent> att = Qa008.Of<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, att.Count);
            Assert.AreEqual(ally.Id, att[0].UserId);
            Assert.AreEqual(near.Id, att[0].TargetId, "기다려 candidate (adjacent) while the focus is unseen");
            Assert.AreEqual(new Pos(3, 2), Qa008.C(s, ally).Pos);
            Assert.AreEqual(far.Id, s.World.Party.FocusId, "kept: only 1 unseen whole time");
        }

        [Test]
        public void R016_FocusSurvivesFourUnseenWholeTimes_ReleasedAtTheFifth_OneEvent()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 2, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 10, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Focus(wild.Id)).Accepted);
            s.World.Get(wild.Id).Pos = new Pos(20, 1); // out of sight from now on

            var released = new List<FocusChangedEvent>();
            for (int t = 1; t <= 6; t++)
            {
                StepResult r = s.Submit(Command.Wait());
                released.AddRange(Qa008.Of<FocusChangedEvent>(r.Events));
                if (t < 5) Assert.AreEqual(wild.Id, s.World.Party.FocusId, "after " + t + " unseen whole times");
                else Assert.IsNull(s.World.Party.FocusId, "after " + t);
            }
            Assert.AreEqual(1, released.Count);
            Assert.IsNull(released[0].TargetId);
        }

        // =====================================================================================
        // boss brain
        // =====================================================================================

        [TestCase(WildAiState.Wandering)]
        [TestCase(WildAiState.Investigating)]
        [TestCase(WildAiState.Fleeing)]
        public void R017_BossWithAStoredStateOtherThanSleepingOrHunting_ActsAsHunting(WildAiState stored)
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 2, 1).Ai(stored);
            if (stored == WildAiState.Fleeing) boss.Status("scared", 5); // added directly (immunity bypassed): still no 도망
            b.Roll(1, 100);
            GameSession s = b.Build();
            Creature c = Qa008.C(s, boss);

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            List<AiStateChangedEvent> ch = Qa008.Of<AiStateChangedEvent>(r.Events);
            Assert.AreEqual(1, ch.Count);
            Assert.AreEqual(WildAiState.Hunting, ch[0].To);
            Assert.AreEqual(new Pos(2, 1), c.Pos, "never steps away (no 도망)");
            List<AttackResolvedEvent> att = Qa008.Of<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, att.Count, "hunts the adjacent hero in the same turn");
            Assert.AreEqual(hero.Id, att[0].TargetId);
        }

        [Test]
        public void R026_ScriptedActionHook_FirstOnEveryHuntingTurn_ReplacesR018_NotCalledOnTheWakingTurn()
        {
            var script = new Qa008BossScript { Act = true };
            ScenarioBuilder b = Qa008.Builder(r => r.Boss = script);
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();
            Creature c = Qa008.C(s, boss);

            StepResult r = s.Submit(Command.Wait()); // t0: sees the hero → 쫓음, the turn is a wait, no hook
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            CollectionAssert.IsEmpty(script.Calls, "the waking turn does not reach the hook");

            r = s.Submit(Command.Wait()); // t1: hook acts → nothing else
            CollectionAssert.AreEqual(new[] { boss.Id + "@1:Hunting" }, script.Calls);
            Assert.AreEqual(0, Qa008.Of<AttackResolvedEvent>(r.Events).Count);
            Assert.AreEqual(0, Qa008.Of<MoveUsedEvent>(r.Events).Count);
            Assert.AreEqual(Qa008.T(2), c.NextTime, "exactly the hook's 1.0");

            script.Act = false;
            r = s.Submit(Command.Wait()); // t2: hook declines → R-018 (adjacent hero)
            Assert.AreEqual(2, script.Calls.Count);
            Assert.Greater(Qa008.Of<AttackResolvedEvent>(r.Events).Count, 0, "an R-018 attack");
            Assert.AreEqual(Qa008.T(3), c.NextTime);
        }

        [Test]
        public void R026_ScriptedActionHookIsCalledEvenWhenTheBossSeesNobody()
        {
            var script = new Qa008BossScript { Act = true };
            ScenarioBuilder b = Qa008.Builder(r => r.Boss = script);
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 16, 1).Hunting(10, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(1, script.Calls.Count);
            Assert.AreEqual(new Pos(16, 1), Qa008.C(s, boss).Pos, "the hook acted, no step toward the last seen cell");
            Assert.AreEqual(0, Qa008.StepsOf(r, boss.Id).Count);
        }

        [Test]
        public void R017_HuntingBossHit_NoStateEvent_LastSeenKept()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 16, 1).Hunting(10, 1).Next(3);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = Qa008.C(s, boss);

            w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Attack, w.Hero, "bump", false);
            List<GameEvent> ev = Qa008.Drain(s);

            Assert.AreEqual(0, Qa008.Of<AiStateChangedEvent>(ev).Count);
            Assert.AreEqual(new Pos(10, 1), c.LastSeen);
            Assert.AreEqual(Qa008.T(3), c.NextTime);
        }
    }
}
