using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Rules.Boss;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Rules.Boss
{
    /// <summary>AD-23 / IC-08 / IC-10h: the boss install marks itself and puts in P10's objects (only P10's names and objects
    /// are asserted — never whole lists).</summary>
    public class BossInstallTests
    {
        [Test]
        public void AD23_DefaultRulesMarkBoss()
        {
            CollectionAssert.Contains(RuleSetFactory.CreateDefault().InstalledModules, "boss");
        }

        [Test]
        public void IC10h_SlotListenerStatSourceAndSummonEffectAreRegistered()
        {
            RuleSet r = RuleSetFactory.CreateDefault();

            Assert.IsTrue(r.Boss is BossRules);
            Assert.IsTrue(r.SubCatalogs.Contains((IBehaviourCatalog)r.Boss));
            IDamageListener phase = r.DamageListeners.Single(l => l is BossPhaseListener);
            Assert.AreEqual(300, phase.Order);
            Assert.AreEqual(RuleOrder.BossPhase, phase.Order);
            IStatModifierSource atk = r.StatSources.Single(s => s is BossPhaseStatSource);
            Assert.AreEqual(710, atk.Order);
            Assert.AreEqual(StatStage.StatusMul, atk.Stage);
            Assert.IsTrue(r.MoveEffects["summon"] is SummonMoveEffect);
        }

        [Test]
        public void IC10h_BothScriptsAreRegisteredUnderTheirSpeciesIds()
        {
            var b = new BossRules();
            Assert.AreEqual("moundmother", b.Find("moundmother").SpeciesId);
            Assert.AreEqual("bellcrab", b.Find("bellcrab").SpeciesId);
            Assert.IsNull(b.Find("clodpup"));
            Assert.IsNull(b.Find(null));
            Assert.IsTrue(b.Has(BehaviourKind.BossScript, "bellcrab"));
            Assert.IsFalse(b.Has(BehaviourKind.MoveEffect, "bellcrab"));
        }

        /// <summary>Every boss script id and the "summon" move effect of the content are registered (ContentValidator).</summary>
        [Test]
        public void TheDefaultRuleSetValidatesBossScriptsAndEveryMoveEffect()
        {
            CollectionAssert.IsEmpty(ContentValidator.ValidateBehaviours(TestContent.Db, RuleSetFactory.CreateDefault(),
                BehaviourKind.BossScript, BehaviourKind.MoveEffect));
        }
    }
}
