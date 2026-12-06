using System;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Bag icons (F-026 "미확인은 배정 색·무늬", CONTENT §14): an Icon item's <see cref="UiItem.SpriteKey"/> of the form
    /// <c>"runitem:&lt;itemId&gt;"</c> is drawn with <c>BoardView.ItemSprite(world, itemId)</c> — the same sprite as on the board, so an
    /// unidentified kind shows the run's assigned colour (dew) or glyph (charm) only, never its real kind. Other keys go to the
    /// icon source installed before (P14 <c>IconResolver</c>). <see cref="Install"/> chains the source once (WindowsInstall).
    /// </summary>
    public static class ItemIcons
    {
        public const string Prefix = "runitem:";

        public static string Key(string itemId) => Prefix + itemId;

        /// <summary>Wraps <c>s.Ui.IconSource</c>: <see cref="Prefix"/> keys → the run's item sprite, the rest → the previous source.</summary>
        public static void Install(AppServices s)
        {
            if (s?.Ui == null) return;
            Func<string, Sprite> previous = s.Ui.IconSource;
            s.Ui.IconSource = key =>
            {
                if (key != null && key.StartsWith(Prefix, StringComparison.Ordinal))
                {
                    World w = s.Host?.Session?.World;
                    string id = key.Substring(Prefix.Length);
                    // No run → nothing (the real item sprite would show an unidentified kind).
                    return w != null && s.Board != null ? s.Board.ItemSprite(w, id) : null;
                }
                return previous?.Invoke(key);
            };
        }
    }
}
