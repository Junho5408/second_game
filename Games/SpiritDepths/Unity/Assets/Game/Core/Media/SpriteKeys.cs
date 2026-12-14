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

        private static string Req(string s) => s ?? throw new ArgumentNullException(nameof(s));
    }
}
