using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Combat
{
    /// <summary>
    /// ARCHITECTURE §4.3 damage/faint order (DamageListeners → deferred faints in target order → IReviver / KillRewards /
    /// IBossRules), AD-35 (structured death cause only: rules call World.EndInDefeat; the Session makes the sentence and the
    /// single RunEnded), F-001 AC-08 (allies falling is not a defeat; final allies) and F-008 AC-07 (a fallen ally's knot).
    /// Rule-direct tests call the combat slot on a built world (internal access, AD-21: the deferred-faint list and the
    /// structured record are not reachable through the public API).
    /// </summary>
    public class FaintTests
    {
        private sealed class RecordingListener : IDamageListener
        {
            private readonly List<string> _log;
            private readonly string _name;

            internal RecordingListener(string name, int order, List<string> log)
            {
                _name = name;
                Order = order;
                _log = log;
            }

            public int Order { get; }

            public void OnDamaged(World w, Creature target, int amount, Creature source, HpCause cause) =>
                _log.Add(_name + ":#" + target.Id + ":" + amount + ":hp" + target.Hp + ":" + cause + ":" + (source == null ? "-" : "#" + source.Id));
        }

        private sealed class RecordingReward : IKillReward
        {
            private readonly List<string> _log;
            private readonly string _name;

            internal RecordingReward(string name, int order, List<string> log)
            {
                _name = name;
                Order = order;
                _log = log;
            }

            public int Order { get; }

            public void OnWildFainted(World w, Creature wild, Creature killer) =>
                _log.Add(_name + ":#" + wild.Id + ":" + (killer == null ? "-" : "#" + killer.Id) + ":inWorld=" + (w.Get(wild.Id) != null));
        }

        private sealed class FakeReviver : IReviver
        {
            private readonly bool _revive;
            internal int Calls;

            internal FakeReviver(bool revive)
            {
                _revive = revive;
            }

            public bool TryRevive(World w, Creature hero)
            {
                Calls++;
                if (_revive) hero.Hp = 5;
                return _revive;
            }
        }

        private sealed class FakeBoss : IBossRules
        {
            internal readonly List<string> Defeated = new List<string>();

            public bool TryScriptedAction(World w, Creature boss) => false;

            public void OnDefeated(World w, Creature boss, Creature killer) =>
                Defeated.Add("#" + boss.Id + ":" + (killer == null ? "-" : "#" + killer.Id));
        }

        // ---- §4.3 order ----

        [Test]
        public void A43_DamageListenersRunInOrderAfterHpChangedAndBeforeTheFaint()
        {
            var log = new List<string>();
            ScenarioBuilder b = BattleFixtures.Builder(r =>
            {
                r.DamageListeners.Add(new RecordingListener("late", 250, log));
                r.DamageListeners.Add(new RecordingListener("early", 150, log));
            });
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Hp(3).Status("asleep", 3);
            GameSession s = b.Build();
            World w = s.World;
            Creature target = w.Get(wild.Id);
            w.Rules.Combat.ApplyDamage(w, target, 2, HpCause.Attack, w.Get(hero.Id), "bump", false);
            CollectionAssert.AreEqual(new[] { "early:#2:2:hp1:Attack:#1", "late:#2:2:hp1:Attack:#1" }, log);
            Assert.IsFalse(target.HasStatus("asleep"), "the status listener (Order 100) removed asleep");
            List<EventKind> kinds = BattleFixtures.RuleKinds(w.PendingEvents);
            CollectionAssert.AreEqual(new[] { EventKind.HpChanged, EventKind.StatusRemoved }, kinds);

            log.Clear();
            w.Rules.Combat.ApplyDamage(w, target, 5, HpCause.Attack, w.Get(hero.Id), "bump", false);
            CollectionAssert.AreEqual(new[] { "early:#2:1:hp0:Attack:#1", "late:#2:1:hp0:Attack:#1" }, log, "amount = HP actually lost");
            Assert.IsNull(w.Get(wild.Id), "an immediate faint removes the wild");
        }

        [Test]
        public void A43_AMultiTargetMoveResolvesFaintsAfterAllTargetsInTargetOrder()
        {
            var rewards = new List<string>();
            ScenarioBuilder b = BattleFixtures.Builder(r =>
            {
                r.KillRewards.Add(new RecordingReward("drop", 200, rewards));
                r.KillRewards.Add(new RecordingReward("exp", 100, rewards));
            });
            b.Room(5, 5);
            PutSpec hero = b.Hero("hearthtail", 9, 2, 2).Moves("ash_wave");
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 3, 2).Hp(1);  // distance 1, Id 2
            PutSpec c = b.Put("clodpup", 1, Side.Wild, 1, 1).Hp(1);  // distance 1, Id 3
            b.Roll(1, 100, 1, 100, 5); // both die: no effect rolls (R-008 ③ needs a living target) — the spare 5 stays
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1));
            List<EventKind> kinds = BattleFixtures.RuleKinds(r.Events);
            CollectionAssert.AreEqual(new[]
            {
                EventKind.MoveUsed,
                EventKind.AttackResolved, EventKind.HpChanged,
                EventKind.AttackResolved, EventKind.HpChanged,
                EventKind.CreatureFainted, EventKind.CreatureRemoved,
                EventKind.CreatureFainted, EventKind.CreatureRemoved,
            }, kinds);
            List<CreatureFaintedEvent> fainted = BattleFixtures.Events<CreatureFaintedEvent>(r.Events);
            Assert.AreEqual(a.Id, fainted[0].Id);
            Assert.AreEqual(c.Id, fainted[1].Id);
            Assert.AreEqual(HpCause.Attack, fainted[0].Cause);
            CollectionAssert.AreEqual(new[]
            {
                "exp:#2:#1:inWorld=False", "drop:#2:#1:inWorld=False",
                "exp:#3:#1:inWorld=False", "drop:#3:#1:inWorld=False",
            }, rewards, "KillRewards in Order, per faint in target order, killer = the user");
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "no burn roll for a fainted target");
            Assert.AreEqual(0, s.World.PendingFaints.Count);
        }

        [Test]
        public void A43_SummonsGetNoRewardsAndABossGoesToTheBossRules()
        {
            var rewards = new List<string>();
            var boss = new FakeBoss();
            ScenarioBuilder b = BattleFixtures.Builder(r =>
            {
                r.KillRewards.Add(new RecordingReward("exp", 100, rewards));
                r.Boss = boss;
            });
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 2, 2);
            PutSpec summon = b.Put("clodpup", 5, Side.Wild, 3, 2).Summon();
            PutSpec mother = b.Put("moundmother", 8, Side.Wild, 1, 2);
            GameSession s = b.Build();
            World w = s.World;
            w.Rules.Combat.ApplyDamage(w, w.Get(summon.Id), 999, HpCause.Attack, w.Get(hero.Id), "bump", false);
            w.Rules.Combat.ApplyDamage(w, w.Get(mother.Id), 999, HpCause.Attack, w.Get(hero.Id), "bump", false);
            Assert.IsEmpty(rewards);
            CollectionAssert.AreEqual(new[] { "#" + mother.Id + ":#" + hero.Id }, boss.Defeated);
            Assert.IsNull(w.Get(summon.Id));
            Assert.IsNull(w.Get(mother.Id));
        }

        [Test]
        public void A43_TheReviverIsAskedFirstAndASuccessfulReviveCancelsTheDefeat()
        {
            var reviver = new FakeReviver(true);
            ScenarioBuilder b = BattleFixtures.Builder(r => r.Reviver = reviver);
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;
            w.Rules.Combat.ApplyDamage(w, w.Get(hero.Id), 999, HpCause.Burn, null, null, false);
            Assert.AreEqual(1, reviver.Calls);
            Assert.IsFalse(w.Run.Ended);
            Assert.AreEqual(5, w.Get(hero.Id).Hp);
            Assert.AreEqual(0, BattleFixtures.Events<CreatureFaintedEvent>(w.PendingEvents).Count);

            var refuses = new FakeReviver(false);
            ScenarioBuilder b2 = BattleFixtures.Builder(r => r.Reviver = refuses);
            b2.Room(5, 5);
            b2.Hero("sparknut", 1, 1, 1);
            World w2 = b2.Build().World;
            w2.Rules.Combat.ApplyDamage(w2, w2.Hero, 999, HpCause.Burn, null, null, false);
            Assert.AreEqual(1, refuses.Calls);
            Assert.AreEqual(RunResult.Defeat, w2.Run.Result);
        }

        // ---- AD-35: rules only record ----

        [Test]
        public void AD35_AnImmediateHeroFaintRecordsTheStructuredCauseOnly()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 1, 2);
            World w = b.Build().World;
            w.Rules.Combat.ApplyDamage(w, w.Get(hero.Id), 999, HpCause.Attack, w.Get(wild.Id), "bump", false);
            Assert.AreEqual(RunResult.Defeat, w.Run.Result);
            Assert.IsTrue(w.Run.EndPending);
            Assert.AreEqual(HpCause.Attack, w.Run.PendingDeath.Cause);
            Assert.AreEqual("clodpup", w.Run.PendingDeath.SourceSpeciesId);
            Assert.AreEqual("bump", w.Run.PendingDeath.DetailId);
            Assert.IsNull(w.Run.DeathCause, "the sentence is the Session's");
            Assert.AreEqual(0, w.PendingFaints.Count);
            CollectionAssert.AreEqual(new[] { "puddlit" }, w.Run.FinalAllySpeciesIds);
            Assert.AreEqual(0, BattleFixtures.Events<RunEndedEvent>(w.PendingEvents).Count, "rules never emit RunEnded");
            CreatureFaintedEvent f = BattleFixtures.Events<CreatureFaintedEvent>(w.PendingEvents)[0];
            Assert.AreEqual(hero.Id, f.Id);
            Assert.AreEqual(HpCause.Attack, f.Cause);
            Assert.IsNotNull(w.Get(hero.Id), "the hero stays in the World");
        }

        [Test]
        public void AD35_ABurnTickFaintRecordsBurnWithoutSourceOrDetail()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("puddlit", 1, 1, 1);
            World w = b.Build().World;
            w.Rules.Combat.ApplyDamage(w, w.Hero, 999, HpCause.Burn, null, null, false);
            Assert.AreEqual(RunResult.Defeat, w.Run.Result);
            Assert.AreEqual(HpCause.Burn, w.Run.PendingDeath.Cause);
            Assert.IsNull(w.Run.PendingDeath.SourceSpeciesId);
            Assert.IsNull(w.Run.PendingDeath.DetailId);
        }

        [Test]
        public void AD35_ADeferredFaintWaitsInTheWorldListUntilResolved()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("frostcap", 1, Side.Wild, 2, 1);
            World w = b.Build().World;
            w.Rules.Combat.ApplyDamage(w, w.Get(hero.Id), 999, HpCause.Attack, w.Get(wild.Id), "frost_flick", true);
            Assert.IsFalse(w.Run.Ended, "deferred");
            Assert.AreEqual(1, w.PendingFaints.Count);
            Assert.AreEqual(hero.Id, w.PendingFaints[0].TargetId);
            Assert.AreEqual("frostcap", w.PendingFaints[0].SourceSpeciesId);
            Assert.AreEqual("frost_flick", w.PendingFaints[0].DetailId);
            w.Rules.Combat.ResolvePendingFaints(w);
            Assert.AreEqual(RunResult.Defeat, w.Run.Result);
            Assert.AreEqual("frost_flick", w.Run.PendingDeath.DetailId);
            Assert.AreEqual(0, w.PendingFaints.Count);
        }

        [Test]
        public void AD35_EntriesAfterTheHerosDefeatAreDropped()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("frostcap", 1, Side.Wild, 2, 1);
            World w = b.Build().World;
            w.Rules.Combat.ApplyDamage(w, w.Get(hero.Id), 999, HpCause.Attack, w.Get(wild.Id), "bump", true);
            w.Rules.Combat.ApplyDamage(w, w.Get(wild.Id), 999, HpCause.Attack, w.Get(hero.Id), "bump", true);
            Assert.AreEqual(2, w.PendingFaints.Count);
            w.Rules.Combat.ResolvePendingFaints(w);
            Assert.AreEqual(RunResult.Defeat, w.Run.Result);
            Assert.IsNotNull(w.Get(wild.Id), "the wild's faint was dropped (R-027: nothing after the end)");
            Assert.AreEqual(0, w.PendingFaints.Count);
        }

        [Test]
        public void AD35_AfterAVictoryTheHerosZeroHpChangesNothing()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;
            Assert.IsTrue(w.EndInVictory());
            w.Rules.Combat.ApplyDamage(w, w.Hero, 999, HpCause.Burn, null, null, false);
            Assert.AreEqual(RunResult.Victory, w.Run.Result);
            Assert.IsNull(w.Run.PendingDeath);
            Assert.AreEqual(0, BattleFixtures.Events<CreatureFaintedEvent>(w.PendingEvents).Count);
        }

        [Test]
        public void AD35_ThroughTheSessionABumpDeathReadsClodpupBasicAttack()
        {
            ScenarioBuilder b = BattleFixtures.Builder(r => r.Brains["wild"] = new BumpHeroBrain());
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Moves();
            GameSession s = b.Build();
            s.Testing.Roll(1, 100); // the wild's bump: 90 + 3×(4−6) = 84 ≥ 1
            StepResult r = s.Submit(Command.Wait());
            AssertDefeat(s, r, "흙강아지 · 기본 공격");
            BattleFixtures.AssertRejected(s, Command.Move(Dir.E), RejectReason.RunEnded);
        }

        [Test]
        public void AD35_ThroughTheSessionAMoveDeathNamesTheMove()
        {
            ScenarioBuilder b = BattleFixtures.Builder(r => r.Brains["wild"] = new MoveAtHeroBrain("mud_toss"));
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            b.Put("clodpup", 1, Side.Wild, 3, 1).Ai(WildAiState.Hunting).Moves("mud_toss");
            GameSession s = b.Build();
            s.Testing.Roll(1, 100, 5); // hit, V; the hero is at 0 → no slowed roll, the spare 5 stays
            StepResult r = s.Submit(Command.Wait());
            AssertDefeat(s, r, "흙강아지 · 진흙 경단");
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "no effect roll on the fainted hero");
        }

        [Test]
        public void AD35_ThroughTheSessionABurnDeathReadsBurn()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("puddlit", 1, 1, 1).Hp(1).Status("burn", 2); // C-03: not fire
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            AssertDefeat(s, r, "그을음");
        }

        private static void AssertDefeat(GameSession s, StepResult r, string cause)
        {
            List<RunEndedEvent> ended = BattleFixtures.Events<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count, "exactly one RunEnded");
            Assert.AreEqual(RunResult.Defeat, ended[0].Result);
            Assert.AreEqual(cause, ended[0].Cause);
            Assert.AreEqual(cause, s.World.Run.DeathCause);
            Assert.AreEqual(SessionState.RunEnded, s.State);
            Assert.IsFalse(s.World.Run.EndPending);
            Assert.AreEqual(0, s.World.PendingFaints.Count);
            List<EventKind> kinds = BattleFixtures.RuleKinds(r.Events);
            Assert.AreEqual(EventKind.RunEnded, kinds[kinds.Count - 1]);
            Assert.AreEqual(1, BattleFixtures.Events<CreatureFaintedEvent>(r.Events).Count);
        }

        // ---- F-001 AC-08, F-008 AC-07 ----

        [Test]
        public void F001_AC08_BothAlliesFallingIsNotADefeatAndTheFinalAlliesAreNone()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("puddlit", 1, 1, 1).Hp(1);
            b.Put("clodpup", 1, Side.Ally, 2, 1).Hp(1).Next(50).Status("burn", 1);
            b.Put("frostbun", 1, Side.Ally, 1, 2).Hp(1).Next(50).Status("burn", 1);
            b.ApplyAt(3, hero, "burn", 1);
            GameSession s = b.Build();
            s.Submit(Command.Wait()); // time 1: both allies' burn ticks
            Assert.AreEqual(0, s.World.Allies.Count);
            Assert.IsFalse(s.World.Run.Ended, "allies falling is not a defeat");
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            s.Testing.WaitUntil(10);
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual(0, s.World.Run.FinalAllySpeciesIds.Count, "결과의 마지막 동료 = 없음");
        }

        [Test]
        public void F001_AC08_TheFinalAllyIsTheOneInThePartyWhenTheRunEnds()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("puddlit", 1, 1, 1).Hp(1);
            b.Put("frostbun", 1, Side.Ally, 1, 2).Hp(1).Next(50).Status("burn", 1);
            b.Put("clodpup", 1, Side.Ally, 2, 1).Next(50);
            b.ApplyAt(3, hero, "burn", 1);
            GameSession s = b.Build();
            s.Testing.WaitUntil(10);
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            CollectionAssert.AreEqual(new[] { "clodpup" }, s.World.Run.FinalAllySpeciesIds);
        }

        [Test]
        public void F008_AC07_AFallenAllyLeavesThePartyAndDropsItsKnot()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 2).Hp(1).Next(50).Knot("nimble_knot").Status("burn", 1);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Wait());
            Assert.IsNull(s.World.Get(ally.Id));
            Assert.AreEqual(0, s.World.Allies.Count);
            CollectionAssert.DoesNotContain(s.World.Party.AllyIds, ally.Id);
            ItemPile pile = s.World.Floor.PileAt(new Pos(3, 2));
            Assert.IsNotNull(pile);
            Assert.AreEqual("nimble_knot", pile.Top.ItemId);
            ItemPlacedEvent placed = BattleFixtures.Events<ItemPlacedEvent>(r.Events)[0];
            Assert.AreEqual(PlaceReason.KnotFall, placed.Reason);
            CreatureFaintedEvent f = BattleFixtures.Events<CreatureFaintedEvent>(r.Events)[0];
            Assert.AreEqual(Side.Ally, f.Side);
            Assert.AreEqual(HpCause.Burn, f.Cause);
            Assert.IsFalse(s.World.Run.Ended);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        [Test]
        public void R016_AFocusOnAFallenWildIsReleased()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1);
            World w = b.Build().World;
            w.Party.FocusId = wild.Id; // internal: the Focus command is P06's
            w.Rules.Combat.ApplyDamage(w, w.Get(wild.Id), 999, HpCause.Attack, w.Get(hero.Id), "bump", false);
            Assert.IsNull(w.Party.FocusId);
            Assert.AreEqual(1, BattleFixtures.Events<FocusChangedEvent>(w.PendingEvents).Count);
        }
    }
}
