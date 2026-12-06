using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Rules.Survival;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Tests.Rules.Survival
{
    /// <summary>AD-23 / IC-08: the survival install marks itself and puts in its own objects (only P09's names and objects are
    /// asserted — never the whole list).</summary>
    public class SurvivalInstallTests
    {
        [Test]
        public void AD23_DefaultRulesMarkSurvival()
        {
            CollectionAssert.Contains(RuleSetFactory.CreateDefault().InstalledModules, "survival");
        }

        [Test]
        public void IC10g_RegenLightShrineAndTheFruitsAreRegisteredWithTheirOrders()
        {
            RuleSet r = RuleSetFactory.CreateDefault();

            ITimePhase regen = r.TimePhases.Single(p => p is RegenPhase);
            ITimePhase light = r.TimePhases.Single(p => p is LightPhase);
            Assert.AreEqual(RuleOrder.Regen, regen.Order);
            Assert.AreEqual(200, regen.Order);
            Assert.AreEqual(RuleOrder.Light, light.Order);
            Assert.AreEqual(300, light.Order);
            Assert.Less(r.TimePhases.IndexOf(regen), r.TimePhases.IndexOf(light), "R-002 ①: (b) regen before (c) light");
            IMovementListener shrine = r.MovementListeners.Single(l => l is ShrineListener);
            Assert.AreEqual(RuleOrder.Shrine, shrine.Order);
            Assert.IsTrue(r.ItemEffects["glow_fruit"] is FruitEffect);
            Assert.IsTrue(r.ItemEffects["small_glow_fruit"] is FruitEffect);
        }
    }
}
