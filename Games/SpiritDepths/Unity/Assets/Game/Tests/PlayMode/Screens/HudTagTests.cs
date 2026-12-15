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
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// P-57 edge tags (SPIRITDEPTHS-067) and the tag parts of F-028 AC-21..23 / AC-26 (review 057 N-3: tag visibility and tag clicks
    /// asserted on the HUD items). 1280×720 (U 2, virtual 640×360): slot k at up (610, 306 − 24k, 26, 22). Tags are read from the
    /// UiRoot items (names <c>hud-tag-*</c>) and <see cref="HudTags.Shown"/>. Every test that plays commands ends with the
    /// CODING_CONVENTION §4 rules-unchanged check.
    /// </summary>
    public class HudTagTests
    {
        private const int W = 1280, H = 720, U = 2;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static GameApp Boot()
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(W, H);
            return app;
        }

        private static UiItem Find(GameApp app, string name) => app.Services.Ui.Find(name);

        private static HudLayer Hud(GameApp app)
        {
            foreach (IUiLayer l in app.Services.Ui.Layers)
            {
                if (l is HudLayer h) return h;
            }
            return null;
        }

        private static IReadOnlyList<string> Shown(GameApp app) => Hud(app).Tags.Shown;

        private static void Frames(GameApp app, float seconds, float dt = 0.05f)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += dt) app.ProcessFrame(InputFrame.None, dt);
        }

        /// <summary>Frames until the playback, the buffer and any automatic action are over.</summary>
        private static void Drive(GameApp app, float dt = 0.05f, int max = 2000)
        {
            GameSession s = app.Services.Host?.Session;
            for (int i = 0; i < max; i++)
            {
                bool busy = app.IsPlaying || app.Services.Router.Buffer.HasValue || app.Services.Router.AutoPhase ||
                            (s != null && s.State == SessionState.AutoActive);
                if (!busy) return;
                app.ProcessFrame(InputFrame.None, dt);
            }
        }

        private static void Key(GameApp app, GameKey k)
        {
            app.ProcessFrame(InputFrame.Key(k), 0f);
            Drive(app);
        }

        private static void AssertRulesUnchanged(GameSession played, ScenarioBuilder bare, params Command[] commands)
        {
            GameSession core = bare.Build();
            foreach (Command c in commands)
            {
                core.Submit(c);
                if (core.State == SessionState.AutoActive) core.RunAuto();
            }
            Assert.AreEqual(core.Fingerprint(), played.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>The screen rectangle of slot k (P-60 / P-57).</summary>
        private static Rect Slot(int k)
        {
            RectInt r = UiLayout.TagSlotUp(W, H, k);
            return new Rect(r.x * U, r.y * U, r.width * U, r.height * U);
        }

        /// <summary>F-028 AC-21 base: Room*(9,9), hero (1,1), wild A (4,1), wild B (1,5) — both asleep, Next 100, both seen.</summary>
        private static ScenarioBuilder Ac21(ContentDb db, out PutSpec a, out PutSpec b)
        {
            var sb = new ScenarioBuilder(db);
            sb.RoomKnown(9, 9);
            sb.Hero("sparknut", 1, 1, 1);
            a = sb.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100);
            b = sb.Put("clodpup", 1, Side.Wild, 1, 5).Ai(WildAiState.Sleeping).Next(100);
            return sb;
        }

        /// <summary>
        /// P-57 AC-01 + F-028 AC-21 (a) tag part: at the start the danger tag shows "2" and the attack tag A's picture; 0.15 s later both
        /// are all the way in (x = 610 up); the danger tag is above the attack tag (bottom-up order resume, stairs, loot, attack, danger —
        /// here slots 0 and 1). The wilds leave the sight (test hook removes them) → 0.15 s later no danger / attack tag and no target
        /// marker.
        /// </summary>
        [Test]
        public void P57_AC01_DangerAndAttackTagsSlideInAndOut()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out PutSpec a, out PutSpec b));
            app.ProcessFrame(InputFrame.None, 0f);
            CollectionAssert.AreEqual(new[] { UiNames.HudTagAttack, UiNames.HudTagDanger }, Shown(app));
            Assert.AreEqual("2", Find(app, UiNames.HudTagCount).Text, "two wilds in sight");
            Assert.IsTrue(app.Services.PixelText.Owns(Find(app, UiNames.HudTagCount).Sprite), "a 2 up pixel number");
            UiItem attackIcon = Find(app, UiNames.HudTagIcon(UiNames.HudTagAttack));
            Assert.AreEqual(a.Id.ToString(), attackIcon.Text, "A's picture");
            Assert.AreEqual(SpriteKeys.Creature("clodpup"), attackIcon.SpriteKey);
            Assert.Greater(Find(app, UiNames.HudTagDanger).Rect.x, Slot(1).x, "sliding in from the right");

            Frames(app, 0.15f);
            UiItem danger = Find(app, UiNames.HudTagDanger), attack = Find(app, UiNames.HudTagAttack);
            Assert.AreEqual(Slot(0), attack.Rect, "attack: the lowest visible tag, all the way in");
            Assert.AreEqual(Slot(1), danger.Rect, "danger right above it");
            Assert.Less(danger.Rect.y, attack.Rect.y, "danger is above attack");
            Assert.IsNotNull(danger.Tooltip);
            StringAssert.Contains("Tab", danger.Tooltip, "the bound key in the tooltip");

            s.Testing.Remove(a.Id);
            s.Testing.Remove(b.Id);
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.IsNull(Find(app, UiNames.HudTagDanger), "hiding: no longer clickable");
            Frames(app, 0.15f);
            Assert.AreEqual(0, Shown(app).Count);
            Assert.IsNull(Find(app, UiNames.HudTagIcon(UiNames.HudTagAttack)), "gone after 0.15 s");
            Assert.IsNull(Find(app, UiNames.HudTagIcon(UiNames.HudTagDanger)));
            Assert.IsNull(app.Services.Board.TargetMarkerId, "and the target marker");

            GameSession bare = Ac21(AppRig.Db(app), out PutSpec a2, out PutSpec b2).Build();
            bare.Testing.Remove(a2.Id);
            bare.Testing.Remove(b2.Id);
            Assert.AreEqual(bare.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>
        /// P-57 AC-02 (the 1280×720 half; the zoom-step-3 camera half is 068's P-65) + F-028 AC-21 (b) tag part: a click on the danger
        /// tag = the bound NextTarget action through SubmitRaw → in that frame the attack target is B, the marker on B and the attack
        /// tag's picture B (it flashes white 0.10 s); B is inside the safe area so the camera does not look away. <c>sfx_ui_click</c>.
        /// Tab and the tag click are no commands.
        /// </summary>
        [Test]
        public void P57_AC02_ADangerTagClickPicksTheNextTarget()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out PutSpec a, out PutSpec b));
            Frames(app, 0.2f);
            string before = s.Fingerprint();
            int clicks = app.Services.Sound.PlayCount(UiSounds.Click);
            Assert.IsTrue(app.Services.Ui.Click(UiNames.HudTagDanger));
            Assert.AreEqual(b.Id, app.Services.Router.Target.Id, "the click picked B at once");
            Assert.AreEqual(clicks + 1, app.Services.Sound.PlayCount(UiSounds.Click), "sfx_ui_click");
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(b.Id, app.Services.Board.TargetMarkerId, "the marker on B");
            Assert.AreEqual(b.Id.ToString(), Find(app, UiNames.HudTagIcon(UiNames.HudTagAttack)).Text, "the attack tag shows B");
            Assert.IsFalse(app.Services.Camera.Looking, "B is inside the safe area: the camera stays");

            app.ProcessFrame(InputFrame.Key(GameKey.Tab), 0f);
            Assert.AreEqual(a.Id, app.Services.Router.Target.Id, "Tab: back to A (wraps)");
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(a.Id.ToString(), Find(app, UiNames.HudTagIcon(UiNames.HudTagAttack)).Text, "the attack tag follows Tab");
            Assert.AreEqual(0, AppRig.Commands(app), "no command");
            Assert.AreEqual(before, s.Fingerprint(), "picking a target changed no rule state");
        }

        /// <summary>
        /// P-57 AC-03 (loot): an item pile on the hero's cell → the loot tag with the top stack's icon; its click = PickUp (G) → the item
        /// is in the bag and the tag slides out.
        /// </summary>
        [Test]
        public void P57_AC03_TheLootTagShowsTheTopStackAndPicksItUp()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 2, 1);
                b.Item(2, 1, "dew_heal");
                b.Item(2, 1, "glow_fruit");
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            Frames(app, 0.2f);
            CollectionAssert.AreEqual(new[] { UiNames.HudTagLoot }, Shown(app));
            Assert.AreEqual(Slot(0), Find(app, UiNames.HudTagLoot).Rect);
            string top = s.World.Floor.PileAt(s.World.Hero.Pos).Top.ItemId;
            Assert.AreEqual(top, Find(app, UiNames.HudTagIcon(UiNames.HudTagLoot)).Text, "the top stack's icon");
            Assert.AreEqual(ItemIcons.Key(s.World, top), Find(app, UiNames.HudTagIcon(UiNames.HudTagLoot)).SpriteKey);
            StringAssert.Contains("(G)", Find(app, UiNames.HudTagLoot).Tooltip);

            Assert.IsTrue(app.Services.Ui.Click(UiNames.HudTagLoot));
            Assert.AreEqual(CommandKind.PickUp, app.Services.Router.LastIssued.Kind, "the click is the PickUp action");
            Drive(app);
            Frames(app, 0.2f);
            string next = s.World.Floor.PileAt(s.World.Hero.Pos)?.Top?.ItemId;
            Assert.IsNotNull(next, "premise: one stack is left");
            Assert.AreNotEqual(top, next);
            Assert.AreEqual(next, Find(app, UiNames.HudTagIcon(UiNames.HudTagLoot)).Text, "the tag shows the new top stack");

            // review 067 W-5: the last pick-up empties the pile → the loot tag slides out to the right in 0.15 s
            Assert.IsTrue(app.Services.Ui.Click(UiNames.HudTagLoot));
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.IsNull(s.World.Floor.PileAt(s.World.Hero.Pos)?.Top, "premise: the pile is gone");
            Assert.IsNull(Find(app, UiNames.HudTagLoot), "hiding: no longer clickable");
            app.ProcessFrame(InputFrame.None, 0.08f);
            UiItem sliding = Find(app, UiNames.HudTagIcon(UiNames.HudTagLoot));
            Assert.IsNotNull(sliding, "still drawn while it slides out");
            Assert.Greater(sliding.Rect.x, Slot(0).x + 5 * U, "moving out to the right (the icon rests 5 up into the tag)");
            Assert.AreEqual(Slot(0).y + 3 * U, sliding.Rect.y, 1e-3f, "on its row (the icon sits 3 up into the tag)");
            Drive(app);
            Frames(app, 0.2f);
            Assert.IsNull(Find(app, UiNames.HudTagIcon(UiNames.HudTagLoot)), "gone after 0.15 s");
            Assert.AreEqual(0, Shown(app).Count);
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.PickUp(), Command.PickUp());
        }

        /// <summary>
        /// P-57 AC-04, the bracket half (review 067 F-8): the attack target marker's gap g is 1..2 ap outside A's picture and changes
        /// between two frames 0.4 s apart (the 0.8 s pulse); it is on A. The hide / return half (aim cursor, Esc) is 059's
        /// <c>InputRuleRuntimeTests.F028_AC21_f</c>. The marker centre's absolute position is not asserted here (066 lifts it for P-49).
        /// </summary>
        [Test]
        public void P57_AC04_TheMarkerGapPulsesBetweenOneAndTwo()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out PutSpec a, out _));
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(a.Id, app.Services.Board.TargetMarkerId, "premise: the marker is on A");
            Assert.AreEqual(BoardView.MarkerGapNew, app.Services.Board.TargetMarkerGap, "a new target starts wide");
            Frames(app, 0.2f);
            int g1 = app.Services.Board.TargetMarkerGap;
            Frames(app, 0.4f);
            int g2 = app.Services.Board.TargetMarkerGap;
            Assert.That(g1, Is.InRange(BoardView.MarkerGapMin, BoardView.MarkerGapMax), "g at 0.2 s");
            Assert.That(g2, Is.InRange(BoardView.MarkerGapMin, BoardView.MarkerGapMax), "g at 0.6 s");
            Assert.AreEqual(1, BoardView.MarkerGapMin);
            Assert.AreEqual(2, BoardView.MarkerGapMax);
            Assert.AreNotEqual(g1, g2, "g changes between frames 0.4 s apart");
            Assert.AreEqual(a.Id, app.Services.Board.TargetMarkerId, "still on A");
            Assert.IsTrue(app.Services.Board.TargetMarkerCenter.HasValue);
            Assert.AreEqual(0, AppRig.Commands(app));
            AssertRulesUnchanged(s, Ac21(AppRig.Db(app), out _, out _));
        }

        /// <summary>
        /// P-57 AC-03 (stairs) + F-028 AC-23 tag part: a stairs click whose travel stops "arrived" on the stairs (a wild was seen) →
        /// the stairs tag is visible; its click goes down (Descend).
        /// </summary>
        [Test]
        public void F028_AC23_TheStairsTagAfterAStairsClickGoesDown()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Stairs(9, 3);
                b.Hero("sparknut", 1, 1, 3);
                b.Put("clodpup", 1, Side.Wild, 5, 1).Ai(WildAiState.Sleeping).Next(100);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            Assert.IsFalse(Contains(Shown(app), UiNames.HudTagStairs), "premise: not on the stairs");
            AppRig.ClickCell(app, new Pos(9, 3));
            Command travel = app.Services.Router.LastIssued;
            Drive(app);
            Frames(app, 0.2f);
            Assert.AreEqual(new Pos(9, 3), s.World.Hero.Pos, "premise: arrived, not gone down");
            Assert.IsTrue(Contains(Shown(app), UiNames.HudTagStairs), "the stairs tag");
            UiItem stairs = Find(app, UiNames.HudTagStairs);
            Assert.IsNotNull(stairs);
            StringAssert.Contains("Enter", stairs.Tooltip);
            Assert.IsTrue(app.Services.Ui.Click(UiNames.HudTagStairs));
            Drive(app);
            AppRig.Settle(app);
            Assert.AreEqual(2, s.World.Floor.Number, "the stairs tag click goes down");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), travel, Command.Descend());
        }

        /// <summary>F-028 AC-26 tag part: a key step onto the stairs → the stairs tag; a step off → it slides out.</summary>
        [Test]
        public void F028_AC26_AKeyStepOntoTheStairsShowsTheStairsTag()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Stairs(5, 2);
                b.Hero("sparknut", 1, 4, 2);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            Key(app, GameKey.D);
            Frames(app, 0.2f);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos);
            CollectionAssert.AreEqual(new[] { UiNames.HudTagStairs }, Shown(app));
            Assert.AreEqual(Slot(0), Find(app, UiNames.HudTagStairs).Rect);
            Key(app, GameKey.D);
            Frames(app, 0.2f);
            Assert.AreEqual(0, Shown(app).Count, "off the stairs");
            Assert.IsNull(Find(app, UiNames.HudTagStairs));
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Move(Dir.E, true), Command.Move(Dir.E, true));
        }

        /// <summary>
        /// P-57 AC-03 (resume) + F-028 AC-22 tag part: Travel((15,2)) stops at (5,2) (condition 1) → the resume tag is visible and is the
        /// lowest tag (under danger / attack); a right click and a wait keep it; its click = Resume (R) → the same Travel again; a step
        /// west clears the slot and the tag slides out.
        /// </summary>
        [Test]
        public void F028_AC22_TheResumeTagShowsWhileAResumeIsStored()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(15, 3);
                b.Hero("sparknut", 1, 1, 2);
                b.Put("frostcap", 1, Side.Wild, 13, 2).Ai(WildAiState.Sleeping).Next(100);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            AppRig.ClickCell(app, new Pos(15, 2));
            Command travel = app.Services.Router.LastIssued;
            Drive(app);
            Frames(app, 0.2f);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "premise: condition 1 at (5,2)");
            CollectionAssert.AreEqual(new[] { UiNames.HudTagResume, UiNames.HudTagAttack, UiNames.HudTagDanger }, Shown(app));
            Assert.AreEqual(Slot(0), Find(app, UiNames.HudTagResume).Rect, "resume is the lowest");
            Assert.AreEqual(Slot(2), Find(app, UiNames.HudTagDanger).Rect);
            StringAssert.Contains("(R)", Find(app, UiNames.HudTagResume).Tooltip);

            app.ProcessFrame(InputFrame.RightClickAt(new Pos(8, 2)), 0f);
            app.ProcessFrame(InputFrame.Key(GameKey.Escape), 0f);
            Key(app, GameKey.Space);
            Frames(app, 0.2f);
            Assert.IsTrue(Contains(Shown(app), UiNames.HudTagResume), "a right click and a wait keep it");

            Assert.IsTrue(app.Services.Ui.Click(UiNames.HudTagResume));
            Assert.AreSame(travel, app.Services.Router.LastIssued, "the tag click resumes the same Travel");
            Drive(app);
            Frames(app, 0.2f);
            Assert.AreEqual(12, s.World.Hero.Pos.X, "condition 2 next to the frostcap");
            Assert.IsTrue(Contains(Shown(app), UiNames.HudTagResume), "stored again");

            Key(app, GameKey.A);
            Frames(app, 0.2f);
            Assert.IsFalse(Contains(Shown(app), UiNames.HudTagResume), "a step clears it");
            Assert.IsNull(Find(app, UiNames.HudTagResume));
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), travel, Command.Wait(), travel, Command.Move(Dir.W, true));
        }

        /// <summary>
        /// P-57 AC-05: all five tags visible (hero stopped by condition 1 on the stairs with an item pile, a wild in sight, a resume
        /// stored) → the column is 118 up tall (slot 4 top to slot 0 bottom) inside "hud-tags", stacked bottom-up resume, stairs, loot,
        /// attack, danger, and no tag overlaps another HUD rectangle (P-60).
        /// </summary>
        [Test]
        public void P57_AC05_FiveTagsAre118UpAndOverlapNothing()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(15, 3);
                b.Stairs(5, 2);
                b.Item(5, 2, "glow_fruit");
                b.Hero("sparknut", 1, 1, 2);
                b.Put("frostcap", 1, Side.Wild, 13, 2).Ai(WildAiState.Sleeping).Next(100);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            AppRig.ClickCell(app, new Pos(15, 2));
            Command travel = app.Services.Router.LastIssued;
            Drive(app);
            Frames(app, 0.3f);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "premise: stopped on the stairs");
            Assert.IsNotNull(s.World.Floor.PileAt(s.World.Hero.Pos), "premise: the pile is still there");
            CollectionAssert.AreEqual(UiLayout.HudTagOrder, Shown(app), "all five, bottom-up in the fixed order");
            for (int k = 0; k < 5; k++) Assert.AreEqual(Slot(k), Find(app, UiLayout.HudTagOrder[k]).Rect, UiLayout.HudTagOrder[k]);
            float top = Find(app, UiNames.HudTagDanger).Rect.yMin, bottom = Find(app, UiNames.HudTagResume).Rect.yMax;
            Assert.AreEqual(118 * U, bottom - top, "118 up");
            Rect col = UiLayout.Hud(W, H)[UiNames.HudTags];
            Assert.AreEqual(top, col.yMin);
            Assert.AreEqual(bottom, col.yMax);
            foreach (KeyValuePair<string, Rect> e in UiLayout.Hud(W, H))
            {
                if (e.Key == UiNames.HudTags || e.Key.StartsWith(UiNames.HudTagPrefix, System.StringComparison.Ordinal)) continue;
                for (int k = 0; k < 5; k++)
                    Assert.IsFalse(Find(app, UiLayout.HudTagOrder[k]).Rect.Overlaps(e.Value), UiLayout.HudTagOrder[k] + " overlaps " + e.Key);
            }
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), travel);
        }

        private static bool Contains(IReadOnlyList<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == value) return true;
            }
            return false;
        }
    }
}
