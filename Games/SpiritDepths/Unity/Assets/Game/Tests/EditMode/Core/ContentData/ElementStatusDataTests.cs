using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>elements.json (CONTENT §1, R-007) and statuses.json (CONTENT §4, R-009).</summary>
    public class ElementStatusDataTests
    {
        [TestCase(0, "water", "물", "#4A9BE8", "soaked")]
        [TestCase(1, "fire", "불", "#F26B3A", "burn")]
        [TestCase(2, "ice", "얼음", "#A8E6F0", "icebound")]
        [TestCase(3, "earth", "땅", "#B5835A", "slowed")]
        [TestCase(4, "electric", "전기", "#F2D74A", "dazed")]
        [TestCase(5, "plain", "무", "#C8C8C8", null)]
        public void Content1_ElementRow(int index, string id, string name, string color, string immuneStatus)
        {
            ElementDef e = TestContent.Db.ElementList[index];
            Assert.AreEqual(id, e.Id);
            Assert.AreEqual(name, e.Name);
            Assert.AreEqual(color, e.ColorHex);
            Assert.AreEqual(immuneStatus, e.ImmuneStatusId);
        }

        [Test]
        public void Content1_RingAndMultipliers()
        {
            ElementChart c = TestContent.Db.Elements;
            CollectionAssert.AreEqual(new[] { "water", "fire", "ice", "earth", "electric" }, c.Ring);
            Assert.AreEqual(150, c.Strong);
            Assert.AreEqual(100, c.Normal);
            Assert.AreEqual(67, c.Weak);
        }

        // R-007 table rows (attack → defend: water, fire, ice, earth, electric)
        [TestCase("water", 100, 150, 100, 100, 67)]
        [TestCase("fire", 67, 100, 150, 100, 100)]
        [TestCase("ice", 100, 67, 100, 150, 100)]
        [TestCase("earth", 100, 100, 67, 100, 150)]
        [TestCase("electric", 150, 100, 100, 67, 100)]
        [TestCase("plain", 100, 100, 100, 100, 100)]
        public void R007_ChartRowFromRealData(string attack, int water, int fire, int ice, int earth, int electric)
        {
            ElementChart c = TestContent.Db.Elements;
            Assert.AreEqual(new[] { water, fire, ice, earth, electric }, new[]
            {
                c.Multiplier(attack, "water"), c.Multiplier(attack, "fire"), c.Multiplier(attack, "ice"),
                c.Multiplier(attack, "earth"), c.Multiplier(attack, "electric"),
            });
        }

        // id, name, bad, timing, immune element, bossImmune, bossHalfDuration, wildOnly, params (sorted key=value)
        [TestCase("burn", "그을음", true, "turns", "fire", false, false, false, "bossTickPct=2, tickPct=5")]
        [TestCase("icebound", "꽁꽁", true, "turns", "ice", false, true, false, "")]
        [TestCase("soaked", "젖음", true, "turns", "water", false, false, false, "agiDelta=-4")]
        [TestCase("dazed", "멍함", true, "actions", "electric", true, false, false, "immuneTurns=5")]
        [TestCase("slowed", "둔화", true, "turns", "earth", false, true, false, "costPct=200")]
        [TestCase("asleep", "꾸벅잠", true, "actions", null, true, false, false, "")]
        [TestCase("empowered", "강화", false, "turns", null, false, false, false, "atkPct=130")]
        [TestCase("guarded", "단단함", false, "turns", null, false, false, false, "defPct=150")]
        [TestCase("hasted", "신속", false, "turns", null, false, false, false, "costPct=50")]
        [TestCase("regrowth", "재생", false, "turns", null, false, false, false, "tickPct=5")]
        [TestCase("scared", "겁먹음", true, "turns", null, true, false, true, "")]
        public void Content4_StatusRow(string id, string name, bool bad, string timing, string immuneElement,
            bool bossImmune, bool bossHalf, bool wildOnly, string parameters)
        {
            StatusDef s = TestContent.Db.Status(id);
            Assert.AreEqual(name, s.Name);
            Assert.AreEqual(bad, s.IsBad, "좋음/나쁨");
            Assert.AreEqual(timing, s.Timing.ToString().ToLowerInvariant());
            Assert.AreEqual(immuneElement, s.ImmuneElementId, "면역 속성");
            Assert.AreEqual(bossImmune, s.BossImmune, "보스 면역");
            Assert.AreEqual(bossHalf, s.BossHalvedDuration, "보스 지속 절반");
            Assert.AreEqual(wildOnly, s.WildOnly, "야생 전용");
            Assert.AreEqual(parameters, ContentDataFormat.Params(s.Params), "수치");
            StringAssert.StartsWith("#", s.IconColorHex);
            Assert.AreEqual(7, s.IconColorHex.Length);
        }

        /// <summary>
        /// CODING_CONVENTION §1.7: the row strings do not depend on the machine culture. sv-SE (also fi-FI, nb-NO) renders
        /// a negative sign as U+2212; a clone of InvariantCulture with that sign stands in for it so the test does not need ICU data.
        /// </summary>
        [Test]
        public void Content4_ParamsFormatIsCultureFree()
        {
            var saved = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                var minus = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
                minus.NumberFormat.NegativeSign = "−";
                System.Globalization.CultureInfo.CurrentCulture = minus;
                Assert.AreEqual("−4", (-4).ToString(), "culture switch took effect");
                Assert.AreEqual("agiDelta=-4", ContentDataFormat.Params(TestContent.Db.Status("soaked").Params));
                Assert.AreEqual("-4 0 7", ContentDataFormat.Ints(new[] { -4, 0, 7 }));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = saved;
            }
        }

        [Test]
        public void R009_ElevenStatusesInTableOrder()
        {
            var ids = new List<string>();
            foreach (StatusDef s in TestContent.Db.StatusList) ids.Add(s.Id);
            CollectionAssert.AreEqual(new[]
            {
                "burn", "icebound", "soaked", "dazed", "slowed", "asleep", "empowered", "guarded", "hasted", "regrowth", "scared",
            }, ids);
        }

        [Test]
        public void Content4_IconColorsFollowTheElementColors()
        {
            // §4 icon colour names: 그을음 주홍 / 꽁꽁 옅은 하늘 / 젖음 파랑 / 멍함 노랑 / 둔화 갈색 = the §1 colours of the same names.
            ContentDb db = TestContent.Db;
            Assert.AreEqual("#F26B3A", db.Status("burn").IconColorHex);
            Assert.AreEqual("#A8E6F0", db.Status("icebound").IconColorHex);
            Assert.AreEqual("#4A9BE8", db.Status("soaked").IconColorHex);
            Assert.AreEqual("#F2D74A", db.Status("dazed").IconColorHex);
            Assert.AreEqual("#B5835A", db.Status("slowed").IconColorHex);
        }
    }
}
