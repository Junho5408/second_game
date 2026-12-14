using System;
using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>Small factories for <see cref="UiItem"/>s (built in <c>IUiLayer.Build</c>, outside OnGUI).</summary>
    public static class UiItems
    {
        public static UiItem Panel(string name, Rect r, string text, int style) =>
            new UiItem { Name = name, Kind = UiItemKind.Panel, Rect = r, Text = text, Style = style };

        public static UiItem Label(string name, Rect r, string text, int style) =>
            new UiItem { Name = name, Kind = UiItemKind.Label, Rect = r, Text = text, Style = style };

        public static UiItem Button(string name, Rect r, string text, int style, Action onClick, bool enabled = true) =>
            new UiItem { Name = name, Kind = UiItemKind.Button, Rect = r, Text = text, Style = style, OnClick = onClick, Enabled = enabled };

        public static UiItem Icon(string name, Rect r, string spriteKey) =>
            new UiItem { Name = name, Kind = UiItemKind.Icon, Rect = r, SpriteKey = spriteKey };

        /// <summary>
        /// A meter: the named Bar (frame style, <see cref="UiItem.Fill"/> = <paramref name="fill"/>, no text), a solid fill Panel of
        /// <paramref name="fillStyle"/> exactly over the inner rectangle UiRoot fills (2 px inset × fill — so the fill colour is
        /// the skin's, not UiRoot's built-in green), and the <paramref name="text"/> as two unnamed Labels over the whole bar: its
        /// 1 px drop shadow (<see cref="UiStyles.BarTextShadow"/>) and the white text (<see cref="UiStyles.BarText"/>), in that
        /// order (SPIRITDEPTHS-028). Returns the Bar.
        /// </summary>
        public static UiItem AddMeter(IList<UiItem> into, string name, Rect r, float fill, int frameStyle, int fillStyle, string text)
        {
            float f = Mathf.Clamp01(fill);
            var bar = new UiItem { Name = name, Kind = UiItemKind.Bar, Rect = r, Fill = f, Style = frameStyle };
            into.Add(bar);
            if (f > 0f && fillStyle != UiStyles.Default) into.Add(Panel(null, FillRect(r, f), null, fillStyle));
            if (!string.IsNullOrEmpty(text))
            {
                into.Add(Label(null, r, text, UiStyles.BarTextShadow));
                into.Add(Label(null, r, text, UiStyles.BarText));
            }
            return bar;
        }

        /// <summary>The rectangle UiRoot fills for a Bar (2 px inset, width × fill).</summary>
        public static Rect FillRect(Rect r, float fill) =>
            new Rect(r.x + 2f, r.y + 2f, Mathf.Max(0f, (r.width - 4f) * Mathf.Clamp01(fill)), Mathf.Max(0f, r.height - 4f));

        /// <summary>Adds every item of <paramref name="items"/> to <paramref name="into"/>.</summary>
        /// <summary>062: <see cref="AddAll"/> with every item's alpha × <paramref name="alpha"/> (copies; 1 → the items themselves, ≤ 0 → none).</summary>
        public static void AddAllFaded(IList<UiItem> into, List<UiItem> items, float alpha)
        {
            if (alpha >= 1f)
            {
                AddAll(into, items);
                return;
            }
            if (alpha <= 0f) return;
            foreach (UiItem i in items)
            {
                UiItem c = i.Copy();
                c.Alpha *= alpha;
                into.Add(c);
            }
        }

        public static void AddAll(IList<UiItem> into, List<UiItem> items)
        {
            for (int i = 0; i < items.Count; i++) into.Add(items[i]);
        }
    }
}
