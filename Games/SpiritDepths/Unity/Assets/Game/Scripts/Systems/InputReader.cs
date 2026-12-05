using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// The only reader of the legacy Input Manager (AD-11, CODING_CONVENTION §3): keys pressed this frame → <see cref="GameKey"/>
    /// bits, mouse → board cells. When the mouse is over a visible UI item (UiRoot.HitTest) no cell is reported — UI buttons are
    /// pressed through OnGUI only. Reading is separate from processing: tests build <see cref="InputFrame"/>s by hand.
    /// </summary>
    public static class InputReader
    {
        /// <summary>This frame's input for <paramref name="app"/> (null app → empty frame).</summary>
        public static InputFrame Read(GameApp app)
        {
            if (app == null || app.Services == null) return InputFrame.Empty;
            ulong bits = 0;
            bits |= Key(KeyCode.UpArrow, GameKey.Up) | Key(KeyCode.DownArrow, GameKey.Down) |
                    Key(KeyCode.LeftArrow, GameKey.Left) | Key(KeyCode.RightArrow, GameKey.Right);
            bits |= Key(KeyCode.W, GameKey.W) | Key(KeyCode.A, GameKey.A) | Key(KeyCode.S, GameKey.S) | Key(KeyCode.D, GameKey.D) |
                    Key(KeyCode.Q, GameKey.Q) | Key(KeyCode.E, GameKey.E) | Key(KeyCode.Z, GameKey.Z) | Key(KeyCode.C, GameKey.C);
            bits |= Key(KeyCode.Keypad1, GameKey.Num1) | Key(KeyCode.Keypad2, GameKey.Num2) | Key(KeyCode.Keypad3, GameKey.Num3) |
                    Key(KeyCode.Keypad4, GameKey.Num4) | Key(KeyCode.Keypad5, GameKey.Num5) | Key(KeyCode.Keypad6, GameKey.Num6) |
                    Key(KeyCode.Keypad7, GameKey.Num7) | Key(KeyCode.Keypad8, GameKey.Num8) | Key(KeyCode.Keypad9, GameKey.Num9);
            bits |= Key(KeyCode.Alpha1, GameKey.Alpha1) | Key(KeyCode.Alpha2, GameKey.Alpha2) | Key(KeyCode.Alpha3, GameKey.Alpha3) |
                    Key(KeyCode.Alpha4, GameKey.Alpha4) | Key(KeyCode.Alpha5, GameKey.Alpha5) | Key(KeyCode.Alpha6, GameKey.Alpha6) |
                    Key(KeyCode.Alpha7, GameKey.Alpha7) | Key(KeyCode.Alpha8, GameKey.Alpha8) | Key(KeyCode.Alpha9, GameKey.Alpha9);
            bits |= Key(KeyCode.Space, GameKey.Space) | Key(KeyCode.Return, GameKey.Enter) | Key(KeyCode.KeypadEnter, GameKey.Enter) |
                    Key(KeyCode.Escape, GameKey.Escape) | Key(KeyCode.Tab, GameKey.Tab);
            bits |= Key(KeyCode.R, GameKey.R) | Key(KeyCode.G, GameKey.G) | Key(KeyCode.I, GameKey.I) | Key(KeyCode.P, GameKey.P) |
                    Key(KeyCode.F, GameKey.F) | Key(KeyCode.X, GameKey.X) | Key(KeyCode.L, GameKey.L) | Key(KeyCode.N, GameKey.N) |
                    Key(KeyCode.Y, GameKey.Y);
            bits |= Key(KeyCode.F1, GameKey.F1) | Key(KeyCode.F2, GameKey.F2) | Key(KeyCode.F3, GameKey.F3) | Key(KeyCode.F4, GameKey.F4);
            string typed = Input.inputString;
            if (!string.IsNullOrEmpty(typed) && typed.IndexOf('>') >= 0) bits |= 1UL << (int)GameKey.Greater;

            Pos? hover = null, click = null;
            bool right = false;
            Vector3 mouse = Input.mousePosition;
            UiRoot ui = app.Services.Ui;
            BoardView board = app.Services.Board;
            bool overUi = ui != null && ui.HitTest(new Vector2(mouse.x, Screen.height - mouse.y));
            if (!overUi && board != null && board.World != null && board.World.Floor != null)
            {
                Vector2Int c = board.ScreenToCell(mouse);
                var p = new Pos(c.x, c.y);
                if (board.World.Floor.Grid.InBounds(p))
                {
                    hover = p;
                    if (Input.GetMouseButtonDown(0)) click = p;
                    else if (Input.GetMouseButtonDown(1))
                    {
                        click = p;
                        right = true;
                    }
                }
            }
            float scroll = Input.mouseScrollDelta.y;
            int wheel = scroll > 0.01f ? 1 : scroll < -0.01f ? -1 : 0;
            // Any key or mouse button (also unmapped keys, clicks outside the map or on UI) stops Travel/Rest (review F2).
            bool anyPress = Input.anyKeyDown;
            return new InputFrame(bits, hover, click, right, wheel, anyPress);
        }

        private static ulong Key(KeyCode code, GameKey key) => Input.GetKeyDown(code) ? 1UL << (int)key : 0UL;
    }
}
