using NUnit.Framework;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Save
{
    /// <summary>
    /// DS-21 profile codec: canonical text, round trip, and "unreadable → new profile". Contract sync 12 (058, AD-73): the new
    /// profile text now always carries <c>regionStoriesSeen</c> and the four new settings (DS-21 encoding rule, example 1).
    /// </summary>
    public class ProfileCodecTests
    {
        private const string NewProfileText =
            "{\"profileVersion\":1,\"totalRuns\":0,\"wins\":0,\"winsByStarter\":[[\"sparknut\",0],[\"puddlit\",0],[\"frostbun\",0]]," +
            "\"bestFloor\":0,\"recent\":[],\"guidesSeen\":[],\"guidesEnabled\":true,\"regionStoriesSeen\":[]," +
            "\"settings\":{\"bgmVolume\":80,\"sfxVolume\":80,\"fastMoves\":false,\"fullscreen\":false," +
            "\"holdToWalk\":true,\"zoomOffset\":0,\"screenFx\":\"normal\",\"grid\":false}}";

        /// <summary>The DS-21 example.</summary>
        private const string Ds21Example =
            "{ \"profileVersion\": 1, \"totalRuns\": 3, \"wins\": 1,\n" +
            "  \"winsByStarter\": [ [\"sparknut\", 1], [\"puddlit\", 0], [\"frostbun\", 0] ],\n" +
            "  \"bestFloor\": 10,\n" +
            "  \"recent\": [ { \"result\": \"victory\", \"floor\": 10, \"starter\": \"sparknut\", \"hero\": \"hearthtail\", \"level\": 14,\n" +
            "                \"time\": \"2981.5\", \"allies\": [\"wellfawn\"], \"cause\": null, \"seed\": 1234 } ],\n" +
            "  \"guidesSeen\": [\"G01\", \"G02\"], \"guidesEnabled\": true,\n" +
            "  \"settings\": { \"bgmVolume\": 80, \"sfxVolume\": 80, \"fastMoves\": false, \"fullscreen\": false } }";

        private static Profile Full()
        {
            var p = new Profile { TotalRuns = 12, Wins = 3, BestFloor = 10, GuidesEnabled = false };
            p.SetWins("frostbun", 2);
            p.SetWins("sparknut", 1);
            p.AddRecent(new RunRecord(RunResult.Defeat, 4, "puddlit", "puddlit", 6, "512.25", new[] { "clodpup", "frostcap" }, "흙강아지 · 기본 공격", 9));
            p.AddRecent(new RunRecord(RunResult.Abandon, 3, "frostbun", "frostbun", 5, "300", null, null, 4000000000u));
            p.AddRecent(new RunRecord(RunResult.Victory, 10, "sparknut", "hearthtail", 14, "2981.5", new[] { "wellfawn" }, null, 1234));
            p.MarkGuideSeen("G03");
            p.MarkGuideSeen("G01");
            p.Settings = new Settings(0, 100, true, true);
            return p;
        }

        [Test]
        public void DS21_NewProfileText()
        {
            Assert.AreEqual(NewProfileText, ProfileCodec.Encode(new Profile()));
        }

        [Test]
        public void DS21_ExampleDecodes()
        {
            Profile p = ProfileCodec.Decode(Ds21Example);
            Assert.AreEqual(3, p.TotalRuns);
            Assert.AreEqual(1, p.Wins);
            Assert.AreEqual(1, p.WinsOf("sparknut"));
            Assert.AreEqual(0, p.WinsOf("puddlit"));
            Assert.AreEqual(10, p.BestFloor);
            RunRecord r = p.Recent[0];
            Assert.AreEqual(RunResult.Victory, r.Result);
            Assert.AreEqual(10, r.Floor);
            Assert.AreEqual("sparknut", r.StarterId);
            Assert.AreEqual("hearthtail", r.HeroSpeciesId);
            Assert.AreEqual(14, r.HeroLevel);
            Assert.AreEqual("2981.5", r.Time);
            CollectionAssert.AreEqual(new[] { "wellfawn" }, r.AllySpeciesIds);
            Assert.IsNull(r.Cause);
            Assert.AreEqual(1234u, r.Seed);
            CollectionAssert.AreEqual(new[] { "G01", "G02" }, p.GuidesSeen);
            Assert.IsTrue(p.GuidesEnabled);
            Assert.AreEqual(80, p.Settings.SfxVolume);
        }

        [Test]
        public void DS21_FullProfileRoundTrips()
        {
            Profile p = Full();
            string text = ProfileCodec.Encode(p);
            Profile back = ProfileCodec.Decode(text);
            Assert.AreEqual(text, ProfileCodec.Encode(back));
            Assert.AreEqual(12, back.TotalRuns);
            Assert.AreEqual(3, back.Wins);
            Assert.AreEqual(2, back.WinsOf("frostbun"));
            Assert.AreEqual(1, back.WinsOf("sparknut"));
            Assert.AreEqual(3, back.Recent.Count);
            Assert.AreEqual(RunResult.Victory, back.Recent[0].Result, "newest first");
            Assert.AreEqual(RunResult.Abandon, back.Recent[1].Result);
            Assert.AreEqual(4000000000u, back.Recent[1].Seed);
            CollectionAssert.IsEmpty(back.Recent[1].AllySpeciesIds);
            Assert.AreEqual("흙강아지 · 기본 공격", back.Recent[2].Cause);
            CollectionAssert.AreEqual(new[] { "clodpup", "frostcap" }, back.Recent[2].AllySpeciesIds);
            Assert.AreEqual("512.25", back.Recent[2].Time);
            CollectionAssert.AreEqual(new[] { "G01", "G03" }, back.GuidesSeen);
            Assert.IsFalse(back.GuidesEnabled);
            Assert.AreEqual(0, back.Settings.BgmVolume);
            Assert.AreEqual(100, back.Settings.SfxVolume);
            Assert.IsTrue(back.Settings.FastMoves);
            Assert.IsTrue(back.Settings.Fullscreen);
        }

        [Test]
        public void W07_WinsByStarterInStarterOrderWithZeros()
        {
            string text = ProfileCodec.Encode(Full());
            StringAssert.Contains("\"winsByStarter\":[[\"sparknut\",1],[\"puddlit\",0],[\"frostbun\",2]]", text);
            StringAssert.Contains("\"result\":\"abandon\"", text);
        }

        [Test]
        public void DS21_RecentKeepsTheNewestTen()
        {
            string text = ProfileCodec.Encode(new Profile());
            var recent = new System.Text.StringBuilder("[");
            for (int i = 0; i < 12; i++)
            {
                if (i > 0) recent.Append(',');
                recent.Append("{'result':'defeat','floor':" + (i + 1) + ",'starter':'sparknut','hero':'sparknut','level':1,'time':'1','allies':[],'cause':'x','seed':1}");
            }
            recent.Append(']');
            Profile p = ProfileCodec.Decode(JsonEdit.Set(text, "recent", recent.ToString()));
            Assert.AreEqual(Profile.RecentCapacity, p.Recent.Count);
            Assert.AreEqual(1, p.Recent[0].Floor, "first entry = newest");
            Assert.AreEqual(10, p.Recent[9].Floor);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("{}")]
        public void DS21_UnreadableTextIsANewProfile(string json)
        {
            Assert.AreEqual(NewProfileText, ProfileCodec.Encode(ProfileCodec.Decode(json)));
        }

        [TestCase("profileVersion", "2")]
        [TestCase("profileVersion", "'1'")]
        [TestCase("totalRuns", "-1")]
        [TestCase("wins", "1.5")]
        [TestCase("winsByStarter[0]", "['sparknut']")]
        [TestCase("winsByStarter[1][1]", "-2")]
        [TestCase("winsByStarter[1][0]", "'sparknut'")]
        [TestCase("bestFloor", "null")]
        [TestCase("recent[0].result", "'draw'")]
        [TestCase("recent[0].result", "'none'")]
        [TestCase("recent[0].seed", "-1")]
        [TestCase("recent[0].seed", "4294967296")]
        [TestCase("recent[0].level", "0")]
        [TestCase("recent[0].allies", "[1]")]
        [TestCase("recent[0].hero", "null")]
        [TestCase("guidesSeen[0]", "3")]
        [TestCase("guidesEnabled", "'yes'")]
        [TestCase("settings.bgmVolume", "101")]
        [TestCase("settings.sfxVolume", "-1")]
        [TestCase("settings", "null")]
        public void DS21_BadValueIsANewProfile(string path, string raw)
        {
            string text = ProfileCodec.Encode(Full());
            Profile p = ProfileCodec.Decode(JsonEdit.Set(text, path, raw));
            Assert.AreEqual(NewProfileText, ProfileCodec.Encode(p), path + " = " + raw);
        }

        [Test]
        public void DS21_MissingKeyIsANewProfile()
        {
            string text = ProfileCodec.Encode(Full());
            foreach (string key in new[] { "totalRuns", "wins", "winsByStarter", "bestFloor", "recent", "guidesSeen", "guidesEnabled", "settings",
                         "settings.fastMoves", "recent[0].cause", "recent[0].time" })
            {
                Assert.AreEqual(NewProfileText, ProfileCodec.Encode(ProfileCodec.Decode(JsonEdit.Remove(text, key))), key);
            }
        }

        [Test]
        public void DS21_NullProfileThrows()
        {
            Assert.Throws<System.ArgumentNullException>(() => ProfileCodec.Encode(null));
        }

        // ------------------------------------------------------------------ contract sync 12 (IC-19d, AD-73 — SPIRITDEPTHS-058)

        /// <summary>The pre-058 text of <see cref="Full"/> (no new keys).</summary>
        private const string OldFullText =
            "{\"profileVersion\":1,\"totalRuns\":2,\"wins\":1,\"winsByStarter\":[[\"sparknut\",1],[\"puddlit\",0],[\"frostbun\",0]]," +
            "\"bestFloor\":5,\"recent\":[{\"result\":\"victory\",\"floor\":10,\"starter\":\"sparknut\",\"hero\":\"hearthtail\",\"level\":14," +
            "\"time\":\"2981.5\",\"allies\":[],\"cause\":null,\"seed\":1234}],\"guidesSeen\":[\"G01\"],\"guidesEnabled\":false," +
            "\"settings\":{\"bgmVolume\":30,\"sfxVolume\":60,\"fastMoves\":true,\"fullscreen\":true}}";

        [Test]
        public void DS21_OldProfileWithoutTheNewKeysLoadsWithDefaultsAndKeepsTheRecords()
        {
            Profile p = ProfileCodec.Decode(OldFullText);
            Assert.AreEqual(2, p.TotalRuns, "records kept");
            Assert.AreEqual(1, p.Recent.Count);
            CollectionAssert.AreEqual(new[] { "G01" }, p.GuidesSeen);
            Assert.AreEqual(30, p.Settings.BgmVolume);
            Assert.IsTrue(p.Settings.Fullscreen);
            Assert.IsTrue(p.Settings.HoldToWalk);
            Assert.AreEqual(0, p.Settings.ZoomOffset);
            Assert.AreEqual(ScreenFxLevel.Normal, p.Settings.ScreenFx);
            Assert.IsFalse(p.Settings.Grid);
            Assert.IsNull(p.Settings.Keys);
            CollectionAssert.IsEmpty(p.RegionStoriesSeen);
        }

        [Test]
        public void DS21_NewKeysRoundTripInTheContractOrder()
        {
            Profile p = Full();
            p.MarkRegionStorySeen("moss");
            p.MarkRegionStorySeen("kiln");
            var keys = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.IReadOnlyList<string>>
            {
                { "rest", new[] { "V", null } }, { "move_n", new[] { "W", "Up" } }, { "bag", new string[] { null, null } },
            };
            p.Settings = p.Settings.WithHoldToWalk(false).WithZoomOffset(-1).WithScreenFx(ScreenFxLevel.Weak).WithGrid(true).WithKeys(keys);
            string text = ProfileCodec.Encode(p);
            StringAssert.Contains("\"guidesEnabled\":false,\"regionStoriesSeen\":[\"moss\",\"kiln\"],\"settings\":", text, "first-seen order");
            StringAssert.Contains("\"fullscreen\":true,\"holdToWalk\":false,\"zoomOffset\":-1,\"screenFx\":\"weak\",\"grid\":true," +
                                  "\"keys\":{\"bag\":[null,null],\"move_n\":[\"W\",\"Up\"],\"rest\":[\"V\",null]}}", text, "ordinal action ids");
            Profile back = ProfileCodec.Decode(text);
            Assert.AreEqual(text, ProfileCodec.Encode(back));
            CollectionAssert.AreEqual(new[] { "moss", "kiln" }, back.RegionStoriesSeen);
            Assert.IsFalse(back.Settings.HoldToWalk);
            Assert.AreEqual(-1, back.Settings.ZoomOffset);
            Assert.AreEqual(ScreenFxLevel.Weak, back.Settings.ScreenFx);
            Assert.IsTrue(back.Settings.Grid);
            Assert.AreEqual("V", back.Settings.Keys["rest"][0]);
            Assert.IsNull(back.Settings.Keys["bag"][1]);
            Assert.AreEqual(3, back.Settings.Keys.Count);
            Assert.AreEqual(ScreenFxLevel.Off, ProfileCodec.Decode(JsonEdit.Set(text, "settings.screenFx", "'off'")).Settings.ScreenFx);
            Assert.AreEqual(ScreenFxLevel.Normal, ProfileCodec.Decode(JsonEdit.Set(text, "settings.screenFx", "'normal'")).Settings.ScreenFx);
        }

        [Test]
        public void DS21_DefaultKeyTableWritesNoKeysEntry()
        {
            string text = ProfileCodec.Encode(Full());
            StringAssert.DoesNotContain("\"keys\"", text, "Settings.Keys == null → no keys entry (DS-21 example 1)");
            StringAssert.Contains("\"regionStoriesSeen\":[]", text, "an empty list is still written");
        }

        [TestCase("settings.holdToWalk", "'yes'")]
        [TestCase("settings.holdToWalk", "1")]
        [TestCase("settings.zoomOffset", "2")]
        [TestCase("settings.zoomOffset", "-2")]
        [TestCase("settings.zoomOffset", "0.5")]
        [TestCase("settings.zoomOffset", "'1'")]
        [TestCase("settings.screenFx", "'loud'")]
        [TestCase("settings.screenFx", "1")]
        [TestCase("settings.grid", "null")]
        [TestCase("regionStoriesSeen", "'moss'")]
        [TestCase("regionStoriesSeen", "['moss',3]")]
        [TestCase("settings.keys", "[]")]
        [TestCase("settings.keys", "{'rest':['V']}")]
        [TestCase("settings.keys", "{'rest':['V',null,null]}")]
        [TestCase("settings.keys", "{'rest':['V',3]}")]
        [TestCase("settings.keys", "{'rest':'V'}")]
        public void DS21_ABadNewValueFallsBackToItsDefaultOnly(string path, string raw)
        {
            Profile full = Full();
            full.MarkRegionStorySeen("moss");
            full.Settings = full.Settings.WithHoldToWalk(false).WithZoomOffset(1).WithScreenFx(ScreenFxLevel.Off).WithGrid(true)
                .WithKeys(new System.Collections.Generic.Dictionary<string, System.Collections.Generic.IReadOnlyList<string>> { { "rest", new[] { "V", null } } });
            Profile p = ProfileCodec.Decode(JsonEdit.Set(ProfileCodec.Encode(full), path, raw));
            Assert.AreEqual(12, p.TotalRuns, path + ": the records are kept");
            Assert.AreEqual(3, p.Recent.Count, path);
            Assert.AreEqual(100, p.Settings.SfxVolume, path + ": the old settings are kept");
            Assert.AreEqual(path == "settings.holdToWalk" ? true : false, p.Settings.HoldToWalk, path);
            Assert.AreEqual(path == "settings.zoomOffset" ? 0 : 1, p.Settings.ZoomOffset, path);
            Assert.AreEqual(path == "settings.screenFx" ? ScreenFxLevel.Normal : ScreenFxLevel.Off, p.Settings.ScreenFx, path);
            Assert.AreEqual(path != "settings.grid", p.Settings.Grid, path);
            if (path == "settings.keys") Assert.IsNull(p.Settings.Keys, raw + " → no keys (default table)");
            else Assert.AreEqual("V", p.Settings.Keys["rest"][0], path);
            if (path == "regionStoriesSeen") CollectionAssert.IsEmpty(p.RegionStoriesSeen, raw);
            else CollectionAssert.AreEqual(new[] { "moss" }, p.RegionStoriesSeen, path);
        }

        [Test]
        public void DS21_DuplicateRegionIdsAreReadOnce()
        {
            string text = JsonEdit.Set(ProfileCodec.Encode(Full()), "regionStoriesSeen", "['moss','kiln','moss']");
            CollectionAssert.AreEqual(new[] { "moss", "kiln" }, ProfileCodec.Decode(text).RegionStoriesSeen);
        }

        [Test]
        public void DS21_OldKeyErrorsStillGiveANewProfile()
        {
            string text = ProfileCodec.Encode(Full());
            Assert.AreEqual(NewProfileText, ProfileCodec.Encode(ProfileCodec.Decode(JsonEdit.Set(text, "settings.fullscreen", "'no'"))),
                "the old keys keep the 읽기 실패 → 새 프로필 rule");
        }
    }
}
