using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.State
{
    public class RuleSetTests
    {
        private sealed class FakeSource : IStatModifierSource
        {
            internal FakeSource(int order, string tag)
            {
                Order = order;
                Tag = tag;
            }

            public int Order { get; }
            public string Tag { get; }
            public StatStage Stage => StatStage.Knot;
            public int AddFor(World w, Creature c, StatKind stat) => 0;
            public int PercentFor(World w, Creature c, StatKind stat) => 100;
        }

        private sealed class FakePhase : ITimePhase
        {
            internal FakePhase(int order) { Order = order; }
            public int Order { get; }
            public GameTime? NextTime(World w, GameTime after) => null;
            public void Run(World w, GameTime t) { }
        }

        private sealed class FakeCatalog : IBehaviourCatalog
        {
            public bool Has(BehaviourKind kind, string id) => kind == BehaviourKind.TrapEffect && id == "trap_spike";
        }

        private sealed class FakeGrowth : IGrowthRules
        {
            public void GiveExp(World w, Creature member, int amount) { }
            public void ProcessLearnQueue(World w) { }
        }

        private sealed class FakeHandler : ICommandHandler
        {
            public RejectReason Validate(World w, Command c) => RejectReason.None;
            public void Execute(World w, Command c) { }
        }

        [Test]
        public void IC08_CreateBareHasNullSlotsAndEmptyLists()
        {
            RuleSet r = RuleSet.CreateBare();
            Assert.IsFalse(r.Frozen);
            Assert.IsNotNull(r.Combat);
            Assert.IsNotNull(r.Status);
            Assert.IsNotNull(r.Floors);
            Assert.IsNotNull(r.Growth);
            Assert.IsNotNull(r.Reviver);
            Assert.IsNotNull(r.Boss);
            Assert.AreEqual(0, r.TimePhases.Count);
            Assert.AreEqual(0, r.StatSources.Count);
            Assert.AreEqual(0, r.MovementListeners.Count);
            Assert.AreEqual(0, r.DamageListeners.Count);
            Assert.AreEqual(0, r.KillRewards.Count);
            Assert.AreEqual(0, r.CommandHandlers.Count);
            Assert.AreEqual(0, r.Brains.Count);
            Assert.AreEqual(0, r.MoveEffects.Count);
            Assert.AreEqual(0, r.ItemEffects.Count);
            Assert.AreEqual(0, r.SubCatalogs.Count);
            Assert.AreEqual(0, r.InstalledModules.Count);
        }

        [Test]
        public void AD31_NullGrowthGiveExpThrowsAndQueueIsNoOp()
        {
            World w = StateFixtures.WithRoom(5, 5);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            var ex = Assert.Throws<InvalidOperationException>(() => w.Rules.Growth.GiveExp(w, hero, 10));
            StringAssert.Contains("growth not installed", ex.Message);
            // Review W4: a non-empty queue, so a Null implementation that dequeued or started a choice would be caught.
            w.Pending.EnqueueLearn(new LearnRequest(hero.Id, "cinder_nip"));
            string before = WorldJson.Encode(w);
            w.Rules.Growth.ProcessLearnQueue(w);
            Assert.AreEqual(1, w.Pending.LearnQueue.Count);
            Assert.IsFalse(w.Pending.LearnWaiting);
            Assert.AreEqual(before, WorldJson.Encode(w));
        }

        [Test]
        public void AD31_GrowthSlotAcceptsAFakeBeforeFreeze()
        {
            RuleSet r = RuleSet.CreateBare();
            var fake = new FakeGrowth();
            r.Growth = fake;
            r.Freeze();
            Assert.AreSame(fake, r.Growth);
        }

        [Test]
        public void IC08_NullCombatBumpThrowsDamageOnlyLowersHpHealCaps()
        {
            World w = StateFixtures.WithRoom(5, 5);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            Creature wild = StateFixtures.Put(w, "clodpup", 1, Side.Wild, 2, 1);
            var ex = Assert.Throws<InvalidOperationException>(() => w.Rules.Combat.Bump(w, hero, wild));
            StringAssert.Contains("combat not installed", ex.Message);

            w.Rules.Combat.ApplyDamage(w, wild, 5, HpCause.Attack, hero, "bump", false);
            Assert.AreEqual(11, wild.Hp, "16 − 5");
            w.Rules.Combat.ApplyDamage(w, wild, 50, HpCause.Attack, hero, "bump", false);
            Assert.AreEqual(0, wild.Hp, "floored at 0, no faint handling");
            Assert.AreSame(wild, w.Get(wild.Id), "still in the world");
            Assert.AreEqual(0, w.PendingEvents.Count, "no events");

            w.Rules.Combat.Heal(w, wild, 100, HpCause.Heal);
            Assert.AreEqual(16, wild.Hp, "healed up to max HP");
            Assert.DoesNotThrow(() => w.Rules.Combat.ResolvePendingFaints(w));
        }

        [Test]
        public void IC08_NullStatusOnlyAddsInstances()
        {
            World w = StateFixtures.WithRoom(5, 5);
            w.SetNow(GameTime.FromTurns(2));
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            IStatusRules s = w.Rules.Status;
            // Null status does not judge immunity: sparknut is fire and would be burn-immune under R-009.
            Assert.AreEqual(StatusApplyResult.Applied, s.Apply(w, hero, "burn", 3, null));
            Assert.AreEqual(StatusApplyResult.Applied, s.Apply(w, hero, "dazed", 2, null));
            Assert.AreEqual(StatusApplyResult.Applied, s.Apply(w, hero, "empowered", 4, null));
            Assert.AreEqual(3, hero.Statuses.Count);
            Assert.AreEqual("burn", hero.Statuses[0].StatusId);
            Assert.AreEqual(GameTime.FromTurns(2), hero.Statuses[0].AppliedAt);
            Assert.AreEqual(3, hero.Statuses[0].Duration);
            Assert.AreEqual(0, hero.Statuses[1].Duration, "dazed counts actions");
            Assert.AreEqual(2, hero.Statuses[1].ActionsLeft);
            Assert.AreEqual(StatusApplyResult.Restarted, s.Apply(w, hero, "burn", 1, null));
            Assert.AreEqual(1, hero.FindStatus("burn").Duration);

            Assert.IsFalse(s.ConsumeForcedWait(w, hero));
            Assert.AreEqual(100, s.CostPercent(w, hero, ActionKind.Move));
            Assert.IsFalse(s.IsImmune(w, hero, "burn"));

            s.RemoveAllBad(w, hero, RemoveReason.Item);
            Assert.AreEqual(1, hero.Statuses.Count);
            Assert.IsTrue(hero.HasStatus("empowered"));
            s.Remove(w, hero, "empowered", RemoveReason.Expired);
            Assert.AreEqual(0, hero.Statuses.Count);
            s.Apply(w, hero, "regrowth", 2, null);
            s.RemoveAll(w, hero, RemoveReason.Revive);
            Assert.AreEqual(0, hero.Statuses.Count);
        }

        [Test]
        public void IC08_BareFloorsReviverBossDefaults()
        {
            World w = StateFixtures.WithRoom(5, 5);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            Assert.DoesNotThrow(() => w.Rules.Floors.SetupRun(w));
            Assert.Throws<InvalidOperationException>(() => w.Rules.Floors.Build(w, 1));
            Assert.IsFalse(w.Rules.Reviver.TryRevive(w, hero));
            Assert.IsFalse(w.Rules.Boss.TryScriptedAction(w, hero));
            Assert.DoesNotThrow(() => w.Rules.Boss.OnDefeated(w, hero, null));
        }

        [Test]
        public void IC08_FreezeStableSortsListsByOrder()
        {
            RuleSet r = RuleSet.CreateBare();
            var s700 = new FakeSource(700, "mul");
            var s500a = new FakeSource(500, "a");
            var s500b = new FakeSource(500, "b");
            var s400 = new FakeSource(400, "knot");
            r.StatSources.Add(s700);
            r.StatSources.Add(s500a);
            r.StatSources.Add(s500b);
            r.StatSources.Add(s400);
            r.TimePhases.Add(new FakePhase(RuleOrder.Respawn));
            r.TimePhases.Add(new FakePhase(RuleOrder.StatusTicks));
            r.Freeze();
            Assert.IsTrue(r.Frozen);
            CollectionAssert.AreEqual(new IStatModifierSource[] { s400, s500a, s500b, s700 }, new List<IStatModifierSource>(r.StatSources));
            Assert.AreEqual(RuleOrder.StatusTicks, r.TimePhases[0].Order);
            Assert.AreEqual(RuleOrder.Respawn, r.TimePhases[1].Order);
        }

        [Test]
        public void IC08_FrozenRuleSetRejectsEveryChange()
        {
            RuleSet r = RuleSet.CreateBare();
            r.Freeze();
            Assert.Throws<InvalidOperationException>(() => r.StatSources.Add(new FakeSource(1, "x")));
            Assert.Throws<InvalidOperationException>(() => r.TimePhases.Add(new FakePhase(1)));
            Assert.Throws<InvalidOperationException>(() => r.MovementListeners.Clear());
            Assert.Throws<InvalidOperationException>(() => r.CommandHandlers.Add(CommandKind.Wait, new FakeHandler()));
            Assert.Throws<InvalidOperationException>(() => r.Brains["wild"] = null);
            Assert.Throws<InvalidOperationException>(() => r.SubCatalogs.Add(new FakeCatalog()));
            Assert.Throws<InvalidOperationException>(() => r.Growth = new FakeGrowth());
            Assert.Throws<InvalidOperationException>(() => r.MarkInstalled("session"));
            Assert.DoesNotThrow(() => r.Freeze(), "freezing twice is a no-op");
        }

        [Test]
        public void AD23_MarkInstalledKeepsOrderAndRejectsDuplicates()
        {
            RuleSet r = RuleSet.CreateBare();
            r.MarkInstalled("session");
            r.MarkInstalled("combat");
            CollectionAssert.AreEqual(new[] { "session", "combat" }, new List<string>(r.InstalledModules));
            Assert.Throws<InvalidOperationException>(() => r.MarkInstalled("session"));
            r.Freeze();
            CollectionAssert.AreEqual(new[] { "session", "combat" }, new List<string>(r.InstalledModules));
        }

        [Test]
        public void IC08_HasChecksRegistriesAndSubCatalogs()
        {
            RuleSet r = RuleSet.CreateBare();
            Assert.IsFalse(r.Has(BehaviourKind.TrapEffect, "trap_spike"));
            r.SubCatalogs.Add(new FakeCatalog());
            Assert.IsTrue(r.Has(BehaviourKind.TrapEffect, "trap_spike"));
            Assert.IsFalse(r.Has(BehaviourKind.MoveEffect, "status"));
            Assert.IsFalse(r.Has(BehaviourKind.MoveEffect, null));
        }

        [Test]
        public void IC08_SlotsRejectNull()
        {
            RuleSet r = RuleSet.CreateBare();
            Assert.Throws<ArgumentNullException>(() => r.Combat = null);
            Assert.Throws<ArgumentNullException>(() => r.Growth = null);
        }

        [Test]
        public void IC08_RuleOrderConstants()
        {
            // IC-08 Order table (R-002 ① (a)~(d), R-005 stages 4~7, listeners).
            Assert.AreEqual(100, RuleOrder.StatusTicks);
            Assert.AreEqual(200, RuleOrder.Regen);
            Assert.AreEqual(300, RuleOrder.Light);
            Assert.AreEqual(400, RuleOrder.Respawn);
            Assert.AreEqual(450, RuleOrder.FocusCount);
            Assert.AreEqual(400, RuleOrder.Knot);
            Assert.AreEqual(500, RuleOrder.Terrain);
            Assert.AreEqual(600, RuleOrder.StatusAdd);
            Assert.AreEqual(700, RuleOrder.StatusMul);
            Assert.AreEqual(710, RuleOrder.BossPhaseMul);
            Assert.AreEqual(100, RuleOrder.Trap);
            Assert.AreEqual(200, RuleOrder.Shrine);
            Assert.AreEqual(300, RuleOrder.ManualDiscovery);
            Assert.AreEqual(100, RuleOrder.StatusOnDamage);
            Assert.AreEqual(200, RuleOrder.AiOnDamage);
            Assert.AreEqual(300, RuleOrder.BossPhase);
            Assert.AreEqual(100, RuleOrder.Exp);
            Assert.AreEqual(200, RuleOrder.Drop);
            Assert.AreEqual(4, (int)StatStage.Knot);
            Assert.AreEqual(7, (int)StatStage.StatusMul);
        }
    }
}
