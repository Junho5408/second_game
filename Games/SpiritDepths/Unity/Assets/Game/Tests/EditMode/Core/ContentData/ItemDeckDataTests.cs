using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>item_decks.json against CONTENT §9 and R-024.</summary>
    public class ItemDeckDataTests
    {
        [Test]
        public void Content9_CategoryDeckSumsTo14()
        {
            // §9 / F-015 AC-05 (SPIRITDEPTHS-043): fruit weight 1 → the category deck is 14 cards.
            ItemDecksDef d = TestContent.Db.ItemDecks;
            Assert.AreEqual("dew 6, charm 5, fruit 1, ribbon 1, knot 1", ContentDataFormat.Deck(d.CategoryDeck));
            Assert.AreEqual(14, ContentDataFormat.DeckSum(d.CategoryDeck));
        }

        [TestCase(0, ItemCategory.Dew, "dew_heal 4, dew_cleanse 2, dew_haste 2, dew_insight 1, dew_cinder 2, dew_slumber 2")]
        [TestCase(1, ItemCategory.Charm, "charm_map 3, charm_identify 3, charm_blink 2, charm_dread 2, charm_lure 2")]
        [TestCase(2, ItemCategory.Fruit, "small_glow_fruit 3, glow_fruit 1")]
        [TestCase(3, ItemCategory.Ribbon, "bond_ribbon 1")]
        [TestCase(4, ItemCategory.Knot, "sturdy_knot 1, nimble_knot 1, resonance_knot 1")]
        public void Content9_KindDeck(int index, ItemCategory category, string kinds)
        {
            ItemDecksDef d = TestContent.Db.ItemDecks;
            Assert.AreEqual(5, d.KindDecks.Count);
            Assert.AreEqual(category, d.KindDecks[index].Category);
            Assert.AreEqual(kinds, ContentDataFormat.Deck(d.KindDecks[index].Kinds));
        }

        [Test]
        public void R024_GuaranteeOnlyItemsAreInNoDeck()
        {
            foreach (KindDeckDef k in TestContent.Db.ItemDecks.KindDecks)
            {
                foreach (WeightedId w in k.Kinds)
                {
                    Assert.AreNotEqual("dew_sturdy", w.Id);
                    Assert.AreNotEqual("charm_temper", w.Id);
                    Assert.AreNotEqual("revival_lamp", w.Id);
                }
            }
        }

        // §9 (SPIRITDEPTHS-043): the floors 1–4 bundle holds only bond_ribbon 2 (its sturdy dew / tempering charm share moved
        // to the start bag); the floors 6–9 bundle is unchanged.
        [TestCase(0, "1 2 3 4", "bond_ribbon 2")]
        [TestCase(1, "6 7 8 9", "dew_sturdy 2, charm_temper 3, bond_ribbon 2")]
        public void Content9_GuaranteeBundle(int index, string floors, string items)
        {
            ItemDecksDef d = TestContent.Db.ItemDecks;
            Assert.AreEqual(2, d.Bundles.Count);
            Assert.AreEqual(floors, ContentDataFormat.Ints(d.Bundles[index].Floors));
            Assert.AreEqual(items, ContentDataFormat.Counts(d.Bundles[index].Items));
        }

        [Test]
        public void Content9_FloorFruitLampDropAndStartBag()
        {
            ItemDecksDef d = TestContent.Db.ItemDecks;
            Assert.AreEqual("glow_fruit", d.FloorFruitItemId);
            Assert.AreEqual("revival_lamp", d.LampItemId);
            Assert.AreEqual("2 3 4 6 7 8", ContentDataFormat.Ints(d.LampFloors));
            Assert.AreEqual(10, d.DropChancePct);
            Assert.AreEqual("bond_ribbon 1, small_glow_fruit 1, dew_sturdy 2, charm_temper 3", ContentDataFormat.Counts(d.StartBag));
        }

        [Test]
        public void Content9_RunTotalsOutsideTheDecks()
        {
            // §9: per run (decks excluded) 튼튼 이슬 5, 단련 부적 6, 인연 리본 6 (start 1 + bundles 4 + boss 1), 빛열매 9, 되살림 등잔 1.
            ContentDb db = TestContent.Db;
            int sturdy = 0, temper = 0, ribbon = 0, glow = 0;
            foreach (GuaranteeBundleDef b in db.ItemDecks.Bundles) Add(b.Items, ref sturdy, ref temper, ref ribbon, ref glow);
            Add(db.ItemDecks.StartBag, ref sturdy, ref temper, ref ribbon, ref glow);
            foreach (BossDef b in db.Bosses) Add(b.Reward, ref sturdy, ref temper, ref ribbon, ref glow);
            int normalFloors = 0;
            foreach (FloorDef f in db.Floors)
            {
                if (f.Kind == FloorKind.Normal) normalFloors++;
            }
            Assert.AreEqual("glow_fruit", db.ItemDecks.FloorFruitItemId);
            glow += normalFloors;
            Assert.AreEqual(new[] { 5, 6, 6, 9 }, new[] { sturdy, temper, ribbon, glow });
        }

        private static void Add(System.Collections.Generic.IReadOnlyList<ItemCount> items, ref int sturdy, ref int temper, ref int ribbon, ref int glow)
        {
            foreach (ItemCount c in items)
            {
                if (c.ItemId == "dew_sturdy") sturdy += c.Count;
                if (c.ItemId == "charm_temper") temper += c.Count;
                if (c.ItemId == "bond_ribbon") ribbon += c.Count;
                if (c.ItemId == "glow_fruit") glow += c.Count;
            }
        }
    }
}
