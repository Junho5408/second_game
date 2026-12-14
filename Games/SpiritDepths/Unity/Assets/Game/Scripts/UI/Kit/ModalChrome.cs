using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// 067 (P-51) modal window helpers: the scrim (#000000 α0.5 over the whole screen) and the window shadow (α0.5, 2 up right / down)
    /// put under a window's items, and the outside-click rule ("창 바깥 클릭 = 그 창의 Esc"): a left click whose press and release are
    /// both outside the window frame. A frame with the mouse at (0, 0) (the board-cell test frames) is never an outside click.
    /// </summary>
    public sealed class ModalChrome
    {
        private bool _downOutside;

        /// <summary>Scrim + shadow at the start of <paramref name="items"/> (frame null → scrim only).</summary>
        public static void AddUnder(List<UiItem> items, Rect? frame, int screenWidth, int screenHeight)
        {
            int u = UiZoom.U(screenWidth, screenHeight);
            items.Insert(0, UiItems.Panel(UiNames.WindowScrim, new Rect(0, 0, screenWidth, screenHeight), null, UiStyles.Scrim));
            if (frame.HasValue)
            {
                Rect fr = frame.Value;
                items.Insert(1, UiItems.Panel(UiNames.WindowShadow, new Rect(fr.x + 2 * u, fr.y + 2 * u, fr.width, fr.height), null, UiStyles.Shadow));
            }
        }

        /// <summary>Forget a press (the window just opened).</summary>
        public void Reset() => _downOutside = false;

        /// <summary>True on the release frame of a click that went down and up outside <paramref name="frame"/>.</summary>
        public bool OutsideClick(InputFrame f, Rect? frame)
        {
            if (!frame.HasValue || f.Mouse == Vector2.zero) return false;
            bool outside = !frame.Value.Contains(f.Mouse);
            if (f.LeftDown && !f.LeftUp)
            {
                _downOutside = outside;
                return false;
            }
            if (f.LeftUp)
            {
                bool was = _downOutside || (f.LeftDown && outside);
                _downOutside = false;
                return was && outside;
            }
            return false;
        }
    }
}
