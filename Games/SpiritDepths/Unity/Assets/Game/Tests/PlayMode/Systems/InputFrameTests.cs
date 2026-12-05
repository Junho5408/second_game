using System;
using NUnit.Framework;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>GameKey / InputFrame factories (IC-18, W2-02, W3-01).</summary>
    public class InputFrameTests
    {
        [Test]
        public void W3_01_NumberRowGoesToNineAndAllKeysFitInTheBits()
        {
            Assert.IsTrue(Enum.IsDefined(typeof(GameKey), "Alpha5"));
            Assert.IsTrue(Enum.IsDefined(typeof(GameKey), "Alpha9"));
            Assert.AreEqual(49, Enum.GetValues(typeof(GameKey)).Length, "None + 48 keys");
            foreach (GameKey k in Enum.GetValues(typeof(GameKey)))
            {
                Assert.Less((int)k, 64, k + " fits in ulong KeyBits");
                if (k == GameKey.None) continue;
                InputFrame f = InputFrame.Key(k);
                Assert.IsTrue(f.Pressed(k));
                Assert.AreEqual(1UL << (int)k, f.KeyBits);
                Assert.IsTrue(f.AnyInput);
            }
        }

        [Test]
        public void IC18_KeyNoneThrows()
        {
            Assert.Throws<ArgumentException>(() => InputFrame.Key(GameKey.None));
            Assert.Throws<ArgumentException>(() => InputFrame.Empty.With(GameKey.None));
            Assert.IsFalse(InputFrame.Key(GameKey.D).Pressed(GameKey.None));
        }

        [Test]
        public void IC18_EmptyIsDefault()
        {
            InputFrame e = InputFrame.Empty;
            Assert.AreEqual(0UL, e.KeyBits);
            Assert.IsFalse(e.AnyInput);
            Assert.IsNull(e.ClickCell);
            Assert.IsNull(e.HoverCell);
            Assert.AreEqual(0, e.WheelDelta);
            Assert.IsFalse(default(InputFrame).AnyInput);
        }

        [Test]
        public void IC18_WithAddsKeys()
        {
            InputFrame f = InputFrame.Key(GameKey.W).With(GameKey.Space);
            Assert.IsTrue(f.Pressed(GameKey.W));
            Assert.IsTrue(f.Pressed(GameKey.Space));
            Assert.IsFalse(f.Pressed(GameKey.Up), "WASD and arrows stay separate");
        }

        [Test]
        public void IC18_MouseFactories()
        {
            var cell = new Pos(3, 4);
            InputFrame c = InputFrame.Click(cell);
            Assert.AreEqual(cell, c.ClickCell);
            Assert.AreEqual(cell, c.HoverCell);
            Assert.IsFalse(c.RightClick);
            Assert.IsTrue(c.AnyInput);
            Assert.IsTrue(InputFrame.Click(cell, true).RightClick);

            InputFrame h = InputFrame.Hover(cell);
            Assert.AreEqual(cell, h.HoverCell);
            Assert.IsNull(h.ClickCell);
            Assert.IsFalse(h.AnyInput, "hovering alone does not stop Travel");

            InputFrame any = InputFrame.AnyKey();
            Assert.IsTrue(any.AnyPress);
            Assert.IsTrue(any.AnyInput, "an unmapped key or an off-map click is input (review F2)");
            Assert.AreEqual(0UL, any.KeyBits);
            Assert.IsNull(any.ClickCell);
            Assert.IsTrue(any.With(GameKey.D).AnyPress, "With keeps the flag");
            Assert.IsFalse(InputFrame.Key(GameKey.D).AnyPress);
            Assert.IsTrue(new InputFrame(0UL, null, null, false, 0, true).AnyInput);

            InputFrame w = InputFrame.Wheel(-1);
            Assert.AreEqual(-1, w.WheelDelta);
            Assert.IsTrue(w.AnyInput);
        }
    }
}
