using NUnit.Framework;
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 013 — review 013 W-5: the §13.1 Recorder inputs of <see cref="BotRunner.Run"/> on fixed seeds of real runs, pinned to
    /// exact values and cross-checked against QA's own measurement (<see cref="Qa013.Play"/>: light read from the world after
    /// every step, boss entries from floor numbers instead of FloorEntered events). The pinned values were measured at
    /// d6d5365 and re-pinned in SPIRITDEPTHS-045 (043 balance data + the "희미할 때 쉬지 않음" bot rule moved every run; the
    /// seeds were re-chosen so each test keeps its situation; the 봉인 탐색 bot rule of SPIRITDEPTHS-049 rescued frostbun#20, the
    /// only floor-2 dark defeat, so that test moved to frostbun#82 — the only one of the 900 runs that still dies in the dark
    /// before boss 1, on floor 4); a content or rule change that moves them is a deliberate
    /// re-pin, a Recorder change that moves them is a bug.
    /// <para>Mutations these kill (review 013 W-5 list): <c>_lightZero = true</c> → no-op (sparknut#120, frostbun#82 expect
    /// true); <c>_dimNoFruit = true</c> → no-op (sparknut#120, frostbun#14 expect true); <c>_boss1Allies = …</c> deleted
    /// (expect 1 / 2); <c>_boss2Allies = …</c> deleted (expect 2 / 1); <c>_boss2Level = level</c> → <c>_boss1Level</c> (expect
    /// 14 &gt; 6, 14 &gt; 7).</para>
    /// </summary>
    public sealed class Qa013RecorderTests
    {
        private static BotRunResult Run(uint seed, string starter) =>
            BotRunner.Run(Qa013.Db, RuleSetFactory.CreateDefault(), seed, starter);

        /// <summary>Every Recorder field equals QA's independent measurement of the same run.</summary>
        private static void AssertSameAsQa(BotRunResult r)
        {
            Qa013.Trace t = Qa013.Play(r.Seed, r.StarterId, checkPolicy: false);
            string who = r.StarterId + "#" + r.Seed;
            Assert.AreEqual(t.Result, r.Result, who + " result");
            Assert.AreEqual(t.EndTime, r.EndTime, who + " end time");
            Assert.AreEqual(t.FloorReached, r.FloorReached, who + " floor");
            Assert.AreEqual(BotRunner.Digest(t.FinalFingerprint), r.Fingerprints[0], who + " final world");
            Assert.AreEqual(t.LightHitZero, r.LightHitZero, who + " LightHitZero");
            Assert.AreEqual(t.DimWithoutFruit, r.DimWithoutFruit, who + " DimWithoutFruit");
            Assert.AreEqual(t.ReachedBoss1, r.ReachedBoss1, who + " ReachedBoss1");
            Assert.AreEqual(t.Boss1Won, r.Boss1Won, who + " Boss1Won");
            Assert.AreEqual(t.Boss1Level, r.Boss1EntryLevel, who + " Boss1EntryLevel");
            Assert.AreEqual(t.Boss2Level, r.Boss2EntryLevel, who + " Boss2EntryLevel");
            Assert.AreEqual(t.Boss1Allies, r.Boss1EntryAllies, who + " Boss1EntryAllies");
            Assert.AreEqual(t.Boss2Allies, r.Boss2EntryAllies, who + " Boss2EntryAllies");
            Assert.AreEqual(t.Boss2Light, r.Boss2EntryLight, who + " Boss2EntryLight");
            Assert.AreEqual(t.DeathFloor, r.DeathFloor, who + " DeathFloor");
            CollectionAssert.AreEqual(t.FloorDurations, r.FloorDurations, who + " FloorDurations");
        }

        [Test]
        public void W5_AVictoryThatRanOutOfLight_sparknut120()
        {
            BotRunResult r = Run(120, "sparknut");

            Assert.AreEqual(RunResult.Victory, r.Result);
            Assert.AreEqual(GameTime.FromTurns(2645), r.EndTime);
            Assert.IsTrue(r.LightHitZero, "light reached 0 on the way (W-5 _lightZero)");
            Assert.IsTrue(r.DimWithoutFruit, "a hero turn at light ≤ lightDim with no fruit in the bag (W-5 _dimNoFruit)");
            Assert.IsTrue(r.ReachedBoss1);
            Assert.IsTrue(r.Boss1Won);
            Assert.AreEqual(6, r.Boss1EntryLevel);
            Assert.AreEqual(1, r.Boss1EntryAllies, "W-5 _boss1Allies");
            Assert.AreEqual(14, r.Boss2EntryLevel, "W-5 _boss2Level: exact");
            Assert.Greater(r.Boss2EntryLevel.Value, r.Boss1EntryLevel.Value, "W-5: boss 2 is entered at a higher level");
            Assert.AreEqual(2, r.Boss2EntryAllies, "W-5 _boss2Allies");
            Assert.AreEqual(61, r.Boss2EntryLight);
            Assert.IsNull(r.DeathFloor);
            AssertSameAsQa(r);
        }

        [Test]
        public void W5_AVictoryWithoutLightTrouble_puddlit1()
        {
            BotRunResult r = Run(1, "puddlit");

            Assert.AreEqual(RunResult.Victory, r.Result);
            Assert.AreEqual(GameTime.FromTurns(2452), r.EndTime);
            Assert.IsFalse(r.LightHitZero, "the victory run never reached light 0");
            Assert.IsFalse(r.DimWithoutFruit);
            Assert.AreEqual(7, r.Boss1EntryLevel);
            Assert.AreEqual(2, r.Boss1EntryAllies);
            Assert.AreEqual(14, r.Boss2EntryLevel);
            Assert.Greater(r.Boss2EntryLevel.Value, r.Boss1EntryLevel.Value);
            Assert.AreEqual(1, r.Boss2EntryAllies, "one ally was lost between the bosses");
            Assert.AreEqual(170, r.Boss2EntryLight);
            Assert.AreEqual(8, r.FloorDurations.Count);
            AssertSameAsQa(r);
        }

        [Test]
        public void W5_ADefeatInTheDarkBeforeBoss1_frostbun82()
        {
            BotRunResult r = Run(82, "frostbun");

            Assert.AreEqual(RunResult.Defeat, r.Result);
            Assert.AreEqual(4, r.FloorReached);
            Assert.AreEqual(4, r.DeathFloor);
            Assert.IsTrue(r.LightHitZero);
            Assert.IsTrue(r.DimWithoutFruit);
            Assert.IsFalse(r.ReachedBoss1);
            Assert.AreEqual(0, r.Boss1EntryAllies);
            Assert.AreEqual(0, r.Boss2EntryAllies);
            Assert.IsNull(r.Boss2EntryLight);
            AssertSameAsQa(r);
        }

        [Test]
        public void W5_DimWithoutFruitButNeverZero_frostbun14()
        {
            BotRunResult r = Run(14, "frostbun");

            Assert.AreEqual(RunResult.Defeat, r.Result);
            Assert.AreEqual(4, r.DeathFloor);
            Assert.IsTrue(r.DimWithoutFruit, "dim with an empty fruit bag");
            Assert.IsFalse(r.LightHitZero, "but the light never reached 0");
            AssertSameAsQa(r);
        }

        [Test]
        public void W5_ReachedAndBeatBoss1WithNoAlly_DiedOnFloor9_puddlit167()
        {
            BotRunResult r = Run(167, "puddlit");

            Assert.AreEqual(RunResult.Defeat, r.Result);
            Assert.AreEqual(9, r.DeathFloor);
            Assert.IsTrue(r.ReachedBoss1);
            Assert.IsTrue(r.Boss1Won);
            Assert.AreEqual(7, r.Boss1EntryLevel);
            Assert.AreEqual(0, r.Boss1EntryAllies);
            Assert.IsNull(r.Boss2EntryLevel);
            Assert.AreEqual(7, r.FloorDurations.Count, "floors 1–4 and 6–8 left behind");
            AssertSameAsQa(r);
        }
    }
}
