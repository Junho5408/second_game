using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Session;

namespace SpiritDepths.Tests.Session
{
    /// <summary>IC-19d settings values (058, AD-81): defaults, With… copies keep the other values, range and shape checks.</summary>
    public class SettingsTests
    {
        [Test]
        public void IC19d_DefaultsOfTheNewValues()
        {
            Settings d = Settings.Default;
            Assert.IsTrue(d.HoldToWalk, "F-027 3: hold-to-walk on by default");
            Assert.AreEqual(0, d.ZoomOffset);
            Assert.AreEqual(ScreenFxLevel.Normal, d.ScreenFx);
            Assert.IsFalse(d.Grid);
            Assert.IsNull(d.Keys, "null = the default key table");
            var old = new Settings(10, 20, true, true);
            Assert.IsTrue(old.HoldToWalk, "the 4-value constructor gives the defaults");
            Assert.IsNull(old.Keys);
        }

        [Test]
        public void IC19d_WithCopiesKeepEveryOtherValue()
        {
            var keys = new Dictionary<string, IReadOnlyList<string>> { { "rest", new[] { "V", null } } };
            Settings s = new Settings(10, 20, true, true).WithHoldToWalk(false).WithZoomOffset(-1).WithScreenFx(ScreenFxLevel.Off)
                .WithGrid(true).WithKeys(keys);
            Assert.AreEqual(10, s.BgmVolume);
            Assert.AreEqual(20, s.SfxVolume);
            Assert.IsTrue(s.FastMoves);
            Assert.IsTrue(s.Fullscreen);
            Assert.IsFalse(s.HoldToWalk);
            Assert.AreEqual(-1, s.ZoomOffset);
            Assert.AreEqual(ScreenFxLevel.Off, s.ScreenFx);
            Assert.IsTrue(s.Grid);
            Assert.AreEqual("V", s.Keys["rest"][0]);
            Assert.IsNull(s.Keys["rest"][1]);

            Settings b = s.WithBasics(30, 40, false, false);
            Assert.AreEqual(30, b.BgmVolume);
            Assert.AreEqual(40, b.SfxVolume);
            Assert.IsFalse(b.FastMoves);
            Assert.IsFalse(b.Fullscreen);
            Assert.IsFalse(b.HoldToWalk, "WithBasics keeps the newer values");
            Assert.AreEqual(-1, b.ZoomOffset);
            Assert.AreEqual(ScreenFxLevel.Off, b.ScreenFx);
            Assert.IsTrue(b.Grid);
            Assert.AreSame(s.Keys, b.Keys);
            Assert.IsNull(s.WithKeys(null).Keys, "back to the default table");
        }

        [Test]
        public void IC19d_KeysAreCopied()
        {
            var slots = new[] { "V", null };
            var keys = new Dictionary<string, IReadOnlyList<string>> { { "rest", slots } };
            Settings s = Settings.Default.WithKeys(keys);
            slots[0] = "Z";
            keys["bag"] = new[] { "I", null };
            Assert.AreEqual("V", s.Keys["rest"][0], "the caller's array is not kept");
            Assert.IsFalse(s.Keys.ContainsKey("bag"), "the caller's dictionary is not kept");
        }

        [Test]
        public void IC19d_RangeAndShapeChecks()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Settings.Default.WithZoomOffset(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settings.Default.WithZoomOffset(-2));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settings.Default.WithScreenFx((ScreenFxLevel)7));
            Assert.Throws<ArgumentException>(() => Settings.Default.WithKeys(new Dictionary<string, IReadOnlyList<string>> { { "rest", new[] { "V" } } }));
            Assert.Throws<ArgumentException>(() => Settings.Default.WithKeys(new Dictionary<string, IReadOnlyList<string>> { { "rest", null } }));
            Assert.Throws<ArgumentException>(() =>
                Settings.Default.WithKeys(new Dictionary<string, IReadOnlyList<string>> { { "rest", new[] { "V", null, "Z" } } }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settings.Default.WithBasics(101, 0, false, false));
            Assert.AreEqual(1, Settings.Default.WithZoomOffset(1).ZoomOffset);
        }
    }
}
