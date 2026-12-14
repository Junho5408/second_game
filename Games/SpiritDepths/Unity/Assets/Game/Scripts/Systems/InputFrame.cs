using System.Text;
using SpiritDepths.Core.Util;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// One frame of input (IC-21d, replaces IC-18): keys pressed / held / released this frame, the mouse (GUI position, buttons,
    /// board cells, wheel). Board cells are null when the mouse is over a UI item that takes clicks (<c>UiRoot.HitTest</c> — items
    /// with <c>ClickThrough</c> are skipped). <c>default</c> = <see cref="None"/>: a frame where only time passes.
    /// <para><see cref="ClickCell"/> is reported on the frame the <b>left button goes up</b> when it moved at most 8 × Z screen
    /// pixels from where it went down (half a cell — exactly half a cell is still a click, F-027 8 / review 057 W-4); farther is a
    /// drag (068). <see cref="AnyPress"/> = some key or mouse button went down (not up) — it stops automatic actions (F-023 AC-09).</para>
    /// <para>Test factories: <see cref="Key"/> is a tap (pressed and released in the same frame — the hold-to-walk combo wait then
    /// resolves at once), <see cref="Hold"/> / <see cref="Release"/> drive hold-to-walk, <see cref="And"/> merges two frames.</para>
    /// </summary>
    public readonly struct InputFrame
    {
        public InputFrame(KeySet pressed, KeySet held, KeySet released, Vector2 mouse, Pos? hoverCell, bool leftDown, bool leftHeld,
            bool leftUp, Pos? clickCell, Pos? rightClickCell, bool rightClick, float wheelDelta, bool anyPress)
        {
            Pressed = pressed;
            Held = held.Union(pressed);
            Released = released;
            Mouse = mouse;
            HoverCell = hoverCell;
            LeftDown = leftDown;
            LeftHeld = leftHeld;
            LeftUp = leftUp;
            ClickCell = clickCell;
            RightClickCell = rightClickCell;
            RightClick = rightClick;
            WheelDelta = wheelDelta;
            AnyPress = anyPress || !pressed.IsEmpty || leftDown || rightClick;
        }

        /// <summary>Keys that went down this frame.</summary>
        public KeySet Pressed { get; }

        /// <summary>Keys down this frame (pressed ones included).</summary>
        public KeySet Held { get; }

        /// <summary>Keys that went up this frame.</summary>
        public KeySet Released { get; }

        /// <summary>GUI position (top-left origin, screen pixels): cursor picture, tooltips, drags.</summary>
        public Vector2 Mouse { get; }

        /// <summary>The board cell under the mouse; null over a UI item that takes clicks or off the map.</summary>
        public Pos? HoverCell { get; }

        public bool LeftDown { get; }

        public bool LeftHeld { get; }

        public bool LeftUp { get; }

        /// <summary>Left click on a board cell (see the class remarks).</summary>
        public Pos? ClickCell { get; }

        /// <summary>The board cell right-clicked this frame (info panel); null when none or not over the board.</summary>
        public Pos? RightClickCell { get; }

        /// <summary>The right button went down this frame (not over a UI item that takes clicks).</summary>
        public bool RightClick { get; }

        public float WheelDelta { get; }

        /// <summary>Some key or mouse button went down this frame, mapped or not (also off the map or on UI).</summary>
        public bool AnyPress { get; }

        /// <summary>A press, a click, a right click or the wheel.</summary>
        public bool AnyInput => AnyPress || !Pressed.IsEmpty || ClickCell.HasValue || RightClick || LeftDown || WheelDelta != 0f;

        public static InputFrame None => default;

        /// <summary>Same as <see cref="None"/> (IC-18 name kept for the tests).</summary>
        public static InputFrame Empty => default;

        /// <summary>A tap: <paramref name="k"/> pressed and released in this frame. <see cref="GameKey.None"/> → ArgumentException.</summary>
        public static InputFrame Key(GameKey k)
        {
            KeySet s = KeySet.Empty.With(k);
            return new InputFrame(s, s, s, Vector2.zero, null, false, false, false, null, null, false, 0f, true);
        }

        /// <summary>Holding <paramref name="k"/>; <paramref name="pressedThisFrame"/> = it went down this frame.</summary>
        public static InputFrame Hold(GameKey k, bool pressedThisFrame)
        {
            KeySet s = KeySet.Empty.With(k);
            return new InputFrame(pressedThisFrame ? s : KeySet.Empty, s, KeySet.Empty, Vector2.zero, null, false, false, false, null, null, false, 0f,
                pressedThisFrame);
        }

        /// <summary><paramref name="k"/> went up this frame.</summary>
        public static InputFrame Release(GameKey k)
        {
            KeySet s = KeySet.Empty.With(k);
            return new InputFrame(KeySet.Empty, KeySet.Empty, s, Vector2.zero, null, false, false, false, null, null, false, 0f, false);
        }

        /// <summary>A full left click on a board cell (down and up in this frame, no drag); the mouse hovers that cell.</summary>
        public static InputFrame Click(Pos cell) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, Vector2.zero, cell, true, false, true, cell, null, false, 0f, true);

        /// <summary>The frame the left button goes down over a board cell (real input order, review 058 R-1 / W-4): a press
        /// (<see cref="AnyPress"/>), no click yet.</summary>
        public static InputFrame LeftPress(Pos cell) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, Vector2.zero, cell, true, true, false, null, null, false, 0f, true);

        /// <summary>The frame the left button goes up over the same cell: the click (<see cref="ClickCell"/>), not a press.</summary>
        public static InputFrame LeftRelease(Pos cell) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, Vector2.zero, cell, false, false, true, cell, null, false, 0f, false);

        /// <summary>This frame without its left release and click (InputRouter: the release of a consumed press, review 058 R-1).</summary>
        internal InputFrame WithoutLeftRelease() =>
            new InputFrame(Pressed, Held, Released, Mouse, HoverCell, LeftDown, LeftHeld, false, null, RightClickCell, RightClick, WheelDelta,
                AnyPress);

        /// <summary>A right click on a board cell (info panel).</summary>
        public static InputFrame RightClickAt(Pos cell) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, Vector2.zero, cell, false, false, false, null, cell, true, 0f, true);

        public static InputFrame Wheel(float delta, Pos? hover = null) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, Vector2.zero, hover, false, false, false, null, null, false, delta, false);

        /// <summary>A left-button drag frame (068): mouse at <paramref name="to"/>; no click cell.</summary>
        public static InputFrame Drag(Vector2 from, Vector2 to, bool down, bool up) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, to, null, down, !up, up, null, null, false, 0f, down);

        /// <summary>Mouse resting on a cell (info, F-020). Not an input for <see cref="AnyInput"/>.</summary>
        public static InputFrame Hover(Pos cell) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, Vector2.zero, cell, false, false, false, null, null, false, 0f, false);

        /// <summary>A key or button with no game meaning (unmapped key, click outside the map or on UI): it is a press.</summary>
        public static InputFrame AnyKey() =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, Vector2.zero, null, false, false, false, null, null, false, 0f, true);

        /// <summary>One more tapped key in the same frame.</summary>
        public InputFrame With(GameKey k) => And(Key(k));

        /// <summary>Both frames at once (key sets united, mouse values of the first unless the first has none).</summary>
        public InputFrame And(InputFrame o) =>
            new InputFrame(Pressed.Union(o.Pressed), Held.Union(o.Held), Released.Union(o.Released), Mouse != Vector2.zero ? Mouse : o.Mouse,
                HoverCell ?? o.HoverCell, LeftDown || o.LeftDown, LeftHeld || o.LeftHeld, LeftUp || o.LeftUp, ClickCell ?? o.ClickCell,
                RightClickCell ?? o.RightClickCell, RightClick || o.RightClick, WheelDelta != 0f ? WheelDelta : o.WheelDelta, AnyPress || o.AnyPress);

        public override string ToString()
        {
            var s = new StringBuilder("InputFrame(");
            if (!Pressed.IsEmpty) s.Append("pressed ").Append(Pressed).Append(' ');
            if (Held != Pressed) s.Append("held ").Append(Held).Append(' ');
            if (!Released.IsEmpty) s.Append("released ").Append(Released).Append(' ');
            if (ClickCell.HasValue) s.Append("click ").Append(ClickCell.Value).Append(' ');
            if (RightClickCell.HasValue) s.Append("rclick ").Append(RightClickCell.Value).Append(' ');
            else if (HoverCell.HasValue) s.Append("hover ").Append(HoverCell.Value).Append(' ');
            if (WheelDelta != 0f) s.Append("wheel ").Append(WheelDelta).Append(' ');
            if (AnyPress) s.Append("press");
            return s.ToString().TrimEnd() + ")";
        }
    }
}
