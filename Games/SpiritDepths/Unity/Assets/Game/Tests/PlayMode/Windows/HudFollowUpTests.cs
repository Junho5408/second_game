using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;
using CursorMode = SpiritDepths.Runtime.UI.CursorMode;   // CODING_CONVENTION §3: UnityEngine also has a CursorMode

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>
    /// SPIRITDEPTHS-080 (review 067 W-7, W-8). W-7: a HUD window button (bag, party portrait) closes the skill info panel before it
    /// opens its window — the window is then the top one (its buttons enabled) and one Esc closes it. W-8 (CODING_CONVENTION §3
    /// "프레임마다 할당하지 않는다"): the skill info panel is not rebuilt while idle, the tooltip's plain text is made once per text, an
    /// idle HUD frame hands out the same items, strings and delegates (structural) and allocates nothing (GC.Alloc recorder, when the
    /// editor's recorder sees allocations). 1280×720 (U 2) set explicitly — CI batch mode is 640×480.
    /// </summary>
    public class HudFollowUpTests
    {
        private const int W = 1280, H = 720;
        private const float Dt = 1f / 60f;

        private static object _sink;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static GameApp Boot()
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(W, H);
            return app;
        }

        private static UiItem Find(GameApp app, string name) => WinRig.Find(app, name);

        private static T Layer<T>(GameApp app) where T : class, IUiLayer
        {
            foreach (IUiLayer l in app.Services.Ui.Layers)
            {
                if (l is T t) return t;
            }
            return null;
        }

        private static InputFrame Mouse(Vector2 p, bool down = false, bool held = false, bool up = false, bool right = false) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, p, null, down, held || down, up, null, null, right, 0f, down || right);

        private static void Frames(GameApp app, float seconds)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++) app.ProcessFrame(InputFrame.None, Dt);
        }

        private static void AssertRulesUnchanged(GameSession played, ScenarioBuilder bare)
        {
            Assert.AreEqual(bare.Build().Fingerprint(), played.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>A hero with spark_flick and cinder_nip (cooling), an ally, a sleeping wild far away, two kinds of bag items.</summary>
        private static ScenarioBuilder InfoRoom(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2).Moves("spark_flick", "cinder_nip").Cooldown("cinder_nip", 2.0);
            b.Put("clodpup", 1, Side.Ally, 2, 2);
            b.Put("clodpup", 1, Side.Wild, 8, 2).Ai(WildAiState.Sleeping).Next(100);
            b.Bag("dew_heal", 2);
            b.Bag("glow_fruit", 1);
            return b;
        }

        /// <summary>A busy HUD: low-HP hero with a status and a cooling move on a dew, an ally with a long status, a visible sleeping wild.</summary>
        private static ScenarioBuilder BusyRoom(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(8, 3);
            b.Hero("sparknut", 1, 2, 1).Hp(2).Status("burn", 3).Cooldown("spark_flick", 3.0);
            b.Put("clodpup", 1, Side.Ally, 3, 1).Status("guarded", 450);
            b.Put("clodpup", 1, Side.Wild, 6, 1).Ai(WildAiState.Sleeping).Next(100);
            b.Item(2, 1, "dew_heal");
            return b;
        }

        private static Vector2 Slot(int slot) => UiLayout.Hud(W, H)[UiNames.HudMove(slot)].center;

        /// <summary>Right-clicks skill slot 1 and checks that its info panel is open (premise).</summary>
        private static void OpenInfo(GameApp app, HudLayer hud)
        {
            app.ProcessFrame(Mouse(Slot(1), right: true), 0f);
            Assert.AreEqual(1, hud.InfoSlot, "premise: right click → the skill info panel");
            Assert.IsNotNull(Find(app, UiNames.HudMoveInfo), "premise: the panel is drawn");
        }

        // ------------------------------------------------------------------ W-7

        /// <summary>
        /// Review 067 W-7: with the skill info open, the bag button (the model path <c>Ui.Click</c>, which UiRoot promises is the real
        /// click's path) closes the panel first: InfoSlot 0, no "hud-move-info", every bag slot button enabled, and one Esc closes the
        /// bag (before the fix the panel stayed above the bag, the bag's buttons were disabled and the first Esc closed only the panel).
        /// </summary>
        [Test]
        public void W7_TheBagButtonClosesTheSkillInfoFirst()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, InfoRoom(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            WindowContext ctx = WinRig.Ctx(app);
            var bag = (WindowBase)app.Services.Windows.Get(WindowId.Bag);
            OpenInfo(app, hud);

            Assert.IsTrue(app.Services.Ui.Click(UiNames.HudBtnBag), "the bag button takes the click");
            Assert.AreEqual(0, hud.InfoSlot, "the panel closed first");
            Assert.IsNull(Find(app, UiNames.HudMoveInfo), "no hud-move-info");
            Assert.IsTrue(bag.IsOpen, "the bag opened");
            int slots = 0;
            for (int i = 0; i < Bag.Slots; i++)
            {
                UiItem slot = Find(app, BagWindow.SlotName(i));
                if (slot == null || slot.Kind != UiItemKind.Button) continue;
                slots++;
                Assert.IsTrue(slot.Enabled, BagWindow.SlotName(i) + " is enabled (nothing covers the bag)");
            }
            Assert.Greater(slots, 0, "premise: the bag has slot buttons");
            Assert.IsTrue(Find(app, BagWindow.SlotName(WinRig.SlotOf(s.World, "dew_heal"))).Enabled);

            WinRig.Key(app, GameKey.Escape);
            Assert.IsFalse(bag.IsOpen, "one Esc closes the bag");
            Assert.IsFalse(ctx.EscMenu.IsOpen, "and opens no menu");
            Assert.AreNotEqual(CursorMode.Aim, ctx.Cursor.Mode);
            Assert.AreEqual(0, AppRig.Commands(app), "no command");
            AssertRulesUnchanged(s, InfoRoom(AppRig.Db(app)));
        }

        /// <summary>Review 067 W-7: the same for a party portrait — the party window opens on top with its buttons enabled; one Esc
        /// closes it.</summary>
        [Test]
        public void W7_APortraitClosesTheSkillInfoFirst()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, InfoRoom(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            WindowContext ctx = WinRig.Ctx(app);
            OpenInfo(app, hud);

            Assert.IsTrue(app.Services.Ui.Click(UiNames.HudPortrait(0)), "the portrait takes the click");
            Assert.AreEqual(0, hud.InfoSlot, "the panel closed first");
            Assert.IsNull(Find(app, UiNames.HudMoveInfo), "no hud-move-info");
            Assert.IsTrue(ctx.Party.IsOpen, "the party window opened");
            Assert.IsNotNull(Find(app, PartyWindow.PanelName));
            foreach (string name in new[] { PartyWindow.BtnFollow, PartyWindow.BtnFight, PartyWindow.BtnHold, PartyWindow.MemberName(0) })
            {
                UiItem b = Find(app, name);
                Assert.IsNotNull(b, "premise: " + name);
                Assert.IsTrue(b.Enabled, name + " is enabled (nothing covers the party window)");
            }

            WinRig.Key(app, GameKey.Escape);
            Assert.IsFalse(ctx.Party.IsOpen, "one Esc closes the party window");
            Assert.IsFalse(ctx.EscMenu.IsOpen, "and opens no menu");
            Assert.AreEqual(0, AppRig.Commands(app), "no command");
            AssertRulesUnchanged(s, InfoRoom(AppRig.Db(app)));
        }

        // ------------------------------------------------------------------ W-8: skill info, tooltip

        /// <summary>
        /// Review 067 W-8: the open skill info panel is not rebuilt while idle (no AlwaysRebuild): the same lines, the same item and the
        /// same text for 120 frames; a new screen size rebuilds it once, still 2 up above slot 1 of the new layout.
        /// </summary>
        [Test]
        public void W8_TheSkillInfoIsNotRebuiltWhileIdle()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, InfoRoom(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            var info = (SkillInfoWindow)app.Services.Windows.Get(WindowId.SkillInfo);
            OpenInfo(app, hud);
            int rebuilds = info.Rebuilds;
            IReadOnlyList<string> lines = info.Lines;
            UiItem panel = Find(app, UiNames.HudMoveInfo);
            string text = panel.Text;
            for (int i = 0; i < 120; i++)
            {
                app.ProcessFrame(InputFrame.None, Dt);
                Assert.AreSame(lines, info.Lines, "the lines are made once per open");
                Assert.AreSame(panel, Find(app, UiNames.HudMoveInfo), "the same panel item");
                Assert.AreSame(text, Find(app, UiNames.HudMoveInfo).Text, "the same text");
            }
            Assert.AreEqual(rebuilds, info.Rebuilds, "not rebuilt while idle");
            Assert.AreEqual(1, hud.InfoSlot, "still open");

            app.Services.Ui.ScreenSize = new Vector2Int(1920, 1080);
            app.ProcessFrame(InputFrame.None, Dt);
            Assert.AreEqual(rebuilds + 1, info.Rebuilds, "a new screen size → one rebuild");
            Rect moved = Find(app, UiNames.HudMoveInfo).Rect;
            Rect slot = UiLayout.Hud(1920, 1080)[UiNames.HudMove(1)];
            Assert.AreEqual(slot.yMin - 2 * 3, moved.yMax, 0.01f, "2 up (U 3) above slot 1 of the new layout");
            AssertRulesUnchanged(s, InfoRoom(AppRig.Db(app)));
        }

        /// <summary>
        /// Review 067 W-8: hovering a status icon (a P-55 tooltip whose name line starts with the "[#RRGGBB]" colour marker), the shown
        /// plain text is made once — the same string every frame — and has no marker.
        /// </summary>
        [Test]
        public void W8_TheTooltipPlainTextIsMadeOncePerText()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, BusyRoom(AppRig.Db(app)));
            Frames(app, 1.0f);
            TooltipLayer tip = Layer<TooltipLayer>(app);
            UiItem status = Find(app, UiNames.HudStatus(0, 0));
            Assert.IsNotNull(status, "premise: the hero's status icon");
            StringAssert.StartsWith("[#", status.Tooltip, "premise: a coloured name line");
            Vector2 p = status.Rect.center;
            for (int i = 0; i < 40; i++) app.ProcessFrame(Mouse(p), Dt);
            Assert.IsNotNull(tip.Shown, "premise: the tooltip shows after 0.50 s");
            string shown = tip.Shown;
            Assert.IsFalse(shown.Contains("[#"), "the marker is not shown");
            for (int i = 0; i < 60; i++)
            {
                app.ProcessFrame(Mouse(p), Dt);
                Assert.AreSame(shown, tip.Shown, "Plain is made only when the text changes");
            }
            AssertRulesUnchanged(s, BusyRoom(AppRig.Db(app)));
        }

        // ------------------------------------------------------------------ W-8: HUD

        /// <summary>
        /// Review 067 W-8 (structural): on idle frames of a busy HUD (low-HP pulse, status icons and numbers, experience bar, danger and
        /// loot tags) HudLayer.Build hands out the same item objects in the same order with the same names, texts, tooltips, sprites (but
        /// the attack tag's live board picture) and click delegates — no new item, string or delegate — and the item pool does not grow.
        /// </summary>
        [Test]
        public void W8_AnIdleHudFrameMakesNoNewItems()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, BusyRoom(AppRig.Db(app)));
            Frames(app, 1.0f);
            HudLayer hud = Layer<HudLayer>(app);
            Assert.AreEqual(1f, app.Services.HudAlpha, "premise: the HUD is not fading (a fade copies the items)");
            CollectionAssert.Contains(hud.Tags.Shown, UiNames.HudTagDanger, "premise: the danger tag");
            CollectionAssert.Contains(hud.Tags.Shown, UiNames.HudTagLoot, "premise: the loot tag");
            Assert.IsNotNull(Find(app, UiNames.HudLowHp(0)), "premise: the low-HP pulse");
            Assert.IsNotNull(Find(app, UiNames.HudStatusTurns(1, 0)), "premise: a status number");

            var first = new List<UiItem>(1024);
            hud.Build(W, H, first);
            int n = first.Count, pool = hud.PoolSize;
            Assert.Greater(hud.PoolUsed, 10, "premise: the dynamic part uses the pool");
            var names = new string[n];
            var texts = new string[n];
            var tips = new string[n];
            var sprites = new Sprite[n];
            var clicks = new System.Action[n];
            for (int i = 0; i < n; i++)
            {
                names[i] = first[i].Name;
                texts[i] = first[i].Text;
                tips[i] = first[i].Tooltip;
                sprites[i] = first[i].Sprite;
                clicks[i] = first[i].OnClick;
            }
            UiItem danger = Find(app, UiNames.HudTagDanger);
            Assert.IsNotNull(danger.OnClick, "premise: the danger tag is a button");

            var next = new List<UiItem>(1024);
            for (int f = 0; f < 120; f++)
            {
                app.ProcessFrame(InputFrame.None, Dt);
                next.Clear();
                hud.Build(W, H, next);
                Assert.AreEqual(n, next.Count, "the same items");
                for (int i = 0; i < n; i++)
                {
                    Assert.AreSame(first[i], next[i], "item " + i + " is reused");
                    Assert.AreSame(names[i], next[i].Name, "name " + i);
                    Assert.AreSame(texts[i], next[i].Text, "text " + i);
                    Assert.AreSame(tips[i], next[i].Tooltip, "tooltip " + i);
                    Assert.AreSame(clicks[i], next[i].OnClick, "click " + i);
                    // the attack tag shows the wild's live board picture (P-57), which follows its idle animation frames
                    if (names[i] != UiNames.HudTagIcon(UiNames.HudTagAttack))
                        Assert.IsTrue(sprites[i] == next[i].Sprite, "sprite " + i + " " + names[i]);
                }
            }
            Assert.AreEqual(pool, hud.PoolSize, "the pool did not grow");
            Assert.AreSame(danger.OnClick, Find(app, UiNames.HudTagDanger).OnClick, "one delegate per tag");
            AssertRulesUnchanged(s, BusyRoom(AppRig.Db(app)));
        }

        /// <summary>
        /// Review 067 W-8 (byte budget, CODING_CONVENTION §3): with the Unity profiler's GC.Alloc recorder on this thread, ten idle
        /// HudLayer.Build calls of the busy HUD and ten TooltipLayer.Build calls while a status tooltip shows record no allocation.
        /// The recorder is first checked with a known allocation; if it sees none here (no recorder data in this player) the budget
        /// cannot be measured and the test is ignored — <see cref="W8_AnIdleHudFrameMakesNoNewItems"/> still checks the structure.
        /// </summary>
        [Test]
        public void W8_AnIdleHudFrameAllocatesNothing()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, BusyRoom(AppRig.Db(app)));
            Frames(app, 1.0f);
            HudLayer hud = Layer<HudLayer>(app);
            TooltipLayer tip = Layer<TooltipLayer>(app);
            Assert.AreEqual(1f, app.Services.HudAlpha, "premise: the HUD is not fading");

            // the HUD without the mouse (a hover adds the card outline, which is not part of this budget)
            var hudItems = new List<UiItem>(1024);
            System.Action buildHud = () =>
            {
                for (int i = 0; i < 10; i++)
                {
                    hudItems.Clear();
                    hud.Build(W, H, hudItems);
                }
            };
            buildHud();   // warm up (first calls may fill one-time caches)
            if (AllocSamples(() => _sink = new object[4]) == 0)
                Assert.Ignore("the GC.Alloc recorder records nothing in this player — the byte budget cannot be measured here");
            Assert.AreEqual(0, AllocSamples(buildHud), "an idle HudLayer.Build allocates nothing");

            // the tooltip over the hero's status icon (a coloured line), built over the items below it of the last refresh
            Vector2 p = Find(app, UiNames.HudStatus(0, 0)).Rect.center;
            for (int i = 0; i < 40; i++) app.ProcessFrame(Mouse(p), Dt);
            Assert.IsNotNull(tip.Shown, "premise: the status tooltip shows");
            string shown = tip.Shown;
            var under = new List<UiItem>(app.Services.Ui.Items.Count + 256);
            under.AddRange(app.Services.Ui.Items);
            int below = under.Count;
            System.Action buildTip = () =>
            {
                for (int i = 0; i < 10; i++)
                {
                    under.RemoveRange(below, under.Count - below);
                    tip.Build(W, H, under);
                }
            };
            buildTip();
            Assert.AreEqual(0, AllocSamples(buildTip), "a shown tooltip's Build allocates nothing");
            Assert.AreSame(shown, tip.Shown, "the same plain text");
            AssertRulesUnchanged(s, BusyRoom(AppRig.Db(app)));
        }

        /// <summary>GC.Alloc samples recorded on this thread while <paramref name="body"/> runs (the Unity Test Framework's
        /// AllocatingGCMemory way: disabling the recorder flushes its data).</summary>
        private static int AllocSamples(System.Action body)
        {
            UnityEngine.Profiling.Recorder rec = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            rec.enabled = false;
            rec.FilterToCurrentThread();
            rec.enabled = true;
            body();
            rec.enabled = false;
            rec.CollectFromAllThreads();
            return rec.sampleBlockCount;
        }

        /// <summary>
        /// The pool's reset covers every field of <see cref="UiItem"/>: each public field set to a non-default value comes back to the
        /// value of a new item (a field added to UiItem without a reset would leak from one pooled frame to the next).
        /// </summary>
        [Test]
        public void W8_APooledItemIsResetLikeANewItem()
        {
            GameApp app = Boot();
            Sprite sprite = app.Services.Swatches.Solid(new Color32(1, 2, 3, 255));
            var fresh = new UiItem();
            var used = new UiItem();
            FieldInfo[] fields = typeof(UiItem).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Assert.Greater(fields.Length, 10, "premise");
            foreach (FieldInfo f in fields)
            {
                object value = NotDefault(f.FieldType, f.GetValue(fresh), sprite);
                Assert.IsNotNull(value, "no test value for " + f.Name + " (" + f.FieldType + ") — extend this test and HudLayer.ResetItem");
                f.SetValue(used, value);
                Assert.AreNotEqual(f.GetValue(fresh), f.GetValue(used), "premise: " + f.Name + " changed");
            }
            HudLayer.ResetItem(used);
            foreach (FieldInfo f in fields) Assert.AreEqual(f.GetValue(fresh), f.GetValue(used), f.Name + " is reset");
        }

        private static object NotDefault(System.Type t, object current, Sprite sprite)
        {
            if (t == typeof(string)) return "x";
            if (t == typeof(bool)) return !(bool)current;
            if (t == typeof(int)) return 7;
            if (t == typeof(float)) return 0.25f;
            if (t == typeof(Rect)) return new Rect(1, 2, 3, 4);
            if (t == typeof(Rect?)) return (Rect?)new Rect(1, 2, 3, 4);
            if (t == typeof(Color32?)) return (Color32?)new Color32(1, 2, 3, 4);
            if (t == typeof(Sprite)) return sprite;
            if (t == typeof(System.Action)) return (System.Action)(() => { });
            if (t.IsEnum)
            {
                foreach (object v in System.Enum.GetValues(t))
                {
                    if (!v.Equals(current)) return v;
                }
            }
            return null;
        }
    }
}
