using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Tests.State
{
    /// <summary>AD-35 (IC-07): the run-end record (World.EndInDefeat/EndInVictory, RunInfo end hand-over, DeathRecord) and the
    /// deferred-faint list (World.AddPendingFaint/TakePendingFaints, PendingFaint). Neither is saved (DS-20).</summary>
    public class RunEndTests
    {
        /// <summary>Hero + allies recruited in an order that differs from Id order (Id 3 first, then Id 2).</summary>
        private static World PartyWorld()
        {
            World w = StateFixtures.WithRoom(9, 9);
            StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            Creature a = StateFixtures.Put(w, "clodpup", 1, Side.Wild, 2, 1);
            Creature b = StateFixtures.Put(w, "frostcap", 1, Side.Wild, 3, 1);
            w.SetSide(b, Side.Ally);
            w.SetSide(a, Side.Ally);
            return w;
        }

        [Test]
        public void AD35_EndInDefeatWritesTheResultAlliesAndTheStructuredCause()
        {
            World w = PartyWorld();

            Assert.IsTrue(w.EndInDefeat(HpCause.Attack, "clodpup", "bump"));

            Assert.AreEqual(RunResult.Defeat, w.Run.Result);
            Assert.IsTrue(w.Run.Ended);
            CollectionAssert.AreEqual(new[] { "frostcap", "clodpup" }, new List<string>(w.Run.FinalAllySpeciesIds), "recruit order");
            Assert.IsTrue(w.Run.EndPending);
            Assert.IsNotNull(w.Run.PendingDeath);
            Assert.AreEqual(HpCause.Attack, w.Run.PendingDeath.Cause);
            Assert.AreEqual("clodpup", w.Run.PendingDeath.SourceSpeciesId);
            Assert.AreEqual("bump", w.Run.PendingDeath.DetailId);
            Assert.IsNull(w.Run.DeathCause, "the sentence is the Session's (IC-09c)");
            Assert.AreEqual(0, w.PendingEvents.Count, "no RunEnded from State");
        }

        [Test]
        public void AD35_EndInDefeatAcceptsUnknownValues()
        {
            World w = StateFixtures.WithRoom(3, 3);
            StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);

            Assert.IsTrue(w.EndInDefeat(HpCause.Light, null, null));

            Assert.AreEqual(HpCause.Light, w.Run.PendingDeath.Cause);
            Assert.IsNull(w.Run.PendingDeath.SourceSpeciesId);
            Assert.IsNull(w.Run.PendingDeath.DetailId);
            Assert.AreEqual(0, w.Run.FinalAllySpeciesIds.Count, "no allies = empty list");
        }

        [Test]
        public void AD35_ASecondEndChangesNothing()
        {
            World w = PartyWorld();
            Assert.IsTrue(w.EndInDefeat(HpCause.Burn, null, null));
            DeathRecord first = w.Run.PendingDeath;
            w.SetSide(w.Get(2), Side.Wild); // the party changes afterwards

            Assert.IsFalse(w.EndInDefeat(HpCause.Attack, "clodpup", "bump"));
            Assert.IsFalse(w.EndInVictory());

            Assert.AreEqual(RunResult.Defeat, w.Run.Result);
            Assert.AreSame(first, w.Run.PendingDeath);
            CollectionAssert.AreEqual(new[] { "frostcap", "clodpup" }, new List<string>(w.Run.FinalAllySpeciesIds));
            Assert.IsTrue(w.Run.EndPending);
        }

        [Test]
        public void AD35_EndInVictoryWritesTheResultAndAlliesAndNoCause()
        {
            World w = PartyWorld();

            Assert.IsTrue(w.EndInVictory());

            Assert.AreEqual(RunResult.Victory, w.Run.Result);
            CollectionAssert.AreEqual(new[] { "frostcap", "clodpup" }, new List<string>(w.Run.FinalAllySpeciesIds));
            Assert.IsTrue(w.Run.EndPending);
            Assert.IsNull(w.Run.PendingDeath);
            Assert.IsNull(w.Run.DeathCause);
            Assert.AreEqual(0, w.PendingEvents.Count);
        }

        [Test]
        public void AD35_VictoryFirstWins()
        {
            World w = PartyWorld();
            Assert.IsTrue(w.EndInVictory());

            Assert.IsFalse(w.EndInDefeat(HpCause.Attack, "clodpup", "bump"), "F-001 승리가 먼저");
            Assert.IsFalse(w.EndInVictory());

            Assert.AreEqual(RunResult.Victory, w.Run.Result);
            Assert.IsNull(w.Run.PendingDeath);
            Assert.IsTrue(w.Run.EndPending);
        }

        [Test]
        public void AD35_AnEndedRunDoesNotEndAgainEvenWithoutPending()
        {
            World w = PartyWorld();
            w.Run.Result = RunResult.Defeat; // restored ended state (decoder / test setup)

            Assert.IsFalse(w.EndInVictory());
            Assert.IsFalse(w.EndInDefeat(HpCause.Burn, null, null));

            Assert.IsFalse(w.Run.EndPending);
            Assert.IsNull(w.Run.PendingDeath);
            Assert.AreEqual(0, w.Run.FinalAllySpeciesIds.Count);
        }

        [Test]
        public void AD35_ClearEndPendingKeepsTheResult()
        {
            World w = PartyWorld();
            w.EndInDefeat(HpCause.Attack, "clodpup", "bump");
            w.Run.DeathCause = "흙강아지 · 기본 공격";

            w.Run.ClearEndPending();

            Assert.IsFalse(w.Run.EndPending);
            Assert.IsNull(w.Run.PendingDeath);
            Assert.AreEqual(RunResult.Defeat, w.Run.Result);
            Assert.AreEqual("흙강아지 · 기본 공격", w.Run.DeathCause);
            CollectionAssert.AreEqual(new[] { "frostcap", "clodpup" }, new List<string>(w.Run.FinalAllySpeciesIds));
        }

        [TestCase(RunResult.None)]
        [TestCase(RunResult.Abandon)]
        public void AD35_SetEndedOnlyTakesVictoryOrDefeat(RunResult result)
        {
            World w = StateFixtures.Blank();
            Assert.Throws<ArgumentOutOfRangeException>(() => w.Run.SetEnded(result, null));
            Assert.AreEqual(RunResult.None, w.Run.Result);
            Assert.IsFalse(w.Run.EndPending);
        }

        [Test]
        public void AD35_SetEndedSetsTheHandOver()
        {
            World w = StateFixtures.Blank();
            var d = new DeathRecord(HpCause.Trap, null, "trap_spike");

            w.Run.SetEnded(RunResult.Defeat, d);

            Assert.AreEqual(RunResult.Defeat, w.Run.Result);
            Assert.AreSame(d, w.Run.PendingDeath);
            Assert.IsTrue(w.Run.EndPending);
        }

        [Test]
        public void AD35_EncodeIgnoresTheStructuredCause()
        {
            // Two runs that ended by different damage but carry the same cause sentence have the same fingerprint (DS-20).
            World a = PartyWorld();
            World b = PartyWorld();
            a.EndInDefeat(HpCause.Attack, "clodpup", "bump");
            b.EndInDefeat(HpCause.Burn, null, null);
            a.Run.DeathCause = "그을음";
            b.Run.DeathCause = "그을음";
            Assert.AreEqual(WorldJson.Encode(a), WorldJson.Encode(b), "pending hand-over is not encoded");

            a.Run.ClearEndPending();
            b.Run.ClearEndPending();

            Assert.AreEqual(WorldJson.Encode(a), WorldJson.Encode(b));
            b.Run.DeathCause = "빛이 꺼짐";
            Assert.AreNotEqual(WorldJson.Encode(a), WorldJson.Encode(b), "the sentence is encoded (run.cause)");
        }

        [Test]
        public void AD35_DeathRecordAndPendingFaintKeepTheirValues()
        {
            var d = new DeathRecord(HpCause.Attack, "clodpup", "bump");
            Assert.AreEqual(HpCause.Attack, d.Cause);
            Assert.AreEqual("clodpup", d.SourceSpeciesId);
            Assert.AreEqual("bump", d.DetailId);

            var f = new PendingFaint(4, HpCause.Drain, "frostcap", "snow_lull");
            Assert.AreEqual(4, f.TargetId);
            Assert.AreEqual(HpCause.Drain, f.Cause);
            Assert.AreEqual("frostcap", f.SourceSpeciesId);
            Assert.AreEqual("snow_lull", f.DetailId);
        }

        // ---- deferred-faint list (§4.3 step 3) ----

        [Test]
        public void AD35_PendingFaintsKeepInsertionOrderAndTheFirstEntryPerTarget()
        {
            World w = StateFixtures.WithRoom(5, 5);
            var first = new PendingFaint(3, HpCause.Attack, "sparknut", "cinder_nip");
            var second = new PendingFaint(2, HpCause.Attack, "sparknut", "cinder_nip");
            var again = new PendingFaint(3, HpCause.Burn, null, null);
            Assert.AreEqual(0, w.PendingFaints.Count);

            w.AddPendingFaint(first);
            w.AddPendingFaint(second);
            w.AddPendingFaint(again);

            Assert.AreEqual(2, w.PendingFaints.Count, "the same TargetId again is ignored");
            Assert.AreSame(first, w.PendingFaints[0]);
            Assert.AreSame(second, w.PendingFaints[1]);
            Assert.AreEqual(HpCause.Attack, w.PendingFaints[0].Cause, "the damage that first brought HP to 0 is the cause");
        }

        [Test]
        public void AD35_TakePendingFaintsReturnsThemInOrderAndEmptiesTheList()
        {
            World w = StateFixtures.WithRoom(5, 5);
            var first = new PendingFaint(3, HpCause.Attack, "sparknut", "bump");
            var second = new PendingFaint(2, HpCause.Attack, "sparknut", "bump");
            w.AddPendingFaint(first);
            w.AddPendingFaint(second);

            List<PendingFaint> taken = w.TakePendingFaints();

            CollectionAssert.AreEqual(new[] { first, second }, taken);
            Assert.AreEqual(0, w.PendingFaints.Count);
            List<PendingFaint> empty = w.TakePendingFaints();
            Assert.IsNotNull(empty);
            Assert.AreEqual(0, empty.Count);
            Assert.AreNotSame(taken, empty);

            w.AddPendingFaint(new PendingFaint(3, HpCause.Burn, null, null));
            Assert.AreEqual(1, w.PendingFaints.Count, "after Take the same target may be added again");
            Assert.AreEqual(2, taken.Count, "the taken copy is not the buffer");
        }

        [Test]
        public void AD35_AddPendingFaintRejectsNull()
        {
            World w = StateFixtures.Blank();
            Assert.Throws<ArgumentNullException>(() => w.AddPendingFaint(null));
        }

        [Test]
        public void AD35_EndingTheRunEmptiesThePendingFaints()
        {
            World w = PartyWorld();
            w.AddPendingFaint(new PendingFaint(2, HpCause.Attack, "clodpup", "bump"));
            w.AddPendingFaint(new PendingFaint(1, HpCause.Attack, "clodpup", "bump"));
            List<PendingFaint> taken = w.TakePendingFaints();
            w.AddPendingFaint(new PendingFaint(3, HpCause.Attack, "clodpup", "bump"));

            Assert.IsTrue(w.EndInDefeat(HpCause.Attack, "clodpup", "bump"));

            Assert.AreEqual(0, w.PendingFaints.Count);
            Assert.AreEqual(2, taken.Count, "a copy taken before the end is not touched");

            World v = PartyWorld();
            v.AddPendingFaint(new PendingFaint(2, HpCause.Attack, "clodpup", "bump"));
            Assert.IsTrue(v.EndInVictory());
            Assert.AreEqual(0, v.PendingFaints.Count);
        }

        [Test]
        public void AD35_PendingFaintsAreNotEncoded()
        {
            World w = PartyWorld();
            string before = WorldJson.Encode(w);

            w.AddPendingFaint(new PendingFaint(2, HpCause.Attack, "clodpup", "bump"));

            Assert.AreEqual(before, WorldJson.Encode(w));
        }
    }
}
