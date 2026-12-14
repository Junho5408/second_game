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
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-060 fixes from 059: review 059 W-2 (no stairs hint on a result that ended the run, R-031 ②) and QA BUG-059-1
    /// (a rejected new Travel / Approach keeps the stored Travel; R resends it). State-only assertions (review 057 N-3).
    /// </summary>
    public class Fix059Tests
    {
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

        private static bool Has(StepResult r, EventKind k)
        {
            foreach (GameEvent e in r.Events)
            {
                if (e.Kind == k) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ review 059 W-2

        /// <summary>
        /// Review 059 W-2 (R-031 ② "런이 끝나지 않았으면"): the hero (HP 1) steps onto the stairs with D and a hunting wild knocks it
        /// out in the same result → the run ended, and the stairs hint is not the notice line. Control: the same step with a sleeping
        /// wild shows the hint (so the hint really is suppressed by the run end).
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void W2_NoStairsHintWhenTheHeroDiesOnArrival(bool hunting)
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(7, 3);
            b.Stairs(2, 2);
            b.Hero("sparknut", 1, 1, 2).Hp(1);
            PutSpec wild = b.Put("clodpup", 5, Side.Wild, 3, 2).Moves();
            if (hunting) wild.Ai(WildAiState.Hunting).Next(0.5);
            else wild.Ai(WildAiState.Sleeping).Next(100);
            b.Roll(1, 100, 1, 100);
            GameSession s = AppRig.Attach(app, b);
            string hint = app.Services.Keys.Format(InputRouter.StairsHintText);

            Key(app, GameKey.D);

            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "premise: the hero stepped onto the stairs");
            if (hunting)
            {
                Assert.IsTrue(Has(s.LastResult, EventKind.RunEnded), "premise: the wild ended the run in the same result");
                Assert.AreEqual(SessionState.RunEnded, s.State);
                Assert.AreNotEqual(hint, app.Services.Notices.Current, "no stairs hint on a run-ending result");
            }
            else
            {
                Assert.AreEqual(hint, app.Services.Notices.Current, "control: the hint without a run end");
            }
        }

        // ------------------------------------------------------------------ QA BUG-059-1

        private static ScenarioBuilder Ac22(ContentDb db, out PutSpec hero, out PutSpec cap)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(15, 3);
            hero = b.Hero("sparknut", 1, 1, 2);
            cap = b.Put("frostcap", 1, Side.Wild, 13, 2).Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        /// <summary>
        /// QA 059 §4 BUG-059-1 (F-028 "주인공 칸을 바꾸는 새 이동 명령"만 비움, IC-21d "그대로: 거부된 명령"): a Travel stored at (5,2), the
        /// hero icebound (ApplyAt + one wait); Q (Approach to the frostcap) and a click on (10,2) (Travel) are both rejected as
        /// Icebound → the stored Travel stays; R sends that stored Travel.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void BUG059_1_ARejectedNewTravelOrApproachKeepsTheStoredTravel(bool byQ)
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac22(AppRig.Db(app), out PutSpec hero, out PutSpec cap));
            InputRouter r = app.Services.Router;
            AppRig.ClickCell(app, new Pos(15, 2));
            Command travel = r.LastIssued;
            Assert.AreEqual(CommandKind.Travel, travel.Kind, "premise: Travel");
            Drive(app);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "premise: condition 1 at (5,2)");
            Assert.AreSame(travel, r.Resume.Pending, "premise: stored");

            s.Testing.ApplyAt(0, hero.Id, "icebound", 3);
            Key(app, GameKey.Space);
            Assert.IsTrue(s.World.Hero.HasStatus("icebound"), "premise: the hero is icebound");
            Assert.AreSame(travel, r.Resume.Pending, "premise: a wait keeps the slot");

            if (byQ) Key(app, GameKey.Q);
            else
            {
                AppRig.ClickCell(app, new Pos(10, 2));
                Drive(app);
            }
            Command fresh = r.LastIssued;
            Assert.AreEqual(byQ ? CommandKind.Approach : CommandKind.Travel, fresh.Kind, "premise: the new command");
            Assert.AreNotSame(travel, fresh);
            Assert.IsFalse(s.LastResult.Accepted, "premise: rejected");
            Assert.AreEqual(RejectReason.Icebound, s.LastResult.Reject, "premise: as Icebound");
            Assert.AreSame(travel, r.Resume.Pending, "the stored Travel stays after a rejected new command");

            Key(app, GameKey.R);
            Assert.AreSame(travel, r.LastIssued, "R resends the stored Travel");
        }
    }
}
