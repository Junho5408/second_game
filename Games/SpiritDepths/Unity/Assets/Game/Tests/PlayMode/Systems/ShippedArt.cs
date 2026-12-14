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
    /// The shipped art files (Resources "Art/…", <see cref="SpriteBank.ArtFiles"/> and the present <see cref="SpriteBank.OptionalArtFiles"/>)
    /// as a library for <see cref="AppOptions.Art"/> (062, from 063): tests that check the P-17 / P-08 / P-02 / WP4 fallbacks <b>without</b>
    /// presentation-set pictures must not depend on whether the shipped data has them yet. <see cref="ClipLess"/> drops every id of the
    /// DS-33 presentation sets (<see cref="MediaValidator.Sets"/> — creature clips, fx, region pieces, ui chrome, title). 064 (073 W-4):
    /// the one clip-less art helper — the former <c>FxRig.ClipLessArtWith</c> / <c>FxRig.BootWithArt</c> are <see cref="ClipLess"/> with
    /// an edit and <see cref="BootWith"/>.
    /// </summary>
    internal static class ShippedArt
    {
        /// <summary>
        /// The shipped art without the ids of any DS-33 set; each other sprite passed through <paramref name="edit"/> (its JSON object →
        /// the object to keep; null = drop it). <paramref name="edit"/> null = keep every other sprite as is.
        /// </summary>
        public static PixelArtLibrary ClipLess(ContentDb db, Func<JsonValue, JsonValue> edit = null)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            var drop = new HashSet<string>(StringComparer.Ordinal);
            foreach (MediaSet set in MediaValidator.Sets(db))
            {
                foreach (string id in set.Ids) drop.Add(id);
            }
            var names = new List<string>(SpriteBank.ArtFiles);
            names.AddRange(SpriteBank.OptionalArtFiles);
            var files = new List<KeyValuePair<string, string>>();
            foreach (string name in names)
            {
                var asset = Resources.Load<TextAsset>(SpriteBank.ResourcesFolder + name);
                if (asset == null) continue;
                files.Add(new KeyValuePair<string, string>(name + ".json", Without(asset.text, drop, edit)));
            }
            return PixelArtLibrary.ParseNamed(files);
        }

        /// <summary>An app booted (and its boot fade settled) with <see cref="ClipLess"/> art.</summary>
        public static GameApp BootClipLess() => BootWith(db => ClipLess(db));

        /// <summary>An app booted (boot fade settled) with the art library <paramref name="art"/> makes from the content.</summary>
        public static GameApp BootWith(Func<ContentDb, PixelArtLibrary> art)
        {
            if (art == null) throw new ArgumentNullException(nameof(art));
            GameApp probe = AppRig.Boot();
            PixelArtLibrary library = art(AppRig.Db(probe));
            GameApp.Shutdown();
            AppOptions options = AppOptions.ForTests();
            options.Art = library;
            GameApp app = GameApp.Boot(options);
            AppRig.Settle(app);
            return app;
        }

        private static string Without(string json, HashSet<string> drop, Func<JsonValue, JsonValue> edit)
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
                    if (drop.Contains(s["id"].AsString)) continue;
                    JsonValue edited = edit == null ? s : edit(s);
                    if (edited != null) kept.Add(edited);
                }
                members.Add(new KeyValuePair<string, JsonValue>(m.Key, JsonValue.MakeArray(kept)));
            }
            return JsonWriter.Write(JsonValue.MakeObject(members));
        }
    }
}
