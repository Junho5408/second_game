using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Content;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// DS-31 / DS-32 required lists (IC-17) with the IC-20b additions (060): idle pictures of 2..4 frames, the presentation sets of
    /// DS-33 (all-or-none, AD-76 — 060 adds the frame and the creature clip set; 064 the rest), the shape rules of clip sprites that
    /// are present (P-17 / DS-33 table), the sound rule "the 11 legacy sounds or the whole 78-sound catalogue" and the music rule
    /// "a track or a playlist per required id, the planned set all-or-none, P-66 lengths once it is complete" (DS-34).
    /// Ids that depend on the content (species, regions, traps, items, glyphs, elements, statuses, music) come from the
    /// <see cref="ContentDb"/> (read only, AD-28). Never throws for missing data: every problem is one line in the returned list
    /// (empty = valid).
    /// </summary>
    public static class MediaValidator
    {
        public const int TileSize = 16, BossSize = 32, IconSize = 8;

        /// <summary>IC-20b: a creature picture (= its idle clip) has 2..4 frames (before 060 exactly 2).</summary>
        public const int CreatureFramesMin = 2, CreatureFramesMax = 4;

        /// <summary>P-17 / DS-33: idle "seq" 4..8 steps, idle fps 1..4 (bosses 1..2) when present.</summary>
        public const int IdleSeqMin = 4, IdleSeqMax = 8, IdleFpsMax = 4, BossIdleFpsMax = 2;

        /// <summary>IC-20b: the 11 sounds of DS-32 before the catalogue (sfx_move and sfx_item included).</summary>
        public static readonly IReadOnlyList<string> LegacySounds = Array.AsReadOnly(new[]
        {
            "sfx_move", "sfx_hit", "sfx_hit_strong", "sfx_miss", "sfx_reject", "sfx_level_up", "sfx_evolve",
            "sfx_recruit_ok", "sfx_recruit_fail", "sfx_item", "sfx_stairs",
        });

        /// <summary>IC-17 name of <see cref="LegacySounds"/> (kept for existing callers).</summary>
        public static readonly IReadOnlyList<string> RequiredSounds = LegacySounds;

        /// <summary>IC-20b: the 78 sounds of the PRESENTATION §9.3 table, in table order.</summary>
        public static readonly IReadOnlyList<string> SfxCatalogue = Array.AsReadOnly(new[]
        {
            "sfx_step", "sfx_step_grass", "sfx_step_trample", "sfx_step_water", "sfx_step_ash", "sfx_swap",
            "sfx_swing", "sfx_hit", "sfx_hit_strong", "sfx_hit_weak", "sfx_block", "sfx_miss",
            "sfx_cast_fire", "sfx_cast_water", "sfx_cast_ice", "sfx_cast_earth", "sfx_cast_electric", "sfx_heal",
            "sfx_dot", "sfx_hurt_warn", "sfx_hurt_critical", "sfx_faint", "sfx_status_burn", "sfx_status_ice",
            "sfx_status_soak", "sfx_status_sleep", "sfx_status_bad", "sfx_status_good", "sfx_resist", "sfx_status_off",
            "sfx_level_up", "sfx_evolve", "sfx_learn", "sfx_recruit_ok", "sfx_recruit_fail", "sfx_release",
            "sfx_pickup", "sfx_use_fruit", "sfx_use_dew", "sfx_use_charm", "sfx_knot", "sfx_throw",
            "sfx_shatter", "sfx_item_land", "sfx_identify", "sfx_door_open", "sfx_door_close", "sfx_trap",
            "sfx_alarm", "sfx_secret", "sfx_search", "sfx_map_reveal", "sfx_teleport", "sfx_spawn",
            "sfx_summon", "sfx_dispel", "sfx_revive", "sfx_spring", "sfx_stairs", "sfx_stairs_appear",
            "sfx_descend_deep", "sfx_light_dim", "sfx_light_out", "sfx_light_up", "sfx_alert", "sfx_boss_roar",
            "sfx_boss_phase", "sfx_boss_slain", "sfx_run_lost", "sfx_reject", "sfx_ui_click", "sfx_ui_soft",
            "sfx_ui_open", "sfx_ui_close", "sfx_ui_select", "sfx_ui_confirm", "sfx_ui_ready", "sfx_ui_toast",
        });

        /// <summary>IC-20b: the planned music set's 7 tracks (bgm_boss exists already and is not part of the set).</summary>
        public static readonly IReadOnlyList<string> MusicPlan = Array.AsReadOnly(new[]
        {
            "bgm_title", "bgm_moss_a", "bgm_moss_b", "bgm_kiln_a", "bgm_kiln_b", "bgm_boss_finale", "bgm_victory",
        });

        /// <summary>IC-20b: the planned set's 2 playlists (ids = the regions' music ids). Set = MusicPlan + MusicPlaylists.</summary>
        public static readonly IReadOnlyList<string> MusicPlaylists = Array.AsReadOnly(new[] { "bgm_moss", "bgm_kiln" });

        /// <summary>DS-33 set name of the creature clips.</summary>
        public const string CreatureClipsSet = "creature_clips";

        public static IReadOnlyList<string> Validate(PixelArtLibrary art, AudioLibrary audio, ContentDb content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            var errors = new List<string>();
            if (art == null) errors.Add("art: library missing");
            else
            {
                foreach (Requirement r in Requirements(content)) Check(art, r, errors);
                foreach (MediaSet set in Sets(content)) CheckSet(art, set, errors);
                CheckClips(art, content, errors);
            }
            if (audio == null) errors.Add("audio: library missing");
            else
            {
                CheckSounds(audio, errors);
                CheckMusic(audio, content, errors);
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

        /// <summary>
        /// The DS-33 presentation sets for this content (IC-20b). 060: "creature_clips" = for every creature picture (species, plus a
        /// boss's _p2 picture when DS-31 requires it) its run, attack, cast and faint clip ids (<see cref="SpriteKeys.CreatureClip"/>).
        /// 064 adds the other sets here.
        /// </summary>
        public static IReadOnlyList<MediaSet> Sets(ContentDb content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            var clips = new List<string>();
            foreach (CreaturePicture p in CreaturePictures(content))
            {
                for (int i = 1; i < SpriteKeys.ClipNames.Count; i++) clips.Add(SpriteKeys.CreatureClip(p.Id, SpriteKeys.ClipNames[i]));
            }
            return Array.AsReadOnly(new[] { new MediaSet(CreatureClipsSet, clips.AsReadOnly()) });
        }

        /// <summary>The ids of <paramref name="set"/> that <paramref name="art"/> does not have, in set order.</summary>
        public static IReadOnlyList<string> MissingInSet(PixelArtLibrary art, MediaSet set)
        {
            if (set == null) throw new ArgumentNullException(nameof(set));
            var missing = new List<string>();
            foreach (string id in set.Ids)
            {
                if (art == null || !art.TryGet(id, out _)) missing.Add(id);
            }
            return missing.AsReadOnly();
        }

        // ------------------------------------------------------------------ art

        private sealed class Requirement
        {
            internal Requirement(string id, int size, int framesMin, int framesMax, string recolorKeys = null)
            {
                Id = id;
                Size = size;
                FramesMin = framesMin;
                FramesMax = framesMax;
                RecolorKeys = recolorKeys;
            }

            internal string Id { get; }
            internal int Size { get; }

            /// <summary>Allowed frame count range; 0..0 = any (1..4).</summary>
            internal int FramesMin { get; }

            internal int FramesMax { get; }

            /// <summary>Characters that must be recolor keys (null = none).</summary>
            internal string RecolorKeys { get; }
        }

        private readonly struct CreaturePicture
        {
            internal CreaturePicture(string id, bool boss)
            {
                Id = id;
                Boss = boss;
            }

            internal string Id { get; }

            internal bool Boss { get; }
        }

        /// <summary>DS-31 creature pictures: every species, and a boss's _p2 picture when phase 2 changes element.</summary>
        private static List<CreaturePicture> CreaturePictures(ContentDb db)
        {
            var list = new List<CreaturePicture>();
            foreach (SpeciesDef s in db.SpeciesList)
            {
                bool boss = s.BossPhases.Count > 0;
                list.Add(new CreaturePicture(SpriteKeys.Creature(s.Id), boss));
                if (boss && s.BossPhases.Count > 1 && !string.Equals(s.BossPhases[0].ElementId, s.BossPhases[1].ElementId, StringComparison.Ordinal))
                    list.Add(new CreaturePicture(SpriteKeys.CreaturePhase2(s.Id), true));
            }
            return list;
        }

        private static List<Requirement> Requirements(ContentDb db)
        {
            var list = new List<Requirement>();
            // creatures.json: every species (= its idle clip), 2..4 frames; bosses 32×32 (+ _p2 when phase 2 changes element).
            foreach (CreaturePicture p in CreaturePictures(db))
                list.Add(new Requirement(p.Id, p.Boss ? BossSize : TileSize, CreatureFramesMin, CreatureFramesMax));
            // tiles.json: per region palette + trap tiles.
            var palettes = new List<string>();
            foreach (RegionDef r in db.Regions)
            {
                if (r.PaletteId == null || palettes.Contains(r.PaletteId)) continue;
                palettes.Add(r.PaletteId);
                foreach (string n in SpriteKeys.TileNames) list.Add(new Requirement(SpriteKeys.Tile(r.PaletteId, n), TileSize, 0, 0));
            }
            foreach (TrapDef t in db.TrapList) list.Add(new Requirement(SpriteKeys.Trap(t.Id), TileSize, 0, 0));
            // items.json: identified-from-start items, the two templates, charm glyphs.
            foreach (ItemDef i in db.ItemList)
            {
                if (!i.Unidentified) list.Add(new Requirement(SpriteKeys.Item(i.Id), TileSize, 0, 0));
            }
            list.Add(new Requirement(SpriteKeys.DewTemplate, TileSize, 0, 0, "12"));
            list.Add(new Requirement(SpriteKeys.CharmTemplate, TileSize, 0, 0));
            foreach (NamePoolEntry g in db.Names.CharmGlyphs) list.Add(new Requirement(SpriteKeys.Glyph(g.Id), IconSize, 0, 0));
            // ui.json: element and status icons, cursors and marks.
            foreach (ElementDef e in db.ElementList) list.Add(new Requirement(SpriteKeys.ElementIcon(e.Id), IconSize, 0, 0));
            foreach (StatusDef st in db.StatusList) list.Add(new Requirement(SpriteKeys.StatusIcon(st.Id), IconSize, 0, 0));
            foreach (string u in SpriteKeys.UiNames) list.Add(new Requirement(SpriteKeys.Ui(u), TileSize, 0, 0));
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
            if (r.FramesMin > 0 && (s.Frames.Count < r.FramesMin || s.Frames.Count > r.FramesMax))
                errors.Add("art: " + r.Id + " has " + Num(s.Frames.Count) + " frames, expected " + Range(r.FramesMin, r.FramesMax));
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

        /// <summary>AD-76: a set is complete or empty; a partial set names its first 5 missing ids.</summary>
        private static void CheckSet(PixelArtLibrary art, MediaSet set, List<string> errors)
        {
            IReadOnlyList<string> missing = MissingInSet(art, set);
            if (missing.Count == 0 || missing.Count == set.Ids.Count) return;
            var shown = new List<string>();
            for (int i = 0; i < missing.Count && i < 5; i++) shown.Add(missing[i]);
            errors.Add(set.Name + ": partial set, missing " + string.Join(", ", shown) + (missing.Count > 5 ? "…" : ""));
        }

        /// <summary>
        /// P-17 / DS-33 shapes of what is present (complete set or not): the idle picture's optional seq (4..8 steps) and fps (1..4,
        /// bosses 1..2); every clip sprite that exists has its base picture's size and the table's frame count and fps (fps may be
        /// absent — the Runtime then uses the table value).
        /// </summary>
        private static void CheckClips(PixelArtLibrary art, ContentDb db, List<string> errors)
        {
            foreach (CreaturePicture p in CreaturePictures(db))
            {
                if (!art.TryGet(p.Id, out PixelSprite idle)) continue;
                if (idle.Sequence != null && (idle.Sequence.Count < IdleSeqMin || idle.Sequence.Count > IdleSeqMax))
                    errors.Add("art: " + p.Id + " idle seq has " + Num(idle.Sequence.Count) + " steps, expected " + Range(IdleSeqMin, IdleSeqMax));
                int maxFps = p.Boss ? BossIdleFpsMax : IdleFpsMax;
                if (idle.Fps > maxFps) errors.Add("art: " + p.Id + " idle fps " + Num(idle.Fps) + ", expected " + Range(1, maxFps));
                for (int i = 1; i < SpriteKeys.ClipNames.Count; i++)
                {
                    string clip = SpriteKeys.ClipNames[i];
                    string id = SpriteKeys.CreatureClip(p.Id, clip);
                    if (!art.TryGet(id, out PixelSprite s)) continue;
                    if (s.Width != idle.Width || s.Height != idle.Height)
                        errors.Add("art: " + id + " is " + Num(s.Width) + "x" + Num(s.Height) + ", expected its base picture's " + Num(idle.Width) + "x" + Num(idle.Height));
                    ClipShape(clip, p.Boss, out int fMin, out int fMax, out int fpsMin, out int fpsMax);
                    if (s.Frames.Count < fMin || s.Frames.Count > fMax)
                        errors.Add("art: " + id + " has " + Num(s.Frames.Count) + " frames, expected " + Range(fMin, fMax));
                    if (s.Fps != 0 && (s.Fps < fpsMin || s.Fps > fpsMax))
                        errors.Add("art: " + id + " fps " + Num(s.Fps) + ", expected " + Range(fpsMin, fpsMax));
                }
            }
        }

        /// <summary>DS-33 creature clip table: frames and fps per clip (16×16 species / 32×32 bosses).</summary>
        public static void ClipShape(string clip, bool boss, out int framesMin, out int framesMax, out int fpsMin, out int fpsMax)
        {
            switch (clip)
            {
                case "run":
                    framesMin = 2;
                    framesMax = boss ? 2 : 4;
                    fpsMin = boss ? 8 : 10;
                    fpsMax = boss ? 8 : 16;
                    return;
                case "attack":
                    framesMin = framesMax = 3;
                    fpsMin = fpsMax = 15;
                    return;
                case "cast":
                    framesMin = framesMax = 2;
                    fpsMin = fpsMax = boss ? 8 : 10;
                    return;
                case "faint":
                    framesMin = framesMax = boss ? 4 : 3;
                    fpsMin = fpsMax = boss ? 8 : 10;
                    return;
                default:   // idle
                    framesMin = CreatureFramesMin;
                    framesMax = CreatureFramesMax;
                    fpsMin = 1;
                    fpsMax = boss ? BossIdleFpsMax : IdleFpsMax;
                    return;
            }
        }

        // ------------------------------------------------------------------ audio

        /// <summary>IC-20b 4: all legacy sounds or the whole catalogue (then the legacy ids may be gone).</summary>
        private static void CheckSounds(AudioLibrary audio, List<string> errors)
        {
            var missingLegacy = Missing(LegacySounds, id => audio.TryGetSound(id, out _));
            var missingCatalogue = Missing(SfxCatalogue, id => audio.TryGetSound(id, out _));
            if (missingLegacy.Count == 0 || missingCatalogue.Count == 0) return;
            foreach (string id in missingLegacy) errors.Add("sfx.json: missing sound " + id);
            // Legacy ids that are also catalogue ids do not start the catalogue; a catalogue-only id does.
            bool started = false;
            foreach (string id in SfxCatalogue)
            {
                bool legacy = false;
                foreach (string l in LegacySounds) legacy |= string.Equals(l, id, StringComparison.Ordinal);
                if (!legacy && audio.TryGetSound(id, out _)) started = true;
            }
            if (started) errors.Add("sfx.json: partial catalogue, missing " + First5(missingCatalogue));
        }

        /// <summary>IC-20b 5: each required id is a track or a playlist; the planned set is all-or-none; complete → P-66 lengths.</summary>
        private static void CheckMusic(AudioLibrary audio, ContentDb content, List<string> errors)
        {
            foreach (string id in RequiredMusic(content))
            {
                if (!audio.TryGetTrack(id, out _) && !audio.TryGetPlaylist(id, out _)) errors.Add("music.json: missing track " + id);
            }
            // The plan's playlist ids are today's region track ids (bgm_moss, bgm_kiln): only a playlist counts for the set.
            var missing = Missing(MusicPlan, id => audio.TryGetTrack(id, out _));
            missing.AddRange(Missing(MusicPlaylists, id => audio.TryGetPlaylist(id, out _)));
            if (missing.Count == MusicPlan.Count + MusicPlaylists.Count) return;
            if (missing.Count > 0)
            {
                errors.Add("music.json: partial music plan, missing " + First5(missing));
                return;
            }
            foreach (string id in MusicPlan) CheckLength(audio, id, errors);
            CheckLength(audio, "bgm_boss", errors);
        }

        /// <summary>P-66 AC-01 loop lengths (bars × beats × 60 / bpm).</summary>
        public static bool TryLengthRange(string trackId, out double min, out double max)
        {
            switch (trackId)
            {
                case "bgm_title":
                case "bgm_moss_a":
                case "bgm_moss_b":
                case "bgm_kiln_a":
                case "bgm_kiln_b":
                    min = 60;
                    max = 90;
                    return true;
                case "bgm_boss":
                case "bgm_boss_finale":
                    min = 40;
                    max = 60;
                    return true;
                case "bgm_victory":
                    min = 20;
                    max = 30;
                    return true;
                default:
                    min = max = 0;
                    return false;
            }
        }

        private static void CheckLength(AudioLibrary audio, string id, List<string> errors)
        {
            if (!audio.TryGetTrack(id, out MusicTrack t))
            {
                if (string.Equals(id, "bgm_boss", StringComparison.Ordinal)) return;   // reported by the required list
                errors.Add("music.json: missing track " + id);
                return;
            }
            if (!TryLengthRange(id, out double min, out double max)) return;
            double s = t.LoopSeconds;
            if (s < min - 1e-9 || s > max + 1e-9)
                errors.Add("music.json: " + id + " loop is " + s.ToString("0.##", CultureInfo.InvariantCulture) + " s, expected " +
                           Num((int)min) + ".." + Num((int)max) + " s (P-66)");
        }

        private static List<string> Missing(IReadOnlyList<string> ids, Func<string, bool> has)
        {
            var list = new List<string>();
            foreach (string id in ids)
            {
                if (!has(id)) list.Add(id);
            }
            return list;
        }

        private static string First5(List<string> ids)
        {
            var shown = new List<string>();
            for (int i = 0; i < ids.Count && i < 5; i++) shown.Add(ids[i]);
            return string.Join(", ", shown) + (ids.Count > 5 ? "…" : "");
        }

        private static string Range(int a, int b) => a == b ? Num(a) : Num(a) + ".." + Num(b);

        private static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);
    }
}
