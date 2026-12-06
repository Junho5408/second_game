using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Bag icon keys (F-026, CONTENT §14). An Icon item's <see cref="Systems.UiItem.SpriteKey"/> must be a SpriteKeys id drawn by
    /// P14's <c>IconResolver</c> (IC-18 — <c>UiRoot.IconSource</c> stays P14's), so the key depends only on what the player may
    /// know, and it does not change when the kind is identified (§14 "식별 후에도 같은 아이콘" — review 017 R-7): the branch is
    /// on <c>ItemDef.Unidentified</c> (a property of the category), never on <c>IdentifyState</c>.
    /// <list type="bullet">
    /// <item>items that are never unidentified → <c>item_&lt;id&gt;</c>;</item>
    /// <item>unidentified-category charm → the run's assigned glyph <c>glyph_&lt;assigned&gt;</c> (the "무늬"), else the charm
    /// template;</item>
    /// <item>unidentified-category dew → the dew template <c>item_dew_template</c>.</item>
    /// </list>
    /// Gap (contract change requested): <c>BoardView.ItemSprite</c> draws the dew template recoloured with the assigned colour
    /// and the charm paper with the glyph on it; neither sprite has a SpriteKeys id, and UiItem carries only a key, so the bag
    /// cannot show them without a run-item icon hook (UiItem sprite field, or IconResolver resolving through ItemSprite).
    /// </summary>
    public static class ItemIcons
    {
        /// <summary>The icon key for <paramref name="itemId"/> in this run (unknown id → the plain item key, drawn as a placeholder).</summary>
        public static string Key(World w, string itemId)
        {
            if (w == null || itemId == null || !w.Content.TryGetItem(itemId, out ItemDef def)) return itemId != null ? SpriteKeys.Item(itemId) : null;
            if (!def.Unidentified) return SpriteKeys.Item(itemId);
            if (def.Category == ItemCategory.Dew) return SpriteKeys.DewTemplate;
            w.Identify.AssignedName.TryGetValue(itemId, out string assigned);
            return !string.IsNullOrEmpty(assigned) ? SpriteKeys.Glyph(assigned) : SpriteKeys.CharmTemplate;
        }
    }
}
