using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Rules.Items;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Rules.Items
{
    /// <summary>AD-23 / IC-08 / IC-10g: the items install marks itself and puts in P09's objects; every item behaviour id of the
    /// content is registered (only P09's names and objects are asserted — never whole lists).</summary>
    public class ItemsInstallTests
    {
        [Test]
        public void AD23_DefaultRulesMarkItems()
        {
            CollectionAssert.Contains(RuleSetFactory.CreateDefault().InstalledModules, "items");
        }

        [Test]
        public void IC10g_KnotSourceAndHandlersAreRegistered()
        {
            RuleSet r = RuleSetFactory.CreateDefault();

            IStatModifierSource knot = r.StatSources.Single(s => s is KnotStatSource);
            Assert.AreEqual(RuleOrder.Knot, knot.Order);
            Assert.AreEqual(400, knot.Order);
            Assert.AreEqual(StatStage.Knot, knot.Stage);
            Assert.IsTrue(r.CommandHandlers[CommandKind.Throw] is ThrowHandler);
            Assert.IsTrue(r.CommandHandlers[CommandKind.Equip] is EquipHandler);
            Assert.IsTrue(r.CommandHandlers[CommandKind.Unequip] is UnequipHandler);
        }

        /// <summary>"아이템·함정 행동 ID 전부 등록": every dew, charm, fruit and ribbon has an ItemEffect (ContentValidator).</summary>
        [Test]
        public void EveryUsableItemHasARegisteredEffect()
        {
            RuleSet r = RuleSetFactory.CreateDefault();

            CollectionAssert.IsEmpty(ContentValidator.ValidateBehaviours(TestContent.Db, r, BehaviourKind.ItemEffect));
            foreach (ItemDef it in TestContent.Db.ItemList)
            {
                bool usable = it.Category == ItemCategory.Dew || it.Category == ItemCategory.Charm
                              || it.Category == ItemCategory.Fruit || it.Category == ItemCategory.Ribbon;
                Assert.AreEqual(usable, r.ItemEffects.ContainsKey(it.Id), it.Id);
            }
        }

        /// <summary>The two kinds P09 owns (the boss "summon" move effect is P10's).</summary>
        [Test]
        public void TheDefaultRuleSetValidatesItemAndTrapBehaviours()
        {
            CollectionAssert.IsEmpty(ContentValidator.ValidateBehaviours(TestContent.Db, RuleSetFactory.CreateDefault(),
                BehaviourKind.ItemEffect, BehaviourKind.TrapEffect));
        }
    }
}
