using System;
using NUnit.Framework;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Recognition;
using EndingRules = Origami.Core.Endings.EndingRules;

namespace Origami.Tests.Endings
{
    // C-335 EndingRules.Evaluate — R-018 v3, F-012 AC-01·AC-02.
    public class EndingRulesTests
    {
        private static void Expect(string id, bool epilogue, RunEndReason reason, int money, int books, Grade dragon, int lamps = 0)
        {
            var r = EndingRules.Evaluate(reason, money, books, dragon, lamps);
            Assert.AreEqual(id, r.EndingId, reason + " " + money + " " + books + " " + dragon);
            Assert.AreEqual(epilogue, r.Epilogue, reason + " " + money + " " + books + " " + dragon);
        }

        [Test]
        public void F012_AC01_Endings()
        {
            Expect(EndingIds.Debt, false, RunEndReason.QuotaFailed, 500, 6, Grade.None);
            Expect(EndingIds.Debt, false, RunEndReason.Bankrupt, 0, 1, Grade.None);
            Expect(EndingIds.FoldedNight, false, RunEndReason.BossLost, 900, 6, Grade.None);
            Expect(EndingIds.RisingDragon, false, RunEndReason.BossWon, 196, 6, Grade.Star3);
            Expect(EndingIds.Dawn, false, RunEndReason.BossWon, 196, 5, Grade.Star3);
            Expect(EndingIds.Dawn, false, RunEndReason.BossWon, 196, 6, Grade.Star2);
        }

        [Test]
        public void F012_AC01_IdValues()
        {
            Assert.AreEqual("BAD-1", EndingIds.Debt);
            Assert.AreEqual("BAD-2", EndingIds.FoldedNight);
            Assert.AreEqual("TRUE", EndingIds.RisingDragon);
            Assert.AreEqual("GOOD", EndingIds.Dawn);
        }

        [Test]
        public void F012_AC02_Epilogue()
        {
            Expect(EndingIds.Dawn, true, RunEndReason.BossWon, 300, 5, Grade.Star2);
            Expect(EndingIds.Dawn, false, RunEndReason.BossWon, 299, 5, Grade.Star2);
            Expect(EndingIds.RisingDragon, true, RunEndReason.BossWon, 300, 6, Grade.Star3);
            Expect(EndingIds.FoldedNight, false, RunEndReason.BossLost, 900, 6, Grade.None);
            Expect(EndingIds.Debt, false, RunEndReason.QuotaFailed, 500, 6, Grade.None);
            Assert.AreEqual(300, RuleConstants.EpilogueMoney);
        }

        [Test]
        public void F012_AC02_LampsLostDoNotChangeTheResult()
        {
            var cases = new (RunEndReason Reason, int Money, int Books, Grade Dragon)[]
            {
                (RunEndReason.QuotaFailed, 500, 6, Grade.None), (RunEndReason.Bankrupt, 0, 1, Grade.None),
                (RunEndReason.BossLost, 900, 6, Grade.None), (RunEndReason.BossWon, 196, 6, Grade.Star3),
                (RunEndReason.BossWon, 196, 5, Grade.Star3), (RunEndReason.BossWon, 196, 6, Grade.Star2),
                (RunEndReason.BossWon, 300, 5, Grade.Star2), (RunEndReason.BossWon, 299, 5, Grade.Star2),
                (RunEndReason.BossWon, 300, 6, Grade.Star3),
            };
            foreach (var c in cases)
            {
                var zero = EndingRules.Evaluate(c.Reason, c.Money, c.Books, c.Dragon, 0);
                for (int lamps = 1; lamps <= 3; lamps++)
                {
                    var other = EndingRules.Evaluate(c.Reason, c.Money, c.Books, c.Dragon, lamps);
                    Assert.IsTrue(zero.Equals(other), c + " lamps " + lamps);
                    Assert.AreEqual(zero.GetHashCode(), other.GetHashCode());
                }
            }
        }

        [Test]
        public void R018_PriorityIgnoresGradeForBadEndings()
        {
            // Grade given with a non-boss reason does not matter (BAD-1 / BAD-2 come first).
            Expect(EndingIds.Debt, false, RunEndReason.Bankrupt, 900, 6, Grade.Star3);
            Expect(EndingIds.FoldedNight, false, RunEndReason.BossLost, 900, 6, Grade.Star3);
            Expect(EndingIds.FoldedNight, false, RunEndReason.BossLost, 0, 1, Grade.Star1, 3);
        }

        [Test]
        public void R018_TrueNeedsStar3AndSixBooks()
        {
            for (int books = 1; books <= 6; books++)
                foreach (var g in new[] { Grade.Star2, Grade.Star3 })
                    Expect(books == 6 && g == Grade.Star3 ? EndingIds.RisingDragon : EndingIds.Dawn, false,
                        RunEndReason.BossWon, 0, books, g);
        }

        [Test]
        public void C335_EndingResult_ValueEquality()
        {
            var a = EndingRules.Evaluate(RunEndReason.BossWon, 300, 5, Grade.Star2, 0);
            var b = EndingRules.Evaluate(RunEndReason.BossWon, 999, 1, Grade.Star3, 2);
            Assert.IsTrue(a.Equals(b));
            Assert.IsTrue(a.Equals((object)b));
            var c = EndingRules.Evaluate(RunEndReason.BossWon, 299, 5, Grade.Star2, 0);
            Assert.IsFalse(a.Equals(c), "epilogue differs");
            var d = EndingRules.Evaluate(RunEndReason.BossWon, 300, 6, Grade.Star3, 0);
            Assert.IsFalse(a.Equals(d), "id differs");
            Assert.IsFalse(a.Equals((EndingResult)null));
            Assert.IsFalse(a.Equals((object)"GOOD"));
        }

        [Test]
        public void C335_InvalidReason()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EndingRules.Evaluate(RunEndReason.None, 0, 1, Grade.None, 0));
            // value 1 = the deleted v2 "Completed" (A3-9: left empty, ORIGAMI-046 review W-1) — not a v3 end reason
            Assert.Throws<ArgumentOutOfRangeException>(() => EndingRules.Evaluate((RunEndReason)1, 0, 1, Grade.None, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => EndingRules.Evaluate((RunEndReason)6, 0, 1, Grade.None, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => EndingRules.Evaluate((RunEndReason)(-1), 0, 1, Grade.None, 0));
        }

        [Test]
        public void C335_InvalidNumbers()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EndingRules.Evaluate(RunEndReason.Bankrupt, -1, 1, Grade.None, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => EndingRules.Evaluate(RunEndReason.Bankrupt, 0, 0, Grade.None, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => EndingRules.Evaluate(RunEndReason.Bankrupt, 0, 7, Grade.None, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => EndingRules.Evaluate(RunEndReason.BossLost, 0, 1, Grade.None, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => EndingRules.Evaluate(RunEndReason.BossLost, 0, 1, Grade.None, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => EndingRules.Evaluate(RunEndReason.BossWon, 0, 6, (Grade)4, 0));
        }

        [Test]
        public void R018_BossWonNeedsDragonStar2OrBetter()
        {
            var e1 = Assert.Throws<ArgumentException>(() => EndingRules.Evaluate(RunEndReason.BossWon, 0, 6, Grade.None, 0));
            Assert.AreEqual(typeof(ArgumentException), e1.GetType());
            var e2 = Assert.Throws<ArgumentException>(() => EndingRules.Evaluate(RunEndReason.BossWon, 0, 6, Grade.Star1, 0));
            Assert.AreEqual(typeof(ArgumentException), e2.GetType());
        }
    }
}
