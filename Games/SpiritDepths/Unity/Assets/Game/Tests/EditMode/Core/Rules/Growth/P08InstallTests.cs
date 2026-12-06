using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Rules.Growth;
using SpiritDepths.Core.Rules.Inventory;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;

namespace SpiritDepths.Tests.Rules.Growth
{
    /// <summary>
    /// AD-23 / IC-08: the three P08 install partials mark themselves and put in the same objects the test fixture uses
    /// (<see cref="GrowthFixtures"/>). Only P08's own names and objects are asserted — never the whole list (IC-08).
    /// </summary>
    public class P08InstallTests
    {
        [Test]
        public void AD23_DefaultRulesMarkGrowthRecruitAndInventory()
        {
            RuleSet r = RuleSetFactory.CreateDefault();
            CollectionAssert.Contains(r.InstalledModules, "growth");
            CollectionAssert.Contains(r.InstalledModules, "recruit");
            CollectionAssert.Contains(r.InstalledModules, "inventory");
        }

        [Test]
        public void AD31_TheDefaultGrowthSlotIsGrowthSlotAndTheExpRewardRunsAt100()
        {
            RuleSet r = RuleSetFactory.CreateDefault();
            Assert.IsTrue(r.Growth is GrowthSlot);
            IKillReward exp = r.KillRewards.FirstOrDefault(k => k is ExpReward);
            Assert.IsNotNull(exp);
            Assert.AreEqual(RuleOrder.Exp, exp.Order);
            Assert.AreEqual(100, exp.Order);
        }

        [Test]
        public void IC08_P08CommandHandlersAndTheRibbonEffectAreRegistered()
        {
            RuleSet r = RuleSetFactory.CreateDefault();
            Assert.IsTrue(r.CommandHandlers[CommandKind.LearnChoice] is LearnChoiceHandler);
            Assert.IsTrue(r.CommandHandlers[CommandKind.Release] is ReleaseHandler);
            Assert.IsTrue(r.CommandHandlers[CommandKind.PickUp] is PickUpHandler);
            Assert.IsTrue(r.CommandHandlers[CommandKind.Drop] is DropHandler);
            Assert.IsTrue(r.CommandHandlers[CommandKind.UseItem] is UseItemHandler);
            Assert.IsTrue(r.CommandHandlers[CommandKind.ChooseItemTarget] is ChooseItemTargetHandler);
            Assert.IsTrue(r.ItemEffects["bond_ribbon"] is RibbonEffect);
        }

        /// <summary>AD-31: with the default rules, Exp(파티원, n) is the real R-012 (no more "growth not installed").</summary>
        [Test]
        public void AD31_TestingGiveExpUsesTheInstalledGrowthRules()
        {
            var b = new ScenarioBuilder(GrowthFixtures.Db);
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            var s = b.Build();
            s.Testing.GiveExp(hero.Id, 10);
            Assert.AreEqual(2, s.World.Get(hero.Id).Level);
        }
    }
}
