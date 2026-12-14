using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>progression.json (CONTENT §11, R-012/R-014), balance.json (§13.3, DS-14) and guides.json (§12).</summary>
    public class ProgressionDataTests
    {
        [Test]
        public void Content11_Constants()
        {
            ProgressionDef p = TestContent.Db.Progression;
            Assert.AreEqual(20, p.MaxLevel);
            Assert.AreEqual(7, p.EvolveLevel);
            Assert.AreEqual(5, p.NeedMul);
            Assert.AreEqual(1, p.NeedAdd);
            Assert.AreEqual(2, p.KillExpBase);
        }

        [Test]
        public void R012_Decay()
        {
            IReadOnlyList<(int? maxDiff, int pct)> d = TestContent.Db.Progression.Decay;
            Assert.AreEqual(3, d.Count);
            Assert.AreEqual(2, d[0].maxDiff);
            Assert.AreEqual(100, d[0].pct);
            Assert.AreEqual(4, d[1].maxDiff);
            Assert.AreEqual(50, d[1].pct);
            Assert.IsNull(d[2].maxDiff);
            Assert.AreEqual(0, d[2].pct);
        }

        // §11 table: Lv, need(Lv), cumulative exp to reach Lv
        [TestCase(1, 10, 0)]
        [TestCase(2, 15, 10)]
        [TestCase(3, 20, 25)]
        [TestCase(4, 25, 45)]
        [TestCase(5, 30, 70)]
        [TestCase(6, 35, 100)]
        [TestCase(7, 40, 135)]
        [TestCase(8, 45, 175)]
        [TestCase(9, 50, 220)]
        [TestCase(10, 55, 270)]
        [TestCase(11, 60, 325)]
        [TestCase(12, 65, 385)]
        [TestCase(13, 70, 450)]
        [TestCase(14, 75, 520)]
        [TestCase(15, 80, 595)]
        [TestCase(16, 85, 675)]
        [TestCase(17, 90, 760)]
        [TestCase(18, 95, 850)]
        [TestCase(19, 100, 945)]
        [TestCase(20, 0, 1045)]
        public void Content11_ExpTable(int level, int need, int cumulative)
        {
            ContentDb db = TestContent.Db;
            if (level < db.Progression.MaxLevel) Assert.AreEqual(need, db.NeedExp(level), "need");
            else Assert.AreEqual(20, level, "Lv 20 has no need (—)");
            int sum = 0;
            for (int l = 1; l < level; l++) sum += db.NeedExp(l);
            Assert.AreEqual(cumulative, sum, "누적");
        }

        [Test]
        public void DS14_BalanceValues()
        {
            // R-005/R-021 wild 75·70, R-021 respawn 60/10, R-010 regen 10/6/rest 200, R-011 light 500/500/150/5, R-004 sight 72,
            // R-022 bag 16/throw 5, R-025 search 3/25/60, R-003 water +3, R-006 20/100/3, R-007 90–110/125, R-017 10/3/8 (SPIRITDEPTHS-043: regen 6, lightDim 150, wake 10),
            // R-016 focus 5/heal 40/follow 2/target 3/buff 3, R-015 20/6/15/10/5/95.
            var expected = new Dictionary<string, int>
            {
                { "wildHpPct", 75 }, { "wildAtkPct", 70 }, { "respawnInterval", 60 },
                { "regenInterval", 10 }, { "regenPct", 6 }, { "restMaxTurns", 200 },
                { "lightMax", 500 }, { "lightStart", 500 }, { "lightDim", 150 }, { "lightOutHpInterval", 5 },
                { "sightRadiusSq", 72 }, { "bagSlots", 16 }, { "throwRange", 5 }, { "searchRadius", 3 }, { "manualDiscoverPct", 25 }, { "hiddenTrapPct", 60 },
                { "waterAgiBonus", 3 }, { "hitMin", 20 }, { "hitMax", 100 }, { "hitAgiFactor", 3 }, { "varianceMin", 90 }, { "varianceMax", 110 },
                { "stabPct", 125 }, { "wakePct", 10 }, { "investigateWaits", 3 }, { "traitFleeTurns", 8 }, { "focusUnseenTurns", 5 },
                { "allyHealHpPct", 40 }, { "allyFollowDistance", 2 }, { "followTargetRange", 3 }, { "buffRange", 3 },
                { "recruitBase", 20 }, { "recruitHpFactorTenths", 6 }, { "recruitStatusBonus", 15 }, { "recruitLevelPenalty", 10 }, { "recruitMin", 5 }, { "recruitMax", 95 },
                { "respawnMinWalk", 10 },
            };
            BalanceDef b = TestContent.Db.Balance;
            Assert.AreEqual(expected.Count, b.All.Count);
            foreach (KeyValuePair<string, int> kv in expected) Assert.AreEqual(kv.Value, b.Get(kv.Key), kv.Key);
        }

        [TestCase("G01", "적을 보면 이동이 멈춰요. 부딪히면 기본 공격, {키:기술 1}·{키:기술 2}·{키:기술 3} 키는 기술이에요. 오른쪽 클릭으로 무엇이든 살펴볼 수 있어요.")]
        [TestCase("G02", "아이템 칸에 들어서면 저절로 주워요(적이 보이면 {키:줍기} 키). 멀리 있으면 클릭해서 가요. 가방은 {키:가방} 키예요.")]
        [TestCase("G03", "처음 보는 이슬과 부적은 써 봐야 정체를 알아요. 이슬은 던지면 깨져요.")]
        [TestCase("G04", "약해졌거나 잠든 정령에게 인연 리본을 건네 보세요. 친구가 될 수 있어요.")]
        [TestCase("G05", "동료에게 {키:따라와} 따라와 · {키:싸워} 싸워 · {키:기다려} 기다려 · {키:집중} 집중을 지시할 수 있어요. 파티 창은 {키:파티 창} 키예요.")]
        [TestCase("G06", "빛이 희미해요. 빛열매를 먹어 주세요. 0이 되면 HP가 줄어요.")]
        [TestCase("G07", "기술은 3개까지예요. 잊을 기술을 고르거나 배우지 않을 수 있어요.")]
        [TestCase("G08", "진화했어요! 능력치가 크게 올랐어요.")]
        [TestCase("G09", "함정은 찾기({키:찾기} 키)로 미리 찾을 수 있어요. 클릭 이동은 보이는 함정을 피해요.")]
        [TestCase("G10", "속성 고리: 물 → 불 → 얼음 → 땅 → 전기 → 물. 살펴보기에서 상성을 확인하세요.")]
        [TestCase("G11", "강한 기척이 느껴져요. 동료 명령과 상성을 준비하세요.")]
        [TestCase("G12", "위험해요! 깨어 있는 적이 없으면 {키:쉬기} 키로 쉬어 회복할 수 있어요.")]
        public void Content12_GuideText(string id, string text)
        {
            int index = int.Parse(id.Substring(1), System.Globalization.CultureInfo.InvariantCulture) - 1;
            GuideDef g = TestContent.Db.Guides[index];
            Assert.AreEqual(id, g.Id);
            Assert.AreEqual(text, g.Text);
        }

        [Test]
        public void Content12_TwelveGuides()
        {
            Assert.AreEqual(12, TestContent.Db.Guides.Count);
        }
    }
}
