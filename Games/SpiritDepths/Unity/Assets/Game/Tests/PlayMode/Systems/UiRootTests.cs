using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SpiritDepths.Runtime.Systems;
using UnityEngine;
using UnityEngine.TestTools;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// The IMGUI base (AD-11, AD-32, IC-18): item model, Find/Click, OnGUI presses run on the next frame (W3-08), skin seam and
    /// release, font size (W3-02). Batch-mode editors never call OnGUI, so the press path is driven through <see cref="UiRoot.Press"/>
    /// — the method OnGUI calls.
    /// </summary>
    public class UiRootTests
    {
        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) UnityEngine.Object.Destroy(_go);
            _go = null;
            GameApp.Shutdown();
        }

        private UiRoot NewRoot()
        {
            _go = new GameObject("UiRootTest");
            UiRoot ui = _go.AddComponent<UiRoot>();
            ui.ScreenSize = new Vector2Int(1280, 720);
            return ui;
        }

        /// <summary>AD-62: an Icon item is drawn with its own sprite when it has one (the key source is not asked), else with
        /// IconSource(SpriteKey); no source, no key or no item → null; a destroyed own sprite falls back to the key.</summary>
        [Test]
        public void AD62_IconOfPrefersTheItemSpriteThenTheKeySource()
        {
            UiRoot ui = NewRoot();
            var tex = new Texture2D(4, 4);
            Sprite own = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            Sprite keyed = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            try
            {
                var asked = new List<string>();
                ui.IconSource = key =>
                {
                    asked.Add(key);
                    return key == "k" ? keyed : null;
                };
                var withSprite = new UiItem { Kind = UiItemKind.Icon, SpriteKey = "k", Sprite = own };
                var keyOnly = new UiItem { Kind = UiItemKind.Icon, SpriteKey = "k" };

                Assert.AreSame(own, ui.IconOf(withSprite));
                Assert.AreEqual(0, asked.Count, "the key source is not asked when the item has a sprite");
                Assert.AreSame(keyed, ui.IconOf(keyOnly));
                CollectionAssert.AreEqual(new[] { "k" }, asked);
                Assert.IsNull(ui.IconOf(new UiItem { Kind = UiItemKind.Icon, SpriteKey = "missing" }), "the source has none");
                Assert.IsNull(ui.IconOf(new UiItem { Kind = UiItemKind.Icon }), "no key, no sprite");
                Assert.AreEqual(2, asked.Count, "a null key is not asked");
                Assert.IsNull(ui.IconOf(null));

                ui.IconSource = null;
                Assert.IsNull(ui.IconOf(keyOnly), "no source → null");
                Assert.AreSame(own, ui.IconOf(withSprite), "the item's own sprite needs no source");

                ui.IconSource = key => keyed;
                UnityEngine.Object.DestroyImmediate(own);
                Assert.AreSame(keyed, ui.IconOf(withSprite), "a destroyed item sprite (Unity fake null) → the key");
            }
            finally
            {
                if (own != null) UnityEngine.Object.DestroyImmediate(own);
                UnityEngine.Object.DestroyImmediate(keyed);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void IC18_FindPrefersTheUpperLayer()
        {
            UiRoot ui = NewRoot();
            var low = new TestLayer(100, () => new UiItem { Name = "x", Kind = UiItemKind.Label, Text = "low" });
            var high = new TestLayer(300, () => new UiItem { Name = "x", Kind = UiItemKind.Label, Text = "high" });
            ui.Register(high);
            ui.Register(low);
            ui.Refresh();
            Assert.AreEqual(2, ui.Items.Count);
            Assert.AreEqual("low", ui.Items[0].Text, "drawn in Order");
            Assert.AreEqual("high", ui.Find("x").Text);
            Assert.IsNull(ui.Find("nope"));
            Assert.IsNull(ui.Find(null));
            high.Visible = false;
            ui.Refresh();
            Assert.AreEqual("low", ui.Find("x").Text, "invisible layers build nothing");
        }

        [Test]
        public void IC18_ClickRunsTheButtonThenRefreshes()
        {
            UiRoot ui = NewRoot();
            int clicks = 0;
            var layer = new TestLayer(100, () => new UiItem { Name = "btn", Kind = UiItemKind.Button, Text = "누르기", OnClick = () => clicks++ });
            ui.Register(layer);
            ui.Refresh();
            int builds = layer.Builds;
            Assert.IsTrue(ui.Click("btn"));
            Assert.AreEqual(1, clicks);
            Assert.AreEqual(builds + 1, layer.Builds, "Click ends with Refresh (W2-04)");
            Assert.IsFalse(ui.Click("missing"));
            Assert.IsFalse(ui.Click(null));
        }

        [Test]
        public void IC18_ClickIgnoresDisabledButtonsAndLabels()
        {
            UiRoot ui = NewRoot();
            int clicks = 0;
            ui.Register(new TestLayer(100,
                () => new UiItem { Name = "off", Kind = UiItemKind.Button, Enabled = false, OnClick = () => clicks++ },
                () => new UiItem { Name = "label", Kind = UiItemKind.Label, OnClick = () => clicks++ },
                () => new UiItem { Name = "hidden", Kind = UiItemKind.Button, Visible = false, OnClick = () => clicks++ }));
            ui.Refresh();
            Assert.IsFalse(ui.Click("off"));
            Assert.IsFalse(ui.Click("label"));
            Assert.IsFalse(ui.Click("hidden"));
            Assert.AreEqual(0, clicks);
        }

        [Test]
        public void AD32_W3_08_OnGuiPressRunsOnTheNextFrame()
        {
            GameApp app = AppRig.Boot();
            UiRoot ui = app.Services.Ui;
            int clicks = 0;
            ui.Register(new TestLayer(250, () => new UiItem { Name = "test-press", Kind = UiItemKind.Button, Rect = new Rect(1, 2, 30, 20), OnClick = () => clicks++ }));
            ui.Refresh();
            ui.Press(ui.Find("test-press"));
            Assert.AreEqual(0, clicks, "OnGUI only remembers the press");
            Assert.IsTrue(ui.HasPendingPress);
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.AreEqual(1, clicks, "run at the start of the next frame");
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.AreEqual(1, clicks, "once");
        }

        [Test]
        public void W3_08_UnnamedButtonPressSurvivesARebuild()
        {
            UiRoot ui = NewRoot();
            int clicks = 0;
            // The layer makes new UiItem objects on every Build and the button has no name.
            ui.Register(new TestLayer(100, () => new UiItem { Kind = UiItemKind.Button, Text = "확인", Rect = new Rect(10, 10, 80, 30), OnClick = () => clicks++ }));
            ui.Refresh();
            UiItem pressed = ui.Items[0];
            ui.Refresh();
            Assert.AreNotSame(pressed, ui.Items[0]);
            ui.Press(pressed);
            Assert.IsTrue(ui.RunPendingPress());
            Assert.AreEqual(1, clicks);
            Assert.IsFalse(ui.RunPendingPress(), "nothing pending any more");
        }

        [Test]
        public void W3_08_PressOfAVanishedButtonDoesNothing()
        {
            UiRoot ui = NewRoot();
            int clicks = 0;
            var layer = new TestLayer(100, () => new UiItem { Name = "gone", Kind = UiItemKind.Button, Rect = new Rect(0, 0, 10, 10), OnClick = () => clicks++ });
            ui.Register(layer);
            ui.Refresh();
            UiItem pressed = ui.Find("gone");
            layer.Visible = false;
            ui.Refresh();
            ui.Press(pressed);
            Assert.IsFalse(ui.RunPendingPress());
            Assert.AreEqual(0, clicks);
        }

        [Test]
        public void W3_08_DuplicateVisibleButtonNamesWarnOnce()
        {
            UiRoot ui = NewRoot();
            ui.Register(new TestLayer(100,
                () => new UiItem { Name = "dup", Kind = UiItemKind.Button },
                () => new UiItem { Name = "dup", Kind = UiItemKind.Button }));
            LogAssert.Expect(LogType.Warning, new Regex("two visible buttons are named 'dup'"));
            ui.Refresh();
            ui.Refresh();
            LogAssert.NoUnexpectedReceived();   // the second Refresh does not warn again (review L5)
        }

        /// <summary>
        /// _Part (review L7b): only the model side — an explicit null skin stays null and the replaced skin is released. That
        /// OnGUI then draws with the built-in box/label/button styles cannot run in the batch-mode editor (no OnGUI); it is
        /// checked on the CI player capture (ShotTour "board": the temporary screen labels use the built-in path until P14).
        /// </summary>
        [Test]
        public void AD32_NullSkinIsTheBuiltInPath_Part()
        {
            UiRoot ui = NewRoot();
            var skin = new FakeSkin();
            ui.Skin = skin;
            ui.Skin = null;   // W3-03: explicit, independent of what the installs put in
            Assert.IsNull(ui.Skin);
            Assert.AreEqual(1, skin.Releases, "the replaced skin is released");
            Assert.DoesNotThrow(() => ui.Refresh());
        }

        [UnityTest]
        public IEnumerator AD32_ReplacingTheSkinReleasesTheOldOneAndDestroyReleasesTheLast()
        {
            UiRoot ui = NewRoot();
            var a = new FakeSkin();
            var b = new FakeSkin();
            ui.Skin = a;
            ui.Skin = a;
            Assert.AreEqual(0, a.Releases, "same skin again → no release");
            ui.Skin = b;
            Assert.AreEqual(1, a.Releases);
            Assert.AreSame(b, ui.Skin);
            UnityEngine.Object.Destroy(_go);
            _go = null;
            yield return null;
            Assert.AreEqual(1, b.Releases, "UiRoot.OnDestroy releases the skin");
        }

        [Test]
        public void W3_02_P52_FontSizeIsTheBodySizeTimesTheUiZoom()
        {
            // 067 (P-50 / P-52, spec change): the continuous scale is gone — the body size is 8 up × U.
            UiRoot ui = NewRoot();
            ui.ScreenSize = new Vector2Int(1280, 720);
            Assert.AreEqual(16, ui.FontSize);
            ui.ScreenSize = new Vector2Int(1920, 1080);
            Assert.AreEqual(24, ui.FontSize);
            ui.ScreenSize = new Vector2Int(1024, 720);
            Assert.AreEqual(16, ui.FontSize, "U = 2 (was 13 at the 0.8 scale)");
            ui.ScreenSize = new Vector2Int(800, 600);
            Assert.AreEqual(8, ui.FontSize, "U = 1");
        }

        [Test]
        public void IC18_ScreenSizeIsPassedToLayers()
        {
            UiRoot ui = NewRoot();
            var layer = new TestLayer(100);
            ui.Register(layer);
            ui.ScreenSize = new Vector2Int(1024, 768);
            ui.Refresh();
            Assert.AreEqual(1024, layer.LastWidth);
            Assert.AreEqual(768, layer.LastHeight);
        }

        [Test]
        public void IC18_HitTestIgnoresLabels()
        {
            UiRoot ui = NewRoot();
            ui.Register(new TestLayer(100,
                () => new UiItem { Kind = UiItemKind.Label, Rect = new Rect(0, 0, 100, 100) },
                () => new UiItem { Kind = UiItemKind.Button, Rect = new Rect(200, 0, 50, 50) }));
            ui.Refresh();
            Assert.IsFalse(ui.HitTest(new Vector2(10, 10)));
            Assert.IsTrue(ui.HitTest(new Vector2(210, 10)));
            Assert.IsFalse(ui.HitTest(new Vector2(500, 500)));
        }

        /// <summary>Review 057 N-5: ClickThrough items (toasts, hints, the fader) never take the mouse — HitTest skips them.</summary>
        [Test]
        public void N5_HitTestSkipsClickThroughItems()
        {
            UiRoot ui = NewRoot();
            ui.Register(new TestLayer(100,
                () => new UiItem { Kind = UiItemKind.Panel, Rect = new Rect(0, 0, 100, 100), ClickThrough = true },
                () => new UiItem { Kind = UiItemKind.Button, Rect = new Rect(200, 0, 50, 50), ClickThrough = true },
                () => new UiItem { Kind = UiItemKind.Panel, Rect = new Rect(300, 0, 50, 50) }));
            ui.Refresh();
            Assert.IsFalse(ui.HitTest(new Vector2(10, 10)), "click-through panel");
            Assert.IsFalse(ui.HitTest(new Vector2(210, 10)), "click-through button");
            Assert.IsTrue(ui.HitTest(new Vector2(310, 10)), "a normal panel still takes the mouse");
        }

        /// <summary>Review 057 N-5: Alpha, TextColor, FontPx and Outline; the defaults draw exactly as before.</summary>
        [Test]
        public void N5_ItemDrawFieldsAndDefaults()
        {
            var plain = new UiItem { Kind = UiItemKind.Label, Text = "x" };
            Assert.AreEqual(1f, plain.Alpha, "default alpha 1");
            Assert.IsNull(plain.TextColor);
            Assert.AreEqual(0, plain.FontPx);
            Assert.IsFalse(plain.Outline);
            Assert.IsFalse(plain.ClickThrough);
            var gui = new Color(0.2f, 0.4f, 0.6f, 0.8f);
            Assert.AreEqual(gui, UiRoot.TintOf(plain, gui), "alpha 1 → the GUI colour unchanged");
            Assert.IsFalse(UiRoot.NeedsOwnStyle(plain), "defaults use the skin style");
            Assert.AreEqual(13, UiRoot.FontPxOf(plain, 13), "FontPx 0 → the skin size");
            Assert.IsFalse(UiRoot.DrawsOutline(plain));

            var faded = new UiItem { Kind = UiItemKind.Label, Text = "x", Alpha = 0.25f, TextColor = new Color32(255, 0, 0, 255), FontPx = 16, Outline = true };
            Assert.AreEqual(0.8f * 0.25f, UiRoot.TintOf(faded, gui).a, 1e-5f, "alpha multiplies");
            Assert.AreEqual(gui.r, UiRoot.TintOf(faded, gui).r, 1e-5f);
            Assert.IsTrue(UiRoot.NeedsOwnStyle(faded));
            Assert.AreEqual(16, UiRoot.FontPxOf(faded, 13));
            Assert.IsTrue(UiRoot.DrawsOutline(faded));
            Assert.AreEqual(0f, UiRoot.TintOf(new UiItem { Alpha = -3f }, gui).a, 1e-5f, "alpha clamps at 0");
            Assert.IsFalse(UiRoot.DrawsOutline(new UiItem { Kind = UiItemKind.Button, Text = "x", Outline = true }), "only labels");
            Assert.IsFalse(UiRoot.DrawsOutline(new UiItem { Kind = UiItemKind.Label, Text = "", Outline = true }), "no text, no outline");
            Assert.AreEqual(8, UiRoot.OutlineOffsets.Count);
        }

        [Test]
        public void IC18_RegisterNullThrows()
        {
            UiRoot ui = NewRoot();
            Assert.Throws<ArgumentNullException>(() => ui.Register(null));
        }

        internal sealed class TestLayer : IUiLayer
        {
            private readonly Func<UiItem>[] _make;

            public TestLayer(int order, params Func<UiItem>[] make)
            {
                Order = order;
                _make = make;
            }

            public int Order { get; }

            public bool Visible { get; set; } = true;

            public int Builds { get; private set; }

            public int LastWidth { get; private set; }

            public int LastHeight { get; private set; }

            public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
            {
                Builds++;
                LastWidth = screenWidth;
                LastHeight = screenHeight;
                foreach (Func<UiItem> m in _make) into.Add(m());
            }
        }

        private sealed class FakeSkin : IUiSkin
        {
            public int Releases;

            public GUIStyle Get(UiItemKind kind, int style, Font font, int fontSize) => null;

            public void Release() => Releases++;
        }
    }
}
