using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// ShotTour scenes of the board (IC-21j, PRESENTATION §0.4). Like the window and screen poses they build fixed set-ups on a memory
    /// store (CODING_CONVENTION §1.2: Core <c>Testing</c> only inside a ShotPose's Prepare). 060:
    /// <list type="bullet">
    /// <item>"creature_clips" (P-17 AC-05): a known 13×5 room, the hero 불씨톨 and five sleeping 불씨톨 in a row, each held at the
    /// middle frame of one clip — idle, run, attack, cast, faint (the generated fallbacks while the creature art has no clips, 063
    /// draws them).</item>
    /// </list>
    /// 064 and 066 add their scenes here. The real save store is never touched.
    /// </summary>
    internal static class BoardPoses
    {
        public const string CreatureClips = "creature_clips";

        /// <summary>Seed of the fixed scenes.</summary>
        public const uint Seed = 1;

        /// <summary>The held clips (name, length in seconds at normal speed) — "idle" holds nothing.</summary>
        private static readonly (string Clip, float Seconds)[] Clips =
        {
            ("idle", 0f), ("run", EventPlayer.MoveSeconds), ("attack", ClipPlanner.MeleeSeconds), ("cast", ClipPlanner.BurstCast),
            ("faint", ClipPlanner.FaintSeconds),
        };

        public static void Register(AppServices s)
        {
            s.ShotPoses.Add(new ShotPose(CreatureClips, PrepareCreatureClips));
        }

        private static void PrepareCreatureClips(GameApp app)
        {
            ContentDb db = app.Services.Content;
            if (db == null) return;
            var b = new ScenarioBuilder(db);
            b.RoomKnown(13, 5);
            b.Seed(Seed);
            b.Hero("sparknut", 5, 7, 4);   // in the middle: all five are in sight
            var ids = new PutSpec[Clips.Length];
            for (int i = 0; i < Clips.Length; i++) ids[i] = b.Put("sparknut", 5, Side.Wild, 3 + 2 * i, 2).Ai(WildAiState.Sleeping).Next(100);
            app.AttachHost(GameHost.Attach(b.Build(), new MemorySaveStore()));
            app.Services.Player.FinishAll();
            BoardView board = app.Services.Board;
            for (int i = 0; i < Clips.Length; i++)
            {
                if (Clips[i].Seconds <= 0f) continue;
                board.HoldCreatureClip(ids[i].Id, Clips[i].Clip, Clips[i].Seconds, Clips[i].Seconds / 2f);
            }
            app.Services.Ui.Refresh();
        }
    }
}
