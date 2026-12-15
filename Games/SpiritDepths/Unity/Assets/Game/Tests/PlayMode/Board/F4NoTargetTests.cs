using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-068 — 074 design change H-2 (F-024 집중 row, F-028 AC-21 (g1)/(g2)/(g3), CONTENT §16.7): F4 with no attack target
    /// always shows "노릴 대상이 없다." and plays one sfx_reject, sends no Core command, takes no time and logs nothing, keeps the
    /// resume slot; the next command clears the line. And 074 L-4 (F-028 AC-22): a rejected new Approach / Travel (Icebound)
    /// keeps the resume tag on screen with the reject line (the state half is Fix059Tests.BUG059_1_…KeepsTheStoredTravel).
    /// Every test that plays commands ends with the CODING_CONVENTION §4 rules-unchanged check.
    /// </summary>
    public class F4NoTargetTests
    {
        private const string NoTargetLine = "노릴 대상이 없다.";
        private const string IceboundLine = "꽁꽁 얼어서 움직일 수 없다.";

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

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

        private static bool TagShown(GameApp app, string name)
        {
            UiItem it = app.Services.Ui.Find(name);
            return it != null && it.Visible;
        }

        /// <summary>F4 with no attack target, then the shared (g) checks: the line in the log's place, one sfx_reject, no command, the
        /// same World.Now and log count, no focus.</summary>
        private static void PressF4AndAssertRejected(GameApp app, GameSession s)
        {
            InputRouter r = app.Services.Router;
            r.Target.Refresh(s.World);
            Assert.IsFalse(r.Target.Id.HasValue, "premise: no attack target");
            GameTime now = s.World.Now;
            int logLines = s.World.Log.Lines.Count;
            int commands = AppRig.Commands(app);
            int rejects = app.Services.Sound.PlayCount(InputRouter.SfxReject);
            int stepsFinished = app.Services.Player.StepsFinished, clipsStarted = app.Services.Player.ClipsStarted;
            Command pending = r.Resume.Pending;

            Key(app, GameKey.F4);

            Assert.AreEqual(NoTargetLine, app.Services.Notices.Current, "the NoTarget line");
            Assert.AreEqual(Texts.Reject(RejectReason.NoTarget), NoTargetLine, "CONTENT §16.7 literal");
            Assert.IsTrue(app.Services.Notices.IsReject, "a reject line");
            Assert.AreEqual(rejects + 1, app.Services.Sound.PlayCount("sfx_reject"), "exactly one sfx_reject");
            Assert.AreEqual(commands, AppRig.Commands(app), "no Core command");
            Assert.AreEqual(now, s.World.Now, "World.Now unchanged");
            Assert.AreEqual(logLines, s.World.Log.Lines.Count, "World.Log count unchanged");
            Assert.IsNull(s.World.Party.FocusId, "no focus");
            Assert.AreEqual(stepsFinished, app.Services.Player.StepsFinished, "IC-21m: no step played");
            Assert.AreEqual(clipsStarted, app.Services.Player.ClipsStarted, "IC-21m: no clip played");
            Assert.AreSame(pending, r.Resume.Pending, "IC-21m: the resume slot is unchanged");
            if (AppRig.ScreensInstalled(app))
            {
                string[] log = app.Services.Ui.Find("hud-log").Text.Split('\n');
                Assert.AreEqual(NoTargetLine, log[log.Length - 1], "the bottom line of the log's place");
            }
        }

        /// <summary>(g1): Room*(9,9), hero sparknut (1,1), ally clodpup (2,2), no wild, no move used → F4 → the line, one sfx_reject, no
        /// command, time and log unchanged, no focus. Then Space (Wait) clears the line.</summary>
        [Test]
        public void F028_AC21_g1_F4WithNoTargetAndNoLastTarget()
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var sb = new ScenarioBuilder(db);
                sb.RoomKnown(9, 9);
                sb.Hero("sparknut", 1, 1, 1);
                sb.Put("clodpup", 1, Side.Ally, 2, 2);
                return sb;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            app.ProcessFrame(InputFrame.None, 0f);

            PressF4AndAssertRejected(app, s);

            Key(app, GameKey.Space);
            Assert.AreNotEqual(NoTargetLine, app.Services.Notices.Current, "the next command clears the line");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Wait());
        }

        /// <summary>(g2): the hero's last target is a wild that is no longer in sight. C clodpup (4,1) sleeping, Next 100, HP 30; key 1
        /// twice → spark_flick on C (Core's last target = C). The AC moves C to (9,9) with the test tool; the PlayMode assembly has no
        /// move hook (SessionTestHooks has Remove, not Move; Creature.Pos is internal), so C is removed silently instead — what the AC
        /// checks is the same: no visible wild, no attack target, F4 → the (g1) result. Then Space clears the line.</summary>
        [Test]
        public void F028_AC21_g2_F4WithALastTargetOutOfSight()
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db, out PutSpec c)
            {
                var sb = new ScenarioBuilder(db);
                sb.RoomKnown(9, 9);
                sb.Hero("sparknut", 1, 1, 1);
                sb.Put("clodpup", 1, Side.Ally, 2, 2);
                c = sb.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100).Stats(30, null, null, null).Hp(30);
                return sb;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app), out PutSpec wc));
            app.ProcessFrame(InputFrame.None, 0f);
            Key(app, GameKey.Alpha1);
            Key(app, GameKey.Alpha1);
            Assert.AreEqual(CommandKind.UseMove, app.Services.Router.LastIssued.Kind, "premise: spark_flick used");
            Assert.IsTrue(s.LastResult.Accepted, "premise: accepted");
            Assert.IsNotNull(s.World.Get(wc.Id), "premise: C is still standing (HP 30)");
            Command flick = app.Services.Router.LastIssued;

            s.Testing.Remove(wc.Id);
            PressF4AndAssertRejected(app, s);

            Key(app, GameKey.Space);
            Assert.AreNotEqual(NoTargetLine, app.Services.Notices.Current, "the next command clears the line");

            GameSession core = Scenario(AppRig.Db(app), out PutSpec bc).Build();
            core.Submit(flick);
            core.Testing.Remove(bc.Id);
            core.Submit(Command.Wait());
            Assert.AreEqual(core.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>F-028 AC-22 base: Room*(15,3), hero (1,2), frostcap (13,2) sleeping, Next 100.</summary>
        private static ScenarioBuilder Ac22(ContentDb db, out PutSpec hero, out PutSpec cap)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(15, 3);
            hero = b.Hero("sparknut", 1, 1, 2);
            cap = b.Put("frostcap", 1, Side.Wild, 13, 2).Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        /// <summary>Travel((15,2)) stops at (5,2) on condition 1 and the resume tag shows.</summary>
        private static Command TravelUntilStopped(GameApp app, GameSession s)
        {
            InputRouter r = app.Services.Router;
            AppRig.ClickCell(app, new Pos(15, 2));
            Command travel = r.LastIssued;
            Assert.AreEqual(CommandKind.Travel, travel.Kind, "premise: Travel");
            Drive(app);
            app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "premise: condition 1 at (5,2)");
            Assert.AreSame(travel, r.Resume.Pending, "premise: stored");
            if (AppRig.ScreensInstalled(app)) Assert.IsTrue(TagShown(app, UiNames.HudTagResume), "premise: the resume tag shows");
            return travel;
        }

        /// <summary>(g3) (074 R2-3): the AC-22 travel stops at (5,2), the resume tag shows; the frostcap is removed (no visible wild) →
        /// F4 → the (g1) result, and the resume tag still shows (the slot is kept).</summary>
        [Test]
        public void F028_AC21_g3_F4RejectKeepsTheResumeTag()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac22(AppRig.Db(app), out _, out PutSpec cap));
            Command travel = TravelUntilStopped(app, s);

            s.Testing.Remove(cap.Id);
            PressF4AndAssertRejected(app, s);
            app.ProcessFrame(InputFrame.None, 0.05f);

            Assert.AreSame(travel, app.Services.Router.Resume.Pending, "the resume slot is kept");
            if (AppRig.ScreensInstalled(app)) Assert.IsTrue(TagShown(app, UiNames.HudTagResume), "the resume tag still shows");

            GameSession core = Ac22(AppRig.Db(app), out _, out PutSpec bc).Build();
            core.Submit(travel);
            if (core.State == SessionState.AutoActive) core.RunAuto();
            core.Testing.Remove(bc.Id);
            Assert.AreEqual(core.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>074 L-4 (F-028 AC-22): with a stored Travel and the hero icebound 3, Q (Approach to the frostcap) or a click on (10,2)
        /// (Travel) is rejected as Icebound → the reject line "꽁꽁 얼어서 움직일 수 없다.", one sfx_reject, the same time, and the resume
        /// tag still shows.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void L4_ARejectedNewApproachOrTravelKeepsTheResumeTag(bool byQ)
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac22(AppRig.Db(app), out PutSpec hero, out _));
            InputRouter r = app.Services.Router;
            Command travel = TravelUntilStopped(app, s);

            s.Testing.ApplyAt(0, hero.Id, "icebound", 3);
            Key(app, GameKey.Space);
            Assert.IsTrue(s.World.Hero.HasStatus("icebound"), "premise: the hero is icebound");
            GameTime now = s.World.Now;
            int rejects = app.Services.Sound.PlayCount("sfx_reject");

            if (byQ) Key(app, GameKey.Q);
            else
            {
                AppRig.ClickCell(app, new Pos(10, 2));
                Drive(app);
            }
            Command fresh = r.LastIssued;
            Assert.AreEqual(byQ ? CommandKind.Approach : CommandKind.Travel, fresh.Kind, "premise: the new command");
            Assert.IsFalse(s.LastResult.Accepted, "premise: rejected");
            Assert.AreEqual(RejectReason.Icebound, s.LastResult.Reject, "premise: as Icebound");
            Assert.AreEqual(IceboundLine, app.Services.Notices.Current, "the reject line");
            Assert.AreEqual(rejects + 1, app.Services.Sound.PlayCount("sfx_reject"), "one sfx_reject");
            Assert.AreEqual(now, s.World.Now, "the time is unchanged");
            app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.AreSame(travel, r.Resume.Pending, "the slot is kept");
            if (AppRig.ScreensInstalled(app)) Assert.IsTrue(TagShown(app, UiNames.HudTagResume), "the resume tag still shows");

            GameSession core = Ac22(AppRig.Db(app), out PutSpec bh, out _).Build();
            core.Submit(travel);
            if (core.State == SessionState.AutoActive) core.RunAuto();
            core.Testing.ApplyAt(0, bh.Id, "icebound", 3);
            core.Submit(Command.Wait());
            core.Submit(fresh);
            Assert.AreEqual(core.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }
    }
}
