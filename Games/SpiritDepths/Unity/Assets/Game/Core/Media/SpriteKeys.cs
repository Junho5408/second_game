using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.Media
{
    /// <summary>Sprite id rules of DS-30 (one place, used by MediaValidator, SpriteBank and BoardView).</summary>
    public static class SpriteKeys
    {
        public const string DewTemplate = "item_dew_template";
        public const string CharmTemplate = "item_charm_template";

        /// <summary>DS-31 tile names per region palette (floor_0/floor_1 are the decoration variants).</summary>
        public static readonly IReadOnlyList<string> TileNames = Array.AsReadOnly(new[]
        {
            "floor_0", "floor_1", "wall", "door_closed", "door_open", "grass_tall", "grass_short", "water",
            "stairs_up", "stairs_down", "spring", "spring_dry", "ash",
        });

        /// <summary>DS-31 ui.json 16×16 sprites (without the "ui_" prefix).</summary>
        public static readonly IReadOnlyList<string> UiNames =
            Array.AsReadOnly(new[] { "cursor", "target", "target_bad", "alert", "focus", "stairs_hint" });

        public static string Creature(string speciesId) => "creature_" + Req(speciesId);

        /// <summary>P-17 clip names in table order (IC-20a). "idle" is the base picture itself.</summary>
        public static readonly IReadOnlyList<string> ClipNames = Array.AsReadOnly(new[] { "idle", "run", "attack", "cast", "faint" });

        /// <summary>
        /// IC-20a (060, AD-75): the sprite id of a creature clip — "idle" → <paramref name="baseKey"/> itself, any other clip →
        /// baseKey + "_" + clip ("creature_sparknut_run", "creature_bellcrab_p2_faint").
        /// </summary>
        public static string CreatureClip(string baseKey, string clip)
        {
            Req(baseKey);
            Req(clip);
            return string.Equals(clip, "idle", StringComparison.Ordinal) ? baseKey : baseKey + "_" + clip;
        }

        /// <summary>Boss phase-2 picture (bosses whose element changes, DS-31).</summary>
        public static string CreaturePhase2(string speciesId) => "creature_" + Req(speciesId) + "_p2";

        /// <summary>regionPalette = RegionDef.PaletteId ("moss", "kiln").</summary>
        public static string Tile(string regionPalette, string name) => "tile_" + Req(regionPalette) + "_" + Req(name);

        /// <summary>"trap_spike" → "tile_trap_spike" (DS-30 "tile_trap_&lt;함정 끝 이름&gt;").</summary>
        public static string Trap(string trapId)
        {
            string id = Req(trapId);
            return "tile_trap_" + (id.StartsWith("trap_", StringComparison.Ordinal) ? id.Substring(5) : id);
        }

        public static string Item(string itemId) => "item_" + Req(itemId);

        public static string ElementIcon(string elementId) => "icon_element_" + Req(elementId);

        public static string StatusIcon(string statusId) => "icon_status_" + Req(statusId);

        /// <summary>Charm glyph (names.json charmGlyphs id), 8×8, drawn over the charm template.</summary>
        public static string Glyph(string glyphId) => "glyph_" + Req(glyphId);

        public static string Ui(string name) => "ui_" + Req(name);

        // ------------------------------------------------------------------ 064: DS-33 presentation sets (IC-20a)

        /// <summary>
        /// DS-33 region piece names (61, table order) — <c>tile_&lt;palette&gt;_&lt;name&gt;</c>: floor variant 2, floor decorations,
        /// spring stone, wall faces, wall tops (4-bit N=1 E=2 S=4 W=8 + alt), eaves (16×6), doors and the lintel (16×4), wall decorations,
        /// grass variants, front leaves (16×8, 2 frames) and shores (4-bit).
        /// </summary>
        public static readonly IReadOnlyList<string> TileNames3D = Array.AsReadOnly(BuildTileNames3D());

        private static string[] BuildTileNames3D()
        {
            var n = new List<string> { "floor_2", "floor_deco_0", "floor_deco_1", "floor_deco_2", "floor_deco_3", "spring_stone",
                "face_single", "face_left", "face_right", "face_mid", "face_mid_alt" };
            for (int i = 0; i < 16; i++) n.Add("top_" + i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            n.Add("top_0_alt");
            n.AddRange(new[] { "eave_single", "eave_left", "eave_right", "eave_mid",
                "door_front_closed", "door_front_half", "door_front_open", "door_side_closed", "door_side_half", "door_side_open", "door_lintel",
                "wall_deco_0", "wall_deco_1", "grass_tall_1", "grass_short_1", "grass_front_0", "grass_front_1" });
            for (int i = 0; i < 16; i++) n.Add("shore_" + i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return n.ToArray();
        }

        /// <summary>DS-33 flowing-water sheet of a region palette (32×32): "water_" + palette.</summary>
        public static string WaterSheet(string palette) => "water_" + Req(palette);

        /// <summary>DS-33 region illustration (192×108): "illust_" + region id.</summary>
        public static string RegionIllust(string regionId) => "illust_" + Req(regionId);

        /// <summary>DS-33 / P-30 emotion icons and the other effect ids of the "fx" set.</summary>
        public const string EmoZ = "emo_z", EmoAlert = "emo_alert", EmoLost = "emo_lost", FxStatusIcebound = "fx_status_icebound",
                            FxStatusIceboundBoss = "fx_status_icebound_boss", FxSparkle = "fx_sparkle", FxHeart = "fx_heart", FxSpike = "fx_spike",
                            IllustSpringRestored = "illust_spring_restored";

        /// <summary>The five orb elements of <see cref="FxOrb"/> (plain has none).</summary>
        public static readonly IReadOnlyList<string> OrbElements = Array.AsReadOnly(new[] { "water", "fire", "ice", "earth", "electric" });

        /// <summary>DS-33 "fx" set (14 ids, table order).</summary>
        public static readonly IReadOnlyList<string> FxIds = Array.AsReadOnly(new[]
        {
            EmoZ, EmoAlert, EmoLost, "fx_orb_water", "fx_orb_fire", "fx_orb_ice", "fx_orb_earth", "fx_orb_electric",
            FxStatusIcebound, FxStatusIceboundBoss, FxSparkle, FxHeart, FxSpike, IllustSpringRestored,
        });

        /// <summary>P-31 bolt orb (4×4, 2 frames): "fx_orb_" + element id.</summary>
        public static string FxOrb(string elementId) => "fx_orb_" + Req(elementId);

        /// <summary>P-61 busy indicator and the P-59 cursors (DS-33 "ui_chrome").</summary>
        public const string Busy = "ui_busy", CursorPoint = "cursor_point", CursorAim = "cursor_aim", CursorAttack = "cursor_attack", CursorGrab = "cursor_grab";

        /// <summary>DS-33 "ui_chrome" set (37 ids, table order): 8 frame pieces, 5 tools, 19 icons, the busy seed and 4 cursors.</summary>
        public static readonly IReadOnlyList<string> UiChromeIds = Array.AsReadOnly(new[]
        {
            "ui_frame_window", "ui_frame_button", "ui_frame_button_down", "ui_frame_button_off", "ui_frame_slot", "ui_frame_tag",
            "ui_frame_toast", "ui_frame_bar",
            "ui_tool_wait", "ui_tool_rest", "ui_tool_search", "ui_tool_bag", "ui_tool_menu",
            "ui_icon_light", "ui_icon_mode_follow", "ui_icon_mode_fight", "ui_icon_mode_hold", "ui_icon_focus", "ui_icon_region_moss",
            "ui_icon_region_kiln", "ui_icon_boss", "ui_icon_danger", "ui_icon_resume", "ui_mouse_left", "icon_knot_sturdy",
            "icon_knot_nimble", "icon_knot_resonance", "ui_icon_title_new", "ui_icon_title_continue", "ui_icon_title_delete",
            "ui_icon_title_records", "ui_icon_title_settings",
            Busy, CursorPoint, CursorAim, CursorAttack, CursorGrab,
        });

        /// <summary>DS-33 "title" set (6 ids): four background layers, the logo and the light seed.</summary>
        public static readonly IReadOnlyList<string> TitleIds = Array.AsReadOnly(new[]
        {
            "title_layer_0", "title_layer_1", "title_layer_2", "title_layer_3", "title_logo", "title_seed",
        });

        private static string Req(string s) => s ?? throw new ArgumentNullException(nameof(s));
    }
}
