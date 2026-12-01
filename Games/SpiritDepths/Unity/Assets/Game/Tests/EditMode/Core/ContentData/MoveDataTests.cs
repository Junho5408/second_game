using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>moves.json against CONTENT §3 (all 31 rows, every column).</summary>
    public class MoveDataTests
    {
        // id, name, element, shape, range/radius (0 = "—"), power, accuracy (0 = "—" → null), cooldown, bossOnly, effects
        [TestCase("bump", "기본 공격", "plain", "melee", 1, 4, 90, 0, false, "-")]
        [TestCase("spark_flick", "불티 튕기기", "fire", "bolt", 4, 6, 90, 2, false, "-")]
        [TestCase("cinder_nip", "불씨 깨물기", "fire", "melee", 1, 9, 95, 3, false, "status burn 3 30")]
        [TestCase("hearth_glow", "화롯불 지피기", "fire", "self", 0, 0, 0, 12, false, "selfStatus empowered 5")]
        [TestCase("ash_wave", "잿불 물결", "fire", "burst", 1, 10, 85, 6, false, "status burn 3 20")]
        [TestCase("bonfire_lance", "화톳불 창", "fire", "beam", 5, 16, 85, 8, false, "status burn 3 30")]
        [TestCase("splash_shot", "물방울 쏘기", "water", "bolt", 4, 6, 95, 2, false, "-")]
        [TestCase("drench", "흠뻑 적시기", "water", "bolt", 3, 5, 100, 4, false, "status soaked 4 100")]
        [TestCase("spring_mend", "샘물 치유", "water", "ally", 3, 0, 0, 10, false, "healPct 30")]
        [TestCase("ripple_ring", "물결 고리", "water", "burst", 1, 9, 90, 6, false, "status soaked 4 30")]
        [TestCase("geyser", "간헐천", "water", "beam", 5, 16, 85, 8, false, "-")]
        [TestCase("frost_flick", "서리 튕기기", "ice", "bolt", 2, 7, 95, 2, false, "-")]
        [TestCase("frost_snare", "발 얼리기", "ice", "bolt", 4, 3, 90, 5, false, "status icebound 3 100")]
        [TestCase("snow_lull", "눈꽃 자장가", "ice", "burst", 1, 0, 75, 12, false, "status asleep 4 100")]
        [TestCase("warmth_steal", "온기 훔치기", "ice", "melee", 1, 9, 95, 5, false, "drain 50")]
        [TestCase("hail_burst", "우박 터뜨리기", "ice", "burst", 1, 15, 85, 8, false, "-")]
        [TestCase("snow_quilt", "눈 이불", "ice", "self", 0, 0, 0, 15, false, "selfStatus regrowth 6")]
        [TestCase("mud_toss", "진흙 경단", "earth", "bolt", 4, 6, 90, 2, false, "status slowed 3 20")]
        [TestCase("clay_shell", "흙 껍질", "earth", "self", 0, 0, 0, 10, false, "selfStatus guarded 5")]
        [TestCase("sludge_snare", "질척 늪", "earth", "bolt", 4, 4, 95, 6, false, "status slowed 4 100")]
        [TestCase("quake_stomp", "쿵쿵 발구름", "earth", "burst", 1, 11, 90, 6, false, "-")]
        [TestCase("boulder_ram", "바위 들이받기", "earth", "melee", 1, 14, 85, 5, false, "-")]
        [TestCase("zap_shot", "찌릿 탄", "electric", "bolt", 5, 6, 95, 2, false, "-")]
        [TestCase("static_tap", "정전기 톡", "electric", "melee", 1, 8, 90, 4, false, "status dazed 2 25")]
        [TestCase("quick_current", "재빠른 전류", "electric", "self", 0, 0, 0, 14, false, "selfStatus hasted 5")]
        [TestCase("bolt_line", "번개 줄기", "electric", "beam", 6, 11, 90, 6, false, "-")]
        [TestCase("crackle_ring", "지지직 고리", "electric", "burst", 2, 13, 85, 9, false, "status dazed 2 30")]
        [TestCase("mound_quake", "둔덕 흔들기", "earth", "burst", 2, 12, 90, 5, true, "-")]
        [TestCase("burrow_call", "흙강아지 부르기", "earth", "summon", 0, 0, 0, 15, true, "summon clodpup 5 2 4")]
        [TestCase("bell_storm", "벼락 종소리", "electric", "burst", 3, 14, 85, 6, true, "status dazed 1 40")]
        [TestCase("molten_rain", "녹물 비", "fire", "beam", 7, 18, 85, 5, true, "status burn 3 50")]
        public void Content3_MoveRow(string id, string name, string element, string shape, int range, int power, int accuracy,
            int cooldown, bool bossOnly, string effects)
        {
            MoveDef m = TestContent.Db.Move(id);
            Assert.AreEqual(name, m.Name);
            Assert.AreEqual(element, m.ElementId);
            Assert.AreEqual(shape, m.Shape.ToString().ToLowerInvariant());
            Assert.AreEqual(range, m.Range, "사거리/반경");
            Assert.AreEqual(power, m.Power, "위력");
            Assert.AreEqual(accuracy == 0 ? (int?)null : accuracy, m.Accuracy, "명중");
            Assert.AreEqual(cooldown, m.Cooldown, "재사용");
            Assert.AreEqual(bossOnly, m.BossOnly, "보스 전용");
            Assert.AreEqual(effects, ContentDataFormat.Effects(m.Effects), "효과");
        }

        [Test]
        public void Content3_ThirtyOneMovesInTableOrder()
        {
            var ids = new List<string>();
            foreach (MoveDef m in TestContent.Db.MoveList) ids.Add(m.Id);
            CollectionAssert.AreEqual(new[]
            {
                "bump", "spark_flick", "cinder_nip", "hearth_glow", "ash_wave", "bonfire_lance",
                "splash_shot", "drench", "spring_mend", "ripple_ring", "geyser",
                "frost_flick", "frost_snare", "snow_lull", "warmth_steal", "hail_burst", "snow_quilt",
                "mud_toss", "clay_shell", "sludge_snare", "quake_stomp", "boulder_ram",
                "zap_shot", "static_tap", "quick_current", "bolt_line", "crackle_ring",
                "mound_quake", "burrow_call", "bell_storm", "molten_rain",
            }, ids);
        }
    }
}
