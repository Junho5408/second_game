using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Game;
using Origami.Core.Run;
using Origami.Core.Texts;
using static Origami.Tests.Texts.TextScenarios;

namespace Origami.Tests.Qa
{
    /// <summary>
    /// QA ORIGAMI-056: the C-370 "quota line format invariant" (ARCHITECTURE A3-19) that the Runtime quota-line emphasis
    /// (C-394, <c>OrigamiGui.QuotaLinePrefix = "빚 "</c>) relies on. In <see cref="GameTexts.SettlementLines"/> exactly one
    /// line starts with "빚 " (빚 + one space, Ordinal) when <c>Quota.Status ≠ None</c>, and none when it is None.
    /// Swept over every settled night 1..12 with poor / exact / rich money and with a day of sales.
    /// </summary>
    public class QuotaLinePrefixInvariantQaTests
    {
        private const string Prefix = "빚 ";

        private static void AssertInvariant(SettlementResult r, string what)
        {
            var lines = GameTexts.SettlementLines(r);
            var hits = lines.Where(l => l.StartsWith(Prefix, System.StringComparison.Ordinal)).ToList();
            int expected = r.Quota.Status == QuotaStatus.None ? 0 : 1;
            Assert.AreEqual(expected, hits.Count, what + " status " + r.Quota.Status + ": " + string.Join(" | ", lines));
            if (expected == 1)
            {
                string q = "빚 " + r.Quota.Quota.Amount + "원 ";
                Assert.IsTrue(hits[0].StartsWith(q, System.StringComparison.Ordinal), what + ": " + hits[0]);
                Assert.AreEqual(r.Quota.Status == QuotaStatus.Paid, hits[0].Contains(" 냄 → 남은 돈 "), what + ": " + hits[0]);
                Assert.AreEqual(r.Quota.Status == QuotaStatus.Failed, hits[0].Contains(" — 모자람 "), what + ": " + hits[0]);
            }
        }

        [Test]
        public void EveryNight_PoorExactRich_QuotaPrefixOnlyOnQuotaLine([Range(1, 12)] int day, [Values(0, 2, 30, 100000)] int money)
        {
            var g = new OrigamiGame(new RunSetup(day, money, new[] { BookIds.B1 }));
            AssertInvariant(Night(g).Settlement, "day " + day + " money " + money);
        }

        [Test]
        public void FullRunWithSales_QuotaPrefixOnlyOnQuotaLine()
        {
            var g = new OrigamiGame(new RunSetup(1, 100000, new[] { BookIds.B1 }));
            int quotaNights = 0;
            for (int night = 1; night <= 12; night++)
            {
                Sit(g);
                for (int i = 0; i < 3; i++) Ref(g, ModelIds.Plane);
                var r = Night(g).Settlement;
                if (r.Quota.Status != QuotaStatus.None) quotaNights++;
                AssertInvariant(r, "night " + night);
            }
            Assert.Greater(quotaNights, 0, "sweep must cover quota nights");
        }
    }
}
