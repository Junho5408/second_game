using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// The pure layout functions (IC-18 UiLayout, AD-25). F-024 AC-02 is checked at the five sizes of ARCHITECTURE §9 without
    /// changing the real resolution (batch mode cannot); the real 1920×1080 screen is a playtest item, the CI player capture
    /// ("game.png") is checked by the reviewer.
    /// </summary>
    public class UiLayoutTests
    {
        private static readonly int[][] Sizes =
        {
            new[] { 1920, 1080 }, new[] { 1280, 720 }, new[] { 1024, 720 }, new[] { 1280, 800 }, new[] { 1024, 768 },
        };

        /// <summary>Every IC-18 hud-* name (hud-boss is P15's slot but its rectangle is reserved here).</summary>
        private static readonly string[] HudNames =
        {
            "hud-party", "hud-member-0", "hud-member-1", "hud-member-2", "hud-light", "hud-exp", "hud-floor", "hud-time", "hud-bar",
            "hud-moves", "hud-move-1", "hud-move-2", "hud-move-3", "hud-mode", "hud-log", "hud-boss",
        };

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void F024_AC02_HudIsOnScreenWithoutOverlaps(int w, int h)
        {
            IReadOnlyDictionary<string, Rect> hud = UiLayout.Hud(w, h);
            foreach (string n in HudNames) Assert.IsTrue(hud.ContainsKey(n), n + " missing at " + w + "x" + h);
            foreach (KeyValuePair<string, Rect> e in hud)
            {
                Rect r = e.Value;
                Assert.Greater(r.width, 0f, e.Key);
                Assert.Greater(r.height, 0f, e.Key);
                Assert.IsTrue(r.xMin >= 0f && r.yMin >= 0f && r.xMax <= w && r.yMax <= h, e.Key + " " + r + " is off the " + w + "x" + h + " screen");
            }
            var names = new List<string>(hud.Keys);
            for (int i = 0; i < names.Count; i++)
            {
                for (int j = i + 1; j < names.Count; j++)
                {
                    string a = names[i], b = names[j];
                    // ② top-level items never overlap; siblings under the same parent never overlap either.
                    if (UiLayout.ParentOf(a) != UiLayout.ParentOf(b)) continue;
                    Assert.IsFalse(hud[a].Overlaps(hud[b]), a + " " + hud[a] + " overlaps " + b + " " + hud[b] + " at " + w + "x" + h);
                }
            }
            // ③ children inside their parent (the whole chain: hud-move-1 ⊂ hud-moves ⊂ hud-bar).
            foreach (string n in names)
            {
                string parent = UiLayout.ParentOf(n);
                if (parent == null) continue;
                Assert.IsTrue(hud.ContainsKey(parent), n + " → missing parent " + parent);
                Rect c = hud[n], p = hud[parent];
                Assert.IsTrue(c.xMin >= p.xMin && c.yMin >= p.yMin && c.xMax <= p.xMax && c.yMax <= p.yMax,
                    n + " " + c + " is not inside " + parent + " " + p + " at " + w + "x" + h);
            }
        }

        [Test]
        public void AD25_NonWideScreensReallyMoveTheAnchoredGroups()
        {
            // 16:10 and 4:3: the bottom bar, the log and the right column follow the screen edges.
            Assert.AreNotEqual(UiLayout.Hud(1280, 720)["hud-bar"].y, UiLayout.Hud(1280, 800)["hud-bar"].y);
            Assert.AreNotEqual(UiLayout.Hud(1024, 720)["hud-log"].y, UiLayout.Hud(1024, 768)["hud-log"].y);
            Assert.AreNotEqual(UiLayout.Hud(1920, 1080)["hud-floor"].x, UiLayout.Hud(1280, 720)["hud-floor"].x);
            Rect bar = UiLayout.Hud(1024, 768)["hud-bar"];
            Assert.AreEqual(1024f - 4f * 2f, bar.xMax, "067 (P-60): the skills + toolbar row is anchored 4 up from the right edge");
        }

        [Test]
        public void P50_AC02_EveryHudRectangleIsAMultipleOfU()
        {
            foreach (int[] size in new[] { new[] { 1280, 720 }, new[] { 1920, 1080 } })
            {
                int u = UiZoom.U(size[0], size[1]);
                foreach (KeyValuePair<string, Rect> e in UiLayout.Hud(size[0], size[1]))
                {
                    Rect r = e.Value;
                    foreach (float v in new[] { r.x, r.y, r.width, r.height })
                        Assert.AreEqual(0f, v % u, e.Key + " " + r + " at " + size[0] + "x" + size[1] + " (U " + u + ")");
                }
            }
        }

        [Test]
        public void IC18_ParentOf()
        {
            Assert.AreEqual("hud-party", UiLayout.ParentOf("hud-member-0"));
            Assert.AreEqual("hud-party", UiLayout.ParentOf("hud-member-2"));
            Assert.AreEqual("hud-moves", UiLayout.ParentOf("hud-move-1"));
            Assert.AreEqual("hud-bar", UiLayout.ParentOf("hud-moves"));
            Assert.AreEqual("hud-light", UiLayout.ParentOf("hud-mode"), "067 P-54: the mode icon is in the light row");
            Assert.AreEqual("hud-party", UiLayout.ParentOf("hud-light"));
            Assert.AreEqual("hud-member-0", UiLayout.ParentOf("hud-exp"), "067 P-54: the hero card's experience bar");
            Assert.AreEqual("hud-tags", UiLayout.ParentOf("hud-tag-danger"));
            Assert.AreEqual("hud-bar", UiLayout.ParentOf("hud-btn-wait"));
            Assert.IsNull(UiLayout.ParentOf("hud-party"));
            Assert.IsNull(UiLayout.ParentOf("hud-bar"));
            Assert.IsNull(UiLayout.ParentOf("hud-log"));
            Assert.IsNull(UiLayout.ParentOf(null));
        }

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void P14_ScreenLayoutsFitTheScreen(int w, int h)
        {
            // Items that are shown together must not overlap (backdrops and containers excluded).
            CheckScreen(UiLayout.Title(w, h), w, h, new[] { "title-logo", "title-sub", "title-message", "btn-continue", "btn-new-run", "btn-records", "btn-settings", "title-records", "title-footer" });
            CheckScreen(UiLayout.Starter(w, h), w, h, new[] { "btn-new-run-ok", "btn-new-run-cancel" });
            AssertInside(UiLayout.Starter(w, h), "btn-new-run-ok", "modal-new-run");
            AssertInside(UiLayout.Starter(w, h), "btn-new-run-cancel", "modal-new-run");
            CheckScreen(UiLayout.Starter(w, h), w, h, new[] { "starter-heading", "starter-card-0", "starter-card-1", "starter-card-2", "btn-starter-back" });
            for (int i = 0; i < 3; i++) AssertInside(UiLayout.Starter(w, h), "btn-starter-" + i, "starter-card-" + i);
            CheckScreen(UiLayout.Result(w, h), w, h, new[] { "result-outcome", "result-floor", "result-hero", "result-time", "result-ally", "result-cause", "result-seed", "btn-retry", "btn-title" });
            foreach (string n in new[] { "result-outcome", "result-seed", "btn-retry", "btn-title" }) AssertInside(UiLayout.Result(w, h), n, "result-panel");
            AssertInside(UiLayout.LogFull(w, h), "btn-log-close", "log-full");
            Assert.Greater(UiLayout.LogLineHeight(w, h), 0);
        }

        private static void CheckScreen(IReadOnlyDictionary<string, Rect> d, int w, int h, string[] together)
        {
            foreach (KeyValuePair<string, Rect> e in d)
                Assert.IsTrue(e.Value.xMin >= 0f && e.Value.yMin >= 0f && e.Value.xMax <= w && e.Value.yMax <= h, e.Key + " off screen at " + w + "x" + h);
            for (int i = 0; i < together.Length; i++)
            {
                Assert.IsTrue(d.ContainsKey(together[i]), together[i]);
                for (int j = i + 1; j < together.Length; j++)
                    Assert.IsFalse(d[together[i]].Overlaps(d[together[j]]), together[i] + " overlaps " + together[j] + " at " + w + "x" + h);
            }
        }

        private static void AssertInside(IReadOnlyDictionary<string, Rect> d, string child, string parent)
        {
            Rect c = d[child], p = d[parent];
            Assert.IsTrue(c.xMin >= p.xMin && c.yMin >= p.yMin && c.xMax <= p.xMax && c.yMax <= p.yMax, child + " not inside " + parent);
        }
    }
}
