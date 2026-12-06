using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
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
    /// F-024 AC-01 with every window installed: each key of the table reaches its command or window through the real input order
    /// (windows first — the idle cursor takes only the targeted move keys), and AC-07: each listed event plays its effect once.
    /// </summary>
    public class KeyTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => WinRig.Find(app, name);

        [Test]
        public void F024_AC01_EveryKeyOfTheTableReachesItsCommandOrWindow()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(11, 7);
            b.Hero("sparknut", 5, 5, 3).Moves("spark_flick", "cinder_nip", "hearth_glow");
            b.Item(5, 3, "glow_fruit");
            b.Stairs(5, 4);
            PutSpec wild = b.Put("frostcap", 1, Side.Wild, 8, 3).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(500);
            b.Roll(1, 100, 1, 100, 1, 100);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            Creature hero = w.Hero;
            WindowContext ctx = WinRig.Ctx(app);

            // Moves: every direction key steps and comes back.
            (GameKey key, GameKey back)[] pairs =
            {
                (GameKey.Up, GameKey.Down), (GameKey.W, GameKey.S), (GameKey.Num8, GameKey.Num2), (GameKey.Left, GameKey.Right),
                (GameKey.A, GameKey.D), (GameKey.Num4, GameKey.Num6), (GameKey.Q, GameKey.C), (GameKey.Num7, GameKey.Num3),
                (GameKey.E, GameKey.Z), (GameKey.Num9, GameKey.Num1),
            };
            foreach (var p in pairs)
            {
                Pos start = hero.Pos;
                WinRig.Key(app, p.key);
                Assert.AreNotEqual(start, hero.Pos, p.key + " moves");
                WinRig.Key(app, p.back);
                Assert.AreEqual(start, hero.Pos, p.back + " moves back");
            }
            GameTime t = w.Now;
            WinRig.Key(app, GameKey.Space);
            Assert.AreEqual(t + GameTime.FromDouble(1), w.Now, "Space waits");
            WinRig.Key(app, GameKey.Num5);
            Assert.AreEqual(t + GameTime.FromDouble(2), w.Now, "Num5 waits");
            WinRig.Key(app, GameKey.G);
            Assert.AreEqual(1, w.Bag.Count("glow_fruit"), "G picks up");
            t = w.Now;
            WinRig.Key(app, GameKey.F);
            Assert.IsTrue(w.Now > t, "F searches (takes time)");
            Assert.AreEqual(0, WinRig.Count(s, EventKind.CreatureMoved), "in place");
            Assert.IsNull(WinRig.RejectedKind(s));
            // R reaches Rest: the frostcap is in party sight, so R-010 rejects it (the running rest is R6_RKeyRestsUntilAKeyStopsIt).
            Assert.IsTrue(w.IsPartyVisible(w.Get(wild.Id).Pos), "scenario: the wild is in sight");
            t = w.Now;
            WinRig.Key(app, GameKey.R);
            Assert.AreEqual(CommandKind.Rest, WinRig.RejectedKind(s), "R submits Rest");
            Assert.AreEqual(t, w.Now, "a refused rest takes no time");
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);

            WinRig.Key(app, GameKey.F2);
            Assert.AreEqual(PartyMode.Fight, w.Party.Mode);
            WinRig.Key(app, GameKey.F3);
            Assert.AreEqual(PartyMode.Hold, w.Party.Mode);
            WinRig.Key(app, GameKey.F1);
            Assert.AreEqual(PartyMode.Follow, w.Party.Mode);

            // Moves 1..3 through the cursor (F-022), F4 = focus the aimed wild.
            t = w.Now;
            WinRig.Keys(app, GameKey.Alpha1, GameKey.Alpha1);
            Assert.AreEqual(t + GameTime.FromDouble(1), w.Now, "1 1 → spark_flick");
            Assert.AreEqual(wild.Id, w.LastHeroTargetId);
            WinRig.Key(app, GameKey.F4);
            Assert.AreEqual(wild.Id, w.Party.FocusId, "F4 → focus");
            WinRig.Key(app, GameKey.Alpha3);
            Assert.AreEqual(t + GameTime.FromDouble(2), w.Now, "3 → hearth_glow at once");
            WinRig.Key(app, GameKey.Alpha2);
            Assert.AreEqual(CursorMode.Aim, ctx.Cursor.Mode, "2 → aim cinder_nip");
            WinRig.Key(app, GameKey.Escape);

            // Windows: I, P, L, Esc, X.
            WinRig.Key(app, GameKey.I);
            Assert.IsNotNull(Find(app, BagWindow.PanelName), "I");
            WinRig.Key(app, GameKey.I);
            WinRig.Key(app, GameKey.P);
            Assert.IsNotNull(Find(app, PartyWindow.PanelName), "P");
            WinRig.Key(app, GameKey.P);
            WinRig.Key(app, GameKey.L);
            Assert.IsTrue(app.Services.Windows.Get(WindowId.Log).IsOpen, "L");
            WinRig.Key(app, GameKey.L);
            WinRig.Key(app, GameKey.Escape);
            Assert.IsNotNull(Find(app, EscMenuWindow.PanelName), "Esc");
            WinRig.Key(app, GameKey.Escape);
            WinRig.Key(app, GameKey.X);
            Assert.AreEqual(CursorMode.Info, ctx.Cursor.Mode, "X");
            WinRig.Key(app, GameKey.Enter);
            Assert.IsNotNull(Find(app, InfoPanel.PanelName), "X + Enter → info");
            WinRig.Key(app, GameKey.Escape);

            // Enter / '>' on the stairs descend.
            t = w.Now;
            WinRig.Key(app, GameKey.Down);
            Assert.AreEqual(new Pos(5, 4), hero.Pos);
            WinRig.Key(app, GameKey.Enter);
            Assert.AreEqual(2, s.World.Floor.Number, "Enter on the stairs → Descend");
        }

        /// <summary>Review 017 R-6: with no wild in sight and a hurt hero, R starts a rest that takes time; a key stops it.</summary>
        [Test]
        public void R6_RKeyRestsUntilAKeyStopsIt()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            PutSpec heroSpec = b.Hero("sparknut", 5, 2, 2).Hp(5);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            GameTime t = w.Now;
            WinRig.Key(app, GameKey.R);
            Assert.IsNull(WinRig.RejectedKind(s), "nothing refuses the rest");
            Assert.IsTrue(s.State == SessionState.AutoActive || w.Now > t, "R started the rest");
            for (int i = 0; i < 50 && s.State == SessionState.AutoActive; i++) WinRig.Key(app, GameKey.Space);   // a key stops the rest
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.IsTrue(w.Now > t, "the rest took time");
            Assert.AreEqual(heroSpec.Id, w.Hero.Id);
        }

        [Test]
        public void F024_AC01_GreaterDescends()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 4);
            b.Stairs(2, 2);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = AppRig.Attach(app, b);
            WinRig.Key(app, GameKey.Greater);
            Assert.AreEqual(2, s.World.Floor.Number);
        }

        // ------------------------------------------------------------------ AC-07 sounds

        private static int Played(GameApp app, string id) => app.Services.Sound.PlayCount(id);

        private static void ExpectOnce(GameApp app, string id, System.Action act)
        {
            int before = Played(app, id);
            act();
            Assert.AreEqual(before + 1, Played(app, id), id);
        }

        [Test]
        public void F024_AC07_EachListedEventPlaysItsEffectOnce()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Item(1, 1, "glow_fruit");
            b.Stairs(3, 1);
            AppRig.Attach(app, b);
            ExpectOnce(app, "sfx_item", () => WinRig.Key(app, GameKey.G));
            ExpectOnce(app, "sfx_move", () => WinRig.Key(app, GameKey.D));
            ExpectOnce(app, "sfx_reject", () => WinRig.Key(app, GameKey.Up));
            ExpectOnce(app, "sfx_item", () =>
            {
                WinRig.OpenItemMenu(app, WinRig.SlotOf(app.Services.Host.Session.World, "glow_fruit"));
                WinRig.Key(app, GameKey.Alpha1);   // 먹기
            });
            WinRig.Key(app, GameKey.D);
            ExpectOnce(app, "sfx_stairs", () => WinRig.Key(app, GameKey.Enter));

            // Hit (bump: plain → earth 100), strong hit (spark_flick: fire → ice 150), miss.
            b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 2, 2);
            b.Put("clodpup", 1, Side.Wild, 3, 2).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            AppRig.Attach(app, b);
            ExpectOnce(app, "sfx_hit", () => WinRig.Key(app, GameKey.D));
            b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 2, 2);
            b.Put("frostcap", 1, Side.Wild, 4, 2).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            AppRig.Attach(app, b);
            ExpectOnce(app, "sfx_hit_strong", () => WinRig.Keys(app, GameKey.Alpha1, GameKey.Alpha1));
            b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 2, 2);
            b.Put("clodpup", 1, Side.Wild, 3, 2).Stats(200, null, null, 60).Ai(WildAiState.Hunting).Next(100);
            b.Roll(100);
            AppRig.Attach(app, b);
            ExpectOnce(app, "sfx_miss", () => WinRig.Key(app, GameKey.D));

            // Level up + evolution in one kill.
            b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 6, 2, 2).Exp(34);
            b.Put("clodpup", 6, Side.Wild, 3, 2).Hp(1).Ai(WildAiState.Hunting).Next(100);   // Lv 6: full experience (R-012)
            b.Roll(1, 100);
            GameSession evo = AppRig.Attach(app, b);
            int up = Played(app, "sfx_level_up"), ev = Played(app, "sfx_evolve");
            WinRig.Key(app, GameKey.D);
            Assert.AreEqual("hearthtail", evo.World.Hero.SpeciesId, "premise: Lv 7 evolves");
            Assert.AreEqual(up + 1, Played(app, "sfx_level_up"));
            Assert.AreEqual(ev + 1, Played(app, "sfx_evolve"));

            // Recruit fail, then success (ribbon from the bag menu).
            b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 3, 2, 2);
            b.Bag("bond_ribbon", 2);
            b.Put("clodpup", 1, Side.Wild, 3, 2).Hp(1).Ai(WildAiState.Hunting).Next(100);
            b.Roll(100, 1);
            GameSession rec = AppRig.Attach(app, b);
            ExpectOnce(app, "sfx_recruit_fail", () =>
            {
                WinRig.OpenItemMenu(app, WinRig.SlotOf(rec.World, "bond_ribbon"));
                WinRig.Key(app, GameKey.Alpha1);
            });
            ExpectOnce(app, "sfx_recruit_ok", () =>
            {
                WinRig.OpenItemMenu(app, WinRig.SlotOf(rec.World, "bond_ribbon"));
                WinRig.Key(app, GameKey.Alpha1);
            });
        }
    }
}
