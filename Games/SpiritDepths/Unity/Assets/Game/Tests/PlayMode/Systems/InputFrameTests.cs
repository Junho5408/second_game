using System;
using NUnit.Framework;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// GameKey / KeySet / InputFrame factories (IC-21d — SPIRITDEPTHS-058 rewrite of the IC-18 W2-02/W3-01 tests: the key bits
    /// became a <see cref="KeySet"/> of pressed / held / released keys, the mouse got down / held / up and a right-click cell).
    /// </summary>
    public class InputFrameTests
    {
        [Test]
        public void W3_01_AllKeysFitInTheKeySetAndGreaterIsGone()
        {
            Assert.IsTrue(Enum.IsDefined(typeof(GameKey), "Alpha5"));
            Assert.IsTrue(Enum.IsDefined(typeof(GameKey), "Alpha9"));
            Assert.IsFalse(Enum.IsDefined(typeof(GameKey), "Greater"), "Greater → Period (IC-21d)");
            foreach (string name in new[] { "B", "H", "J", "K", "M", "O", "T", "U", "V", "Alpha0", "F12", "Backquote", "Minus", "Equals",
                         "LeftBracket", "RightBracket", "Backslash", "Semicolon", "Quote", "Comma", "Period", "Slash", "Insert", "Home",
                         "End", "PageUp", "PageDown", "Backspace", "Delete", "Num0", "NumPeriod", "NumMultiply", "NumDivide", "NumPlus",
                         "NumMinus", "NumEnter" })
                Assert.IsTrue(Enum.IsDefined(typeof(GameKey), name), name);
            foreach (GameKey k in Enum.GetValues(typeof(GameKey)))
            {
                Assert.Less((int)k, KeySet.Capacity, k + " fits in a KeySet");
                if (k == GameKey.None) continue;
                InputFrame f = InputFrame.Key(k);
                Assert.IsTrue(f.Pressed.Has(k));
                Assert.IsTrue(f.Held.Has(k), "a tap is held on its frame");
                Assert.IsTrue(f.Released.Has(k), "and released (tap)");
                Assert.AreEqual(KeySet.Of(k), f.Pressed);
                Assert.IsTrue(f.AnyInput);
                Assert.IsTrue(f.AnyPress);
            }
        }

        [Test]
        public void IC21d_KeySetIsAValueSet()
        {
            KeySet a = KeySet.Of(GameKey.W, GameKey.NumEnter);
            Assert.IsTrue(a.Has(GameKey.W));
            Assert.IsTrue(a.Has(GameKey.NumEnter), "values above 63 use the second word");
            Assert.IsFalse(a.Has(GameKey.S));
            Assert.AreEqual(a, KeySet.Of(GameKey.NumEnter).With(GameKey.W));
            Assert.IsTrue(default(KeySet).IsEmpty);
            Assert.IsFalse(a.IsEmpty);
            Assert.Throws<ArgumentException>(() => default(KeySet).With(GameKey.None));
            Assert.IsFalse(a.Has(GameKey.None));
        }

        [Test]
        public void IC18_KeyNoneThrows()
        {
            Assert.Throws<ArgumentException>(() => InputFrame.Key(GameKey.None));
            Assert.Throws<ArgumentException>(() => InputFrame.Empty.With(GameKey.None));
            Assert.IsFalse(InputFrame.Key(GameKey.D).Pressed.Has(GameKey.None));
        }

        [Test]
        public void IC18_EmptyIsDefault()
        {
            InputFrame e = InputFrame.Empty;
            Assert.IsTrue(e.Pressed.IsEmpty);
            Assert.IsTrue(e.Held.IsEmpty);
            Assert.IsFalse(e.AnyInput);
            Assert.IsFalse(e.AnyPress);
            Assert.IsNull(e.ClickCell);
            Assert.IsNull(e.HoverCell);
            Assert.IsNull(e.RightClickCell);
            Assert.AreEqual(0f, e.WheelDelta);
            Assert.IsFalse(default(InputFrame).AnyInput);
            Assert.AreEqual(InputFrame.None.Pressed, e.Pressed);
        }

        [Test]
        public void IC18_WithAddsKeys()
        {
            InputFrame f = InputFrame.Key(GameKey.W).With(GameKey.Space);
            Assert.IsTrue(f.Pressed.Has(GameKey.W));
            Assert.IsTrue(f.Pressed.Has(GameKey.Space));
            Assert.IsFalse(f.Pressed.Has(GameKey.Up), "WASD and arrows stay separate");
        }

        [Test]
        public void IC21d_HoldAndRelease()
        {
            InputFrame down = InputFrame.Hold(GameKey.D, true);
            Assert.IsTrue(down.Pressed.Has(GameKey.D));
            Assert.IsTrue(down.Held.Has(GameKey.D));
            Assert.IsFalse(down.Released.Has(GameKey.D));
            Assert.IsTrue(down.AnyPress);
            InputFrame held = InputFrame.Hold(GameKey.D, false);
            Assert.IsFalse(held.Pressed.Has(GameKey.D));
            Assert.IsTrue(held.Held.Has(GameKey.D));
            Assert.IsFalse(held.AnyPress, "holding is not a new press (it does not stop Travel)");
            InputFrame up = InputFrame.Release(GameKey.D);
            Assert.IsTrue(up.Released.Has(GameKey.D));
            Assert.IsFalse(up.Held.Has(GameKey.D));
            Assert.IsFalse(up.AnyPress);
            InputFrame both = InputFrame.Hold(GameKey.W, false).And(InputFrame.Hold(GameKey.D, true));
            Assert.IsTrue(both.Held.Has(GameKey.W) && both.Held.Has(GameKey.D));
            Assert.IsTrue(both.Pressed.Has(GameKey.D) && !both.Pressed.Has(GameKey.W));
        }

        [Test]
        public void IC21d_MouseFactories()
        {
            var cell = new Pos(3, 4);
            InputFrame c = InputFrame.Click(cell);
            Assert.AreEqual(cell, c.ClickCell);
            Assert.AreEqual(cell, c.HoverCell);
            Assert.IsTrue(c.LeftDown && c.LeftUp, "a click is down and up in one frame");
            Assert.IsFalse(c.RightClick);
            Assert.IsNull(c.RightClickCell);
            Assert.IsTrue(c.AnyInput);
            Assert.IsTrue(c.AnyPress);

            InputFrame r = InputFrame.RightClickAt(cell);
            Assert.IsTrue(r.RightClick);
            Assert.AreEqual(cell, r.RightClickCell);
            Assert.IsNull(r.ClickCell, "a right click is not a left click");
            Assert.IsTrue(r.AnyPress);

            InputFrame h = InputFrame.Hover(cell);
            Assert.AreEqual(cell, h.HoverCell);
            Assert.IsNull(h.ClickCell);
            Assert.IsFalse(h.AnyInput, "hovering alone does not stop Travel");

            InputFrame any = InputFrame.AnyKey();
            Assert.IsTrue(any.AnyPress);
            Assert.IsTrue(any.AnyInput, "an unmapped key or an off-map click is input (review F2)");
            Assert.IsTrue(any.Pressed.IsEmpty);
            Assert.IsNull(any.ClickCell);
            Assert.IsTrue(any.With(GameKey.D).AnyPress, "With keeps the flag");
            Assert.IsTrue(new InputFrame(default, default, default, Vector2.zero, null, false, false, false, null, null, false, 0f, true).AnyInput);

            InputFrame w = InputFrame.Wheel(-1f);
            Assert.AreEqual(-1f, w.WheelDelta);
            Assert.IsTrue(w.AnyInput);
            Assert.IsFalse(w.AnyPress, "the wheel does not stop Travel (not a button press)");

            InputFrame drag = InputFrame.Drag(new Vector2(10, 10), new Vector2(60, 10), false, true);
            Assert.IsTrue(drag.LeftUp);
            Assert.IsNull(drag.ClickCell, "a drag is not a click (F-027 8)");
        }
    }
}
