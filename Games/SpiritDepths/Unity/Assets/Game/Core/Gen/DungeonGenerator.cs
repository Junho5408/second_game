using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// The floor builder of the real game (IC-12, replaces the session's FallbackFloorBuilder through the gen install).
    /// <para><see cref="SetupRun"/>: run setup on the Setup stream (unidentified names, lamp floor) and fresh generation and
    /// drop decks — see RunSetup.</para>
    /// <para><see cref="Build"/>: boss floors come from bosses.json (no rolls). A normal floor N is tried with attempt k = 0, 1, …
    /// on its own Gen stream Seeds.Create(runSeed, Gen, N, k), a clone of the run's generation state and a fresh spawn deck
    /// (AD-03). The first attempt without an R-020 violation (<see cref="FloorConstraints"/>) is kept: its clone becomes
    /// World.Gen, its wilds are added to the world (next action = now + 1.0), Diagnostics.Attempts = k + 1. A failed attempt
    /// leaves nothing behind. After layout.maxAttempts failures → <see cref="GenerationFailedException"/>.
    /// The result depends only on (run seed, starter, N, generation state at the start of N) — never on the party, the time
    /// or the previous floor's play (R-001). Stateless (the painter catalog is immutable).</para>
    /// </summary>
    public sealed class DungeonGenerator : IFloorBuilder
    {
        public DungeonGenerator()
        {
            Painters = RoomPainterCatalog.CreateDefault();
        }

        /// <summary>The nine room painters (also announced to the validator by the gen install).</summary>
        internal RoomPainterCatalog Painters { get; }

        public void SetupRun(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            RunSetup.Apply(w);
        }

        /// <summary>Floor number outside floors.json → <see cref="ArgumentOutOfRangeException"/>; a normal floor before
        /// SetupRun → <see cref="InvalidOperationException"/>.</summary>
        public FloorState Build(World w, int floor)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            ContentDb db = w.Content;
            FloorDef def = null;
            for (int i = 0; i < db.Floors.Count; i++)
            {
                if (db.Floors[i].Floor == floor) def = db.Floors[i];
            }
            if (def == null) throw new ArgumentOutOfRangeException(nameof(floor), "floor " + floor + " is not in floors.json");
            if (def.Kind == FloorKind.Boss) return BossFloors.Build(w, def);

            GenState start = w.Gen;
            if (start == null || start.SpecialRoomDeck == null || start.GenDecks == null || start.GenDecks.Category == null)
                throw new InvalidOperationException("the run is not set up (call SetupRun first)");
            int max = db.Layout.MaxAttempts;
            string last = null;
            for (int k = 0; k < max; k++)
            {
                GenState gen = start.Clone();
                var rng = new RngStream(StreamKind.Gen, Seeds.Create(w.Run.Seed, StreamKind.Gen, floor, k));
                var attempt = new FloorAttempt(w, def, gen, start, rng, SpawnRules.CreateSpawnDeck(w, def), Painters);
                if (!attempt.Run())
                {
                    last = attempt.Failure;
                    continue;
                }
                FloorState f = attempt.Floor;
                f.Diagnostics.Attempts = k + 1;
                w.Gen = gen;
                for (int i = 0; i < attempt.Wilds.Count; i++)
                {
                    WildPlan p = attempt.Wilds[i];
                    SpawnRules.CreateWild(w, p.SpeciesId, p.Level, p.Cell, p.Ai, w.Now, false);
                }
                return f;
            }
            throw new GenerationFailedException(floor, max, last);
        }
    }
}
