using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Bot
{
    /// <summary>
    /// One reference-bot run (IC-16, F-025): the outcome and the raw material of the CONTENT §13.1 metrics. Made by
    /// <see cref="BotRunner.Run"/>; tests may build one through the internal constructor.
    /// </summary>
    public sealed class BotRunResult
    {
        internal BotRunResult(uint seed, string starterId, RunResult result, int floorReached, GameTime endTime, int commandCount,
            int? boss1EntryLevel, int? boss2EntryLevel, int boss1EntryAllies, int boss2EntryAllies, bool reachedBoss1, bool boss1Won,
            bool lightHitZero, bool dimWithoutFruit, int? boss2EntryLight, IReadOnlyList<GameTime> floorDurations, int? deathFloor,
            IReadOnlyList<string> fingerprints, int rejectedCommands, int lightDim)
        {
            Seed = seed;
            StarterId = starterId;
            Result = result;
            FloorReached = floorReached;
            EndTime = endTime;
            CommandCount = commandCount;
            Boss1EntryLevel = boss1EntryLevel;
            Boss2EntryLevel = boss2EntryLevel;
            Boss1EntryAllies = boss1EntryAllies;
            Boss2EntryAllies = boss2EntryAllies;
            ReachedBoss1 = reachedBoss1;
            Boss1Won = boss1Won;
            LightHitZero = lightHitZero;
            DimWithoutFruit = dimWithoutFruit;
            Boss2EntryLight = boss2EntryLight;
            FloorDurations = floorDurations ?? new List<GameTime>().AsReadOnly();
            DeathFloor = deathFloor;
            Fingerprints = fingerprints ?? new List<string>().AsReadOnly();
            RejectedCommands = rejectedCommands;
            LightDim = lightDim;
        }

        public uint Seed { get; }

        public string StarterId { get; }

        /// <summary>Victory / Defeat; None = the run hit the time or command limit (F-025 AC-01 failure).</summary>
        public RunResult Result { get; }

        /// <summary>Deepest floor reached (Run.MaxFloorReached).</summary>
        public int FloorReached { get; }

        /// <summary>World time when the run stopped.</summary>
        public GameTime EndTime { get; }

        /// <summary>Commands submitted (Travel/Rest continuation steps are not commands; a rejected command and the wait that
        /// replaces it count as two).</summary>
        public int CommandCount { get; }

        /// <summary>Hero level when the first boss floor (5) was entered; not reached → null.</summary>
        public int? Boss1EntryLevel { get; }

        /// <summary>Hero level when the second boss floor (10) was entered; not reached → null.</summary>
        public int? Boss2EntryLevel { get; }

        /// <summary>Allies when the first boss floor was entered (0 when not reached).</summary>
        public int Boss1EntryAllies { get; }

        /// <summary>Allies when the second boss floor was entered (0 when not reached).</summary>
        public int Boss2EntryAllies { get; }

        public bool ReachedBoss1 { get; }

        /// <summary>The first boss was defeated (BossDefeated on the first boss floor).</summary>
        public bool Boss1Won { get; }

        /// <summary>The light reached 0 at some point (a LightChanged with value 0).</summary>
        public bool LightHitZero { get; }

        /// <summary>At some hero turn the light was ≤ balance.lightDim with no glow fruit and no small glow fruit in the bag.</summary>
        public bool DimWithoutFruit { get; }

        /// <summary>The balance.lightDim threshold <see cref="DimWithoutFruit"/> was measured with (SPIRITDEPTHS-045: the report
        /// label shows this value instead of a hard-coded one).</summary>
        public int LightDim { get; }

        /// <summary>Light when the second boss floor was entered; not reached → null.</summary>
        public int? Boss2EntryLight { get; }

        /// <summary>Time spent on each normal floor that was left by the stairs (arrival → next arrival), in floor order.</summary>
        public IReadOnlyList<GameTime> FloorDurations { get; }

        /// <summary>Floor of the defeat; not a defeat → null.</summary>
        public int? DeathFloor { get; }

        /// <summary>F-025 AC-02 comparison material: one 16-hex-digit FNV-1a 64 digest of the final world fingerprint
        /// (<c>GameSession.Fingerprint()</c>) — a digest, not the whole string, so 900 runs stay small.</summary>
        public IReadOnlyList<string> Fingerprints { get; }

        /// <summary>Commands the bot chose that the session rejected (each followed by a wait). Diagnostic; expected 0.</summary>
        public int RejectedCommands { get; }
    }
}
