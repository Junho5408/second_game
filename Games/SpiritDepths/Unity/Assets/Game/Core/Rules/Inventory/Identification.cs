using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Inventory
{
    /// <summary>
    /// Unidentified kinds (IC-10f, R-023). A kind is identified for the rest of the run (bag, floor and later items alike —
    /// the shown name is always computed from <see cref="World.Identify"/>). Stateless.
    /// </summary>
    public static class Identification
    {
        /// <summary>
        /// Shown name (R-023): an unidentified dew/charm kind → "&lt;assigned colour/glyph&gt; &lt;category word&gt;" ("붉은 이슬",
        /// "별 부적"); identified kinds and every other item → the real name ("회복 이슬"). The category word is the last word
        /// of the item's real name in items.json (every dew name ends in "이슬", every charm name in "부적"), so no Korean text
        /// lives in rule code (CODING_CONVENTION §1.7). No assigned name yet → the category word alone. Unknown id → the id.
        /// </summary>
        public static string DisplayName(World w, string itemId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            if (!w.Content.TryGetItem(itemId, out ItemDef def)) return itemId;
            if (!def.Unidentified || w.Identify.IsIdentified(itemId)) return def.Name;
            string word = CategoryWord(def.Name);
            if (!w.Identify.AssignedName.TryGetValue(itemId, out string nameId)) return word;
            NamePools pools = w.Content.Names;
            var list = def.Category == ItemCategory.Charm ? pools.CharmGlyphs : pools.DewColors;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Id, nameId, StringComparison.Ordinal)) return list[i].Name + " " + word;
            }
            return word;
        }

        /// <summary>
        /// Identifies <paramref name="itemId"/>'s kind (ItemIdentified, by elimination false); then, if exactly one kind of the
        /// same category (dews / charms) is still unidentified, that one too (ItemIdentified, by elimination true). An item
        /// that is not an unidentified kind, or is already identified → nothing.
        /// </summary>
        public static void Identify(World w, string itemId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            if (!w.Content.TryGetItem(itemId, out ItemDef def) || !def.Unidentified || w.Identify.IsIdentified(itemId)) return;
            w.Identify.Identify(itemId);
            w.Emit(new ItemIdentifiedEvent(w.Now, itemId, false));
            string last = null;
            int remaining = 0;
            var items = w.Content.ItemList;
            for (int i = 0; i < items.Count; i++)
            {
                ItemDef d = items[i];
                if (!d.Unidentified || d.Category != def.Category || w.Identify.IsIdentified(d.Id)) continue;
                remaining++;
                last = d.Id;
            }
            if (remaining != 1) return;
            w.Identify.Identify(last);
            w.Emit(new ItemIdentifiedEvent(w.Now, last, true));
        }

        private static string CategoryWord(string realName)
        {
            int space = realName.LastIndexOf(' ');
            return space >= 0 ? realName.Substring(space + 1) : realName;
        }
    }
}
