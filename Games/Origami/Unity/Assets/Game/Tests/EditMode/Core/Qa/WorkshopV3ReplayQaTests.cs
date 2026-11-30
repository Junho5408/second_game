using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Recognition;
using Origami.Core.Run;
using static Origami.Tests.Qa.WsDriver;

namespace Origami.Tests.Qa
{
    /// <summary>
    /// QA ORIGAMI-046: independent black-box replays of v3 FEATURE [Core] AC scripts (F-001, F-003, F-008, F-010, F-011, F-012, F-015)
    /// and extra R-023 restore = replay cases. Every expected number was recomputed by QA from GAME_RULES R-015/R-016/R-022/R-023 and
    /// CONTENT §1 base prices (plane 6, house 8, envelope 5, hat 5, dog 18), not copied from the developer's tests.
    /// Folding of plane/house/dog uses the QA transcription (V2SpecBook); envelope/hat (new in v3) use ModelCatalog steps.
    /// </summary>
    public class WorkshopV3ReplayQaTests
    {
        private const string Door = "door";

        // ---------------------------------------------------------------- helpers

        /// <summary>Ref(m) through the catalogue steps (for v3-only models not in the QA transcription).</summary>
        private static void RefCat3(OrigamiGame g, string id)
        {
            Ok(g, x => x.TakeSheet(), "take " + id);
            foreach (var s in ModelCatalog.Find(id).Steps)
            {
                var st = s;
                switch (st.Kind)
                {
                    case FoldStepKind.Fold: Ok(g, x => x.Fold(st.Grab, st.Drop, st.Mountain, st.Layers), id); break;
                    case FoldStepKind.Crease: Ok(g, x => x.Crease(st.Grab, st.Drop, st.Layers), id); break;
                    default: Ok(g, x => x.Flip(), id); break;
                }
            }
            var rec = Ok(g, x => x.Finish(), "finish " + id).Recognition;
            Assert.That((rec.ModelId, rec.Grade, rec.Percent), Is.EqualTo((id, Grade.Star3, 100)), "Ref " + id);
        }

        private static CommandResult NightR(OrigamiGame g)
        {
            if (g.Snapshot.Mode == WorkshopMode.Seated) Stand(g);
            Ok(g, x => x.Interact(Bed), "bed");
            return Ok(g, x => x.Sleep(true), "sleep");
        }

