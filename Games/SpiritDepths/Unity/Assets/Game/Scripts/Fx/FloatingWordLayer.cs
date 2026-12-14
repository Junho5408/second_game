using System;
using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// P-13 words (IC-21b, 060, review 057 R-9): every <see cref="FloatSize.Word"/> text of the model becomes one IMGUI label — the
    /// Korean UI font at max(8, 7 × Z) px, the text colour and alpha, a 1 px outline (#1B1426, 8 directions), bottom centre at
    /// worldToGui(World). Order 150: above the screen (100), below the HUD (200) and windows. worldToGui null (no camera) → that word is
    /// not drawn (the model is the same on CI).
    /// </summary>
    public sealed class FloatingWordLayer : IUiLayer
    {
        public const int Order = 150;
        public const string ItemPrefix = "float-word-";

        private readonly FloatingTextLayer _model;
        private readonly Func<Vector2, Vector2?> _worldToGui;

        public FloatingWordLayer(FloatingTextLayer model, Func<Vector2, Vector2?> worldToGui)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _worldToGui = worldToGui;
        }

        /// <summary>The font the words are measured and drawn with (UiRoot.Font); null → the estimate of <see cref="TextMeasure"/>.</summary>
        public Func<Font> FontSource { get; set; }

        int IUiLayer.Order => Order;

        public bool Visible => _model.Count > 0;

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            int z = _model.Zoom;
            int fontPx = FloatingTextLayer.WordFontPixels(z);
            Font font = FontSource?.Invoke();
            IReadOnlyList<FloatingText> items = _model.Items;
            for (int i = 0; i < items.Count; i++)
            {
                FloatingText t = items[i];
                if (t.Size != FloatSize.Word) continue;
                Vector2? gui = _worldToGui?.Invoke(t.World);
                if (!gui.HasValue) continue;
                int w = TextMeasure.Width(t.Text, fontPx, font);
                into.Add(new UiItem
                {
                    Name = ItemPrefix + i,
                    Kind = UiItemKind.Label,
                    Rect = new Rect(Mathf.Round(gui.Value.x - w / 2f), Mathf.Round(gui.Value.y - fontPx), w, fontPx),
                    Text = t.Text,
                    TextColor = t.Color,
                    Alpha = t.Alpha,
                    FontPx = fontPx,
                    Outline = true,
                    ClickThrough = true,
                });
            }
        }
    }
}
