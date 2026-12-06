using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Bag icon keys (F-026 "미확인은 배정 색·무늬", CONTENT §14). An Icon item's <see cref="Systems.UiItem.SpriteKey"/> must be a
    /// SpriteKeys id drawn by P14's <c>IconResolver</c> (IC-18 — P15 does not replace <c>UiRoot.IconSource</c>), so an
    /// unidentified kind never gets a key that depends on its real kind:
    /// <list type="bullet">
    /// <item>identified (or never-unidentified) items → <c>item_&lt;id&gt;</c>;</item>
    /// <item>unidentified charm → the run's assigned glyph <c>glyph_&lt;assigned&gt;</c> (the "무늬"), else the charm template;</item>
    /// <item>unidentified dew → the dew template <c>item_dew_template</c> (one picture for every dew; its assigned colour is in the
    /// display name "&lt;색&gt; 이슬"). The board's recoloured dew (<c>BoardView.ItemSprite</c>) has no SpriteKeys id — reported as a
    /// contract gap (an icon hook for run item sprites would let the bag show the colour too).</item>
    /// </list>
    /// </summary>
    public static class ItemIcons
    {
        /// <summary>The icon key for <paramref name="itemId"/> in this run (unknown id → the plain item key, drawn as a placeholder).</summary>
        public static string Key(World w, string itemId)
        {
            if (w == null || itemId == null || !w.Content.TryGetItem(itemId, out ItemDef def)) return itemId != null ? SpriteKeys.Item(itemId) : null;
            if (!def.Unidentified || w.Identify.IsIdentified(itemId)) return SpriteKeys.Item(itemId);
            if (def.Category == ItemCategory.Dew) return SpriteKeys.DewTemplate;
            w.Identify.AssignedName.TryGetValue(itemId, out string assigned);
            return !string.IsNullOrEmpty(assigned) ? SpriteKeys.Glyph(assigned) : SpriteKeys.CharmTemplate;
        }
    }
}