        /// <summary>F-001 AC-08 command list: Sit, Ref(plane)×6, Night×3 → day-4 morning.</summary>
        private static OrigamiGame Ac08Run()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Ref3(g, "plane"));
            Assert.That(g.Snapshot.Money, Is.EqualTo(10), "20 − 5 paid sheets × 2");
            Assert.That(Night(g).Total, Is.EqualTo(13 + 7 + 3 + 3 + 3 + 3));
            Assert.That(g.Snapshot.Money, Is.EqualTo(42));
            Night(g);
            return g;
        }

        /// <summary>F-015 AC-04 day: Sit, plane, house, envelope, hat, house, plane, Night (B1 not popular on days 4-6).</summary>
        private static CommandResult Ac04Day(OrigamiGame g)
        {
            Sit(g);
            Ref3(g, "plane");
            Ref3(g, "house");
            RefCat3(g, "envelope");
            RefCat3(g, "hat");
            Ref3(g, "house");
            Ref3(g, "plane");
            var r = NightR(g);
            // plane ★3 floor(6·150·100/10000)=9, 2nd floor(9·60/100)=5; house 12, 2nd 7; envelope/hat floor(7.5)=7
            CollectionAssert.AreEqual(new[] { 9, 12, 7, 7, 7, 5 }, r.Settlement.Lines.Select(l => l.Price).ToArray());
            Assert.That(r.Settlement.Total, Is.EqualTo(47));
            return r;
        }

        private static void Same(GameSnapshot expected, GameSnapshot actual, string what) =>
            Origami.Tests.Game.GameScenarios.AssertSameState(expected, actual, what, "RetryCount");

        // ---------------------------------------------------------------- F-001

        [Test]
        public void Qa_F001_AC05_AND_F012_AC08_BankruptRun_ThenRestoreIsNewRun()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Waste(g));
            Assert.That((g.Snapshot.Money, g.Snapshot.SheetsLeft), Is.EqualTo((10, 0)));
            Rej(g, x => x.TakeSheet(), RejectReason.NoSheetsLeft);
            Night(g);
            Assert.That((g.Snapshot.Day, g.Snapshot.Money), Is.EqualTo((2, 10)));
            Sit(g);
            Times(5, () => Waste(g));
            Assert.That(g.Snapshot.Money, Is.EqualTo(0));
            Rej(g, x => x.TakeSheet(), RejectReason.NotEnoughMoney);
            Assert.That(g.Snapshot.SheetsLeft, Is.EqualTo(1));
            var st = Night(g);
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.Day, s.Money, s.FailureCount, s.EndingId), Is.EqualTo((RunEndReason.Bankrupt, 3, 0, 11, "BAD-1")));
            Assert.That(st.EndReason, Is.EqualTo(RunEndReason.Bankrupt));
            // F-012 AC-08 records
            Assert.That((s.TotalSales, s.TotalPaperCost, s.QuotasPaidTotal, s.RetryCount), Is.EqualTo((0, 20, 0, 0)));
            Assert.That(s.RetryChapter, Is.EqualTo(1));
            Ok(g, x => x.RestoreChapter());
            Same(new OrigamiGame().Snapshot, g.Snapshot, "bankrupt on day 3 → chapter 1 = NewRun");
            Assert.That(g.Snapshot.RetryCount, Is.EqualTo(1));
        }

        [Test]
        public void Qa_F001_AC06_MorningMoneyTwo_NotBankrupt_ThenQuotaFailed()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Waste(g));
            Night(g);
            Sit(g);
            Times(4, () => Waste(g));
            Assert.That(g.Snapshot.Money, Is.EqualTo(2));
            Night(g);
            Assert.That((g.Snapshot.Day, g.Snapshot.IsEnded, g.Snapshot.Money), Is.EqualTo((3, false, 2)));
            var st = Night(g);
            Assert.That((g.Snapshot.EndReason, g.Snapshot.Day), Is.EqualTo((RunEndReason.QuotaFailed, 3)));
            Assert.That((st.Quota.Status, st.Quota.Quota.Amount, st.Quota.Shortfall), Is.EqualTo((QuotaStatus.Failed, 30, 28)));
        }

        [Test]
        public void Qa_F001_AC08_QuotaPaid_Night3_SnapshotIsDay4()
        {
            var g = Ac08Run();
            var r = NightR(g);
            var s = g.Snapshot;
            Assert.That((r.Settlement.Quota.Status, r.Settlement.Quota.Quota.Night, r.Settlement.Quota.Quota.Amount),
                Is.EqualTo((QuotaStatus.Paid, 3, 30)));
            Assert.That(r.Settlement.Lines.Count, Is.EqualTo(0));
            Assert.That((s.Day, s.Money, s.QuotasPaidCount, s.QuotasPaidTotal, s.IsEnded), Is.EqualTo((4, 12, 1, 30, false)));
            CollectionAssert.AreEqual(new[] { "S3" }, r.Beats);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3" }, s.StoryLog);
            Assert.That(s.RetryChapter, Is.EqualTo(2), "last snapshot = day-4 morning (chapter 2)");
        }

        [Test]
        public void Qa_F001_AC09_ExactQuota_ThenBankrupt_AND_F012_AC05_RestoreChapter1()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ref3(g, "house");                // free tutorial sheet, ★3 day 1 popular: floor(8·150·150/10000) = 18
            Times(4, () => Waste(g));
            Assert.That(g.Snapshot.Money, Is.EqualTo(12));
            Night(g);
            Assert.That(g.Snapshot.Money, Is.EqualTo(30));
            Night(g);
            var r = NightR(g);
            CollectionAssert.AreEqual(new[] { "S3" }, r.Beats);
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.Day, s.Money, s.QuotasPaidTotal, s.EndingId), Is.EqualTo((RunEndReason.Bankrupt, 4, 0, 30, "BAD-1")));
            Assert.That(s.RetryChapter, Is.EqualTo(1), "no snapshot on a bankrupt morning");
            Ok(g, x => x.RestoreChapter());
            Same(new OrigamiGame().Snapshot, g.Snapshot, "F-012 AC-05");
        }

        [Test]
        public void Qa_F001_AC10_OneShort()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ref3(g, "house");
            Times(5, () => Waste(g));
            Assert.That(g.Snapshot.Money, Is.EqualTo(10));
            Night(g);
            Assert.That(g.Snapshot.Money, Is.EqualTo(28));
            Night(g);
            Night(g);
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.Day, s.Money, s.QuotasPaidTotal), Is.EqualTo((RunEndReason.QuotaFailed, 3, 28, 0)));
        }

        [Test]
        public void Qa_F001_AC11_Night12_Day13Morning_AndOneShortRestoresToTheSetupMorning()
        {
            var g = Day(12, 610);
            var r = NightR(g);
            var s = g.Snapshot;
            Assert.That((r.Settlement.Quota.Status, r.Settlement.Quota.Quota.Night, r.Settlement.Quota.Quota.Amount),
                Is.EqualTo((QuotaStatus.Paid, 12, 610)));
            Assert.That((s.Day, s.Money, s.IsEnded, s.SheetsLeft, s.Mode), Is.EqualTo((13, 0, false, 0, WorkshopMode.Walking)));
            CollectionAssert.AreEqual(new[] { "S8" }, r.Beats);
            Assert.That(s.RetryChapter, Is.EqualTo(5), "boss-eve snapshot");

            var f = Day(12, 609);
            NightR(f);
            Assert.That((f.Snapshot.EndReason, f.Snapshot.Day, f.Snapshot.Money), Is.EqualTo((RunEndReason.QuotaFailed, 12, 609)));
            Assert.That(f.Snapshot.RetryChapter, Is.EqualTo(4));
            Ok(f, x => x.RestoreChapter());
            Same(Day(12, 609).Snapshot, f.Snapshot, "C-360: the setup state is the last snapshot");
        }

        [Test]
        public void Qa_F001_AC12_NonQuotaNights()
        {
            var g = Day(4, 5);
            var r = NightR(g);
            Assert.That((g.Snapshot.Day, g.Snapshot.Money, r.Settlement.Quota.Status), Is.EqualTo((5, 5, QuotaStatus.None)));
            var b = Day(5, 1);
            NightR(b);
            Assert.That((b.Snapshot.EndReason, b.Snapshot.Day), Is.EqualTo((RunEndReason.Bankrupt, 6)));
        }

        // ---------------------------------------------------------------- F-003

        [Test]
        public void Qa_F003_AC08_Day13Walking()
        {
            var g = Day(13, 50);
            Rej(g, x => x.Interact(Table), RejectReason.WrongMode);
            Rej(g, x => x.Interact(Bed), RejectReason.WrongMode);
            Ok(g, x => x.Interact(Bookshelf));
            Assert.That(g.Snapshot.Mode, Is.EqualTo(WorkshopMode.Bookshelf));
            Ok(g, x => x.CloseBook());
            Ok(g, x => x.Interact(Counter));
            Assert.That(g.Snapshot.Mode, Is.EqualTo(WorkshopMode.Counter));
            Rej(g, x => x.Interact(Door), RejectReason.WrongMode, "door from the counter view: WrongMode first");
            Ok(g, x => x.CloseCounter());
            Rej(g, x => x.Interact(Door), RejectReason.UnknownTarget);
        }

        // ---------------------------------------------------------------- F-008

        [Test]
        public void Qa_F008_AC02_AC03_BuyBook_AndRejectionOrder()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Ref3(g, "plane"));
            Night(g);
            Assert.That(g.Snapshot.Money, Is.EqualTo(42));
            // AC-03: walking → WrongMode before UnknownBook
            Rej(g, x => x.BuyBook("B2"), RejectReason.WrongMode);
            Rej(g, x => x.BuyBook("B7"), RejectReason.WrongMode);
            Sit(g);
            Rej(g, x => x.BuyBook("B2"), RejectReason.WrongMode, "seated, book closed");
            Ok(g, x => x.OpenBook(null));
            Assert.That(g.Snapshot.CurrentBookId, Is.EqualTo("B1"));
            Ok(g, x => x.BuyBook("B2"));
            var s = g.Snapshot;
            Assert.That((s.Money, s.TotalBookCost), Is.EqualTo((12, 30)));
            CollectionAssert.AreEqual(new[] { "B1", "B2" }, s.OwnedBookIds);
            // AC-02 rejections
            Rej(g, x => x.BuyBook("B2"), RejectReason.AlreadyOwned);
            Rej(g, x => x.BuyBook("B1"), RejectReason.AlreadyOwned);
            foreach (var bad in new[] { "B7", "", null, "BOSS" }) Rej(g, x => x.BuyBook(bad), RejectReason.UnknownBook, "id " + bad);

            var z = Day(2, 0);
            Ok(z, x => x.Interact(Bookshelf));
            Rej(z, x => x.BuyBook("B1"), RejectReason.AlreadyOwned, "AlreadyOwned before money");
            Rej(z, x => x.BuyBook("B2"), RejectReason.NotEnoughMoney);
            Assert.That(z.Snapshot.Money, Is.EqualTo(0));
            // money = price is enough (R-014)
            var e = Day(2, 30);
            Ok(e, x => x.Interact(Bookshelf));
            Ok(e, x => x.BuyBook("B2"));
            Assert.That(e.Snapshot.Money, Is.EqualTo(0));
        }

        // ---------------------------------------------------------------- F-010 / F-011

        [Test]
        public void Qa_F010_AC03_HalfFoldIsCrumpled_NearestHouse()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ok(g, x => x.TakeSheet());
            Ok(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0));
            var rec = Ok(g, x => x.Finish()).Recognition;
            Assert.That(rec.IsPiece, Is.False);
            Assert.That(rec.BestModelId, Is.EqualTo("house"));
            Assert.That(rec.BestScore, Is.EqualTo(0.728).Within(0.01), "CONTENT §4.3 T-01");
            Assert.That((g.Snapshot.FailureCount, g.Snapshot.Display.Count), Is.EqualTo((1, 0)));
        }

        [Test]
        public void Qa_F010_AC06_F011_AC03_DisplayOrderAndTags()
        {
            var g = new OrigamiGame();
            Sit(g);
            Assert.That(Var(g, 0.06).Grade, Is.EqualTo(Grade.Star2));
            Ref3(g, "house");
            Assert.That(Var(g, 0.15).Grade, Is.EqualTo(Grade.Star1));
            // ★2 floor(8·100·150/10000)=12 k1; ★3 18 → k2 floor(18·0.6)=10; ★1 floor(8·60·150/10000)=7 → k3 floor(7·0.3)=2
            CollectionAssert.AreEqual(new[] { 12, 10, 2 }, g.Snapshot.Display.Select(p => p.Price).ToArray());
            Assert.That(g.Snapshot.Money, Is.EqualTo(16));
            var st = Night(g);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, st.Lines.Select(l => l.CopyIndex).ToArray());
            Assert.That((st.Total, g.Snapshot.Money, st.Quota.Status), Is.EqualTo((24, 40, QuotaStatus.None)));

            var h = new OrigamiGame();
            Sit(h);
            Ref3(h, "house");
            Var(h, 0.06);
            Var(h, 0.15);
            // 18 + floor(12·0.6)=7 + 2
            Assert.That(Night(h).Total, Is.EqualTo(27));
            Assert.That(h.Snapshot.Money, Is.EqualTo(43));
        }

        [Test]
        public void Qa_F011_AC02_MixedSales_AND_AC04_NotPopular()
        {
            var g = new OrigamiGame();
            Sit(g);
            foreach (var m in new[] { "plane", "house", "plane", "house", "house", "plane" }) Ref3(g, m);
            Assert.That(g.Snapshot.Money, Is.EqualTo(10));
            var st = Night(g);
            CollectionAssert.AreEqual(new[] { 13, 18, 7, 10, 5, 3 }, st.Lines.Select(l => l.Price).ToArray());
            Assert.That((st.Total, g.Snapshot.Money), Is.EqualTo((56, 66)));
            Assert.That((g.Snapshot.Sales.Get("plane"), g.Snapshot.Sales.Get("house")), Is.EqualTo((3, 3)));

            var a = new OrigamiGame();          // F-011 AC-01 then AC-04 (day 2 popular B2)
            Sit(a);
            Times(6, () => Ref3(a, "plane"));
            Night(a);
            Assert.That(a.Snapshot.PopularBookId, Is.EqualTo("B2"));
            Sit(a);
            Ref3(a, "house");
            Ref3(a, "plane");
            Assert.That(a.Snapshot.Money, Is.EqualTo(38));
            var n = Night(a);
            Assert.That((n.Total, a.Snapshot.Money), Is.EqualTo((21, 59)));
        }

        // ---------------------------------------------------------------- F-012 / F-015 / R-023

        [Test]
        public void Qa_F012_AC04_F015_AC04_Day6Fail_RestoreDay4_EqualsReplay_ThenPayQuota2()
        {
            var g = Ac08Run();
            NightR(g);                          // night 3 paid → day 4
            Times(3, () => NightR(g));          // nights 4, 5, 6: 12 < 100
            Assert.That((g.Snapshot.EndReason, g.Snapshot.Day, g.Snapshot.RetryChapter), Is.EqualTo((RunEndReason.QuotaFailed, 6, 2)));
            var r = Ok(g, x => x.RestoreChapter());
            Assert.That(r.Beats, Is.Empty, "RestoreChapter fires nothing");
            var s = g.Snapshot;
            Assert.That((s.Day, s.Money, s.SheetsLeft, s.QuotasPaidCount, s.QuotasPaidTotal, s.Sales.Get("plane"), s.Mode, s.RetryCount),
                Is.EqualTo((4, 12, 6, 1, 30, 6, WorkshopMode.Walking, 1)));
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3" }, s.StoryLog);
            var replay = Ac08Run();
            NightR(replay);
            Same(replay.Snapshot, s, "restore day 4 = replay of F-001 AC-08");

            // F-015 AC-04: three B1 days, quota 2 paid; the restored run and the replay stay identical
            foreach (var x in new[] { g, replay })
            {
                Ac04Day(x);
                Assert.That(x.Snapshot.Money, Is.EqualTo(47));
                Ac04Day(x);
                Assert.That(x.Snapshot.Money, Is.EqualTo(82));
                var n6 = Ac04Day(x);
                Assert.That((n6.Settlement.Quota.Status, n6.Settlement.Quota.Quota.Amount), Is.EqualTo((QuotaStatus.Paid, 100)));
                CollectionAssert.AreEqual(new[] { "S5" }, n6.Beats);
                var t = x.Snapshot;
                Assert.That((t.Day, t.Money, t.QuotasPaidCount, t.QuotasPaidTotal, t.IsEnded), Is.EqualTo((7, 17, 2, 130, false)));
                CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5" }, t.StoryLog);
                Assert.That(t.RetryChapter, Is.EqualTo(3));
            }
            Same(replay.Snapshot, g.Snapshot, "continued after restore = replay");
        }

        [Test]
        public void Qa_R023_Day9Fail_RestoresDay7_NotDay4()
        {
            // Full command run to day 7, then fail night 9; the restore must land on the day-7 morning.
            var g = Ac08Run();
            NightR(g);                                       // day 4, 12
            Times(3, () => Ac04Day(g));                     // day 7, 17, quota 2 paid
            Times(3, () => NightR(g));                      // nights 7, 8, 9: 17 < 260
            var e = g.Snapshot;
            Assert.That((e.EndReason, e.Day, e.Money, e.RetryChapter), Is.EqualTo((RunEndReason.QuotaFailed, 9, 17, 3)));
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6" }, e.StoryLog);
            Ok(g, x => x.RestoreChapter());
            var s = g.Snapshot;
            Assert.That((s.Day, s.Money, s.QuotasPaidTotal, s.RetryCount), Is.EqualTo((7, 17, 130, 1)));
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5" }, s.StoryLog, "S6 (day 8) is after the snapshot");
            var replay = Ac08Run();
            NightR(replay);
            Times(3, () => Ac04Day(replay));
            Same(replay.Snapshot, s, "restore day 7 = replay to day 7");
            // S6 fires again on the day-8 morning of the new timeline
            CollectionAssert.AreEqual(new[] { "S6" }, NightR(g).Beats);
        }

        [Test]
        public void Qa_R023_Night9ExactPay_BankruptDay10_RestoresDay7()
        {
            // F-015 AC-03 third case reached by commands: no snapshot on the bankrupt day-10 morning, so chapter 3 is retried.
            var g = Day(7, 260);
            CollectionAssert.AreEqual(new[] { "S6" }, NightR(g).Beats);
            NightR(g);
            var n9 = NightR(g);
            CollectionAssert.AreEqual(new[] { "S7" }, n9.Beats);
            var e = g.Snapshot;
            Assert.That((e.EndReason, e.Day, e.Money, e.QuotasPaidTotal, e.RetryChapter), Is.EqualTo((RunEndReason.Bankrupt, 10, 0, 130 + 260, 3)), "D-360: Day(7) carries quotas 1-2 (130) as paid");
            CollectionAssert.Contains(e.StoryLog, "S7");
            Ok(g, x => x.RestoreChapter());
            Same(Day(7, 260).Snapshot, g.Snapshot, "back to the day-7 morning");
            CollectionAssert.DoesNotContain(g.Snapshot.StoryLog, "S7");
        }

        [Test]
        public void Qa_F015_AC03_MorningAndQuotaBeats()
        {
            var a = Day(7, 50);
            CollectionAssert.AreEqual(new[] { "S6" }, NightR(a).Beats);
            Assert.That(a.Snapshot.Day, Is.EqualTo(8));
            var b = Day(9, 300);
            CollectionAssert.AreEqual(new[] { "S7" }, NightR(b).Beats);
            Assert.That((b.Snapshot.Day, b.Snapshot.Money, b.Snapshot.IsEnded), Is.EqualTo((10, 40, false)));
            Assert.That(b.Snapshot.RetryChapter, Is.EqualTo(4), "day-10 snapshot");
            var c = Day(9, 260);
            CollectionAssert.AreEqual(new[] { "S7" }, NightR(c).Beats);
            Assert.That((c.Snapshot.EndReason, c.Snapshot.Day), Is.EqualTo((RunEndReason.Bankrupt, 10)));
            CollectionAssert.Contains(c.Snapshot.StoryLog, "S7");
        }

        [Test]
        public void Qa_F012_AC06_AC07_RestoreRejections_RepeatedRetries_NewRunClearsSnapshots()
        {
            var g = new OrigamiGame();
            Rej(g, x => x.RestoreChapter(), RejectReason.WrongMode, "in progress");
            Times(3, () => NightR(g));
            Assert.That(g.Snapshot.EndReason, Is.EqualTo(RunEndReason.QuotaFailed));
            Ok(g, x => x.RestoreChapter());
            Rej(g, x => x.RestoreChapter(), RejectReason.WrongMode, "right after a restore");
            Times(3, () => NightR(g));
            Ok(g, x => x.RestoreChapter());
            Assert.That(g.Snapshot.RetryCount, Is.EqualTo(2));
            Ok(g, x => x.NewRun());
            Assert.That(g.Snapshot.RetryCount, Is.EqualTo(0));

            // NewRun drops later snapshots: reach day 4 (chapter 2), NewRun, fail night 3 → chapter 1 again
            var h = Ac08Run();
            NightR(h);
            Assert.That(h.Snapshot.RetryChapter, Is.EqualTo(2));
            Ok(h, x => x.NewRun());
            Assert.That(h.Snapshot.RetryChapter, Is.EqualTo(1));
            Times(3, () => NightR(h));
            Ok(h, x => x.RestoreChapter());
            Same(new OrigamiGame().Snapshot, h.Snapshot, "chapter-1 snapshot of the new run");
            Assert.That(h.Snapshot.RetryCount, Is.EqualTo(1));
        }
    }
}
