using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;
using CursorMode = SpiritDepths.Runtime.UI.CursorMode;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-060: overhead HP bars (P-14), the faint clip and the fading body (P-15) and grouped area hits (P-16). Every test
    /// that plays a step ends with the rules-unchanged check (CODING_CONVENTION §4).
    /// </summary>
    public class HpBarFaintTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        // ------------------------------------------------------------------ P-14

        /// <summary>Hero (1,2); sleeping wilds with max HP 24: A (4,1) with the given HP, B (5,3) full and further away.</summary>
        private static ScenarioBuilder Bars(ContentDb db, int hp, out PutSpec a, out PutSpec b)
        {
            var sb = new ScenarioBuilder(db);
            sb.RoomKnown(12, 3);
            sb.Hero("sparknut", 1, 1, 2);
            a = sb.Put("sparknut", 1, Side.Wild, 4, 1).Stats(24, null, null, null).Ai(WildAiState.Sleeping).Next(100);
            if (hp > 0) a.Hp(hp);
            b = sb.Put("sparknut", 1, Side.Wild, 5, 3).Stats(24, null, null, null).Ai(WildAiState.Sleeping).Next(100);
            return sb;
        }

        /// <summary>P-14 AC-01 / AC-02: 18/24 → fill 9 ap (ceil 12 × 0.75), 1/24 → 1 ap, 24/24 → no bar (when not marked);
        /// 6/24 (25 %) → #FF9A3C, 7/24 → #5BD16A.</summary>
        [Test]
        public void P14_AC01_AC02_FillAndColour()
        {
            Assert.AreEqual(9, BoardView.FillAp(18, 24, 12));
            Assert.AreEqual(1, BoardView.FillAp(1, 24, 12));
            Assert.AreEqual(12, BoardView.FillAp(24, 24, 12));
            Assert.AreEqual(0, BoardView.FillAp(0, 24, 12));
            Assert.AreEqual((Color32)FxColors.Hex(0xFF9A3C), BoardView.FillColour(6, 24));
            Assert.AreEqual((Color32)FxColors.Hex(0x5BD16A), BoardView.FillColour(7, 24));

            foreach (int hp in new[] { 18, 1, 6, 7 })
            {
                GameApp app = AppRig.Boot();
                GameSession s = AppRig.Attach(app, Bars(AppRig.Db(app), hp, out PutSpec a, out PutSpec b));
                app.ProcessFrame(InputFrame.None, 0f);
                Assert.AreEqual(24, s.World.Get(a.Id).MaxHp, "premise: max HP 24");
                HpBarView bar = app.Services.Board.HpBar(a.Id);
                Assert.IsTrue(bar.Shown, hp + "/24: a bar");
                int w = bar.WidthAp;
                Assert.AreEqual(BoardView.FillAp(hp, 24, w), bar.FillAp, hp + "/24 fill");
                if (w == BoardView.BarWidthAp && hp == 18) Assert.AreEqual(9, bar.FillAp);
                if (w == BoardView.BarWidthAp && hp == 1) Assert.AreEqual(1, bar.FillAp);
                Assert.AreEqual(hp <= 6 ? (Color32)FxColors.Hex(0xFF9A3C) : (Color32)FxColors.Hex(0x5BD16A), bar.Fill, hp + "/24 colour");
                Assert.IsFalse(app.Services.Board.HpBar(b.Id).Shown, "24/24 and not marked: no bar");
                GameApp.Shutdown();
            }
        }

        /// <summary>P-14 AC-01 with the 12 ap bar (not marked): the wild with 18/24 is not the attack target (a nearer full one is).</summary>
        [Test]
        public void P14_AC01_TheSmallBarOfAnUnmarkedWild()
        {
            GameApp app = AppRig.Boot();
            var sb = new ScenarioBuilder(AppRig.Db(app));
            sb.RoomKnown(12, 3);
            sb.Hero("sparknut", 1, 1, 2);
            PutSpec near = sb.Put("sparknut", 1, Side.Wild, 3, 2).Stats(24, null, null, null).Ai(WildAiState.Sleeping).Next(100);
            PutSpec hurt = sb.Put("sparknut", 1, Side.Wild, 8, 2).Stats(24, null, null, null).Hp(18).Ai(WildAiState.Sleeping).Next(100);
            AppRig.Attach(app, sb);
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(near.Id, app.Services.Router.Target.Id, "premise: the near one is the attack target");
            HpBarView bar = app.Services.Board.HpBar(hurt.Id);
            Assert.IsTrue(bar.Shown);
            Assert.AreEqual(12, bar.WidthAp);
            Assert.AreEqual(1, bar.HeightAp);
            Assert.AreEqual(9, bar.FillAp, "ceil(12 × 18 / 24)");
        }

        /// <summary>P-14 AC-03: a full-HP wild under the aim cursor gets the 14×2 bar (B, reached with Tab in the aim; it is not the
        /// attack target and had no bar before).</summary>
        [Test]
        public void P14_AC03_TheAimTargetGetsTheBigBar()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Bars(AppRig.Db(app), 0, out PutSpec a, out PutSpec b));
            var cursor = app.Services.Windows.Get(WindowId.Cursor) as CursorWindow;
            if (cursor == null) Assert.Ignore("windows not installed");
            string before = s.Fingerprint();
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(a.Id, app.Services.Router.Target.Id, "premise: A is the attack target");
            Assert.IsFalse(app.Services.Board.HpBar(b.Id).Shown, "B: no bar before the aim");
            app.ProcessFrame(InputFrame.Key(GameKey.Alpha1), 0f);
            Assert.AreEqual(CursorMode.Aim, cursor.Mode, "premise: aiming");
            for (int i = 0; i < 4 && cursor.Cell != s.World.Get(b.Id).Pos; i++) app.ProcessFrame(InputFrame.Key(GameKey.Tab), 0f);
            Assert.AreEqual(s.World.Get(b.Id).Pos, cursor.Cell, "premise: the aim is on B");
            HpBarView bar = app.Services.Board.HpBar(b.Id);
            Assert.IsTrue(bar.Shown, "B under the aim: a bar at full HP");
            Assert.AreEqual(14, bar.WidthAp);
            Assert.AreEqual(2, bar.HeightAp);
            Assert.AreEqual(14, bar.FillAp);
            app.ProcessFrame(InputFrame.Key(GameKey.Escape), 0f);
            Assert.IsFalse(app.Services.Board.HpBar(b.Id).Shown, "after the aim: none again");
            Assert.AreEqual(before, s.Fingerprint());
        }

        /// <summary>P-14 "조준 대상(… 마우스를 올린 생물)" (review 060 M-2): a full-HP wild under the mouse (the tooltip's hover source)
        /// gets the 14×2 bar; the mouse on an empty cell or off the board → none again.</summary>
        [Test]
        public void P14_TheHoveredCreatureGetsTheBigBar()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Bars(AppRig.Db(app), 0, out PutSpec a, out PutSpec b));
            if (!(app.Services.Windows.Get(WindowId.Cursor) is CursorWindow cursor)) { Assert.Ignore("windows not installed"); return; }
            Pos? hover = null;
            cursor.Context.Tooltip.HoverSource = () => hover;
            string before = s.Fingerprint();
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(a.Id, app.Services.Router.Target.Id, "premise: A is the attack target");
            Assert.IsFalse(app.Services.Board.HpBar(b.Id).Shown, "B: no bar before the hover");
            hover = s.World.Get(b.Id).Pos;
            app.ProcessFrame(InputFrame.None, 0f);
            HpBarView bar = app.Services.Board.HpBar(b.Id);
            Assert.IsTrue(bar.Shown, "B under the mouse: a bar at full HP");
            Assert.AreEqual(14, bar.WidthAp);
            Assert.AreEqual(2, bar.HeightAp);
            Assert.AreEqual(14, bar.FillAp);
            Assert.IsTrue(app.Services.Board.HpBar(a.Id).Shown, "A keeps its attack target bar");
            hover = new Pos(s.World.Get(b.Id).Pos.X, s.World.Get(b.Id).Pos.Y - 1);
            Assert.IsNull(s.World.CreatureAt(hover.Value), "premise: an empty cell");
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.IsFalse(app.Services.Board.HpBar(b.Id).Shown, "the mouse moved away: none again");
            hover = s.World.Get(b.Id).Pos;
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.IsTrue(app.Services.Board.HpBar(b.Id).Shown, "back on B");
            hover = null;
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.IsFalse(app.Services.Board.HpBar(b.Id).Shown, "the mouse left the board: none");
            Assert.AreEqual(before, s.Fingerprint());
        }

        /// <summary>Hero sparknut Lv5 (ATK given) next to a wild sparknut Lv1 (max 24, DEF 20) that waits; hit 1, V 100.</summary>
        private static ScenarioBuilder Hit(ContentDb db, int atk)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 4, 2).Stats(null, atk, null, null);
            b.Put("sparknut", 1, Side.Wild, 5, 2).Stats(24, null, 20, null).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            return b;
        }

        private static int AtkFor(ContentDb db, int damage)
        {
            for (int atk = 1; atk < 400; atk++)
            {
                GameSession bare = Hit(db, atk).Build();
                AttackResolvedEvent a = FxRig.First<AttackResolvedEvent>(bare.Submit(Command.Move(Dir.E, true)));
                if (a != null && a.Hit && a.Damage == damage) return atk;
                if (a != null && a.Damage > damage) break;
            }
            Assert.Fail("no ATK gives " + damage);
            return 0;
        }

        /// <summary>P-14 AC-04: a 24 → 18 hit → from the impact for 0.15 s the 9–12 ap part is the lost colour, then background
        /// (the bar is updated at the impact, not before).</summary>
        [Test]
        public void P14_AC04_TheLostPartShowsFor0_15s()
        {
            int atk = 0;
            FxRig rig = FxRig.Start(db => Hit(db, atk = atk == 0 ? AtkFor(db, 6) : atk));
            int wild = 0;
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Wild) wild = c.Id;
            }
            rig.Frame(0f);
            rig.Press(GameKey.D);
            Assert.AreEqual(18, rig.Session.World.Get(wild).Hp, "premise: 24 → 18");
            HpBarView bar = rig.Board.HpBar(wild);
            Assert.AreEqual(14, bar.WidthAp, "premise: the attack target (14 ap)");
            Assert.AreEqual(14, bar.FillAp, "not updated before the impact");
            rig.Frame(0.05f);
            Assert.AreEqual(14, rig.Board.HpBar(wild).FillAp, "0.05 s: still full");
            rig.Frame(0.05f);
            bar = rig.Board.HpBar(wild);
            Assert.AreEqual(BoardView.FillAp(18, 24, 14), bar.FillAp, "updated at the impact");
            Assert.AreEqual(bar.FillAp, bar.LostFromAp);
            Assert.AreEqual(14, bar.LostToAp, "the lost part");
            rig.Frame(0.14f);
            Assert.AreEqual(14, rig.Board.HpBar(wild).LostToAp, "+0.14 s: still shown");
            rig.Frame(0.02f);
            bar = rig.Board.HpBar(wild);
            Assert.AreEqual(bar.FillAp, bar.LostToAp, "+0.16 s: gone (background)");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-14 AC-04 with the 12 ap bar (the spec's 9–12): the same blow on a wild that is not marked.</summary>
        [Test]
        public void P14_AC04_TheLostPartOfTheSmallBar()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Bars(AppRig.Db(app), 0, out PutSpec a, out PutSpec b));
            app.ProcessFrame(InputFrame.None, 0f);
            BoardView board = app.Services.Board;
            board.SetHp(b.Id, 18, 24);
            HpBarView bar = board.HpBar(b.Id);
            Assert.AreEqual(12, bar.WidthAp);
            Assert.AreEqual(9, bar.FillAp);
            Assert.AreEqual(9, bar.LostFromAp);
            Assert.AreEqual(12, bar.LostToAp, "9–12 ap lost colour");
            app.ProcessFrame(InputFrame.None, 0f);   // set outside a playback: its own frame does not age it
            app.ProcessFrame(InputFrame.None, 0.14f);
            Assert.AreEqual(12, board.HpBar(b.Id).LostToAp);
            app.ProcessFrame(InputFrame.None, 0.02f);
            Assert.AreEqual(9, board.HpBar(b.Id).LostToAp, "background after 0.15 s");
        }

        /// <summary>P-14 AC-05: a boss has no overhead bar even when hurt.</summary>
        [Test]
        public void P14_AC05_NoBarOverABoss()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(11, 7).Floor(5);
            b.Hero("hearthtail", 8, 5, 4);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 5, 2).Hp(91).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = AppRig.Attach(app, b);
            app.ProcessFrame(InputFrame.None, 0.1f);
            Assert.IsTrue(app.Services.Board.IsCreatureShown(boss.Id), "premise: shown");
            Assert.Less(s.World.Get(boss.Id).Hp, s.World.Get(boss.Id).MaxHp, "premise: hurt");
            Assert.IsFalse(app.Services.Board.HpBar(boss.Id).Shown, "no bar");
            app.Services.Board.SetHp(boss.Id, 50, s.World.Get(boss.Id).MaxHp);
            Assert.IsFalse(app.Services.Board.HpBar(boss.Id).Shown, "no bar after a loss either");
        }

        /// <summary>P-14 AC-06 (F-028 AC-21 base): full wilds A and B, A the attack target → a 14×2 bar over A, none over B; Tab → on
        /// that frame B has the 14×2 bar and A none.</summary>
        [Test]
        public void P14_AC06_TheAttackTargetBarFollowsTab()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Bars(AppRig.Db(app), 0, out PutSpec a, out PutSpec b));
            string before = s.Fingerprint();
            app.ProcessFrame(InputFrame.None, 0f);
            BoardView board = app.Services.Board;
            Assert.AreEqual(a.Id, app.Services.Router.Target.Id, "premise: A");
            HpBarView ba = board.HpBar(a.Id);
            Assert.IsTrue(ba.Shown);
            Assert.AreEqual(14, ba.WidthAp);
            Assert.AreEqual(2, ba.HeightAp);
            Assert.IsFalse(board.HpBar(b.Id).Shown, "none over B");
            app.ProcessFrame(InputFrame.Key(GameKey.Tab), 0f);
            Assert.AreEqual(b.Id, app.Services.Router.Target.Id, "premise: Tab → B");
            HpBarView bb = board.HpBar(b.Id);
            Assert.IsTrue(bb.Shown, "B's bar on the Tab frame");
            Assert.AreEqual(14, bb.WidthAp);
            Assert.AreEqual(2, bb.HeightAp);
            Assert.IsFalse(board.HpBar(a.Id).Shown, "A's bar is gone");
            Assert.AreEqual(before, s.Fingerprint());
        }

        // ------------------------------------------------------------------ P-15

        /// <summary>Hero sparknut Lv5 at (4,2); a wild with 1 HP to the east (bump only, waits).</summary>
        private static ScenarioBuilder Kill(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 4, 2);
            b.Put("clodpup", 1, Side.Wild, 5, 2).Hp(1).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            return b;
        }

        /// <summary>Plays the killing blow and returns at the frame the faint clip started (its creature in <paramref name="id"/>).</summary>
        private static void PlayToFaint(FxRig rig, out int id, out Clip faint)
        {
            Clip started = null;
            rig.Player.ClipStarted += c =>
            {
                if (c.Kind == "faint" && started == null) started = c;
            };
            rig.Press(GameKey.D);
            CreatureFaintedEvent f = FxRig.First<CreatureFaintedEvent>(rig.Session.LastResult);
            Assert.IsNotNull(f, "premise: the wild fainted");
            id = f.Id;
            for (int i = 0; i < 100 && started == null; i++) rig.Frame(0.01f);
            Assert.IsNotNull(started, "a faint clip");
            faint = started;
        }

        /// <summary>
        /// P-15 AC-01 / AC-02: the faint clip ends at 0.30 s (Busy off), the fading body's alpha is 0.5 (±0.02) at 0.80 s and it is
        /// gone at 1.30 s; exactly 5 motes rise from it in those 1.30 s.
        /// </summary>
        [Test]
        public void P15_AC01_AC02_TheFaintClipGhostAndMotes()
        {
            FxRig rig = FxRig.Start(Kill);
            int motes0 = rig.Board.Particles.SpawnedOf("mote");
            PlayToFaint(rig, out int id, out Clip faint);
            Assert.AreEqual(0.30f, faint.Seconds, 1e-4f);
            float t = rig.Player.ClipTime;
            Assert.AreEqual("faint", rig.Board.CurrentClip(id), "the body plays the faint");
            while (t < 0.30f - 0.005f)
            {
                Assert.IsTrue(rig.App.IsPlaying, "busy during the faint clip (" + t + ")");
                rig.Frame(0.01f);
                t += 0.01f;
            }
            Assert.IsFalse(rig.App.IsPlaying, "the faint clip ended at 0.30 s");
            Assert.IsNotNull(rig.Board.GhostAlpha(id), "the fading body");
            while (t < 0.80f - 0.005f)
            {
                rig.Frame(0.01f);
                t += 0.01f;
            }
            Assert.AreEqual(0.5f, rig.Board.GhostAlpha(id).Value, 0.02f, "0.80 s: alpha 0.5");
            while (t < 1.30f - 0.005f)
            {
                rig.Frame(0.01f);
                t += 0.01f;
            }
            Assert.IsNull(rig.Board.GhostAlpha(id), "1.30 s: no body");
            Assert.AreEqual(0, rig.Board.GhostCount);
            Assert.AreEqual(BoardView.GhostMotes, rig.Board.Particles.SpawnedOf("mote") - motes0, "exactly 5 motes");
            Assert.AreEqual(5, rig.Board.Particles.SpawnedOf("mote") - motes0);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-15 AC-03: hovering the fading body's cell at 0.50 s (and on for the tooltip's 0.5 s) shows no tooltip.</summary>
        [Test]
        public void P15_AC03_NoTooltipOverTheFadingBody()
        {
            FxRig rig = FxRig.Start(Kill);
            var bag = rig.App.Services.Windows.Get(WindowId.Bag) as WindowBase;
            if (bag == null) Assert.Ignore("windows not installed");
            WindowContext ctx = bag.Context;
            float now = 0f;
            ctx.Clock = () => now;
            PlayToFaint(rig, out int id, out _);
            Pos cell = new Pos(5, 2);
            for (int i = 0; i < 50; i++)
            {
                rig.Frame(0.01f);
                now += 0.01f;
            }
            Assert.IsNotNull(rig.Board.GhostAlpha(id), "premise: the body is fading (0.50 s)");
            ctx.Tooltip.HoverSource = () => cell;
            for (int i = 0; i < 60; i++)
            {
                rig.Frame(0.01f);
                now += 0.01f;
            }
            Assert.IsNotNull(rig.Board.GhostAlpha(id), "premise: still fading after the hover time");
            Assert.IsNull(ctx.Tooltip.Shown, "no tooltip");
            Assert.IsNull(rig.App.Services.Ui.Find(InfoTooltipLayer.Name));
            ctx.Tooltip.HoverSource = () => null;
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>Hero sparknut Lv5 with ash_wave (fire burst r1) at (4,2) and three wilds around it.</summary>
        private static ScenarioBuilder Wave(ContentDb db, int hp, bool oneIce)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 5, 4, 2).Moves("ash_wave");
            var cells = new[] { (5, 2), (3, 2), (4, 3) };
            for (int i = 0; i < 3; i++)
            {
                PutSpec w = b.Put(oneIce && i == 2 ? "frostcap" : "clodpup", 1, Side.Wild, cells[i].Item1, cells[i].Item2);
                if (hp > 0) w.Hp(hp);
                else w.Stats(200, null, null, null);
                w.Moves().Ai(WildAiState.Hunting).Next(100);
            }
            // hit, V, and (only for a target that is still standing) the burn roll (R-008 ③)
            if (hp > 0) b.Roll(1, 100, 1, 100, 1, 100);
            else b.Roll(1, 100, 100, 1, 100, 100, 1, 100, 100);
            return b;
        }

        /// <summary>P-15 AC-04: a burst that knocks out three wilds → one faint clip of 0.30 s, and the three bodies start squashing on
        /// the same frame.</summary>
        [Test]
        public void P15_AC04_ThreeFaintsAreOneClip()
        {
            FxRig rig = FxRig.Start(db => Wave(db, 1, false));
            var faints = new List<Clip>();
            rig.Player.ClipStarted += c =>
            {
                if (c.Kind == "faint") faints.Add(c);
            };
            rig.Press(GameKey.Alpha1);
            rig.Press(GameKey.Alpha1);
            var ids = new List<int>();
            foreach (GameEvent e in rig.Session.LastResult.Events)
            {
                if (e is CreatureFaintedEvent f) ids.Add(f.Id);
            }
            Assert.AreEqual(3, ids.Count, "premise: three fainted");
            int frames = 0;
            while (faints.Count == 0)
            {
                rig.Frame(0.01f);
                Assert.Less(++frames, 100);
            }
            Assert.AreEqual(1, faints.Count, "one faint clip");
            Assert.AreEqual(0.30f, faints[0].Seconds, 1e-4f);
            foreach (int id in ids) Assert.AreEqual("faint", rig.Board.CurrentClip(id), "#" + id + " squashes on that frame");
            rig.Settle();
            Assert.AreEqual(1, faints.Count, "still one");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// 073 fix round 1 (review 073 F-1): the clip-less shipped art (<see cref="ShippedArt.ClipLess"/>) with a <b>full-height</b>
        /// creature_clodpup — two 16×16 frames whose 16 rows are all opaque (outline k, body n / N; no fps, seq or faint clip), the
        /// literal case of P-15 AC-05 (16 ap → 12 ap). The shipped clodpup spans 13–14 rows, where 70, 75 and 80 % land within 1 ap
        /// of one another, so its heights cannot tell the ratio.
        /// </summary>
        private static PixelArtLibrary FullHeightClodpupArt(ContentDb db) => ShippedArt.ClipLess(db, sprite =>
            sprite["id"].AsString != "creature_clodpup" ? sprite : JsonReader.Parse(
                "{\"id\": \"creature_clodpup\", \"w\": 16, \"h\": 16, \"frames\": [" + SolidFrame('n') + ", " + SolidFrame('N') + "]}"));

        /// <summary>A 16×16 frame with every row opaque: an outline ring of k around a body of <paramref name="body"/>.</summary>
        private static string SolidFrame(char body)
        {
            var rows = new List<string>();
            for (int y = 0; y < 16; y++) rows.Add("\"" + (y == 0 || y == 15 ? new string('k', 16) : "k" + new string(body, 14) + "k") + "\"");
            return "[" + string.Join(", ", rows) + "]";
        }

        /// <summary>P-15 AC-05: a creature with a two-frame picture (no faint clip) is drawn 75 % high at 0.15 s — 16 → 12 ap for a
        /// full-height picture (rows dropped, bottom fixed) — and 50 % (8 ap) at 0.25 s. 073: no faint clip whatever the shipped art
        /// has (premise), and a full-height picture (<see cref="FullHeightClodpupArt"/>) so the heights are exact (delta 0: 70 % → 11,
        /// 80 % → 13, 45 % → 7, 55 % → 9 all fail).</summary>
        [Test]
        public void P15_AC05_TheGeneratedSquash()
        {
            FxRig rig = FxRig.Start(Kill, art: FullHeightClodpupArt);
            Assert.IsTrue(rig.App.Services.Sprites.Library.TryGet("creature_clodpup", out PixelSprite idle), "premise: the clodpup picture");
            Assert.AreEqual(2, idle.Frames.Count, "premise: a two-frame picture");
            Assert.AreEqual(16, idle.Height, "premise: 16 ap high");
            Assert.IsFalse(rig.App.Services.Sprites.Library.TryGet("creature_clodpup_faint", out _), "premise: no faint clip");
            PlayToFaint(rig, out int id, out _);
            Assert.AreEqual("creature_clodpup", rig.Board.ShownPictureKey(id), "premise: the fainting creature is the clodpup");
            Assert.AreEqual(16, rig.Board.DrawnHeightAp(id), "premise: the full-height picture at the faint start");
            float t = rig.Player.ClipTime;
            while (t < 0.15f - 1e-4f)
            {
                rig.Frame(0.01f);
                t += 0.01f;
            }
            Assert.AreEqual(12, rig.Board.DrawnHeightAp(id), "0.15 s: 75 % (16 → 12 ap)");
            while (t < 0.25f - 1e-4f)
            {
                rig.Frame(0.01f);
                t += 0.01f;
            }
            Assert.AreEqual(8, rig.Board.DrawnHeightAp(id), "0.25 s: 50 % (16 → 8 ap)");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ P-16

        /// <summary>P-16 AC-01 / AC-02: an r1 burst on three wilds → one clip of 0.10 + 0.06 + 0.10 = 0.26 s, the three numbers on
        /// one frame at 0.16 s; all normal → sfx_hit once; one strong → sfx_hit once + sfx_hit_strong once.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void P16_AC01_AC02_OneClipOneImpactOneSoundPerKind(bool oneStrong)
        {
            FxRig rig = FxRig.Start(db => Wave(db, 0, oneStrong));
            var clips = new List<Clip>();
            rig.Player.ClipStarted += c => clips.Add(c);
            int req0 = rig.Sound.Requests.Count, shown0 = rig.Board.Text.Shown;
            rig.Press(GameKey.Alpha1);
            rig.Press(GameKey.Alpha1);
            int hits = FxRig.Count<AttackResolvedEvent>(rig.Session.LastResult, a => a.Hit && a.Damage > 0);
            Assert.AreEqual(3, hits, "premise: three hits");
            Assert.AreEqual(oneStrong ? 1 : 0, FxRig.Count<AttackResolvedEvent>(rig.Session.LastResult, a => a.Effectiveness > 100), "premise: strong hits");
            Assert.AreEqual("burst", rig.Player.Current?.Kind, "the burst clip");
            Assert.AreEqual(0.26f, rig.Player.ClipLength, 1e-4f, "0.10 + 0.06 × 1 + 0.10");
            float t = 0f;
            while (t < 0.16f - 1e-4f)
            {
                Assert.AreEqual(shown0, rig.Board.Text.Shown, "no number before 0.16 s");
                rig.Frame(0.02f);
                t += 0.02f;
            }
            Assert.AreEqual(shown0 + 3, rig.Board.Text.Shown, "three numbers on the 0.16 s frame");
            rig.Settle();
            Assert.AreEqual(1, clips.FindAll(c => c.Kind == "burst").Count, "one clip");
            Assert.AreEqual(1, rig.RequestsOf("sfx_hit", req0), "sfx_hit once");
            Assert.AreEqual(oneStrong ? 1 : 0, rig.RequestsOf("sfx_hit_strong", req0), "sfx_hit_strong");
            rig.AssertRulesUnchanged();
        }

        /// <summary>Hero sparknut Lv5 at (4,2) with crackle_ring (electric, burst r2); a tough clodpup at (6,2); hit 1, V 100.</summary>
        private static ScenarioBuilder Ring(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 5, 4, 2).Moves("crackle_ring");
            b.Put("clodpup", 1, Side.Wild, 6, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100, 100);
            return b;
        }

        /// <summary>P-16 AC-03: crackle_ring (r2) → a clip of 0.10 + 0.12 + 0.10 = 0.32 s.</summary>
        [Test]
        public void P16_AC03_ARadiusTwoBurst()
        {
            FxRig rig = FxRig.Start(Ring);
            rig.Press(GameKey.Alpha1);
            rig.Press(GameKey.Alpha1);
            Assert.IsNotNull(FxRig.First<MoveUsedEvent>(rig.Session.LastResult, m => m.MoveId == "crackle_ring"), "premise: crackle_ring");
            Assert.AreEqual("burst", rig.Player.Current?.Kind);
            Assert.AreEqual(0.32f, rig.Player.ClipLength, 1e-4f);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-16 퍼짐 고리 (review 060 M-3): crackle_ring (r2) from the hero at (4,2). No ring during the cast (0.10 s); then a 1 ap
        /// border in the light electric colour around the hero's cell grows one Chebyshev cell per 0.06 s — radius 1 from 0.10 s,
        /// radius 2 from 0.16 s — and is gone at the impact (0.22 s, the ring's end). Fast: every time halved (0.05 / 0.08 / 0.11 s).
        /// The ring is drawn: the top-left ap of cell (3,1) has the ring colour at radius 1, the ap inside it does not.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void P16_TheBurstRingGrowsOneCellPer0_06sAndEndsAtTheImpact(bool fast)
        {
            FxRig rig = FxRig.Start(Ring, fx => fx.Fast = fast);
            float k = fast ? 0.5f : 1f;
            int impacts = 0;
            rig.Player.Impact += c => impacts++;
            rig.Press(GameKey.Alpha1);
            rig.Press(GameKey.Alpha1);
            Assert.AreEqual("burst", rig.Player.Current?.Kind, "premise: the burst clip");
            Assert.IsTrue(rig.Session.World.Content.TryGetMove("crackle_ring", out MoveDef def), "premise: crackle_ring");
            Color32 light = rig.Board.ElementLight(def.ElementId);
            Pos hero = new Pos(4, 2);
            bool sawOne = false, sawTwo = false;
            for (int i = 0; i < 200 && rig.Player.Current != null && rig.Player.Current.Kind == "burst"; i++)
            {
                float t = rig.Player.ClipTime;
                int r = rig.Board.BurstRingRadius;
                string at = " at " + t.ToString("0.000");
                if (impacts > 0 || t >= 0.22f * k - 1e-4f) Assert.AreEqual(-1, r, "gone from the impact" + at);
                else if (t < 0.10f * k - 1e-4f) Assert.AreEqual(-1, r, "none during the cast" + at);
                else
                {
                    int expected = t < 0.16f * k - 1e-4f ? 1 : 2;
                    if (Math.Abs(t - 0.16f * k) > 2e-3f) Assert.AreEqual(expected, r, "radius" + at);
                    Assert.AreEqual(hero, rig.Board.BurstRingCentre, "around the user's cell");
                    Assert.AreEqual(light.r, rig.Board.BurstRingColour.r);
                    Assert.AreEqual(light.g, rig.Board.BurstRingColour.g);
                    Assert.AreEqual(light.b, rig.Board.BurstRingColour.b);
                    if (r == 1 && !sawOne)
                    {
                        sawOne = true;
                        Color32[] px = rig.Board.ComposeRegion(new RectInt(3 * 16, -17, 2, 1), BoardLayers.Fog);   // cell (3,1): its top-left ap and the next
                        Assert.IsTrue(px[0].r == light.r && px[0].g == light.g && px[0].b == light.b, "the ring is drawn on the board");
                        px = rig.Board.ComposeRegion(new RectInt(3 * 16 + 1, -18, 1, 1), BoardLayers.Fog);
                        Assert.IsFalse(px[0].r == light.r && px[0].g == light.g && px[0].b == light.b, "1 ap wide: not inside");
                    }
                    if (r == 2) sawTwo = true;
                }
                rig.Frame(0.01f);
            }
            Assert.IsTrue(sawOne, "radius 1 was shown");
            Assert.IsTrue(sawTwo, "radius 2 was shown");
            Assert.Greater(impacts, 0, "premise: the impact");
            Assert.AreEqual(-1, rig.Board.BurstRingRadius, "no ring after the clip");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-17 대체 표현 cast (P-16 "없으면 1 ap 떠오름 + 속성 색 외곽선 1 ap", review 060 M-3): the hero has no cast picture, so while
        /// it casts crackle_ring it is lifted with a 1 ap outline in its light element colour (fire) — the outline colour is drawn
        /// next to the body on the board; after the clip there is no outline.
        /// </summary>
        [Test]
        public void P17_TheCastFallbackOutline()
        {
            FxRig rig = FxRig.Start(Ring, clipLessArt: true);   // the fallback is checked whatever clips the shipped art has (063)
            int hero = rig.Session.World.Hero.Id;
            Assert.IsFalse(rig.App.Services.Sprites.Library.TryGet("creature_sparknut_cast", out _), "premise: no cast picture");
            Assert.IsFalse(rig.Board.CastOutlineShown(hero), "no outline at rest");
            rig.Press(GameKey.Alpha1);
            rig.Press(GameKey.Alpha1);
            Assert.AreEqual("burst", rig.Player.Current?.Kind, "premise: the burst clip");
            rig.Frame(0.05f);
            Assert.AreEqual("cast", rig.Board.CurrentClip(hero), "premise: casting");
            Assert.IsTrue(rig.Board.CastOutlineShown(hero), "the outline while lifted");
            Color32 light = rig.Board.ElementLight(rig.Session.World.Hero.ElementId);
            Color32? colour = rig.Board.CastOutlineColour(hero);
            Assert.IsTrue(colour.HasValue);
            Assert.AreEqual(light.r, colour.Value.r);
            Assert.AreEqual(light.g, colour.Value.g);
            Assert.AreEqual(light.b, colour.Value.b);
            Assert.Greater(OutlinePixels(rig, hero, light), 0, "drawn: outline-coloured pixels around the body");
            rig.Settle();
            Assert.IsFalse(rig.Board.CastOutlineShown(hero), "no outline after the clip");
            Assert.AreEqual(0, OutlinePixels(rig, hero, light), "drawn: none after the clip");
            rig.AssertRulesUnchanged();
        }

        /// <summary>Pixels of exactly <paramref name="c"/> in the 20×20 ap around a creature's picture (particles cleared first), under the
        /// P-48 light above the fog.</summary>
        private static int OutlinePixels(FxRig rig, int id, Color32 c)
        {
            rig.Board.Particles.Clear();
            Vector2 centre = rig.Board.SpriteCenter(id) + new Vector2(0f, rig.Board.LiftOf(id) / 16f);   // P-49 lift (066)
            Color32[] px = rig.Board.ComposeRegion(new RectInt(Mathf.RoundToInt(centre.x * 16f) - 10, Mathf.RoundToInt(centre.y * 16f) - 10, 20, 20), BoardLayers.Fog);
            int n = 0;
            foreach (Color32 p in px)
            {
                if (p.r == c.r && p.g == c.g && p.b == c.b) n++;
            }
            return n;
        }

        /// <summary>
        /// P-16 AC-04: only the visible Area cells are tinted; at the impact + 0.125 s the tint alpha is 0.25 (±0.02). A wild
        /// stormjelly at (6,3) uses crackle_ring (r2) on the hero at (4,3); the wall at (5,1)–(5,2) hides cells it sees (above it)
        /// from the hero.
        /// </summary>
        [Test]
        public void P16_AC04_OnlyVisibleCellsAreTinted()
        {
            FxRig rig = FxRig.Start(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 6);
                b.Wall((5, 1), (5, 2));
                b.Hero("sparknut", 5, 4, 3).Stats(200, null, null, null);
                b.Put("stormjelly", 12, Side.Wild, 6, 3).Moves("crackle_ring").Ai(WildAiState.Hunting).Next(0.5);
                b.Roll(1, 100, 100);
                return b;
            });
            int impacts = 0;
            rig.Player.Impact += c => impacts++;
            rig.Press(GameKey.Space);
            MoveUsedEvent used = FxRig.First<MoveUsedEvent>(rig.Session.LastResult, m => m.MoveId == "crackle_ring");
            Assert.IsNotNull(used, "premise: the wild used crackle_ring");
            for (int i = 0; i < 400 && impacts == 0; i++) rig.Frame(0.005f);
            Assert.Greater(impacts, 0, "premise: its impact");
            int visible = 0, hidden = 0;
            foreach (Pos p in used.Area)
            {
                bool seen = rig.Player.StepVisibility.CellVisible(p);
                if (seen)
                {
                    visible++;
                    Assert.Greater(rig.Board.TintAlphaAt(p), 0f, p + " (visible) is tinted");
                }
                else
                {
                    hidden++;
                    Assert.AreEqual(0f, rig.Board.TintAlphaAt(p), p + " (not visible) is not tinted");
                }
            }
            Assert.Greater(visible, 0, "premise: visible area cells");
            Assert.Greater(hidden, 0, "premise: some area cells are not visible");
            Pos probe = default;
            foreach (Pos p in used.Area)
            {
                if (rig.Player.StepVisibility.CellVisible(p)) probe = p;
            }
            for (int i = 0; i < 25; i++) rig.Frame(0.005f);
            Assert.AreEqual(0.25f, rig.Board.TintAlphaAt(probe), 0.02f, "impact + 0.125 s: 0.25");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }
    }
}
