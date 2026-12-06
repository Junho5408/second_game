using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>items.json (CONTENT §5.1–§5.3), traps.json (§5.4) and names.json (§6).</summary>
    public class ItemDataTests
    {
        // id, name, category, unidentified, params (sorted key=value)
        [TestCase("glow_fruit", "빛열매", "fruit", false, "light=200")]
        [TestCase("small_glow_fruit", "작은 빛열매", "fruit", false, "light=150")]
        [TestCase("bond_ribbon", "인연 리본", "ribbon", false, "")]
        [TestCase("revival_lamp", "되살림 등잔", "special", false, "hpPct=50")]
        [TestCase("sturdy_knot", "단단 매듭", "knot", false, "def=3")]
        [TestCase("nimble_knot", "날쌘 매듭", "knot", false, "agi=3")]
        [TestCase("resonance_knot", "공명 매듭", "knot", false, "stab=150")]
        [TestCase("dew_heal", "회복 이슬", "dew", true, "healPct=60")]
        [TestCase("dew_sturdy", "튼튼 이슬", "dew", true, "maxHp=6")]
        [TestCase("dew_cleanse", "정화 이슬", "dew", true, "")]
        [TestCase("dew_haste", "신속 이슬", "dew", true, "turns=10")]
        [TestCase("dew_insight", "깨달음 이슬", "dew", true, "")]
        [TestCase("dew_cinder", "불티 이슬", "dew", true, "drinkTurns=5, shatterTurns=4")]
        [TestCase("dew_slumber", "잠 이슬", "dew", true, "drinkTurns=6, shatterTurns=4")]
        [TestCase("charm_temper", "단련 부적", "charm", true, "atk=1, def=1")]
        [TestCase("charm_map", "지도 부적", "charm", true, "")]
        [TestCase("charm_identify", "감정 부적", "charm", true, "")]
        [TestCase("charm_blink", "순간이동 부적", "charm", true, "minWalk=10")]
        [TestCase("charm_dread", "위협 부적", "charm", true, "turns=8")]
        [TestCase("charm_lure", "부름 부적", "charm", true, "")]
        public void Content5_ItemRow(string id, string name, string category, bool unidentified, string parameters)
        {
            ItemDef i = TestContent.Db.Item(id);
            Assert.AreEqual(name, i.Name);
            Assert.AreEqual(category, i.Category.ToString().ToLowerInvariant());
            Assert.AreEqual(unidentified, i.Unidentified);
            Assert.AreEqual(20, i.StackMax, "R-022 stack 20");
            Assert.AreEqual(parameters, ContentDataFormat.Params(i.Params));
        }

        [Test]
        public void Content5_TwentyItemsInTableOrder()
        {
            var ids = new List<string>();
            foreach (ItemDef i in TestContent.Db.ItemList) ids.Add(i.Id);
            CollectionAssert.AreEqual(new[]
            {
                "glow_fruit", "small_glow_fruit", "bond_ribbon", "revival_lamp", "sturdy_knot", "nimble_knot", "resonance_knot",
                "dew_heal", "dew_sturdy", "dew_cleanse", "dew_haste", "dew_insight", "dew_cinder", "dew_slumber",
                "charm_temper", "charm_map", "charm_identify", "charm_blink", "charm_dread", "charm_lure",
            }, ids);
        }

        [Test]
        public void AD29_RevivalLampHpPctIsTheOnlySource()
        {
            Assert.AreEqual(50, TestContent.Db.Item("revival_lamp").Params["hpPct"]);
            foreach (string key in TestContent.Db.Balance.All.Keys)
            {
                string k = key.ToLowerInvariant();
                Assert.IsFalse(k.Contains("reviv") || k.Contains("lamp"), "balance must not repeat the lamp HP%: " + key);
            }
        }

        // id, name, params
        [TestCase("trap_spike", "가시 함정", "damagePct=15")]
        [TestCase("trap_bog", "늪 함정", "turns=4")]
        [TestCase("trap_alarm", "경보 함정", "")]
        [TestCase("trap_warp", "순간이동 함정", "")]
        public void Content5_4_TrapRow(string id, string name, string parameters)
        {
            TrapDef t = TestContent.Db.Trap(id);
            Assert.AreEqual(name, t.Name);
            Assert.AreEqual(parameters, ContentDataFormat.Params(t.Params));
        }

        [Test]
        public void Content5_4_FourTrapsInTableOrder()
        {
            var ids = new List<string>();
            foreach (TrapDef t in TestContent.Db.TrapList) ids.Add(t.Id);
            CollectionAssert.AreEqual(new[] { "trap_spike", "trap_bog", "trap_alarm", "trap_warp" }, ids);
        }

        [Test]
        public void Content6_DewColorPool()
        {
            var ids = new List<string>();
            var names = new List<string>();
            foreach (NamePoolEntry e in TestContent.Db.Names.DewColors)
            {
                ids.Add(e.Id);
                names.Add(e.Name);
                StringAssert.StartsWith("#", e.ColorHex);
                Assert.AreEqual(7, e.ColorHex.Length, e.Id);
            }
            CollectionAssert.AreEqual(new[] { "red", "orange", "yellow", "green", "blue", "purple", "white", "gray" }, ids);
            CollectionAssert.AreEqual(new[] { "붉은", "주황", "노란", "초록", "푸른", "보라", "하얀", "회색" }, names);
            var colors = new HashSet<string>();
            foreach (NamePoolEntry e in TestContent.Db.Names.DewColors) colors.Add(e.ColorHex);
            Assert.AreEqual(8, colors.Count, "every dew colour has its own icon colour");
        }

        [Test]
        public void Content6_CharmGlyphPool()
        {
            var ids = new List<string>();
            var names = new List<string>();
            foreach (NamePoolEntry e in TestContent.Db.Names.CharmGlyphs)
            {
                ids.Add(e.Id);
                names.Add(e.Name);
            }
            CollectionAssert.AreEqual(new[] { "star", "moon", "fish", "leaf", "snowflake", "key", "ring", "bird" }, ids);
            CollectionAssert.AreEqual(new[] { "별", "달", "물고기", "나뭇잎", "눈송이", "열쇠", "고리", "새" }, names);
        }

        [Test]
        public void Content6_PoolsCoverTheUnidentifiedKinds()
        {
            // §6: colours 8 → 7 assigned (7 dews), glyphs 8 → 6 assigned (6 charms).
            int dews = 0, charms = 0;
            foreach (ItemDef i in TestContent.Db.ItemList)
            {
                if (i.Category == ItemCategory.Dew) dews++;
                if (i.Category == ItemCategory.Charm) charms++;
            }
            Assert.AreEqual(7, dews);
            Assert.AreEqual(6, charms);
        }
    }
}
