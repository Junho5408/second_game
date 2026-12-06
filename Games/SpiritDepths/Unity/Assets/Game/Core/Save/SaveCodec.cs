using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Save
{
    /// <summary>
    /// The run save file (IC-14b, DS-20): <c>{"saveVersion":1,"gameVersion":"…","world":WorldJson}</c>, compact canonical JSON.
    /// <para>Versioning (DS-20 "버전", R-028, DECISIONS 2026-12-01): a save whose <c>saveVersion</c> is not
    /// <see cref="Version"/> is rejected with <see cref="LoadError.Version"/> and no world is built (F-019 AC-04) — v1 has no
    /// migration. A future format bumps <see cref="Version"/> and adds the upgrade step where <see cref="Decode"/> checks
    /// the version (the only place that reads the header). <c>gameVersion</c> is informational and never checked.</para>
    /// <para>Everything else that cannot be read — empty text, malformed JSON, a missing or non-integer saveVersion, a missing
    /// world, any <see cref="WorldDecoder"/> error — is <see cref="LoadError.Corrupt"/>.</para>
    /// </summary>
    public static class SaveCodec
    {
        public const int Version = 1;

        private const string VersionKey = "saveVersion";
        private const string GameVersionKey = "gameVersion";
        private const string WorldKey = "world";

        /// <summary>The save text of <paramref name="w"/> (null → ArgumentNullException).</summary>
        public static string Encode(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            return JsonWriter.Write(new JsonObjectBuilder()
                .Add(VersionKey, Version)
                .Add(GameVersionKey, GameInfo.Version)
                .Add(WorldKey, WorldJson.ToJson(w))
                .Build());
        }

        /// <summary>
        /// Ok(world, 1) | Failure(Version, found, …) for another saveVersion (no world) | Failure(Corrupt, found or 0, …).
        /// db / rules null → ArgumentNullException.
        /// </summary>
        public static LoadResult Decode(string json, ContentDb db, RuleSet rules)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (string.IsNullOrEmpty(json)) return LoadResult.Failure(LoadError.Corrupt, 0, "empty save");
            JsonValue root;
            try
            {
                root = JsonReader.Parse(json);
            }
            catch (JsonException e)
            {
                return LoadResult.Failure(LoadError.Corrupt, 0, "save is not JSON: " + e.Message);
            }
            int? version = VersionOf(root);
            if (!version.HasValue) return LoadResult.Failure(LoadError.Corrupt, 0, "saveVersion missing or not an integer");
            if (version.Value != Version)
                return LoadResult.Failure(LoadError.Version, version.Value, "saveVersion " + version.Value + " is not " + Version);
            JsonValue world = root[WorldKey];
            if (world == null || world.Kind != JsonKind.Object) return LoadResult.Failure(LoadError.Corrupt, version.Value, "world missing");
            try
            {
                return LoadResult.Success(WorldDecoder.Decode(world, db, rules), version.Value);
            }
            catch (FormatException e)
            {
                return LoadResult.Failure(LoadError.Corrupt, version.Value, e.Message);
            }
        }

        /// <summary>The saveVersion of the header; null/empty, malformed JSON, no object or no integer saveVersion → null.</summary>
        public static int? PeekVersion(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                return VersionOf(JsonReader.Parse(json));
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static int? VersionOf(JsonValue root)
        {
            if (root == null || root.Kind != JsonKind.Object) return null;
            JsonValue v = root[VersionKey];
            if (v == null || v.Kind != JsonKind.Number) return null;
            try
            {
                return v.AsInt;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
