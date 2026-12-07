using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>F-022 AC-06: move keys through the aiming cursor (1 twice → use, 1 → Esc → nothing, a self move at once).</summary>
    public class CursorTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => WinRig.Find(app, name);

        /// <summary>9×5 known room: 불씨톨 Lv 5 (spark_flick, cinder_nip, hearth_glow) at (2,2), wild 서리갓 HP 200 (5,2) idle.</summary>
        private static GameSession Room(GameApp app, out PutSpec wild)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 5, 2, 2).Moves("spark_flick", "cinder_nip", "hearth_glow");
            wild = b.Put("frostcap", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            return AppRig.Attach(app, b);
        }

        [Test]
        public void F022_AC06_OneTwiceUsesTheMoveOnTheDefaultTarget()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Room(app, out PutSpec wild);
            World w = s.World;
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(CursorMode.Aim, cursor.Mode, "1 → aim");
            Assert.AreEqual(new Pos(5, 2), cursor.Cell, "the default target");
            Assert.IsTrue(cursor.Valid);
            Assert.AreEqual(GameTime.Zero, w.Now);
            StringAssert.Contains(AppRig.Db(app).Move("spark_flick").Name, Find(app, CursorWindow.HintName).Text);
            StringAssert.Contains("서리갓", Find(app, CursorWindow.HintName).Text);
            Assert.IsFalse(Find(app, "hud-btn-wait").Enabled, "aiming is modal");

            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(WinRig.T(1), w.Now, "1 again → used, time +1");
            Assert.AreEqual(CursorMode.None, cursor.Mode);
            Assert.AreEqual(1, WinRig.Count(s, EventKind.MoveUsed));
            Assert.Less(w.Get(wild.Id).Hp, 200, "hit (Roll 1)");
            Assert.AreEqual(wild.Id, w.LastHeroTargetId);
        }

        [Test]
        public void R9_AimShowsTheBoltLineTheBeamLineAndTheBurstArea()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(12, 5);
            b.Hero("hearthtail", 10, 2, 2).Moves("spark_flick", "bonfire_lance", "ash_wave");
            b.Put("frostcap", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            GameSession s = AppRig.Attach(app, b);
            CursorWindow cursor = WinRig.Ctx(app).Cursor;

            WinRig.Key(app, GameKey.Alpha1);   // bolt, range 4: stops at the first seen creature
            CollectionAssert.AreEqual(new[] { new Pos(3, 2), new Pos(4, 2), new Pos(5, 2) }, cursor.Path);
            Assert.AreEqual(0, cursor.Area.Count);
            Assert.Greater(cursor.MarksShown, 2, "line marks on the board");
            WinRig.Key(app, GameKey.Escape);

            WinRig.Key(app, GameKey.Alpha2);   // beam, range 5: passes the creature, up to its length
            CollectionAssert.AreEqual(new[] { new Pos(3, 2), new Pos(4, 2), new Pos(5, 2), new Pos(6, 2), new Pos(7, 2) }, cursor.Path);
            WinRig.Key(app, GameKey.Escape);

            WinRig.Key(app, GameKey.Alpha3);   // burst, range 1: the 8 cells around the hero
            Assert.AreEqual(CursorMode.Aim, cursor.Mode);
            Assert.AreEqual(8, cursor.Area.Count);
            CollectionAssert.DoesNotContain(cursor.Area, new Pos(2, 2), "not the hero's cell");
            Assert.AreEqual(0, cursor.Path.Count);
            Assert.IsTrue(cursor.Valid);
            Assert.AreEqual(GameTime.Zero, s.World.Now, "previews take no time");
        }

        /// <summary>Review 017 R2-1 (a): the bolt passes allies (R-008, F-022 "첫 적대 생물") — the line reaches the wild.</summary>
        [Test]
        public void R2_1_TheBoltLinePassesAnAllyToTheWild()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(12, 5);
            b.Hero("hearthtail", 10, 2, 2).Moves("spark_flick", "bonfire_lance", "ash_wave");
            b.Put("sparknut", 5, Side.Ally, 3, 2);
            b.Put("frostcap", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            AppRig.Attach(app, b);
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(new Pos(5, 2), cursor.Cell);
            Assert.IsTrue(cursor.Valid, "Core: the bolt reaches the wild past the ally");
            CollectionAssert.AreEqual(new[] { new Pos(3, 2), new Pos(4, 2), new Pos(5, 2) }, cursor.Path);
        }

        /// <summary>Review 017 R2-1 (b): a bolt flies only to the aimed cell (length = Chebyshev(hero, cell)).</summary>
        [Test]
        public void R2_1_ABoltAtAnEmptyCellOneAwayIsExactlyThatCell()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(12, 5);
            b.Hero("hearthtail", 10, 2, 2).Moves("spark_flick", "bonfire_lance", "ash_wave");
            b.Put("frostcap", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            AppRig.Attach(app, b);
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            WinRig.Key(app, GameKey.Alpha1);
            for (int i = 0; i < 2; i++) WinRig.Key(app, GameKey.Left);
            Assert.AreEqual(new Pos(3, 2), cursor.Cell);
            Assert.IsFalse(cursor.Valid, "no wild there");
            CollectionAssert.AreEqual(new[] { new Pos(3, 2) }, cursor.Path);
        }

        /// <summary>Review 017 W2-1: the burst preview is Core's burst area — cells behind a pillar the hero cannot see are out.</summary>
        [Test]
        public void W2_1_TheBurstPreviewSkipsCellsBehindAPillar()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(12, 7);
            b.Wall((4, 3));
            b.Hero("hearthtail", 10, 3, 3).Moves("crackle_ring");
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            WinRig.Key(app, GameKey.Alpha1);   // burst, range 2
            Assert.AreEqual(CursorMode.Aim, cursor.Mode);
            Assert.IsFalse(w.SeesFromMember(w.Hero, new Pos(5, 3)), "scenario: the pillar hides (5,3)");
            CollectionAssert.DoesNotContain(cursor.Area, new Pos(5, 3), "behind the pillar → not previewed");
            CollectionAssert.Contains(cursor.Area, new Pos(1, 1));
            CollectionAssert.AreEqual(MoveShapes.Area(w, w.Hero, w.Content.Move("crackle_ring"), null), cursor.Area, "= Core's burst cells");
        }

        [Test]
        public void R9_TheBeamLineStopsBeforeAKnownWall()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(12, 5);
            b.Wall((5, 2));
            b.Hero("hearthtail", 10, 2, 2).Moves("spark_flick", "bonfire_lance", "ash_wave");
            AppRig.Attach(app, b);
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            WinRig.Key(app, GameKey.Alpha2);
            for (int i = 0; i < 5; i++) WinRig.Key(app, GameKey.Right);
            Assert.AreEqual(new Pos(7, 2), cursor.Cell);
            CollectionAssert.AreEqual(new[] { new Pos(3, 2), new Pos(4, 2) }, cursor.Path, "cut before the wall the party sees");
        }

        [Test]
        public void F022_AC06_OneThenEscKeepsTheTime()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Room(app, out _);
            string before = s.Fingerprint();
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(CursorMode.Aim, cursor.Mode);
            WinRig.Key(app, GameKey.Escape);
            Assert.AreEqual(CursorMode.None, cursor.Mode);
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Assert.AreEqual(before, s.Fingerprint(), "nothing was sent");
            Assert.IsNull(Find(app, EscMenuWindow.PanelName), "that Esc only cancelled");
            Assert.IsNull(Find(app, CursorWindow.HintName));
        }

        [Test]
        public void F022_AC06_SelfMoveKeyUsesItAtOnce()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Room(app, out _);
            WinRig.Key(app, GameKey.Alpha3);
            Assert.AreEqual(CursorMode.None, WinRig.Ctx(app).Cursor.Mode, "no cursor for a self move");
            Assert.AreEqual(WinRig.T(1), s.World.Now);
            Assert.AreEqual(1, WinRig.Count(s, EventKind.MoveUsed));
        }

        [Test]
        public void F022_CursorKeysTabSwitchAndCooldown()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 5, 2, 2).Moves("spark_flick", "cinder_nip", "hearth_glow");
            PutSpec near = b.Put("frostcap", 1, Side.Wild, 3, 2).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            PutSpec far = b.Put("frostcap", 1, Side.Wild, 2, 4).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            CursorWindow cursor = WinRig.Ctx(app).Cursor;

            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(new Pos(3, 2), cursor.Cell, "nearest first");
            Assert.AreEqual(2, cursor.Candidates.Count);
            WinRig.Key(app, GameKey.Tab);
            Assert.AreEqual(new Pos(2, 4), cursor.Cell, "Tab → next");
            WinRig.Key(app, GameKey.Tab);
            Assert.AreEqual(new Pos(3, 2), cursor.Cell, "wraps");
            WinRig.Key(app, GameKey.Down);
            Assert.AreEqual(new Pos(3, 3), cursor.Cell, "arrows move the cursor");
            Assert.IsFalse(cursor.Valid, "not a candidate → red");
            WinRig.Key(app, GameKey.Enter);
            Assert.AreEqual(GameTime.Zero, w.Now, "rejected (no target there)");
            Assert.AreEqual(CursorMode.Aim, cursor.Mode, "the cursor stays");
            Assert.IsNotNull(cursor.Message);

            WinRig.Key(app, GameKey.Alpha2);
            Assert.AreEqual(CursorMode.Aim, cursor.Mode);
            Assert.AreEqual(2, cursor.Slot, "another move key switches the move");
            Assert.AreEqual(new Pos(3, 2), cursor.Cell, "cinder_nip (melee) → the neighbour");
            WinRig.Frame(app, InputFrame.Click(new Pos(3, 2)));
            Assert.AreEqual(WinRig.T(1), w.Now, "a click on the target uses it");
            Assert.AreEqual(CursorMode.None, cursor.Mode);
            Assert.Less(w.Get(near.Id).Hp, 200);

            WinRig.Key(app, GameKey.Alpha2);
            Assert.AreEqual(CursorMode.None, cursor.Mode, "on cooldown → no cursor");
            Assert.AreEqual(CommandKind.UseMove, WinRig.RejectedKind(s), "the mapper's UseMove is rejected with the reason");
            Assert.AreEqual(WinRig.T(1), w.Now);
            Assert.IsNotNull(w.Get(far.Id));
        }

        // ------------------------------------------------------------------ SPIRITDEPTHS-047

        /// <summary>The reject reason of the session's last step, or null.</summary>
        private static RejectReason? RejectReasonOf(GameSession s)
        {
            foreach (GameEvent e in s.LastResult.Events)
            {
                if (e is CommandRejectedEvent r) return r.Reason;
            }
            return null;
        }

        /// <summary>AD-64 ①: the HUD move button aims like the key (fails with the old direct <c>UseMove(n)</c>) — the board click
        /// then uses the move.</summary>
        [Test]
        public void AD64_TheHudMoveButtonStartsAimingAndABoardClickUsesTheMove()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Room(app, out PutSpec wild);
            World w = s.World;
            CursorWindow cursor = WinRig.Ctx(app).Cursor;

            Assert.IsTrue(WinRig.Click(app, "hud-move-1"));
            Assert.AreEqual(CursorMode.Aim, cursor.Mode, "the button aims (F-024 \"하단 기술 버튼 → 대상 클릭\")");
            Assert.AreEqual(1, cursor.Slot);
            Assert.AreEqual(new Pos(5, 2), cursor.Cell, "the default target");
            Assert.AreEqual(GameTime.Zero, w.Now, "nothing sent yet");
            Assert.AreEqual(0, WinRig.Count(s, EventKind.MoveUsed));

            WinRig.Frame(app, InputFrame.Click(new Pos(5, 2)));
            Assert.AreEqual(1, WinRig.Count(s, EventKind.MoveUsed));
            Assert.AreEqual(WinRig.T(1), w.Now);
            Assert.AreEqual(CursorMode.None, cursor.Mode);
            Assert.Less(w.Get(wild.Id).Hp, 200, "hit (Roll 1)");
        }

        /// <summary>AD-64 ②: a self move button is used at once, without a cursor.</summary>
        [Test]
        public void AD64_TheHudSelfMoveButtonIsUsedAtOnce()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Room(app, out _);
            Assert.IsTrue(WinRig.Click(app, "hud-move-3"));   // hearth_glow (Self)
            Assert.AreEqual(CursorMode.None, WinRig.Ctx(app).Cursor.Mode);
            Assert.AreEqual(WinRig.T(1), s.World.Now);
            Assert.AreEqual(1, WinRig.Count(s, EventKind.MoveUsed));
        }

        /// <summary>AD-64 ③: a move button on cooldown does not aim; its UseMove is rejected OnCooldown, time unchanged (the key path).</summary>
        [Test]
        public void AD64_TheHudMoveButtonOnCooldownIsRejectedWithoutACursor()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Room(app, out _);
            World w = s.World;
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            WinRig.Keys(app, GameKey.Alpha1, GameKey.Alpha1);   // spark_flick used (cooldown 2)
            Assert.AreEqual(WinRig.T(1), w.Now, "premise: used");

            Assert.IsTrue(WinRig.Click(app, "hud-move-1"), "the button stays enabled on cooldown");
            Assert.AreEqual(CursorMode.None, cursor.Mode, "no cursor on cooldown");
            Assert.AreEqual(CommandKind.UseMove, WinRig.RejectedKind(s));
            Assert.AreEqual(RejectReason.OnCooldown, RejectReasonOf(s));
            Assert.AreEqual(WinRig.T(1), w.Now, "time unchanged");
        }

        /// <summary>AD-64 ④: while aiming (modal) the HUD move and wait buttons are disabled.</summary>
        [Test]
        public void AD64_HudButtonsAreDisabledWhileAiming()
        {
            GameApp app = AppRig.Boot();
            Room(app, out _);
            Assert.IsTrue(WinRig.Click(app, "hud-move-1"));
            Assert.AreEqual(CursorMode.Aim, WinRig.Ctx(app).Cursor.Mode);
            for (int slot = 1; slot <= 3; slot++) Assert.IsFalse(Find(app, "hud-move-" + slot).Enabled, "hud-move-" + slot);
            Assert.IsFalse(Find(app, "hud-btn-wait").Enabled);
            Assert.IsFalse(WinRig.Click(app, "hud-move-2"), "a disabled button does nothing");
            WinRig.Key(app, GameKey.Escape);
            Assert.IsTrue(Find(app, "hud-move-1").Enabled, "enabled again after Esc");
        }

        /// <summary>AD-63 ⑤: the bolt / beam preview is Core's <c>Targeting.KnownLine</c> for every cursor cell (the Runtime copy is
        /// gone) — also over never-seen cells behind tall grass, which count as open.</summary>
        [Test]
        public void AD63_TheAimLineIsCoreKnownLineEverywhere()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.Room(12, 5).Grass((4, 2)).Wall((7, 2), (5, 4));
            b.Hero("hearthtail", 10, 2, 2).Moves("spark_flick", "bonfire_lance", "ash_wave");
            b.Put("sparknut", 5, Side.Ally, 1, 2);   // behind the hero on the row: a bolt aimed left passes it; it sees nothing behind the grass
            b.Put("frostcap", 1, Side.Wild, 4, 4).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            b.Put("frostcap", 1, Side.Wild, 6, 2).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            Assert.IsFalse(w.IsPartyVisible(new Pos(7, 2)) || w.IsRemembered(new Pos(7, 2)), "premise: a never-seen wall");
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            int compared = 0;
            for (int slot = 1; slot <= 2; slot++)
            {
                WinRig.Key(app, slot == 1 ? GameKey.Alpha1 : GameKey.Alpha2);
                Assert.AreEqual(CursorMode.Aim, cursor.Mode);
                var move = AppRig.Db(app).Move(w.Hero.MoveSlots[slot - 1]);
                for (int y = 0; y < w.Floor.Grid.Height; y++)
                {
                    for (int x = 0; x < w.Floor.Grid.Width; x++)
                    {
                        cursor.MoveTo(new Pos(x, y));
                        CollectionAssert.AreEqual(Targeting.KnownLine(w, move, cursor.Cell), cursor.Path, move.Id + " at " + cursor.Cell);
                        compared++;
                    }
                }
                WinRig.Key(app, GameKey.Escape);
            }
            Assert.Greater(compared, 100);
            Assert.AreEqual(GameTime.Zero, w.Now, "previews take no time");
        }

        /// <summary>
        /// Review 046 W2-1: <c>Windows.Close(WindowId.Cursor)</c> ends the current choice however it started and whatever came
        /// before — the same result after "key 1" alone (failed before 047: the aim was not Opened) and after "X, Esc, key 1" (the
        /// history that left Opened set). Nothing is sent and the cursor keeps listening for the move keys.
        /// </summary>
        [Test]
        public void W2_1_CloseCursorEndsTheCurrentChoiceWhateverStartedIt()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Room(app, out _);
            string before = s.Fingerprint();
            WindowHost windows = app.Services.Windows;
            CursorWindow cursor = WinRig.Ctx(app).Cursor;

            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(CursorMode.Aim, cursor.Mode, "premise: key 1 aims");
            windows.Close(WindowId.Cursor);
            WinRig.Idle(app);
            Assert.AreEqual(CursorMode.None, cursor.Mode, "key 1 → Close(Cursor) ends the aim");
            Assert.IsNull(Find(app, CursorWindow.HintName));

            WinRig.Keys(app, GameKey.X, GameKey.Escape, GameKey.Alpha1);
            Assert.AreEqual(CursorMode.Aim, cursor.Mode, "premise: X, Esc, key 1 aims");
            windows.Close(WindowId.Cursor);
            WinRig.Idle(app);
            Assert.AreEqual(CursorMode.None, cursor.Mode, "X, Esc, key 1 → Close(Cursor) ends the aim the same way");

            WinRig.Key(app, GameKey.X);
            Assert.AreEqual(CursorMode.Info, cursor.Mode, "premise: X opens the info cursor");
            windows.Close(WindowId.Cursor);
            Assert.AreEqual(CursorMode.None, cursor.Mode, "the X cursor too");

            cursor.BeginFocus();
            Assert.AreEqual(CursorMode.Focus, cursor.Mode);
            windows.Close(WindowId.Cursor);
            Assert.AreEqual(CursorMode.None, cursor.Mode, "a Begin… choice too");

            windows.Close(WindowId.Cursor);   // idle: no effect
            Assert.AreEqual(CursorMode.None, cursor.Mode);
            Assert.IsTrue(cursor.IsOpen, "still the listener (AD-60 ①)");
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Assert.AreEqual(before, s.Fingerprint(), "nothing was sent");
            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(CursorMode.Aim, cursor.Mode, "key 1 still aims after the closes");
        }
    }
}
