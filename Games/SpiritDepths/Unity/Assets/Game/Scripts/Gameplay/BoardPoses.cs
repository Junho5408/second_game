using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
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
    /// <item>"creature_clips_all" (073, P-17 AC-05 / 063 AC-2 for every picture): see <see cref="PrepareCreatureClipsAll"/>.</item>
    /// </list>
    /// <item>"tall_grass" (064, P-37 AC-03): see <see cref="PrepareTallGrass"/>.</item>
    /// <item>"floor3", "floor7" (066, P-43 AC-05 / P-45 AC-02): see <see cref="PrepareFloor"/>.</item>
    /// The real save store is never touched.
    /// </summary>
    internal static class BoardPoses
    {
        public const string CreatureClips = "creature_clips";

        /// <summary>073: every creature picture on its attack strike frame and on its faint last frame.</summary>
        public const string CreatureClipsAll = "creature_clips_all";

        /// <summary>064: the hero on a tall-grass cell, an ally on the floor cell beside it (P-37 AC-03).</summary>
        public const string TallGrass = "tall_grass";

        /// <summary>066: the seeded start rooms of floor 3 (moss) and floor 7 (kiln) — walls, fog and region tiles (P-43 AC-05, P-45 AC-02).</summary>
        public const string Floor3 = "floor3", Floor7 = "floor7";

        /// <summary>"floor3" / "floor7": the run seed and starter, and the seconds the scene runs after the arrival (§0.4: 1.0 s after the card).</summary>
        public const uint FloorSeed = 7;

        public const string FloorStarter = "sparknut";

        public const float FloorSettleSeconds = 1.0f;

        /// <summary>"tall_grass": the hero's cell (tall grass) and the ally's (floor) in the 9×5 known room.</summary>
        public const int GrassHeroX = 4, GrassHeroY = 2, GrassAllyX = 5, GrassAllyY = 2;

        /// <summary>Seed of the fixed scenes.</summary>
        public const uint Seed = 1;

        /// <summary>"creature_clips_all": small species per row, and the room size (the hero stands in its middle cell).</summary>
        public const int AllPerRow = 7, AllRoom = 13;

        /// <summary>The held clips (name, length in seconds at normal speed) — "idle" holds nothing.</summary>
        private static readonly (string Clip, float Seconds)[] Clips =
        {
            ("idle", 0f), ("run", EventPlayer.MoveSeconds), ("attack", ClipPlanner.MeleeSeconds), ("cast", ClipPlanner.BurstCast),
            ("faint", ClipPlanner.FaintSeconds),
        };

        public static void Register(AppServices s)
        {
            // HoldsClips (073): the tour's FinishAll would end the held clips — before 073 the "creature_clips" shot showed idles.
            s.ShotPoses.Add(new ShotPose(CreatureClips, PrepareCreatureClips) { HoldsClips = true });
            s.ShotPoses.Add(new ShotPose(CreatureClipsAll, PrepareCreatureClipsAll) { HoldsClips = true });
            s.ShotPoses.Add(new ShotPose(TallGrass, PrepareTallGrass));   // no held clips: the tour's FinishAll changes nothing
            // 066: no held clips, no stage — the tour's FinishAll and fade wait change nothing (the ambient particles live on)
            s.ShotPoses.Add(new ShotPose(Floor3, app => PrepareFloor(app, 3)));
            s.ShotPoses.Add(new ShotPose(Floor7, app => PrepareFloor(app, 7)));
        }

        /// <summary>
        /// "tall_grass" (064, P-37 AC-03 — the eye check): a known 9×5 room, tall grass on the hero's cell (4, 2) and the cells left of
        /// it, the hero 불씨톨 on (4, 2) (its feet in the front leaves) and an ally 불씨톨 on the floor cell (5, 2) beside it (whole).
        /// </summary>
        private static void PrepareTallGrass(GameApp app)
        {
            ContentDb db = app.Services.Content;
            if (db == null) return;
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 5);
            b.Seed(Seed);
            b.Grass((GrassHeroX, GrassHeroY), (GrassHeroX - 1, GrassHeroY), (GrassHeroX - 2, GrassHeroY), (GrassHeroX - 1, GrassHeroY + 1));
            b.Hero("sparknut", 5, GrassHeroX, GrassHeroY);
            b.Put("sparknut", 5, Side.Ally, GrassAllyX, GrassAllyY);
            app.AttachHost(GameHost.Attach(b.Build(), new MemorySaveStore()));
            app.Services.Player.FinishAll();
            app.Services.Ui.Refresh();
        }

        /// <summary>
        /// "floor3" / "floor7" (066, §0.4): a real run (seed <see cref="FloorSeed"/>, starter 불씨톨) walked down to the floor, attached on a
        /// memory store; its arrival plays out and the board runs <see cref="FloorSettleSeconds"/> more (60 frames of 1/60 s — the halo,
        /// water and ambient particles move) — the start room with its raised walls, fog and region tiles (floor 3 moss, floor 7 kiln).
        /// </summary>
        private static void PrepareFloor(GameApp app, int floor)
        {
            ContentDb db = app.Services.Content;
            if (db == null) return;
            GameSession run = ScenarioBuilder.FromNewRun(db, FloorSeed, FloorStarter, floor).Build();
            app.AttachHost(GameHost.Attach(run, new MemorySaveStore()));
            app.Services.Player.FinishAll();
            const int frames = 60;
            for (int i = 0; i < frames; i++) app.ProcessFrame(InputFrame.None, FloorSettleSeconds / frames);
            app.Services.Ui.Refresh();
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

        /// <summary>
        /// "creature_clips_all" (073, review 063 W-1): a known <see cref="AllRoom"/>² room with the hero 불씨톨 in the middle cell
        /// (7, 7); every picture is within the R-004 sight radius (dx² + dy² ≤ 72), so all are drawn. Sleeping wilds, all facing right
        /// (the drawn direction, P-05), held still:
        /// <list type="bullet">
        /// <item>top half — the <b>attack strike frame</b> (attack frame 1, held at <see cref="ClipPlanner.MeleeImpact"/> of a
        /// <see cref="ClipPlanner.MeleeSeconds"/> clip, P-17 "내지름 장이 타격 순간"): the 16×16 species in species order, 7 per row
        /// every 2nd cell on rows 1 and 3, then the bosses on row 5 (x 3, 7, 11): 둔덕어미, 벼락종게, 벼락종게 2페이즈;</item>
        /// <item>bottom half — the same pictures in the same order on their <b>faint last frame</b> (held at the clip's end:
        /// species <see cref="ClipPlanner.FaintSeconds"/>, bosses <see cref="EventPlayer.BossFaintSeconds"/>): bosses on row 9,
        /// species on rows 11 and 13.</item>
        /// </list>
        /// Bosses are 32×32 (half a cell over each side), so the boss rows keep a free row and column around each picture. A picture
        /// without the clip shows the fallback (idle frame 0 / the squash) — the scene exists for the 063 clips.
        /// </summary>
        private static void PrepareCreatureClipsAll(GameApp app)
        {
            ContentDb db = app.Services.Content;
            if (db == null) return;
            var small = new List<string>();
            var bosses = new List<(string Species, int Phase)>();
            foreach (SpeciesDef sp in db.SpeciesList)
            {
                if (sp.BossPhases.Count == 0)
                {
                    small.Add(sp.Id);
                    continue;
                }
                bosses.Add((sp.Id, 1));
                if (app.Services.Sprites != null && app.Services.Sprites.Has(SpriteKeys.CreaturePhase2(sp.Id))) bosses.Add((sp.Id, 2));
            }
            int mid = (AllRoom + 1) / 2;
            var b = new ScenarioBuilder(db);
            b.RoomKnown(AllRoom, AllRoom);
            b.Seed(Seed);
            b.Hero("sparknut", 5, mid, mid);
            var strikes = new List<(PutSpec Who, bool Boss)>();
            var faints = new List<(PutSpec Who, bool Boss)>();
            for (int i = 0; i < small.Count; i++)
            {
                int x = 1 + 2 * (i % AllPerRow), row = i / AllPerRow;
                strikes.Add((Sleeper(b, small[i], 1, x, 1 + 2 * row), false));
                faints.Add((Sleeper(b, small[i], 1, x, mid + 4 + 2 * row), false));
            }
            for (int i = 0; i < bosses.Count; i++)
            {
                int x = mid + 4 * (i - 1);
                strikes.Add((Sleeper(b, bosses[i].Species, bosses[i].Phase, x, mid - 2), true));
                faints.Add((Sleeper(b, bosses[i].Species, bosses[i].Phase, x, mid + 2), true));
            }
            app.AttachHost(GameHost.Attach(b.Build(), new MemorySaveStore()));
            app.Services.Player.FinishAll();
            BoardView board = app.Services.Board;
            foreach ((PutSpec Who, bool Boss) s in strikes)
            {
                board.SetFacing(s.Who.Id, false);
                board.HoldCreatureClip(s.Who.Id, "attack", ClipPlanner.MeleeSeconds, ClipPlanner.MeleeImpact);
            }
            foreach ((PutSpec Who, bool Boss) s in faints)
            {
                float seconds = s.Boss ? EventPlayer.BossFaintSeconds : ClipPlanner.FaintSeconds;
                board.SetFacing(s.Who.Id, false);
                board.HoldCreatureClip(s.Who.Id, "faint", seconds, seconds);
            }
            app.Services.Ui.Refresh();
        }

        private static PutSpec Sleeper(ScenarioBuilder b, string species, int phase, int x, int y)
        {
            PutSpec p = b.Put(species, 5, Side.Wild, x, y).Ai(WildAiState.Sleeping).Next(100);
            if (phase > 1) p.Phase(phase);
            return p;
        }
    }
}
