using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// ShotTour scenes of the screens (AD-25, IC-18 "title·starter·game·result"), registered after P12's "board". Fixed set-ups
    /// (CODING_CONVENTION §1.2: Runtime may use Core <c>Testing</c> only in ShotPose.Prepare — the methods below are only used as
    /// ShotPose.Prepare — hence internal, with private Prepare methods, review 016 W-6): the game scene is a generated
    /// floor 1 (<c>ScenarioBuilder.FromNewRun</c>, seed 1, first starter) on a memory store; the result scene is a 퐁당이 with
    /// HP 1 and burn 3 that waits until the burn tick ends the run (F-001 AC-11 set-up), attached with <c>AttachHost</c>.
    /// The real save store is never touched by the game/result scenes.
    /// </summary>
    internal static class ScreenPoses
    {
        public const string Title = "title";
        public const string Starter = "starter";
        public const string Game = "game";
        public const string Result = "result";

        /// <summary>062 (P-25 AC-05): the victory screen of a won run (end state).</summary>
        public const string Victory = "victory";

        /// <summary>Seed of the fixed scenes.</summary>
        public const uint Seed = 1;

        public static void Register(AppServices s, ScreenFlow flow)
        {
            s.ShotPoses.Add(new ShotPose(Title, app => flow.ShowTitle()));
            s.ShotPoses.Add(new ShotPose(Starter, app => flow.ShowStarter()));
            s.ShotPoses.Add(new ShotPose(Game, PrepareGame));
            s.ShotPoses.Add(new ShotPose(Result, PrepareResult));
            s.ShotPoses.Add(new ShotPose(Victory, PrepareVictory));
        }

        /// <summary>Game scene: generated floor 1 of seed 1 with the first starter (no content → nothing).</summary>
        private static void PrepareGame(GameApp app)
        {
            ContentDb db = app.Services.Content;
            if (db == null || db.Starters.Count == 0) return;
            GameSession session = ScenarioBuilder.FromNewRun(db, Seed, db.Starters[0].Id).Build();
            app.AttachHost(GameHost.Attach(session, new MemorySaveStore()));
        }

        /// <summary>Result scene: the F-001 AC-11 defeat (퐁당이 HP 1, burn 3, Wait until the run ended; at most 6 waits).</summary>
        private static void PrepareResult(GameApp app)
        {
            ContentDb db = app.Services.Content;
            if (db == null) return;
            GameSession session = EndedRun(db);
            app.AttachHost(GameHost.Attach(session, new MemorySaveStore()));
        }

        /// <summary>Victory scene (062): floor 10, 화롯다람쥐 Lv 30 with a 퐁당이 ally strikes a phase-2 벼락종게 with HP 1 (hit roll) —
        /// the won run attached, so the victory screen shows its end state. Not won (content changed) → nothing.</summary>
        private static void PrepareVictory(GameApp app)
        {
            ContentDb db = app.Services.Content;
            if (db == null) return;
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7).Floor(10);
            b.Seed(Seed);
            b.Hero("hearthtail", 30, 5, 4);
            b.Put("puddlit", 10, SpiritDepths.Core.Events.Side.Ally, 3, 5).Next(100);
            b.Put("bellcrab", 1, SpiritDepths.Core.Events.Side.Wild, 5, 3).Hp(1).Phase(2).Ai(SpiritDepths.Core.Events.WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            GameSession session = b.Build();
            session.Submit(Command.Move(SpiritDepths.Core.Util.Dir.N));
            if (!session.World.Run.Ended) return;
            app.AttachHost(GameHost.Attach(session, new MemorySaveStore()));
        }

        /// <summary>The F-001 AC-11 set-up: 7×5 known room, 퐁당이 Lv 1 HP 1 with burn 3 at (3,3), seed <see cref="Seed"/>; waits until
        /// the run ended (burn tick at time 1, R-009 — fire is immune, so the hero is a water starter, C-03).</summary>
        private static GameSession EndedRun(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(7, 5);
            b.Seed(Seed);
            b.Hero("puddlit", 1, 3, 3).Hp(1).Status("burn", 3);
            GameSession session = b.Build();
            for (int i = 0; i < 6 && !session.World.Run.Ended; i++) session.Submit(Command.Wait());
            return session;
        }
    }
}
