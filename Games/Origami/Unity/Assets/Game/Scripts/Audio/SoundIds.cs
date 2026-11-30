using System;
using System.Collections.Generic;

namespace Origami.Runtime.Audio
{
    /// <summary>
    /// The 17 sound ids of CONTENT_SPECS §6.9 (C-197; v3 C-397 adds <see cref="Hit"/> and <see cref="LampOut"/>, ORIGAMI-054) with
    /// their variant count and table volume, plus the per-id play volume that evens out the file levels of ORIGAMI-030
    /// (<see cref="PlayVolume"/>). <see cref="LampOut"/> is the only 3D one-shot (<see cref="IsSpatial"/>, at the lamp going out).
    /// </summary>
    public static class SoundIds
    {
        public const string AmbRoom = "amb_room", AmbFire = "amb_fire", Step = "step", Chair = "chair", PaperTake = "paper_take",
            PaperFold = "paper_fold", PaperCrease = "paper_crease", PaperFlip = "paper_flip", PaperUnfold = "paper_unfold",
            PaperCrumple = "paper_crumple", FinishChime = "finish_chime", Book = "book", PageTurn = "page_turn", Coin = "coin", Sleep = "sleep",
            Hit = "hit", LampOut = "lamp_out";

        /// <summary>3D distances of <see cref="LampOut"/> (CONTENT §6.9: 최소 1m·최대 8m, Linear like the fire loop).</summary>
        public const float LampOutMinDistance = 1f, LampOutMaxDistance = 8f;

        /// <summary>Reference loudness (dBFS, loudest 100 ms RMS "Max100") the table volumes are meant for: most one-shot files.</summary>
        public const float ReferenceLevelDb = -20f;

        private readonly struct Row
        {
            public Row(string id, int variants, float volume, float fileLevelDb, bool loop)
            {
                Id = id;
                Variants = variants;
                Volume = volume;
                FileLevelDb = fileLevelDb;
                Loop = loop;
            }

            public readonly string Id;
            public readonly int Variants;
            public readonly float Volume;
            public readonly float FileLevelDb;
            public readonly bool Loop;
        }

        // CONTENT §6.9 table order. File levels: Audio/CREDITS.md (Max100 targets of build_audio.py, measured −20.0 … −23.8 dBFS in
        // review ORIGAMI-030); loops are levelled as RMS beds and are not trimmed (FileLevelDb = reference).
        private static readonly Row[] Rows =
        {
            new Row(AmbRoom, 1, 0.20f, ReferenceLevelDb, true),
            new Row(AmbFire, 1, 0.70f, ReferenceLevelDb, true),
            new Row(Step, 4, 0.35f, -22f, false),
            new Row(Chair, 2, 0.50f, -20f, false),
            new Row(PaperTake, 1, 0.50f, -20f, false),
            new Row(PaperFold, 3, 0.60f, -20f, false),
            new Row(PaperCrease, 2, 0.60f, -20f, false),
            new Row(PaperFlip, 1, 0.45f, -20f, false),
            new Row(PaperUnfold, 2, 0.50f, -20f, false),
            new Row(PaperCrumple, 2, 0.60f, -22f, false),
            new Row(FinishChime, 1, 0.50f, -22f, false),
            new Row(Book, 2, 0.50f, -20f, false),
            new Row(PageTurn, 2, 0.45f, -20f, false),
            new Row(Coin, 3, 0.60f, -23.5f, false),
            new Row(Sleep, 1, 0.40f, -20f, false),
            new Row(Hit, 2, 0.60f, -20f, false),        // v3 (ORIGAMI-053 files: Max100 −20 dBFS)
            new Row(LampOut, 1, 0.70f, -20f, false),    // v3, mono, played in 3D at the lamp
        };

        private static readonly string[] AllIds = Array.ConvertAll(Rows, r => r.Id);

        /// <summary>All 17 ids in CONTENT §6.9 table order.</summary>
        public static IReadOnlyList<string> All => AllIds;

        /// <summary>Variant count of the table (loops 1); unknown/null id → 0.</summary>
        public static int Variants(string id) => TryFind(id, out var r) ? r.Variants : 0;

        /// <summary>Table volume 0..1; unknown/null id → 0.</summary>
        public static float Volume(string id) => TryFind(id, out var r) ? r.Volume : 0f;

        /// <summary>True for the two loops (<see cref="AmbRoom"/>, <see cref="AmbFire"/>).</summary>
        public static bool IsLoop(string id) => TryFind(id, out var r) && r.Loop;

        /// <summary>True only for <see cref="LampOut"/>: a one-shot played by a 3D source at the lamp that goes out (C-397).</summary>
        public static bool IsSpatial(string id) => id == LampOut;

        /// <summary>Loudness the id's files were built to (dBFS Max100, CREDITS); unknown id → <see cref="ReferenceLevelDb"/>.</summary>
        public static float FileLevelDb(string id) => TryFind(id, out var r) ? r.FileLevelDb : ReferenceLevelDb;

        /// <summary>
        /// Volume actually given to the AudioSource: <see cref="Volume"/> × 10^((<see cref="ReferenceLevelDb"/> − file level) / 20),
        /// at most 1. Ids whose files were built quieter (steps, crumple, chime −22; coins −23.5) get the difference back, so the
        /// table volumes keep their intended relative loudness (ORIGAMI-030 per-id levels). Unknown id → 0.
        /// </summary>
        public static float PlayVolume(string id)
        {
            if (!TryFind(id, out var r)) return 0f;
            double gain = Math.Pow(10.0, (ReferenceLevelDb - r.FileLevelDb) / 20.0);
            return (float)Math.Min(1.0, r.Volume * gain);
        }

        private static bool TryFind(string id, out Row row)
        {
            if (id != null)
            {
                foreach (var r in Rows)
                {
                    if (r.Id != id) continue;
                    row = r;
                    return true;
                }
            }
            row = default;
            return false;
        }
    }
}
