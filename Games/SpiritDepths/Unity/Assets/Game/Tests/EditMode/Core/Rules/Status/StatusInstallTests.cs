using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Tests.Rules.Combat;

namespace SpiritDepths.Tests.Rules.Status
{
    /// <summary>AD-23 install marker, the objects StatusInstall adds, the eleven registered behaviours (ValidateBehaviours)
    /// and their R-009 flags.</summary>
    public class StatusInstallTests
    {
        [Test]
        public void AD23_StatusIsInstalledWithItsPhaseSourcesListenerAndCatalog()
        {
            RuleSet r = RuleSetFactory.CreateDefault();
            CollectionAssert.Contains(r.InstalledModules, "status");
            var rules = r.Status as StatusRules;
            Assert.IsNotNull(rules);
            CollectionAssert.Contains(r.SubCatalogs, rules);
            int phases = 0, add = 0, mul = 0, listeners = 0;
            foreach (ITimePhase p in r.TimePhases)
            {
                if (p is StatusTickPhase)
                {
                    phases++;
                    Assert.AreEqual(RuleOrder.StatusTicks, p.Order);
                }
            }
            foreach (IStatModifierSource s in r.StatSources)
            {
                if (!(s is StatusStatSource)) continue;
                if (s.Stage == StatStage.StatusAdd && s.Order == RuleOrder.StatusAdd) add++;
                if (s.Stage == StatStage.StatusMul && s.Order == RuleOrder.StatusMul) mul++;
            }
            foreach (IDamageListener l in r.DamageListeners)
            {
                if (l is StatusDamageListener && l.Order == RuleOrder.StatusOnDamage) listeners++;
            }
            Assert.AreEqual(1, phases);
            Assert.AreEqual(1, add);
            Assert.AreEqual(1, mul);
            Assert.AreEqual(1, listeners);
        }

        [Test]
        public void DS16_EveryContentStatusHasARegisteredBehaviour()
        {
            IReadOnlyList<ContentError> errors =
                ContentValidator.ValidateBehaviours(BattleFixtures.Db, RuleSetFactory.CreateDefault(), BehaviourKind.StatusBehaviour);
            Assert.AreEqual(0, errors.Count, errors.Count > 0 ? errors[0].ToString() : "");
            Assert.AreEqual(11, BattleFixtures.Db.StatusList.Count);
        }

        [TestCase("burn", false, false, false, false)]
        [TestCase("icebound", true, false, false, false)]
        [TestCase("soaked", false, false, false, false)]
        [TestCase("dazed", false, true, false, true)]
        [TestCase("slowed", false, false, false, false)]
        [TestCase("asleep", false, true, true, true)]
        [TestCase("empowered", false, false, false, false)]
        [TestCase("guarded", false, false, false, false)]
        [TestCase("hasted", false, false, false, false)]
        [TestCase("regrowth", false, false, false, false)]
        [TestCase("scared", false, false, false, false)]
        public void R009_BehaviourFlags(string id, bool blocksMove, bool forcesWait, bool removedByDamage, bool alwaysHit)
        {
            IStatusBehaviour b = new StatusRules().Behaviour(id);
            Assert.IsNotNull(b);
            Assert.AreEqual(id, b.Id);
            Assert.AreEqual(blocksMove, b.BlocksMove);
            Assert.AreEqual(forcesWait, b.ForcesWait);
            Assert.AreEqual(removedByDamage, b.RemovedByDamage);
            Assert.AreEqual(alwaysHit, b.MakesTargetAlwaysHit);
        }

        [Test]
        public void IC10b_TheRegistryRejectsDuplicatesAndAnswersOnlyStatusBehaviours()
        {
            var rules = new StatusRules();
            Assert.IsTrue(rules.Has(BehaviourKind.StatusBehaviour, "burn"));
            Assert.IsFalse(rules.Has(BehaviourKind.MoveEffect, "burn"));
            Assert.IsFalse(rules.Has(BehaviourKind.StatusBehaviour, "no_such"));
            Assert.IsNull(rules.Behaviour("no_such"));
            IStatusBehaviour burn = rules.Behaviour("burn");
            Assert.Throws<System.ArgumentException>(() => new StatusRules(new[] { burn, burn }));
        }
    }
}
