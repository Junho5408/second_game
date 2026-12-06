using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;
using static SpiritDepths.Tests.Qa.Qa012;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 012 corrupt-save handling end to end through <see cref="GameHost"/> (F-019 AC-04·07, R-028, IC-14a W-3, IC-14b):
    /// every bad save gives Failure(Corrupt) (Version for another saveVersion) without an exception, leaves
    /// <see cref="GameHost.Session"/> unchanged (null at the title, the same object during a run) and keeps the save file
    /// byte for byte until the player deletes it (no record). The base save is a real floor-5 boss fight in phase 2 with two
    /// summons alive and the focus on a summon. Mutations: truncation, versions, huge sizes, NaN / Infinity / out-of-range
    /// numbers, negative numbers, wrong JSON kinds and the removal of every object key of the save.
    /// A mutated save that still loads must be playable (30 steps without an exception).
    /// </summary>
    public sealed class Qa012CorruptSaveTests
    {
        /// <summary>The base save text (built once): moundmother phase 2, two summons, focus on summon #1, an ally with a knot,
        /// statuses and cooldowns, items in the bag and on the floor.</summary>
        internal static string BaseSave()
        {
            return LazyBase.Value;
        }

        private static readonly Lazy<string> LazyBase = new Lazy<string>(() =>
        {
            GameSession s = BossFightSession();
            var store = new MemorySaveStore();
            GameHost.Attach(s, store).SaveNow();
            return store.ReadRun();
        });

        internal static GameSession BossFightSession()
        {
            ScenarioBuilder b = FromNewRun(4, "puddlit", 5);
            b.FindFirst("moundmother").Hp(80).Phase(2).Hunting(10, 9).Status("guarded", 6).Cooldown("mound_quake", 20);
            b.MoveHero(10, 9);
            PutSpec s1 = b.Put("clodpup", 5, Side.Wild, 10, 6).Summon().Hunting(10, 9);
            b.Put("clodpup", 5, Side.Wild, 11, 6).Summon().Hunting(10, 9).Status("slowed", 3);
            b.Put("frostcap", 4, Side.Ally, 9, 10).Knot("sturdy_knot");
            b.Item(12, 12, "glow_fruit", 2);
            b.Bag("charm_temper", 1).Bag("dew_heal", 3);
            GameSession s = b.Build();
            s.World.Hero.Override = new StatOverride(500, 30, 30, null);
            s.World.Hero.Hp = 500;
            Assert.IsTrue(s.Submit(Command.Focus(s1.Id)).Accepted, "premise: focus the summon");
            Assert.AreEqual(2, Summons(s.World).Count, "premise: summons");
            return s;
        }

        // ------------------------------------------------------------------ host checks

        public enum Outcome { Corrupt, Version, Ok, LoadThrew, OkThenThrew, ContractBroken }

        /// <summary>
        /// The F-019 load path for <paramref name="text"/>: a host at the title (Session null) and a host attached to a running
        /// session. Returns the outcome; contract violations (Session changed, save file changed or deleted, a failure with a
        /// world, a Version failure for a v1 header) are <see cref="Outcome.ContractBroken"/> with <paramref name="detail"/>.
        /// </summary>
        internal static Outcome LoadThroughHost(string text, out string detail, bool play = true)
        {
            detail = null;
            const string StoredProfile = "{\"profileVersion\":1,\"totalRuns\":2,\"wins\":0,\"winsByStarter\":[[\"sparknut\",0],[\"puddlit\",0],[\"frostbun\",0]],\"bestFloor\":4,\"recent\":[],\"guidesSeen\":[],\"guidesEnabled\":true,\"settings\":{\"bgmVolume\":80,\"sfxVolume\":80,\"fastMoves\":false,\"fullscreen\":false}}";
            var store = new MemorySaveStore();
            store.WriteProfile(StoredProfile);
            store.WriteRun(text);
            GameHost title;
            LoadResult r;
            try
            {
                title = new GameHost(Db, store, DefaultRules);
                r = title.ContinueRun();
            }
            catch (Exception e)
            {
                detail = e.GetType().Name + ": " + e.Message;
                return Outcome.LoadThrew;
            }
            if (r == null)
            {
                detail = "null LoadResult";
                return Outcome.ContractBroken;
            }
            if (store.ReadRun() != text)
            {
                detail = "the save file changed or was deleted by ContinueRun";
                return Outcome.ContractBroken;
            }
            if (store.ReadProfile() != StoredProfile)
            {
                detail = "the profile changed on load";
                return Outcome.ContractBroken;
            }
            if (!r.Ok)
            {
                if (r.World != null || title.Session != null || r.Message == null)
                {
                    detail = "failure with a world / a session / no message";
                    return Outcome.ContractBroken;
                }
                // Same file through a host that already runs a session: the session must stay the same object, unchanged.
                GameSession running = RunningSession();
                string fp = running.Fingerprint();
                GameHost during;
                LoadResult r2;
                try
                {
                    during = GameHost.Attach(running, store);
                    r2 = during.ContinueRun();
                }
                catch (Exception e)
                {
                    detail = "during a run: " + e.GetType().Name + ": " + e.Message;
                    return Outcome.LoadThrew;
                }
                if (r2.Ok || r2.Error != r.Error || !ReferenceEquals(during.Session, running) || running.Fingerprint() != fp ||
                    store.ReadRun() != text)
                {
                    detail = "during a run: result " + r2.Error + ", session kept " + ReferenceEquals(during.Session, running);
                    return Outcome.ContractBroken;
                }
                return r.Error == LoadError.Version ? Outcome.Version : Outcome.Corrupt;
            }
            if (title.Session == null || title.Session.World != r.World)
            {
                detail = "Ok without the loaded session";
                return Outcome.ContractBroken;
            }
            if (!play) return Outcome.Ok;
            try
            {
                var rng = Pcg32.Seed(7, 0x0C0);
                for (int i = 0; i < 30 && !title.Session.World.Run.Ended; i++) Step(title, Pick(title.Session, rng));
            }
            catch (Exception e)
            {
                detail = "loaded, then play threw " + e.GetType().Name + ": " + e.Message;
                return Outcome.OkThenThrew;
            }
            return Outcome.Ok;
        }

        private static GameSession RunningSession()
        {
            ScenarioBuilder b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            return b.Build();
        }

        private static void AssertOutcome(string text, Outcome expected, string tag)
        {
            Outcome o = LoadThroughHost(text, out string detail);
            Assert.AreEqual(expected, o, tag + (detail != null ? ": " + detail : ""));
        }

        // ------------------------------------------------------------------ tests

        [Test]
        public void Premise_BaseSaveLoadsAndPlays()
        {
            AssertOutcome(BaseSave(), Outcome.Ok, "base save");
        }

        /// <summary>Truncated JSON at 60 cut points (and the empty file): Corrupt, no exception, file kept.</summary>
        [Test]
        public void Truncated_AtEveryCutPoint_IsCorrupt()
        {
            string save = BaseSave();
            var fails = new List<string>();
            var cuts = new List<int> { 0, 1, 2, 10, 17, save.Length - 1, save.Length - 2 };
            for (int i = 1; i <= 60; i++) cuts.Add((int)((long)save.Length * i / 61));
            foreach (int cut in cuts)
            {
                Outcome o = LoadThroughHost(save.Substring(0, cut), out string detail);
                if (o != Outcome.Corrupt) fails.Add("cut " + cut + "/" + save.Length + ": " + o + " " + detail);
            }
            Assert.IsEmpty(fails, string.Join("\n", fails));
        }

        /// <summary>F-019 AC-04 through the host: another integer saveVersion → Version (found version reported, no world);
        /// a header that is not an integer → Corrupt.</summary>
        [TestCase("0", Outcome.Version)]
        [TestCase("2", Outcome.Version)]
        [TestCase("-1", Outcome.Version)]
        [TestCase("99999", Outcome.Version)]
        [TestCase("'1'", Outcome.Corrupt)]
        [TestCase("1.5", Outcome.Corrupt)]
        [TestCase("2147483648", Outcome.Corrupt)]
        [TestCase("null", Outcome.Corrupt)]
        [TestCase("true", Outcome.Corrupt)]
        [TestCase("[1]", Outcome.Corrupt)]
        public void WrongVersion(string raw, Outcome expected)
        {
            string text = JsonEdit.Set(BaseSave(), "saveVersion", raw);
            AssertOutcome(text, expected, "saveVersion " + raw);
            if (expected == Outcome.Version)
            {
                var store = new MemorySaveStore();
                store.WriteRun(text);
                var h = new GameHost(Db, store, DefaultRules);
                Assert.AreEqual(SaveSlotStatus.Incompatible, h.SaveStatus);
                LoadResult r = h.ContinueRun();
                Assert.AreEqual(int.Parse(raw), r.FoundVersion);
                Assert.IsNull(r.World);
            }
        }

        [Test]
        public void MissingVersionAndMissingWorld_AreCorrupt()
        {
            AssertOutcome(JsonEdit.Remove(BaseSave(), "saveVersion"), Outcome.Corrupt, "no saveVersion");
            AssertOutcome(JsonEdit.Remove(BaseSave(), "world"), Outcome.Corrupt, "no world");
            AssertOutcome(JsonEdit.Set(BaseSave(), "world", "[]"), Outcome.Corrupt, "world array");
            AssertOutcome(JsonEdit.Set(BaseSave(), "world", "{}"), Outcome.Corrupt, "world empty");
            AssertOutcome("[]", Outcome.Corrupt, "array file");
            AssertOutcome("{}", Outcome.Corrupt, "empty object");
            AssertOutcome("null", Outcome.Corrupt, "null file");
            AssertOutcome("   ", Outcome.Corrupt, "blank file");
        }

        /// <summary>Huge declared sizes must not allocate or hang: floor size, rows, ids, counts, a long log.</summary>
        [TestCase("floor.width", "1000000000")]
        [TestCase("floor.height", "1000000000")]
        [TestCase("floor.width", "2147483647")]
        [TestCase("floor.height", "-2147483648")]
        [TestCase("floor.number", "2147483647")]
        [TestCase("creatures[0].x", "2147483647")]
        [TestCase("creatures[0].id", "2147483647")]
        public void HugeSizes_AreCorrupt(string path, string raw)
        {
            AssertOutcome(JsonEdit.Set(BaseSave(), "world." + path, raw), Outcome.Corrupt, path + " = " + raw);
        }

        /// <summary>A huge tile row and a huge bag array: Corrupt (size checks before allocation).</summary>
        [Test]
        public void HugeArrays_AreCorrupt()
        {
            string row = "'" + new string('.', 200000) + "'";
            AssertOutcome(JsonEdit.Set(BaseSave(), "world.floor.tiles[0]", row), Outcome.Corrupt, "huge tile row");
            var sb = new StringBuilder("[");
            for (int i = 0; i < 100000; i++) sb.Append(i == 0 ? "null" : ",null");
            sb.Append(']');
            AssertOutcome(JsonEdit.Set(BaseSave(), "world.bag", sb.ToString()), Outcome.Corrupt, "100000 bag slots");
        }

        /// <summary>Non-JSON numbers (NaN, Infinity) are a parse error; 1e400 / 1.5 / 1e3 are not integers → Corrupt.</summary>
        [TestCase("\"light\":", "NaN")]
        [TestCase("\"light\":", "Infinity")]
        [TestCase("\"light\":", "-Infinity")]
        [TestCase("\"light\":", "1e400")]
        [TestCase("\"light\":", "1.5")]
        [TestCase("\"now\":", "NaN")]
        [TestCase("\"now\":", "1e400")]
        [TestCase("\"hp\":", "NaN")]
        [TestCase("\"hp\":", "-1e400")]
        [TestCase("\"hp\":", "0.5")]
        [TestCase("\"x\":", "NaN")]
        [TestCase("\"nextCreatureId\":", "1e10")]
        public void NaNAndNonIntegers_AreCorrupt(string key, string token)
        {
            string save = BaseSave();
            int at = save.IndexOf(key, StringComparison.Ordinal);
            Assert.IsTrue(at >= 0, key);
            int from = at + key.Length;
            int end = from;
            while (end < save.Length && save[end] != ',' && save[end] != '}' && save[end] != ']') end++;
            string text = save.Substring(0, from) + token + save.Substring(end);
            AssertOutcome(text, Outcome.Corrupt, key + token);
        }

        /// <summary>Review 021 W-01/W-02 and the task: removing any object key anywhere in the save → Corrupt.</summary>
        [Test]
        public void EveryMissingKey_IsCorrupt()
        {
            string save = BaseSave();
            var fails = new List<string>();
            int n = 0;
            foreach (string path in KeyPaths(JsonReader.Parse(save)))
            {
                // gameVersion is informational and never read (SaveCodec doc, DS-20 header) — its removal still loads.
                if (path == "gameVersion") continue;
                n++;
                Outcome o = LoadThroughHost(JsonEdit.Remove(save, path), out string detail, false);
                if (o != Outcome.Corrupt) fails.Add("remove " + path + ": " + o + " " + detail);
            }
            Assert.AreEqual(Outcome.Ok, LoadThroughHost(JsonEdit.Remove(save, "gameVersion"), out string gv), "gameVersion is informational: " + gv);
            TestContext.WriteLine(n + " keys removed");
            Assert.Greater(n, 150, "premise: many keys");
            Assert.IsEmpty(fails, string.Join("\n", fails));
        }

        /// <summary>
        /// Wrong JSON kinds and out-of-range numbers on every leaf of the save. A string where a number belongs, a number
        /// where a string belongs, a fraction, 1e400 → Corrupt. Any other mutation (negative numbers, int.MaxValue, null) may
        /// load only if the loaded run then plays 30 steps without an exception; never an exception from the host.
        /// </summary>
        [Test]
        public void EveryLeaf_WrongKindOrNumber_NeverThrows()
        {
            string save = BaseSave();
            var fails = new List<string>();
            var loadedOk = new List<string>();
            foreach (KeyValuePair<string, JsonKind> leaf in LeafPaths(JsonReader.Parse(save)))
            {
                foreach (KeyValuePair<string, bool> m in Mutations(leaf.Value))
                {
                    string text;
                    try
                    {
                        text = JsonEdit.Set(save, leaf.Key, m.Key);
                    }
                    catch (Exception e)
                    {
                        fails.Add("edit " + leaf.Key + " = " + m.Key + ": " + e.Message);
                        continue;
                    }
                    Outcome o = LoadThroughHost(text, out string detail);
                    string tag = leaf.Key + " = " + m.Key;
                    if (o == Outcome.LoadThrew || o == Outcome.OkThenThrew || o == Outcome.ContractBroken)
                        fails.Add(tag + ": " + o + " " + detail);
                    else if (m.Value && o != Outcome.Corrupt && !leaf.Key.StartsWith("gameVersion", StringComparison.Ordinal))
                        fails.Add(tag + ": expected Corrupt, got " + o);
                    else if (o == Outcome.Ok) loadedOk.Add(tag);
                }
            }
            TestContext.WriteLine("mutations that still load and play (" + loadedOk.Count + "):\n" + string.Join("\n", loadedOk));
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(60, fails.Count))));
        }

        /// <summary>F-019 AC-07 / AC-10: a corrupt save is kept, shows up, and DeleteSave removes it without a record.</summary>
        [Test]
        public void CorruptSave_DeleteRecordsNothing()
        {
            var store = new MemorySaveStore();
            store.WriteRun(BaseSave().Substring(0, 500));
            var h = new GameHost(Db, store, DefaultRules);
            Assert.AreNotEqual(SaveSlotStatus.None, h.SaveStatus);
            Assert.IsFalse(h.ContinueRun().Ok);
            Assert.IsTrue(store.HasRun, "kept");
            string profile = store.ReadProfile();
            h.DeleteSave();
            Assert.IsFalse(store.HasRun);
            Assert.AreEqual(SaveSlotStatus.None, h.SaveStatus);
            Assert.AreEqual(0, h.Profile.TotalRuns);
            Assert.AreEqual(profile, store.ReadProfile(), "no record written");
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Every object key path inside "world" (arrays: first and last element) plus the header keys.</summary>
        internal static List<string> KeyPaths(JsonValue root)
        {
            var list = new List<string>();
            Walk(root, "", list, null);
            return list;
        }

        internal static List<KeyValuePair<string, JsonKind>> LeafPaths(JsonValue root)
        {
            var leaves = new List<KeyValuePair<string, JsonKind>>();
            Walk(root, "", null, leaves);
            return leaves;
        }

        private static void Walk(JsonValue v, string path, List<string> keys, List<KeyValuePair<string, JsonKind>> leaves)
        {
            if (v.Kind == JsonKind.Object)
            {
                foreach (KeyValuePair<string, JsonValue> m in v.Members)
                {
                    string p = path.Length == 0 ? m.Key : path + "." + m.Key;
                    keys?.Add(p);
                    Walk(m.Value, p, keys, leaves);
                }
                return;
            }
            if (v.Kind == JsonKind.Array)
            {
                int count = v.Items.Count;
                if (count == 0) return;
                Walk(v.Items[0], path + "[0]", keys, leaves);
                if (count > 1 && !path.EndsWith("tiles", StringComparison.Ordinal) && !path.EndsWith("remembered", StringComparison.Ordinal))
                    Walk(v.Items[count - 1], path + "[" + (count - 1) + "]", keys, leaves);
                return;
            }
            leaves?.Add(new KeyValuePair<string, JsonKind>(path, v.Kind));
        }

        /// <summary>(raw value, must be Corrupt) per leaf kind.</summary>
        private static IEnumerable<KeyValuePair<string, bool>> Mutations(JsonKind kind)
        {
            switch (kind)
            {
                case JsonKind.Number:
                    yield return new KeyValuePair<string, bool>("'x'", true);
                    yield return new KeyValuePair<string, bool>("1.5", true);
                    yield return new KeyValuePair<string, bool>("1e400", true);
                    yield return new KeyValuePair<string, bool>("true", true);
                    yield return new KeyValuePair<string, bool>("-1", false);
                    yield return new KeyValuePair<string, bool>("-2147483648", false);
                    yield return new KeyValuePair<string, bool>("2147483647", false);
                    yield return new KeyValuePair<string, bool>("null", false);
                    break;
                case JsonKind.String:
                    yield return new KeyValuePair<string, bool>("7", true);
                    yield return new KeyValuePair<string, bool>("'zz_not_an_id'", false);
                    yield return new KeyValuePair<string, bool>("null", false);
                    yield return new KeyValuePair<string, bool>("''", false);
                    break;
                case JsonKind.Bool:
                    yield return new KeyValuePair<string, bool>("1", true);
                    yield return new KeyValuePair<string, bool>("'true'", true);
                    yield return new KeyValuePair<string, bool>("null", true);
                    break;
                case JsonKind.Null:
                    yield return new KeyValuePair<string, bool>("'x'", false);
                    yield return new KeyValuePair<string, bool>("-1", false);
                    break;
            }
        }
    }
}
