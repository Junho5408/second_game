using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// UI icon lookup for <see cref="UiRoot.IconSource"/> (the art data P13 may still change, so nothing here depends on a specific
    /// picture): the SpriteBank sprite when it exists, otherwise a SpriteBank placeholder (ARCHITECTURE §9 "속성 색 사각형 + 글자")
    /// coloured from the content — a creature by its element colour, an element icon by that element, a status icon by its icon
    /// colour, anything else grey — with the id's first letter. A missing picture is reported by SpriteBank (one warning per bank).
    /// </summary>
    public sealed class IconResolver
    {
        public const string CreaturePrefix = "creature_";
        public const string ElementPrefix = "icon_element_";
        public const string StatusPrefix = "icon_status_";
        public const string ItemPrefix = "item_";
        public const int PlaceholderSize = 16;

        private static readonly Color32 Grey = new Color32(0x9A, 0xA6, 0xBD, 0xFF);

        private readonly SpriteBank _bank;
        private readonly Func<ContentDb> _content;

        public IconResolver(SpriteBank bank, Func<ContentDb> content)
        {
            _bank = bank ?? throw new ArgumentNullException(nameof(bank));
            _content = content;
        }

        /// <summary>The sprite for a SpriteKeys id; null key → null. Never throws for unknown ids.</summary>
        public Sprite Resolve(string key)
        {
            if (key == null) return null;
            Sprite s = _bank.Get(key);
            if (s != null) return s;
            PlaceholderLook(key, out Color32 fill, out char letter);
            return _bank.Placeholder(PlaceholderSize, fill, letter);
        }

        /// <summary>Colour and letter of the placeholder for <paramref name="key"/> (pure; tests).</summary>
        public void PlaceholderLook(string key, out Color32 fill, out char letter)
        {
            fill = Grey;
            letter = '?';
            if (string.IsNullOrEmpty(key)) return;
            ContentDb db = _content?.Invoke();
            string id = null;
            if (key.StartsWith(CreaturePrefix, StringComparison.Ordinal))
            {
                id = key.Substring(CreaturePrefix.Length);
                if (id.EndsWith("_p2", StringComparison.Ordinal)) id = id.Substring(0, id.Length - 3);
                if (db != null && db.TryGetSpecies(id, out SpeciesDef sp)) fill = ElementColor(db, sp.ElementId);
            }
            else if (key.StartsWith(ElementPrefix, StringComparison.Ordinal))
            {
                id = key.Substring(ElementPrefix.Length);
                if (db != null) fill = ElementColor(db, id);
            }
            else if (key.StartsWith(StatusPrefix, StringComparison.Ordinal))
            {
                id = key.Substring(StatusPrefix.Length);
                if (db != null && db.TryGetStatus(id, out StatusDef st) && st.IconColorHex != null) fill = SpriteBank.ColorOf(st.IconColorHex);
            }
            else if (key.StartsWith(ItemPrefix, StringComparison.Ordinal))
            {
                id = key.Substring(ItemPrefix.Length);
            }
            else
            {
                id = key;
            }
            if (!string.IsNullOrEmpty(id)) letter = char.ToUpperInvariant(id[0]);
        }

        private static Color32 ElementColor(ContentDb db, string elementId) =>
            elementId != null && db.TryGetElement(elementId, out ElementDef e) ? SpriteBank.ColorOf(e.ColorHex) : Grey;
    }
}
