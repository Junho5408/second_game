using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>
    /// F-026 bag, action menu, throw cursor, ribbon and knot entries (AC-01, 02, 03, 08, 09). Runs from ScenarioBuilder →
    /// AppRig.Attach; every input goes through <c>GameApp.ProcessFrame</c>.
    /// </summary>
    public class BagWindowTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => WinRig.Find(app, name);

        [Test]
        public void F026_AC01_BagShowsSixteenSlotsWithDisplayNamesAndKeepsTheTime()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 2, 2);
            b.Bag("dew_heal", 2);
            b.Bag("charm_map", 1);
            b.Bag("glow_fruit", 1);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            string time = Find(app, "hud-time").Text;

            WinRig.Key(app, GameKey.I);
            Assert.IsNotNull(Find(app, BagWindow.PanelName), "I opens the bag in the same frame (< 0.2 s)");
            for (int i = 0; i < Bag.Slots; i++) Assert.IsNotNull(Find(app, BagWindow.SlotName(i)), "slot " + i);
            Assert.IsNull(Find(app, BagWindow.SlotName(16)));

            UiItem dew = Find(app, BagWindow.SlotName(WinRig.SlotOf(w, "dew_heal")));
            string dewName = Texts.ItemName(w, "dew_heal");
            Assert.IsTrue(dewName.EndsWith("이슬", System.StringComparison.Ordinal), dewName);
            StringAssert.Contains(dewName, dew.Text);
            StringAssert.Contains("×2", dew.Text);
            Assert.IsFalse(dew.Text.Contains("회복"), "an unidentified kind shows its colour name only");
            UiItem charm = Find(app, BagWindow.SlotName(WinRig.SlotOf(w, "charm_map")));
            string charmName = Texts.ItemName(w, "charm_map");
            Assert.IsTrue(charmName.EndsWith("부적", System.StringComparison.Ordinal), charmName);
            StringAssert.Contains(charmName, charm.Text);
            Assert.IsFalse(charm.Text.Contains("지도"));
            StringAssert.Contains("빛열매", Find(app, BagWindow.SlotName(WinRig.SlotOf(w, "glow_fruit"))).Text);
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it == null || !it.Visible) continue;
                if (it.Text != null)
                {
                    Assert.IsFalse(it.Text.Contains("dew_heal"), "never the item id (QA 013 O-2)");
                    Assert.IsFalse(it.Text.Contains("회복 이슬"));
                }
            }
            StringAssert.Contains("아직 무엇인지 모른다", Find(app, BagWindow.DetailName).Text, "slot 0 is selected");
            // Icon keys (CONTENT §14; the assigned dew colour / charm paper need the run-item icon hook — contract request).
            Assert.AreEqual(SpriteKeys.DewTemplate, ItemIcons.Key(w, "dew_heal"), "a dew: the category template, never item_dew_heal");
            string assigned;
            Assert.IsTrue(w.Identify.AssignedName.TryGetValue("charm_map", out assigned), "premise: the run assigned a glyph");
            Assert.AreEqual(SpriteKeys.Glyph(assigned), ItemIcons.Key(w, "charm_map"), "a charm: its assigned glyph");
            Assert.AreEqual(SpriteKeys.Item("glow_fruit"), ItemIcons.Key(w, "glow_fruit"), "never-unidentified items: their own picture");
            bool iconShown = false;
            foreach (UiItem it in app.Services.Ui.Items)
                iconShown |= it != null && it.Visible && it.Kind == UiItemKind.Icon && it.SpriteKey == SpriteKeys.DewTemplate;
            Assert.IsTrue(iconShown, "the bag draws the dew icon");
            Assert.IsTrue(app.Services.Ui.IconSource.Target is IconResolver, "P14's resolver draws the bag icons too");

            WinRig.Keys(app, GameKey.Right, GameKey.Down, GameKey.Left, GameKey.Up);
            Assert.AreEqual(time, Find(app, "hud-time").Text, "time stands still while the bag is open");
            Assert.AreEqual(GameTime.Zero, w.Now);
            Assert.IsFalse(Find(app, "hud-btn-wait").Enabled, "the HUD is disabled under the bag");

            WinRig.Key(app, GameKey.Escape);
            Assert.IsNull(Find(app, BagWindow.PanelName), "Esc closes");
            Assert.IsNull(Find(app, EscMenuWindow.PanelName), "the Esc that closed the bag opens no menu");
            WinRig.Key(app, GameKey.I);
            WinRig.Key(app, GameKey.I);
            Assert.IsNull(Find(app, BagWindow.PanelName), "I toggles");
            Assert.AreEqual(GameTime.Zero, w.Now);
        }

        /// <summary>8×5 known room: 불씨톨 (2,2), 회복 이슬 ×2; with an ally 흙강아지 HP 5 at (3,2) when asked.</summary>
        private static GameSession DewRoom(GameApp app, bool ally, out PutSpec allySpec)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 2, 2);
            b.Bag("dew_heal", 2);
            allySpec = ally ? b.Put("clodpup", 1, Side.Ally, 3, 2).Hp(5) : null;
            return AppRig.Attach(app, b);
        }

        [Test]
        public void F026_AC02_DewMenuListsOneFeedEntryPerAdjacentAllyAndTwoFeedsTheAlly()
        {
            GameApp app = AppRig.Boot();
            GameSession s = DewRoom(app, true, out PutSpec allySpec);
            World w = s.World;
            Creature ally = w.Get(allySpec.Id);
            WinRig.OpenItemMenu(app, WinRig.SlotOf(w, "dew_heal"));
            ItemMenuWindow menu = WinRig.Ctx(app).ItemMenu;
            CollectionAssert.AreEqual(new[] { "마시기", "먹이기: " + WindowTexts.CreatureName(ally), "던지기", "버리기" }, menu.Labels);
            StringAssert.Contains("먹이기: " + WindowTexts.CreatureName(ally), Find(app, ItemMenuWindow.RowName(2)).Text);
            Assert.IsNull(Find(app, ItemMenuWindow.RowName(5)));
            Assert.AreEqual(GameTime.Zero, w.Now);

            WinRig.Key(app, GameKey.Alpha2);
            Assert.AreEqual(WinRig.T(1), w.Now, "UseItem: time +1");
            Assert.Greater(ally.Hp, 5, "the ally drank it");
            Assert.AreEqual(1, w.Bag.Count("dew_heal"));
            Assert.IsNull(Find(app, ItemMenuWindow.PanelName), "the menu and the bag close after a command");
            Assert.IsNull(Find(app, BagWindow.PanelName));
        }

        /// <summary>The topmost visible Icon item centred in the bag slot <paramref name="slot"/>, or null.</summary>
        private static UiItem IconOf(GameApp app, int slot)
        {
            UiItem cell = Find(app, BagWindow.SlotName(slot));
            UiItem found = null;
            foreach (UiItem it in app.Services.Ui.Items)
            {
                // 067 (P-56): the count is a pixel-number Icon in the slot's corner — not the item picture.
                if (it != null && it.Visible && it.Kind == UiItemKind.Icon && it.Name != BagWindow.CountName(slot) && cell.Rect.Contains(it.Rect.center))
                    found = it;
            }
            return found;
        }

        /// <summary>
        /// AD-62 (review 017 R-7): the bag draws the board's own item picture (<c>BoardView.ItemSprite</c>) — the dew template in
        /// the run's assigned colour, the charm paper with its assigned glyph, item_&lt;id&gt; otherwise — as the icon item's
        /// <see cref="UiItem.Sprite"/>; the key stays <see cref="ItemIcons.Key"/> (fallback), no text on the icon (no id leak), and
        /// identifying a kind keeps the same picture object (SpriteBank cache).
        /// </summary>
        [Test]
        public void AD62_BagIconsAreTheBoardItemPictures()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 2, 2);
            b.Bag("dew_heal", 2);
            b.Bag("dew_haste", 1);
            b.Bag("charm_map", 1);
            b.Bag("glow_fruit", 1);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            Assert.IsTrue(w.Identify.AssignedName.ContainsKey("charm_map"), "premise: the charm has an assigned glyph");
            Assert.IsFalse(w.Identify.IsIdentified("dew_heal"), "premise: unidentified");

            WinRig.Key(app, GameKey.I);
            string[] ids = { "dew_heal", "dew_haste", "charm_map", "glow_fruit" };
            var shown = new List<object>();
            foreach (string id in ids)
            {
                UiItem icon = IconOf(app, WinRig.SlotOf(w, id));
                Assert.IsNotNull(icon, id + ": an icon in its slot");
                Assert.IsNotNull(icon.Sprite, id + ": the item picture");
                Assert.AreSame(app.Services.Board.ItemSprite(w, id), icon.Sprite, id + ": the board's picture (cached object)");
                Assert.AreSame(icon.Sprite, app.Services.Ui.IconOf(icon), id + ": drawn with it");
                Assert.AreEqual(ItemIcons.Key(w, id), icon.SpriteKey, id + ": the key stays the fallback");
                Assert.IsNull(icon.Text, id + ": no text on the icon");
                shown.Add(icon.Sprite);
            }
            Assert.AreNotSame(shown[0], shown[1], "two dews: two assigned colours");
            Assert.AreNotSame(shown[2], shown[3]);
            WinRig.Key(app, GameKey.Escape);

            WinRig.OpenItemMenu(app, WinRig.SlotOf(w, "dew_heal"));
            WinRig.Key(app, GameKey.Alpha1);   // 마시기 → identified (R-023)
            Assert.IsTrue(w.Identify.IsIdentified("dew_heal"), "premise: drinking identified it");
            WinRig.Key(app, GameKey.I);
            Assert.AreSame(shown[0], IconOf(app, WinRig.SlotOf(w, "dew_heal")).Sprite, "§14: the same picture after identification");
        }

        [Test]
        public void R7_AnIdentifiedKindKeepsItsIcon()
        {
            GameApp app = AppRig.Boot();
            GameSession s = DewRoom(app, false, out _);
            World w = s.World;
            string before = ItemIcons.Key(w, "dew_heal");
            WinRig.OpenItemMenu(app, WinRig.SlotOf(w, "dew_heal"));
            WinRig.Key(app, GameKey.Alpha1);   // 마시기 → identified (R-023)
            Assert.IsTrue(w.Identify.IsIdentified("dew_heal"), "premise: drinking identified it");
            Assert.AreEqual(before, ItemIcons.Key(w, "dew_heal"), "§14: the same icon after identification (not a grey placeholder)");
            Assert.AreEqual(SpriteKeys.DewTemplate, ItemIcons.Key(w, "dew_heal"));
        }

        [Test]
        public void F026_AC02_NoAdjacentAllyNoFeedEntry()
        {
            GameApp app = AppRig.Boot();
            GameSession s = DewRoom(app, false, out _);
            WinRig.OpenItemMenu(app, WinRig.SlotOf(s.World, "dew_heal"));
            CollectionAssert.AreEqual(new[] { "마시기", "던지기", "버리기" }, WinRig.Ctx(app).ItemMenu.Labels);
            WinRig.Key(app, GameKey.Escape);
            Assert.IsNull(Find(app, ItemMenuWindow.PanelName), "Esc goes back to the bag");
            Assert.IsNotNull(Find(app, BagWindow.PanelName));
            Assert.AreEqual(GameTime.Zero, s.World.Now);
        }

        [Test]
        public void F026_AC03_ThrowCursorRejectsDistanceSixAndThrowsAtDistanceThree()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(12, 5);
            b.Hero("sparknut", 1, 1, 2);
            b.Bag("dew_heal", 2);
            PutSpec wild = b.Put("frostcap", 1, Side.Wild, 4, 2).Ai(WildAiState.Hunting).Next(100);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            Assert.AreEqual(5, AppRig.Db(app).Balance.Get("throwRange"), "premise");

            WinRig.OpenItemMenu(app, WinRig.SlotOf(w, "dew_heal"));
            CollectionAssert.AreEqual(new[] { "마시기", "던지기", "버리기" }, WinRig.Ctx(app).ItemMenu.Labels);
            WinRig.Key(app, GameKey.Alpha2);
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            Assert.AreEqual(CursorMode.Throw, cursor.Mode);
            Assert.IsNull(Find(app, BagWindow.PanelName), "the bag closes for the cursor");
            Assert.AreEqual(new Pos(4, 2), cursor.Cell, "start = the F-022 default target within 5");
            Assert.IsTrue(cursor.Valid);
            Assert.AreEqual(new Pos(4, 2), cursor.Landing);
            Assert.AreEqual(9, cursor.Area.Count, "a dew shows the 3×3 outline");
            Assert.Greater(cursor.MarksShown, 9, "cursor, flight and outline marks on the board");
            Assert.IsNotNull(Find(app, CursorWindow.HintName));

            WinRig.Keys(app, GameKey.Right, GameKey.Right, GameKey.Right);
            Assert.AreEqual(new Pos(7, 2), cursor.Cell);
            Assert.IsFalse(cursor.Valid, "distance 6 is red");
            StringAssert.Contains(WindowTexts.CursorOutOfRange, Find(app, CursorWindow.HintName).Text);
            WinRig.Key(app, GameKey.Enter);
            Assert.AreEqual(GameTime.Zero, w.Now, "rejected: time unchanged");
            Assert.AreEqual(CursorMode.Throw, cursor.Mode, "the cursor stays");
            Assert.AreEqual(Texts.Reject(RejectReason.InvalidItemTarget), cursor.Message);
            StringAssert.Contains(cursor.Message, Find(app, CursorWindow.HintName).Text);

            WinRig.Keys(app, GameKey.Left, GameKey.Left, GameKey.Left);
            Assert.IsTrue(cursor.Valid);
            WinRig.Key(app, GameKey.Enter);
            Assert.AreEqual(WinRig.T(1), w.Now, "Throw: time +1");
            Assert.AreEqual(1, w.Bag.Count("dew_heal"));
            Assert.AreEqual(CursorMode.None, cursor.Mode);
            Assert.AreEqual(0, cursor.MarksShown);
            Assert.IsNull(Find(app, CursorWindow.HintName));
            Assert.IsNotNull(w.Get(wild.Id));
        }

        [Test]
        public void F026_ThrowCursorEscCancelsWithoutACommand()
        {
            GameApp app = AppRig.Boot();
            GameSession s = DewRoom(app, false, out _);
            WinRig.OpenItemMenu(app, WinRig.SlotOf(s.World, "dew_heal"));
            WinRig.Key(app, GameKey.Alpha2);
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            Assert.AreEqual(CursorMode.Throw, cursor.Mode);
            Assert.AreEqual(new Pos(2, 2), cursor.Cell, "no wild → the hero's cell");
            Assert.IsFalse(cursor.Valid, "the hero's own cell is not a throw target");
            WinRig.Key(app, GameKey.Escape);
            Assert.AreEqual(CursorMode.None, cursor.Mode);
            Assert.IsNull(Find(app, EscMenuWindow.PanelName));
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Assert.AreEqual(2, s.World.Bag.Count("dew_heal"));
        }

        [Test]
        public void F026_AC08_OneRecruitableNeighbourGetsTheRibbonFromTheMenu()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 3, 2, 2);
            b.Bag("bond_ribbon", 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 2).Hp(1).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1);
            GameSession s = AppRig.Attach(app, b);
            WinRig.OpenItemMenu(app, WinRig.SlotOf(s.World, "bond_ribbon"));
            Assert.AreEqual("건네기", WinRig.Ctx(app).ItemMenu.Labels[0]);
            Assert.IsTrue(Find(app, ItemMenuWindow.RowName(1)).Enabled);
            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(CursorMode.None, WinRig.Ctx(app).Cursor.Mode, "one neighbour → no cursor");
            Assert.AreEqual(1, WinRig.Count(s, EventKind.RecruitAttempted), "UseItem(ribbon, that wild)");
            Assert.AreEqual(Side.Ally, s.World.Get(wild.Id).Side, "Roll 1 → recruited");
        }

        [Test]
        public void F026_AC08_TwoNeighboursChooseWithTheCursor()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 3, 2, 2);
            b.Bag("bond_ribbon", 1);
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 3, 2).Hp(1).Ai(WildAiState.Hunting).Next(100);
            PutSpec c = b.Put("clodpup", 1, Side.Wild, 2, 3).Hp(1).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1);
            GameSession s = AppRig.Attach(app, b);
            WinRig.OpenItemMenu(app, WinRig.SlotOf(s.World, "bond_ribbon"));
            WinRig.Key(app, GameKey.Alpha1);
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            Assert.AreEqual(CursorMode.Ribbon, cursor.Mode, "two neighbours → the cursor");
            Assert.AreEqual(2, cursor.Candidates.Count);
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Pos first = cursor.Cell;
            WinRig.Key(app, GameKey.Tab);
            Assert.AreNotEqual(first, cursor.Cell, "Tab → the other one");
            Pos chosen = cursor.Cell;
            WinRig.Key(app, GameKey.Enter);
            Assert.AreEqual(CursorMode.None, cursor.Mode);
            int chosenId = chosen == new Pos(3, 2) ? a.Id : c.Id, otherId = chosenId == a.Id ? c.Id : a.Id;
            Assert.AreEqual(Side.Ally, s.World.Get(chosenId).Side, "the ribbon went to the wild under the cursor");
            Assert.AreEqual(Side.Wild, s.World.Get(otherId).Side);
        }

        [Test]
        public void F026_AC08_NoNeighbourGreysTheEntryWithItsReason()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 2, 2);
            b.Bag("bond_ribbon", 1);
            GameSession s = AppRig.Attach(app, b);
            WinRig.OpenItemMenu(app, WinRig.SlotOf(s.World, "bond_ribbon"));
            UiItem give = Find(app, ItemMenuWindow.RowName(1));
            Assert.IsFalse(give.Enabled);
            StringAssert.Contains(WindowTexts.NoRibbonTarget, give.Text);
            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Assert.IsNotNull(Find(app, ItemMenuWindow.PanelName));
            StringAssert.Contains(WindowTexts.NoRibbonTarget, Find(app, ItemMenuWindow.HintName).Text);
        }

        [Test]
        public void F026_AC09_SameKnotIsGreyAndSendsNothingButTheAllyCanWearIt()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 3, 2, 2).Knot("sturdy_knot");
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 2);
            b.Bag("sturdy_knot", 1);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            WinRig.OpenItemMenu(app, WinRig.SlotOf(w, "sturdy_knot"));
            CollectionAssert.AreEqual(new[] { "달기", "던지기", "버리기" }, WinRig.Ctx(app).ItemMenu.Labels);
            WinRig.Key(app, GameKey.Alpha1);
            ItemMenuWindow menu = WinRig.Ctx(app).ItemMenu;
            Assert.IsTrue(menu.WearPage, "달기 → the member list");
            UiItem hero = Find(app, ItemMenuWindow.RowName(1));
            Assert.IsFalse(hero.Enabled, "the hero already wears a sturdy knot");
            StringAssert.Contains(WindowTexts.SameKnot, hero.Text);
            Assert.IsTrue(Find(app, ItemMenuWindow.RowName(2)).Enabled, "the ally has no knot");

            string before = s.Fingerprint();
            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(before, s.Fingerprint(), "no command");
            Assert.AreEqual(GameTime.Zero, w.Now);
            StringAssert.Contains(WindowTexts.SameKnot, Find(app, ItemMenuWindow.HintName).Text);
            Assert.IsFalse(WinRig.Click(app, ItemMenuWindow.RowName(1)), "a grey line cannot be clicked");

            WinRig.Key(app, GameKey.Alpha2);
            Assert.AreEqual("sturdy_knot", w.Get(ally.Id).KnotId, "Equip(knot, ally)");
            Assert.AreEqual(0, w.Bag.Count("sturdy_knot"));
            Assert.IsNull(Find(app, ItemMenuWindow.PanelName));
        }

        [Test]
        public void F026_ClickingASlotOpensItsMenu()
        {
            GameApp app = AppRig.Boot();
            GameSession s = DewRoom(app, false, out _);
            Assert.IsTrue(WinRig.Click(app, "hud-btn-bag"), "HUD 가방 button");
            Assert.IsNotNull(Find(app, BagWindow.PanelName));
            int slot = WinRig.SlotOf(s.World, "dew_heal");
            Assert.IsTrue(WinRig.Click(app, BagWindow.SlotName(slot)));
            Assert.IsNotNull(Find(app, ItemMenuWindow.PanelName));
            Assert.IsFalse(Find(app, BagWindow.SlotName(slot)).Enabled, "the bag under the menu is disabled");
            Assert.IsTrue(WinRig.Click(app, ItemMenuWindow.RowName(1)), "마시기");
            Assert.AreEqual(WinRig.T(1), s.World.Now);
            Assert.AreEqual(1, s.World.Bag.Count("dew_heal"));
        }

        [Test]
        public void AD25_BagScenePoseOpensTheBag()
        {
            GameApp app = AppRig.Boot();
            var names = new List<string>();
            foreach (ShotPose p in app.Services.ShotPoses) names.Add(p.Name);
            Assert.Greater(names.IndexOf("bag"), names.IndexOf("result"), string.Join(",", names));
            Assert.Greater(names.IndexOf("info"), names.IndexOf("bag"));
            foreach (ShotPose p in new List<ShotPose>(app.Services.ShotPoses))
            {
                if (p.Name != "bag" && p.Name != "info") continue;
                p.Prepare(app);
                WinRig.Idle(app);
                Assert.IsNotNull(Find(app, p.Name == "bag" ? BagWindow.PanelName : InfoPanel.PanelName), p.Name + ": " + app.DescribeState());
                Assert.IsNotNull(Find(app, "hud-party"), "on the game screen");
            }
        }
    }
}
