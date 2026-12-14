using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Media;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// The shipped art files (Resources "Art/…") as a library for <see cref="AppOptions.Art"/> (062, from 063): tests that check the
    /// P-17 / P-08 / P-02 fallbacks of creatures <b>without</b> clip pictures must not depend on whether the shipped data has them yet.
    /// <see cref="ClipLess"/> drops every id of the DS-33 presentation sets (<see cref="MediaValidator.Sets"/> — the creature clips).
    /// </summary>
    internal static class ShippedArt
    {
        /// <summary>The shipped art without the ids of any DS-33 set (creature run / attack / cast / faint clips).</summary>
        public static PixelArtLibrary ClipLess(ContentDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            var drop = new HashSet<string>(StringComparer.Ordinal);
            foreach (MediaSet set in MediaValidator.Sets(db))
            {
                foreach (string id in set.Ids) drop.Add(id);
            }
            var files = new List<KeyValuePair<string, string>>();
            foreach (string name in SpriteBank.ArtFiles)
            {
                var asset = Resources.Load<TextAsset>(SpriteBank.ResourcesFolder + name);
                if (asset == null) continue;
                files.Add(new KeyValuePair<string, string>(name + ".json", Without(asset.text, drop)));
            }
            return PixelArtLibrary.ParseNamed(files);
        }

        /// <summary>An app booted (and its boot fade settled) with <see cref="ClipLess"/> art.</summary>
        public static GameApp BootClipLess()
        {
            GameApp probe = AppRig.Boot();
            PixelArtLibrary art = ClipLess(AppRig.Db(probe));
            GameApp.Shutdown();
            AppOptions options = AppOptions.ForTests();
            options.Art = art;
            GameApp app = GameApp.Boot(options);
            AppRig.Settle(app);
            return app;
        }

        private static string Without(string json, HashSet<string> drop)
        {
            JsonValue root = JsonReader.Parse(json);
            var members = new List<KeyValuePair<string, JsonValue>>();
            foreach (KeyValuePair<string, JsonValue> m in root.Members)
            {
                if (m.Key != "sprites")
                {
                    members.Add(m);
                    continue;
                }
                var kept = new List<JsonValue>();
                foreach (JsonValue s in m.Value.Items)
                {
                    if (!drop.Contains(s["id"].AsString)) kept.Add(s);
                }
                members.Add(new KeyValuePair<string, JsonValue>(m.Key, JsonValue.MakeArray(kept)));
            }
            return JsonWriter.Write(JsonValue.MakeObject(members));
        }
    }
}
