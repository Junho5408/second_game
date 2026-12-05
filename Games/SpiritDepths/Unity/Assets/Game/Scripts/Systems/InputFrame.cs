using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// One frame of input (IC-18, W2-02). Board mouse values are cells (<c>BoardView.ScreenToCell</c>); when the mouse is over a
    /// visible UI item <see cref="InputReader"/> leaves the cells empty (UI buttons are pressed only through OnGUI /
    /// <see cref="UiRoot.Click"/>). <c>default</c> = <see cref="Empty"/>: no key, no click — a frame where only time passes.
    /// </summary>
    public readonly struct InputFrame
    {
        public InputFrame(ulong keyBits, Pos? hoverCell, Pos? clickCell, bool rightClick, int wheel)
            : this(keyBits, hoverCell, clickCell, rightClick, wheel, false)
        {
        }

        /// <param name="anyPress">Some key or mouse button went down this frame (also keys without a GameKey and clicks outside
        /// the map or on UI) — review F2: such input must stop Travel/Rest too.</param>
        public InputFrame(ulong keyBits, Pos? hoverCell, Pos? clickCell, bool rightClick, int wheel, bool anyPress)
        {
            KeyBits = keyBits;
            HoverCell = hoverCell;
            ClickCell = clickCell;
            RightClick = rightClick;
            WheelDelta = wheel;
            AnyPress = anyPress;
        }

        public static InputFrame Empty => default;

        /// <summary>That key alone was pressed this frame. <see cref="GameKey.None"/> → ArgumentException.</summary>
        public static InputFrame Key(GameKey key) => new InputFrame(Bit(key), null, null, false, 0);

        /// <summary>Left (or right) click on a board cell; the mouse also hovers that cell.</summary>
        public static InputFrame Click(Pos cell, bool right = false) => new InputFrame(0UL, cell, cell, right, 0);

        /// <summary>Mouse resting on a cell (info, F-020). Not an input for <see cref="AnyInput"/>.</summary>
        public static InputFrame Hover(Pos cell) => new InputFrame(0UL, cell, null, false, 0);

        public static InputFrame Wheel(int delta) => new InputFrame(0UL, null, null, false, delta);

        /// <summary>A key or mouse button with no game meaning (unmapped key, click outside the map or on UI): no command, but
        /// it is input (stops Travel/Rest, fast-forwards playback).</summary>
        public static InputFrame AnyKey() => new InputFrame(0UL, null, null, false, 0, true);

        /// <summary>One more key in the same frame.</summary>
        public InputFrame With(GameKey key) => new InputFrame(KeyBits | Bit(key), HoverCell, ClickCell, RightClick, WheelDelta, AnyPress);

        public bool Pressed(GameKey key) => key != GameKey.None && (KeyBits & (1UL << (int)key)) != 0;

        /// <summary>Bit i = (GameKey)i.</summary>
        public ulong KeyBits { get; }

        public Pos? HoverCell { get; }

        public Pos? ClickCell { get; }

        /// <summary>The click (if any) was the right button.</summary>
        public bool RightClick { get; }

        public int WheelDelta { get; }

        /// <summary>Some key or mouse button went down this frame (InputReader: Input.anyKeyDown), mapped or not.</summary>
        public bool AnyPress { get; }

        /// <summary>A key, a click, the wheel or any other press — stops Travel/Rest (F-023 AC-09 "아무 키/클릭") and fast-forwards
        /// playback (F-024 AC-04).</summary>
        public bool AnyInput => KeyBits != 0 || ClickCell.HasValue || WheelDelta != 0 || AnyPress;

        private static ulong Bit(GameKey key)
        {
            int i = (int)key;
            if (key == GameKey.None || i < 0 || i > (int)GameKey.F4) throw new ArgumentException("not a key: " + key, nameof(key));
            return 1UL << i;
        }

        public override string ToString()
        {
            var s = "InputFrame(";
            for (int i = 1; i <= (int)GameKey.F4; i++)
            {
                if ((KeyBits & (1UL << i)) != 0) s += ((GameKey)i) + " ";
            }
            if (ClickCell.HasValue) s += (RightClick ? "rclick " : "click ") + ClickCell.Value + " ";
            else if (HoverCell.HasValue) s += "hover " + HoverCell.Value + " ";
            if (WheelDelta != 0) s += "wheel " + WheelDelta + " ";
            if (AnyPress) s += "press";
            return s.TrimEnd() + ")";
        }
    }
}
