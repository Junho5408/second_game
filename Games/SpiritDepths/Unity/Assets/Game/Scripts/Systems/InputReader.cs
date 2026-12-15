using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// The only reader of the legacy Input Manager (AD-11, CODING_CONVENTION §3, IC-21d): every <see cref="GameKey"/> through
    /// <c>GetKeyDown</c> / <c>GetKey</c> / <c>GetKeyUp</c> (modifier keys are not read — Shift + '.' is <see cref="GameKey.Period"/>),
    /// the mouse buttons (down / held / up), the GUI mouse position, the board cell under the mouse and the wheel. Over a UI item that
    /// takes clicks (<c>UiRoot.HitTest</c>, <c>ClickThrough</c> items skipped) no cell is reported — UI buttons are pressed through
    /// OnGUI only.
    /// <para>A left click (<see cref="InputFrame.ClickCell"/>) is reported on the frame the button goes up, if it went down over the
    /// board and moved at most 8 × Z screen pixels (Z = <c>CameraRig.Zoom</c>, half a cell; F-027 8). The down position is kept on the
    /// app (<see cref="GameApp"/>), not in a static. Reading is separate from processing: tests build <see cref="InputFrame"/>s.</para>
    /// </summary>
    public static class InputReader
    {
        private static readonly GameKey[] s_keys;
        private static readonly KeyCode[] s_codes;

        static InputReader()
        {
            s_keys = BuildKeys(out s_codes);
        }

        /// <summary>The Unity key code of a game key (Return for <see cref="GameKey.Enter"/>); None → KeyCode.None.</summary>
        public static KeyCode CodeOf(GameKey key)
        {
            for (int i = 0; i < s_keys.Length; i++)
            {
                if (s_keys[i] == key) return s_codes[i];
            }
            return KeyCode.None;
        }

        /// <summary>This frame's input for <paramref name="app"/> (null app → <see cref="InputFrame.None"/>).</summary>
        public static InputFrame Read(GameApp app)
        {
            if (app == null || app.Services == null) return InputFrame.None;
            KeySet pressed = default, held = default, released = default;
            for (int i = 0; i < s_keys.Length; i++)
            {
                KeyCode code = s_codes[i];
                if (Input.GetKeyDown(code)) pressed = pressed.With(s_keys[i]);
                if (Input.GetKey(code)) held = held.With(s_keys[i]);
                if (Input.GetKeyUp(code)) released = released.With(s_keys[i]);
            }

            Vector3 mouse = Input.mousePosition;
            var gui = new Vector2(mouse.x, Screen.height - mouse.y);
            UiRoot ui = app.Services.Ui;
            BoardView board = app.Services.Board;
            bool overUi = ui != null && ui.HitTest(gui);
            Pos? hover = null;
            if (!overUi && board != null && board.World != null && board.World.Floor != null)
            {
                // 068 (P-65): through the rig's own mapping, so zoom transitions and drag-looks map the click to the cell drawn there.
                Pos p;
                if (app.CameraRig != null) p = app.CameraRig.CellAt(gui);
                else
                {
                    Vector2Int c = board.ScreenToCell(mouse);
                    p = new Pos(c.x, c.y);
                }
                if (board.World.Floor.Grid.InBounds(p)) hover = p;
            }

            bool leftDown = Input.GetMouseButtonDown(0), leftHeld = Input.GetMouseButton(0), leftUp = Input.GetMouseButtonUp(0);
            bool rightDown = Input.GetMouseButtonDown(1);
            if (leftDown)
            {
                app.LeftDownOverBoard = !overUi;
                app.LeftDownAt = gui;
            }
            Pos? click = null;
            if (leftUp)
            {
                int z = app.CameraRig != null ? app.CameraRig.Zoom : 1;
                float limit = 8f * z;
                if (app.LeftDownOverBoard && hover.HasValue && (gui - app.LeftDownAt).magnitude <= limit + 1e-3f) click = hover;
                app.LeftDownOverBoard = false;
            }
            Pos? rightCell = rightDown ? hover : null;
            float wheel = Input.mouseScrollDelta.y;
            // Any key or mouse button that went down (also unmapped keys and clicks on UI) stops Travel/Rest (review F2).
            bool anyPress = Input.anyKeyDown;
            return new InputFrame(pressed, held, released, gui, hover, leftDown, leftHeld, leftUp, click, rightCell, rightDown && rightCell.HasValue,
                wheel, anyPress);
        }

        private static GameKey[] BuildKeys(out KeyCode[] codes)
        {
            var map = new (GameKey, KeyCode)[]
            {
                (GameKey.Up, KeyCode.UpArrow), (GameKey.Down, KeyCode.DownArrow), (GameKey.Left, KeyCode.LeftArrow), (GameKey.Right, KeyCode.RightArrow),
                (GameKey.W, KeyCode.W), (GameKey.A, KeyCode.A), (GameKey.S, KeyCode.S), (GameKey.D, KeyCode.D),
                (GameKey.Q, KeyCode.Q), (GameKey.E, KeyCode.E), (GameKey.Z, KeyCode.Z), (GameKey.C, KeyCode.C),
                (GameKey.Num1, KeyCode.Keypad1), (GameKey.Num2, KeyCode.Keypad2), (GameKey.Num3, KeyCode.Keypad3),
                (GameKey.Num4, KeyCode.Keypad4), (GameKey.Num5, KeyCode.Keypad5), (GameKey.Num6, KeyCode.Keypad6),
                (GameKey.Num7, KeyCode.Keypad7), (GameKey.Num8, KeyCode.Keypad8), (GameKey.Num9, KeyCode.Keypad9),
                (GameKey.Alpha1, KeyCode.Alpha1), (GameKey.Alpha2, KeyCode.Alpha2), (GameKey.Alpha3, KeyCode.Alpha3),
                (GameKey.Alpha4, KeyCode.Alpha4), (GameKey.Alpha5, KeyCode.Alpha5), (GameKey.Alpha6, KeyCode.Alpha6),
                (GameKey.Alpha7, KeyCode.Alpha7), (GameKey.Alpha8, KeyCode.Alpha8), (GameKey.Alpha9, KeyCode.Alpha9),
                (GameKey.Space, KeyCode.Space), (GameKey.Enter, KeyCode.Return), (GameKey.Escape, KeyCode.Escape), (GameKey.Tab, KeyCode.Tab),
                (GameKey.R, KeyCode.R), (GameKey.G, KeyCode.G), (GameKey.I, KeyCode.I), (GameKey.P, KeyCode.P), (GameKey.F, KeyCode.F),
                (GameKey.X, KeyCode.X), (GameKey.L, KeyCode.L), (GameKey.N, KeyCode.N), (GameKey.Y, KeyCode.Y),
                (GameKey.F1, KeyCode.F1), (GameKey.F2, KeyCode.F2), (GameKey.F3, KeyCode.F3), (GameKey.F4, KeyCode.F4),
                (GameKey.B, KeyCode.B), (GameKey.H, KeyCode.H), (GameKey.J, KeyCode.J), (GameKey.K, KeyCode.K), (GameKey.M, KeyCode.M),
                (GameKey.O, KeyCode.O), (GameKey.T, KeyCode.T), (GameKey.U, KeyCode.U), (GameKey.V, KeyCode.V),
                (GameKey.Alpha0, KeyCode.Alpha0),
                (GameKey.F5, KeyCode.F5), (GameKey.F6, KeyCode.F6), (GameKey.F7, KeyCode.F7), (GameKey.F8, KeyCode.F8),
                (GameKey.F9, KeyCode.F9), (GameKey.F10, KeyCode.F10), (GameKey.F11, KeyCode.F11), (GameKey.F12, KeyCode.F12),
                (GameKey.Backquote, KeyCode.BackQuote), (GameKey.Minus, KeyCode.Minus), (GameKey.Equals, KeyCode.Equals),
                (GameKey.LeftBracket, KeyCode.LeftBracket), (GameKey.RightBracket, KeyCode.RightBracket), (GameKey.Backslash, KeyCode.Backslash),
                (GameKey.Semicolon, KeyCode.Semicolon), (GameKey.Quote, KeyCode.Quote), (GameKey.Comma, KeyCode.Comma),
                (GameKey.Period, KeyCode.Period), (GameKey.Slash, KeyCode.Slash),
                (GameKey.Insert, KeyCode.Insert), (GameKey.Home, KeyCode.Home), (GameKey.End, KeyCode.End), (GameKey.PageUp, KeyCode.PageUp),
                (GameKey.PageDown, KeyCode.PageDown), (GameKey.Backspace, KeyCode.Backspace), (GameKey.Delete, KeyCode.Delete),
                (GameKey.Num0, KeyCode.Keypad0), (GameKey.NumPeriod, KeyCode.KeypadPeriod), (GameKey.NumMultiply, KeyCode.KeypadMultiply),
                (GameKey.NumDivide, KeyCode.KeypadDivide), (GameKey.NumPlus, KeyCode.KeypadPlus), (GameKey.NumMinus, KeyCode.KeypadMinus),
                (GameKey.NumEnter, KeyCode.KeypadEnter),
            };
            var keys = new GameKey[map.Length];
            codes = new KeyCode[map.Length];
            for (int i = 0; i < map.Length; i++)
            {
                keys[i] = map[i].Item1;
                codes[i] = map[i].Item2;
            }
            return keys;
        }
    }
}
