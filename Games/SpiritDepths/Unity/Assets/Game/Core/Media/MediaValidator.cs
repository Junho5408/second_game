using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Content;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// DS-31 / DS-32 required lists (IC-17). Ids that depend on the content (species, regions, traps, items, glyphs,
    /// elements, statuses, music) come from the <see cref="ContentDb"/> (read only, AD-28). Never throws for missing data:
    /// every problem is one line in the returned list (empty = valid).
    /// </summary>
    public static class MediaValidator
    {
        public const int TileSize = 16, BossSize = 32, IconSize = 8;
        public const int CreatureFrames = 2;

        /// <summary>DS-32 required sound effects (IC-18 event → sound table).</summary>
        public static readonly IReadOnlyList<string> RequiredSounds = Array.AsReadOnly(new[]
        {
            "sfx_move", "sfx_hit", "sfx_hit_strong", "sfx_miss", "sfx_reject", "sfx_level_up", "sfx_evolve",
            "sfx_recruit_ok", "sfx_recruit_fail", "sfx_item", "sfx_stairs",
        });

        public static IReadOnlyList<string> Validate(PixelArtLibrary art, AudioLibrary audio, ContentDb content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            var errors = new List<string>();
            if (art == null) errors.Add("art: library missing");
            else
            {
                foreach (Requirement r in Requirements(content)) Check(art, r, errors);
            }
            if (audio == null) errors.Add("audio: library missing");
            else
            {
                foreach (string id in RequiredSounds)
                {
                    if (!audio.TryGetSound(id, out _)) errors.Add("sfx.json: missing sound " + id);
                }
                foreach (string id in RequiredMusic(content))
                {
                    if (!audio.TryGetTrack(id, out _)) errors.Add("music.json: missing track " + id);
                }
            }
            return errors.AsReadOnly();
        }

        /// <summary>Every sprite id DS-31 requires for this content, in table order (creatures, tiles, items, ui).</summary>
        public static IReadOnlyList<string> RequiredSpriteIds(ContentDb content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            var ids = new List<string>();
            foreach (Requirement r in Requirements(content)) ids.Add(r.Id);
            return ids.AsReadOnly();
        }

        /// <summary>Region music ids (definition order, no duplicates) then the boss music id.</summary>
        public static IReadOnlyList<string> RequiredMusic(ContentDb content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            var ids = new List<string>();
            foreach (RegionDef r in content.Regions)
            {
                if (r.MusicId != null && !ids.Contains(r.MusicId)) ids.Add(r.MusicId);
            }
            if (content.BossMusicId != null && !ids.Contains(content.BossMusicId)) ids.Add(content.BossMusicId);
            return ids.AsReadOnly();
        }

        private sealed class Requirement
        {
            internal Requirement(string id, int size, int frames, string recolorKeys = null)
            {
                Id = id;
                Size = size;
                Frames = frames;
                RecolorKeys = recolorKeys;
            }

            internal string Id { get; }
            internal int Size { get; }

            /// <summary>Exact frame count; 0 = any (1..4).</summary>
            internal int Frames { get; }

            /// <summary>Characters that must be recolor keys (null = none).</summary>
            internal string RecolorKeys { get; }
        }

        private static List<Requirement> Requirements(ContentDb db)
        {
            var list = new List<Requirement>();
            // creatures.json: every species, 2 frames; bosses 32×32 (+ _p2 when phase 2 changes element).
            foreach (SpeciesDef s in db.SpeciesList)
            {
                bool boss = s.BossPhases.Count > 0;
                list.Add(new Requirement(SpriteKeys.Creature(s.Id), boss ? BossSize : TileSize, CreatureFrames));
                if (boss && s.BossPhases.Count > 1 && !string.Equals(s.BossPhases[0].ElementId, s.BossPhases[1].ElementId, StringComparison.Ordinal))
                    list.Add(new Requirement(SpriteKeys.CreaturePhase2(s.Id), BossSize, CreatureFrames));
            }
            // tiles.json: per region palette + trap tiles.
            var palettes = new List<string>();
            foreach (RegionDef r in db.Regions)
            {
                if (r.PaletteId == null || palettes.Contains(r.PaletteId)) continue;
                palettes.Add(r.PaletteId);
                foreach (string n in SpriteKeys.TileNames) list.Add(new Requirement(SpriteKeys.Tile(r.PaletteId, n), TileSize, 0));
            }
            foreach (TrapDef t in db.TrapList) list.Add(new Requirement(SpriteKeys.Trap(t.Id), TileSize, 0));
            // items.json: identified-from-start items, the two templates, charm glyphs.
            foreach (ItemDef i in db.ItemList)
            {
                if (!i.Unidentified) list.Add(new Requirement(SpriteKeys.Item(i.Id), TileSize, 0));
            }
            list.Add(new Requirement(SpriteKeys.DewTemplate, TileSize, 0, "12"));
            list.Add(new Requirement(SpriteKeys.CharmTemplate, TileSize, 0));
            foreach (NamePoolEntry g in db.Names.CharmGlyphs) list.Add(new Requirement(SpriteKeys.Glyph(g.Id), IconSize, 0));
            // ui.json: element and status icons, cursors and marks.
            foreach (ElementDef e in db.ElementList) list.Add(new Requirement(SpriteKeys.ElementIcon(e.Id), IconSize, 0));
            foreach (StatusDef st in db.StatusList) list.Add(new Requirement(SpriteKeys.StatusIcon(st.Id), IconSize, 0));
            foreach (string u in SpriteKeys.UiNames) list.Add(new Requirement(SpriteKeys.Ui(u), TileSize, 0));
            return list;
        }

        private static void Check(PixelArtLibrary art, Requirement r, List<string> errors)
        {
            if (!art.TryGet(r.Id, out PixelSprite s))
            {
                errors.Add("art: missing sprite " + r.Id);
                return;
            }
            if (s.Width != r.Size || s.Height != r.Size)
                errors.Add("art: " + r.Id + " is " + Num(s.Width) + "x" + Num(s.Height) + ", expected " + Num(r.Size) + "x" + Num(r.Size));
            if (r.Frames > 0 && s.Frames.Count != r.Frames)
                errors.Add("art: " + r.Id + " has " + Num(s.Frames.Count) + " frames, expected " + Num(r.Frames));
            if (r.RecolorKeys != null)
            {
                string missing = "";
                foreach (char c in r.RecolorKeys)
                {
                    bool found = false;
                    for (int i = 0; i < s.RecolorKeys.Count; i++) found |= s.RecolorKeys[i] == c;
                    if (!found) missing += c;
                }
                if (missing.Length > 0) errors.Add("art: " + r.Id + " needs recolor keys \"" + missing + "\" (DS-30)");
            }
        }

        private static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);
    }
}
