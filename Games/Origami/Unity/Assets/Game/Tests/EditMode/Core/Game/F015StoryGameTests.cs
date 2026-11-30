using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Game;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Game
{
    // F-015 AC-02~AC-04 at game level (R-024, R-023): beats fired by commands (CommandResult.Beats), the story log, once per time
    // line, again after RestoreChapter. Boss beats S9~S11 (AC-05) come with T6; overlays are ScreenFlow (Screens tests).
    public class F015StoryGameTests
    {
        [Test]
        public void F015_AC02_NewRun_S1S2_Night3_S3_OncePerTimeLine()
        {
            var g = new OrigamiGame();
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, Ok(g, g.NewRun()).Beats);
            Sit(g);
            Times(6, () => Ref(g, ModelIds.Plane));
            Assert.AreEqual(0, Night(g).Beats.Count);
            Assert.AreEqual(0, Night(g).Beats.Count);
            CollectionAssert.AreEqual(new[] { "S3" }, Night(g).Beats);
            Times(2, () => Assert.AreEqual(0, Night(g).Beats.Count));
            var last = Night(g);           // night 6 fails
            Assert.AreEqual(0, last.Beats.Count);
            Assert.AreEqual(RunEndReason.QuotaFailed, g.Snapshot.EndReason);
            Assert.AreEqual(1, g.Snapshot.StoryLog.Count(x => x == "S3"), "S3 only once");
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3" }, g.Snapshot.StoryLog);
        }

        [Test]
        public void F015_AC03_MorningAndReceiptBeats()
        {
            var a = Day(7, 50);
            CollectionAssert.AreEqual(new[] { "S6" }, Night(a).Beats, "8일 아침");
            Assert.AreEqual(8, a.Snapshot.Day);

            var b = Day(9, 300);
            var rb = Night(b);
            CollectionAssert.AreEqual(new[] { "S7" }, rb.Beats);
            Assert.AreEqual(10, b.Snapshot.Day);
            Assert.AreEqual(40, b.Snapshot.Money);
            Assert.IsFalse(b.Snapshot.IsEnded);

            var c = Day(9, 260);
            var rc = Night(c);
            CollectionAssert.AreEqual(new[] { "S7" }, rc.Beats);
            Assert.AreEqual(10, c.Snapshot.Day);
            Assert.AreEqual(0, c.Snapshot.Money);
            Assert.IsTrue(c.Snapshot.IsEnded);
            Assert.AreEqual(RunEndReason.Bankrupt, c.Snapshot.EndReason);
            CollectionAssert.Contains(c.Snapshot.StoryLog, "S7", "할당량을 낸 뒤 파산 (R-016)");
        }

        [Test]
        public void F015_AC03_EveryMorningAndQuota_FullCalendar()
        {
            // Beats per night from day 1 with enough money for every quota: S3 (3), S5 (6), S6 (morning 8), S7 (9), S8 (12).
            var g = Day(1, 1000);
            var expected = new[] { "", "", "S3", "", "", "S5", "S6", "", "S7", "", "", "S8" };
            for (int night = 1; night <= 12; night++)
                Assert.AreEqual(expected[night - 1], string.Join(",", Night(g).Beats), "night " + night);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6", "S7", "S8" }, g.Snapshot.StoryLog);
        }

        [Test]
        public void F015_AC04_AfterRestore_LogIsTheSnapshots_AndS5FiresOnNight6()
        {
            var g = F001V3QuotaTests.Ac08Run();
            Times(3, () => Night(g));      // night 6: 12 < 100
            var r = Ok(g, g.RestoreChapter());
            CollectionAssert.IsEmpty(r.Beats);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3" }, g.Snapshot.StoryLog);
            int[] after = { 47, 82, 117 };
            for (int day = 4; day <= 6; day++)
            {
                Sit(g);
                Ref(g, ModelIds.Plane);
                Ref(g, ModelIds.House);
                Ref(g, ModelIds.Envelope);
                Ref(g, ModelIds.Hat);
                Ref(g, ModelIds.House);
                Ref(g, ModelIds.Plane);
                var n = Night(g);
                Assert.AreEqual(47, n.Settlement.Total, "day " + day);
                if (day < 6) Assert.AreEqual(after[day - 4], g.Snapshot.Money, "day " + day);
                else
                {
                    Assert.AreEqual(117, n.Settlement.Quota.MoneyBefore);
                    CollectionAssert.AreEqual(new[] { "S5" }, n.Beats);
                }
            }
            var s = g.Snapshot;
            Assert.AreEqual(7, s.Day);
            Assert.AreEqual(17, s.Money);
            Assert.AreEqual(2, s.QuotasPaidCount);
            Assert.AreEqual(130, s.QuotasPaidTotal);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5" }, s.StoryLog);
            Assert.IsFalse(s.IsEnded);
        }

        [Test]
        public void R024_ABeatAfterTheSnapshotFiresAgainAfterRestore()
        {
            // Chapter-1 restore: S4 (fired after the snapshot) is not in the restored log, so opening B3 fires it again.
            var h = new OrigamiGame();
            Shelf(h);
            CollectionAssert.AreEqual(new[] { "S4" }, Ok(h, h.OpenBook(BookIds.B3)).Beats);
            Ok(h, h.CloseBook());
            Times(3, () => Night(h));      // night 3 fails, snapshot = chapter 1 (before S4)
            Ok(h, h.RestoreChapter());
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, h.Snapshot.StoryLog);
            Shelf(h);
            CollectionAssert.AreEqual(new[] { "S4" }, Ok(h, h.OpenBook(BookIds.B3)).Beats, "S4 again in the new time line");
        }

        [Test]
        public void R024_RejectedCommandsFireNothing()
        {
            var g = new OrigamiGame();
            Rejected(g, x => x.OpenBook(BookIds.B3), RejectReason.WrongMode);
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, g.Snapshot.StoryLog);
            Shelf(g);
            Rejected(g, x => x.OpenBook(BookIds.Boss), RejectReason.NotAvailable);
            Assert.AreEqual(2, g.Snapshot.StoryLog.Count);
            Ok(g, g.CloseBook());
            Times(2, () => Night(g));
            Sit(g);
            Times(6, () => Waste(g));
            Rejected(g, x => x.TakeSheet(), RejectReason.NoSheetsLeft);
            Assert.AreEqual(2, g.Snapshot.StoryLog.Count);
        }
    }
}
