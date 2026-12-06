using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Session;

namespace SpiritDepths.Core.Save
{
    /// <summary>
    /// The record file <c>profile.json</c> (DS-21, R-028, IC-14b). Encoding is canonical: <c>winsByStarter</c> lists the
    /// three starters in DS-21 order (sparknut, puddlit, frostbun — zeros included) followed by any other starter id that has
    /// wins, in ordinal order; <c>recent</c> newest first; <c>guidesSeen</c> in ordinal order.
    /// <para>Decoding never fails: null/empty text, malformed JSON, <c>profileVersion</c> ≠ <see cref="Version"/> or any
    /// shape/range error (missing key, wrong kind, negative count, volume outside 0..100, unknown result) → a new
    /// <see cref="Profile"/> (DS-21 "읽기 실패 → 새 프로필"; the host overwrites the file on its next profile write).</para>
    /// </summary>
    public static class ProfileCodec
    {
        public const int Version = 1;

        /// <summary>DS-21 starter order of <c>winsByStarter</c> (the codec has no ContentDb; matches species.json starterOrder).</summary>
        private static readonly IReadOnlyList<string> StarterOrder = Array.AsReadOnly(new[] { "sparknut", "puddlit", "frostbun" });

        private static bool IsListedStarter(string id)
        {
            for (int i = 0; i < StarterOrder.Count; i++)
            {
                if (string.Equals(StarterOrder[i], id, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>Canonical compact JSON of <paramref name="p"/> (null → ArgumentNullException).</summary>
        public static string Encode(Profile p)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            var wins = new List<JsonValue>();
            for (int i = 0; i < StarterOrder.Count; i++) wins.Add(WinPair(StarterOrder[i], p.WinsOf(StarterOrder[i])));
            var others = new List<string>();
            foreach (KeyValuePair<string, int> kv in p.WinsByStarter)
            {
                if (!IsListedStarter(kv.Key)) others.Add(kv.Key);
            }
            others.Sort(StringComparer.Ordinal);
            for (int i = 0; i < others.Count; i++) wins.Add(WinPair(others[i], p.WinsOf(others[i])));

            var recent = new List<JsonValue>();
            for (int i = 0; i < p.Recent.Count; i++) recent.Add(RecordJson(p.Recent[i]));
            var guides = new List<JsonValue>();
            for (int i = 0; i < p.GuidesSeen.Count; i++) guides.Add(JsonValue.MakeString(p.GuidesSeen[i]));

            Settings s = p.Settings;
            return JsonWriter.Write(new JsonObjectBuilder()
                .Add("profileVersion", Version)
                .Add("totalRuns", p.TotalRuns)
                .Add("wins", p.Wins)
                .Add("winsByStarter", JsonValue.MakeArray(wins))
                .Add("bestFloor", p.BestFloor)
                .Add("recent", JsonValue.MakeArray(recent))
                .Add("guidesSeen", JsonValue.MakeArray(guides))
                .Add("guidesEnabled", p.GuidesEnabled)
                .Add("settings", new JsonObjectBuilder()
                    .Add("bgmVolume", s.BgmVolume)
                    .Add("sfxVolume", s.SfxVolume)
                    .Add("fastMoves", s.FastMoves)
                    .Add("fullscreen", s.Fullscreen)
                    .Build())
                .Build());
        }

        /// <summary>The stored profile, or a new one when the text is null, unreadable or of another version.</summary>
        public static Profile Decode(string json)
        {
            if (string.IsNullOrEmpty(json)) return new Profile();
            try
            {
                return Read(JsonReader.Parse(json)) ?? new Profile();
            }
            catch (JsonException)
            {
                return new Profile();
            }
            catch (FormatException)
            {
                return new Profile();
            }
            catch (ArgumentException)
            {
                return new Profile();
            }
        }

        private static JsonValue WinPair(string starter, int wins) =>
            JsonValue.MakeArray(new[] { JsonValue.MakeString(starter), JsonValue.MakeNumber(wins) });

        private static JsonValue RecordJson(RunRecord r)
        {
            var allies = new List<JsonValue>();
            for (int i = 0; i < r.AllySpeciesIds.Count; i++) allies.Add(JsonValue.MakeString(r.AllySpeciesIds[i]));
            return new JsonObjectBuilder()
                .Add("result", r.Result.ToString().ToLowerInvariant())
                .Add("floor", r.Floor)
                .Add("starter", r.StarterId)
                .Add("hero", r.HeroSpeciesId)
                .Add("level", r.HeroLevel)
                .Add("time", r.Time)
                .Add("allies", JsonValue.MakeArray(allies))
                .Add("cause", r.Cause)
                .Add("seed", (long)r.Seed)
                .Build();
        }

        /// <summary>null when the version is not <see cref="Version"/>; shape errors throw FormatException.</summary>
        private static Profile Read(JsonValue root)
        {
            if (root == null || root.Kind != JsonKind.Object) return null;
            JsonValue version = root["profileVersion"];
            if (version == null || version.Kind != JsonKind.Number) return null;
            if (SaveJson.AsLong(version, root, "profileVersion") != Version) return null;

            var p = new Profile();
            p.TotalRuns = SaveJson.IntAtLeast(root, "totalRuns", 0);
            p.Wins = SaveJson.IntAtLeast(root, "wins", 0);
            IReadOnlyList<JsonValue> wins = SaveJson.Arr(root, "winsByStarter");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < wins.Count; i++)
            {
                IReadOnlyList<JsonValue> pair = SaveJson.Tuple(wins[i], root, "winsByStarter", 2);
                string starter = SaveJson.AsStr(pair[0], wins[i], "0");
                int n = SaveJson.AsInt(pair[1], wins[i], "1");
                if (n < 0) throw SaveJson.Bad(wins[i], "1", "negative wins");
                if (!seen.Add(starter)) throw SaveJson.Bad(root, "winsByStarter", "duplicate starter '" + starter + "'");
                if (n > 0 || !IsListedStarter(starter)) p.SetWins(starter, n);
            }
            p.BestFloor = SaveJson.IntAtLeast(root, "bestFloor", 0);

            IReadOnlyList<JsonValue> recent = SaveJson.Arr(root, "recent");
            int keep = Math.Min(recent.Count, Profile.RecentCapacity);
            for (int i = keep - 1; i >= 0; i--) p.AddRecent(ReadRecord(SaveJson.ExpectObject(recent[i], root, "recent")));

            IReadOnlyList<JsonValue> guides = SaveJson.Arr(root, "guidesSeen");
            for (int i = 0; i < guides.Count; i++) p.MarkGuideSeen(SaveJson.AsStr(guides[i], root, "guidesSeen"));
            p.GuidesEnabled = SaveJson.Bool(root, "guidesEnabled");

            JsonValue s = SaveJson.Obj(root, "settings");
            p.Settings = new Settings(SaveJson.Int(s, "bgmVolume"), SaveJson.Int(s, "sfxVolume"),
                                      SaveJson.Bool(s, "fastMoves"), SaveJson.Bool(s, "fullscreen"));
            return p;
        }

        private static RunRecord ReadRecord(JsonValue r)
        {
            RunResult result = SaveJson.EnumOf<RunResult>(r, "result");
            if (result == RunResult.None) throw SaveJson.Bad(r, "result", "a record needs a result");
            int floor = SaveJson.IntAtLeast(r, "floor", 0);
            string starter = SaveJson.Str(r, "starter");
            string hero = SaveJson.Str(r, "hero");
            int level = SaveJson.IntAtLeast(r, "level", 1);
            string time = SaveJson.Str(r, "time");
            IReadOnlyList<JsonValue> alliesJson = SaveJson.Arr(r, "allies");
            var allies = new List<string>();
            for (int i = 0; i < alliesJson.Count; i++) allies.Add(SaveJson.AsStr(alliesJson[i], r, "allies"));
            string cause = SaveJson.StrOrNull(r, "cause");
            long seed = SaveJson.AsLong(SaveJson.Member(r, "seed"), r, "seed");
            if (seed < 0 || seed > uint.MaxValue) throw SaveJson.Bad(r, "seed", "seed out of range");
            return new RunRecord(result, floor, starter, hero, level, time, allies, cause, (uint)seed);
        }
    }
}
