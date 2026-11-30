using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Game;
using Origami.Core.Recognition;
using Origami.Core.Run;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Game
{
    // F-010 AC-01~AC-06 finish / discard / display with price tags (R-009, R-012, R-015, A3-7) and F-011 AC-01~AC-04, AC-06,
    // AC-07 sale / settlement with the popular book and saturation (R-015, R-016). AC-05 (the full price table) is the pure
    // Economy/SaturationPricingTests (T4) and Catalog/CatalogCompleteTests (T9).
    public class F010F011Tests
    {
        [Test]
        public void F010_AC01_RefHouse()
        {
            var g = new OrigamiGame();
            Sit(g);
            var r = Ref(g, ModelIds.House);
            Assert.IsTrue(r.Recognition.IsPiece);
            var s = g.Snapshot;
            Assert.AreEqual(1, s.Display.Count);
            var d = s.Display[0];
            Assert.AreEqual(ModelIds.House, d.ModelId);
            Assert.AreEqual(BookIds.B1, d.BookId);
            Assert.AreEqual(Grade.Star3, d.Grade);
            Assert.AreEqual(100, d.Percent);   // exact reference state
            Assert.AreEqual(r.Recognition.Score, d.Score);
            Assert.AreEqual(Grading.Percent(d.Score), d.Percent);
            Assert.IsNotNull(d.Shape);
            Assert.AreEqual(1, d.CopyIndex);
            Assert.IsTrue(d.Popular, "day 1 popular book B1");
            Assert.AreEqual(18, d.Price);
            Assert.AreEqual(1, s.Completions.Get(ModelIds.House, Grade.Star3));
            Assert.IsNull(s.Sheet);
            Assert.AreEqual(20, s.Money);
        }

        [Test]
        public void F010_AC01_DisplayShapeIsThePlayersState()
        {
            var g = new OrigamiGame();
            Sit(g);
            Take(g);
            FoldSteps(g, ModelIds.House);
            var state = g.Snapshot.Sheet.State;
            Finish(g);
            Assert.AreSame(state, g.Snapshot.Display[0].Shape);
        }

        [Test]
        public void F010_AC02_NoFolds()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ref(g, ModelIds.House);
            Take(g);
            Assert.AreEqual(18, g.Snapshot.Money);
            Rejected(g, x => x.Finish(), RejectReason.NoFolds);
            Fold(g, V(-1, 1), V(-1, -1));
            Ok(g, g.Undo());
            Rejected(g, x => x.Finish(), RejectReason.NoFolds);
            Ok(g, g.Flip());
            Rejected(g, x => x.Finish(), RejectReason.NoFolds);
        }

        [Test]
        public void F010_AC03_CrumpledPaper()
        {
            var g = new OrigamiGame();
            Sit(g);
            Take(g);
            Fold(g, V(-1, 1), V(-1, -1));
            var r = Finish(g);
            Assert.IsFalse(r.Recognition.IsPiece);
            Assert.IsNull(r.Recognition.ModelId);
            Assert.AreEqual(Grade.None, r.Recognition.Grade);
            Assert.AreEqual(ModelIds.House, r.Recognition.BestModelId);
            Assert.AreEqual(0.728, r.Recognition.BestScore, 0.01);   // CONTENT §4.3 T-01 ±0.01
            var s = g.Snapshot;
            Assert.AreEqual(1, s.FailureCount);
            Assert.AreEqual(0, s.Display.Count);
            Assert.IsTrue(s.Completions.Equals(CompletionCounts.Empty));
            Assert.IsNull(s.Sheet);
        }

        [Test]
        public void F010_AC04_Waste()
        {
            var g = new OrigamiGame();
            Sit(g);
            Waste(g);
            Assert.AreEqual(1, g.Snapshot.FailureCount);
            Assert.AreEqual(0, g.Snapshot.Display.Count);
            Assert.AreEqual(20, g.Snapshot.Money);
            Assert.IsNull(g.Snapshot.Sheet);
        }

        [Test]
        public void F010_AC05_SixHousesInOneDay()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Ref(g, ModelIds.House));
            Assert.AreEqual(6, g.Snapshot.Display.Count);
            Assert.AreEqual(0, g.Snapshot.SheetsLeft);
            Assert.AreEqual(10, g.Snapshot.Money);
            Assert.AreEqual(6, g.Snapshot.Completions.Get(ModelIds.House, Grade.Star3));
            int[] k = { 1, 2, 3, 4, 5, 6 };
            for (int i = 0; i < 6; i++) Assert.AreEqual(k[i], g.Snapshot.Display[i].CopyIndex);
        }

        [Test]
        public void F010_AC06_PriceTags_FixedWhenDisplayed()
        {
            var g = new OrigamiGame();
            Sit(g);
            Var(g, 0.06);
            var first = g.Snapshot.Display[0];
            Assert.AreEqual((Grade.Star2, 1, true, 12), (first.Grade, first.CopyIndex, first.Popular, first.Price));
            Ref(g, ModelIds.House);
            Var(g, 0.15);
            var d = g.Snapshot.Display;
            CollectionAssert.AreEqual(new[] { 12, 10, 2 }, new[] { d[0].Price, d[1].Price, d[2].Price });
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, new[] { d[0].CopyIndex, d[1].CopyIndex, d[2].CopyIndex });
            Assert.AreSame(first, d[0], "an earlier tag never changes (the same piece object)");
            // = the night price (A3-7: NightRules.Price over the same display)
            var r = Night(g);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(d[i].Price, r.Settlement.Lines[i].Price, "slot " + i);
                Assert.AreEqual(d[i].CopyIndex, r.Settlement.Lines[i].CopyIndex);
                Assert.AreEqual(d[i].Popular, r.Settlement.Lines[i].Popular);
                Assert.AreEqual(d[i].BookId, r.Settlement.Lines[i].BookId);
            }
        }

        [Test]
        public void F010_AC06_PriceTag_IsTheNightRulesPriceOfTheDisplay()
        {
            // A3-7 at every slot: the tag of slot i = NightRules.Price(display 1..i, today's popular book)[i].
            var g = Day(4, 60, BookIds.B1, BookIds.B3);   // popular B3
            Sit(g);
            Ref(g, ModelIds.Dog);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Dog);
            Var(g, 0.06);
            Ref(g, ModelIds.Dog);
            var d = g.Snapshot.Display;
            var items = new System.Collections.Generic.List<SaleItem>();
            foreach (var p in d) items.Add(new SaleItem(p.ModelId, ModelCatalog.Find(p.ModelId).BookId, ModelCatalog.Find(p.ModelId).BasePrice, p.Grade));
            var priced = NightRules.Price(items, BookIds.B3);
            for (int i = 0; i < d.Count; i++)
            {
                Assert.AreEqual(priced[i].Price, d[i].Price, "slot " + i);
                Assert.AreEqual(priced[i].CopyIndex, d[i].CopyIndex, "slot " + i);
                Assert.AreEqual(priced[i].Popular, d[i].Popular, "slot " + i);
            }
            CollectionAssert.AreEqual(new[] { 40, 12, 24, 4, 12 }, new[] { d[0].Price, d[1].Price, d[2].Price, d[3].Price, d[4].Price });
        }

        [Test]
        public void F011_AC01_PlaneDay1()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Ref(g, ModelIds.Plane));
            Assert.AreEqual(10, g.Snapshot.Money);
            var r = Night(g);
            Assert.AreEqual(6, r.Settlement.Lines.Count);
            int[] prices = { 13, 7, 3, 3, 3, 3 };
            for (int i = 0; i < 6; i++)
            {
                var l = r.Settlement.Lines[i];
                Assert.AreEqual(ModelIds.Plane, l.ModelId);
                Assert.AreEqual(BookIds.B1, l.BookId);
                Assert.AreEqual(Grade.Star3, l.Grade);
                Assert.IsTrue(l.Popular);
                Assert.AreEqual(i + 1, l.CopyIndex);
                Assert.AreEqual(prices[i], l.Price, "slot " + i);
            }
            Assert.AreEqual(32, r.Settlement.Total);
            Assert.AreEqual(42, r.Settlement.MoneyAfter);
            Assert.AreEqual(42, g.Snapshot.Money);
            Assert.AreEqual(32, g.Snapshot.TotalSales);
            Assert.AreEqual(2, g.Snapshot.Day);
            Assert.AreEqual(6, g.Snapshot.Sales.Get(ModelIds.Plane));
            Assert.AreEqual(0, g.Snapshot.Display.Count);
        }

        [Test]
        public void F011_AC02_MixedSales()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Plane);
            Assert.AreEqual(10, g.Snapshot.Money);
            var r = Night(g);
            int[] prices = { 13, 18, 7, 10, 5, 3 };
            for (int i = 0; i < 6; i++) Assert.AreEqual(prices[i], r.Settlement.Lines[i].Price, "slot " + i);
            Assert.AreEqual(56, r.Settlement.Total);
            Assert.AreEqual(66, g.Snapshot.Money);
            Assert.AreEqual(3, g.Snapshot.Sales.Get(ModelIds.Plane));
            Assert.AreEqual(3, g.Snapshot.Sales.Get(ModelIds.House));
            Assert.AreEqual(6, g.Snapshot.Sales.Sum);
        }

        [Test]
        public void F011_AC03_AC07_DisplayOrderChangesThePrice()
        {
            var g = new OrigamiGame();
            Sit(g);
            Assert.AreEqual(Grade.Star2, Var(g, 0.06).Recognition.Grade);
            Assert.AreEqual(Grade.Star3, Ref(g, ModelIds.House).Recognition.Grade);
            Assert.AreEqual(Grade.Star1, Var(g, 0.15).Recognition.Grade);
            Assert.AreEqual(16, g.Snapshot.Money);
            var r = Night(g);
            var lines = r.Settlement.Lines;
            Assert.AreEqual(3, lines.Count);
            Assert.AreEqual((ModelIds.House, Grade.Star2, 1, 12), (lines[0].ModelId, lines[0].Grade, lines[0].CopyIndex, lines[0].Price));
            Assert.AreEqual((ModelIds.House, Grade.Star3, 2, 10), (lines[1].ModelId, lines[1].Grade, lines[1].CopyIndex, lines[1].Price));
            Assert.AreEqual((ModelIds.House, Grade.Star1, 3, 2), (lines[2].ModelId, lines[2].Grade, lines[2].CopyIndex, lines[2].Price));
            Assert.AreEqual(24, r.Settlement.Total);
            Assert.AreEqual(QuotaStatus.None, r.Settlement.Quota.Status, "AC-07: 할당량 없음");
            Assert.AreEqual(40, r.Settlement.MoneyAfter);
            Assert.AreEqual(40, g.Snapshot.Money);
            Assert.AreEqual(1, r.Settlement.SettledDay);

            var h = new OrigamiGame();
            Sit(h);
            Ref(h, ModelIds.House);
            Var(h, 0.06);
            Var(h, 0.15);
            var r2 = Night(h);
            CollectionAssert.AreEqual(new[] { 18, 7, 2 }, new[] { r2.Settlement.Lines[0].Price, r2.Settlement.Lines[1].Price, r2.Settlement.Lines[2].Price });
            Assert.AreEqual(27, r2.Settlement.Total);
            Assert.AreEqual(43, h.Snapshot.Money);
        }

        [Test]
        public void F011_AC04_NotThePopularBook()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Ref(g, ModelIds.Plane));
            Night(g);                       // day 2, popular B2
            Assert.AreEqual(BookIds.B2, g.Snapshot.PopularBookId);
            Sit(g);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Plane);
            Assert.AreEqual(38, g.Snapshot.Money);
            var r = Night(g);
            Assert.AreEqual(12, r.Settlement.Lines[0].Price);
            Assert.AreEqual(9, r.Settlement.Lines[1].Price);
            Assert.IsFalse(r.Settlement.Lines[0].Popular);
            Assert.IsFalse(r.Settlement.Lines[1].Popular);
            Assert.AreEqual(21, r.Settlement.Total);
            Assert.AreEqual(59, g.Snapshot.Money);
        }

        [Test]
        public void F011_AC06_EmptyDisplay()
        {
            var g = new OrigamiGame();
            var r = Night(g);
            Assert.AreEqual(0, r.Settlement.Lines.Count);
            Assert.AreEqual(0, r.Settlement.Total);
            Assert.AreEqual(20, g.Snapshot.Money);
            Assert.AreEqual(20, r.Settlement.MoneyAfter);
            Assert.AreEqual(2, g.Snapshot.Day);
            Assert.AreEqual(0, g.Snapshot.TotalSales);
        }

        [Test]
        public void F011_AC07_SettlementOfAQuotaNight()
        {
            var h = new OrigamiGame();
            Sit(h);
            Times(6, () => Ref(h, ModelIds.Plane));
            Night(h);
            Night(h);
            var r = Night(h).Settlement;
            Assert.AreEqual(3, r.SettledDay);
            Assert.AreEqual(0, r.Lines.Count);
            Assert.AreEqual(0, r.Total);
            Assert.AreEqual(QuotaStatus.Paid, r.Quota.Status);
            Assert.AreEqual((1, 3, 30), (r.Quota.Quota.Number, r.Quota.Quota.Night, r.Quota.Quota.Amount));
            Assert.AreEqual(12, r.MoneyAfter);
            Assert.AreEqual(4, r.NextDay);
        }

        [Test]
        public void R016_SettlementUsesTheSettledDaysPopularBook()
        {
            // Day 4 (popular B3): a dog sells at the popular price, house at the normal price; the next popular book is day 5's (B2).
            var g = Day(4, 60, BookIds.B1, BookIds.B3);
            Sit(g);
            Ref(g, ModelIds.Dog);
            Ref(g, ModelIds.House);
            var r = Night(g);
            Assert.IsTrue(r.Settlement.Lines[0].Popular);
            Assert.AreEqual(BookIds.B3, r.Settlement.Lines[0].BookId);
            Assert.AreEqual(40, r.Settlement.Lines[0].Price);
            Assert.IsFalse(r.Settlement.Lines[1].Popular);
            Assert.AreEqual(12, r.Settlement.Lines[1].Price);
            Assert.AreEqual(BookIds.B2, r.Settlement.NextPopularBookId);
            Assert.AreEqual(BookIds.B2, g.Snapshot.PopularBookId);
            Assert.AreEqual(1, g.Snapshot.Sales.Get(ModelIds.Dog));
        }

        [Test]
        public void R016_Night12_SalesCountBeforeTheQuota()
        {
            // was R016_Day7SalesAreCountedBeforeTheEnd (v2 7-day end): night 12 sells, then pays 610, then day 13.
            var g = Day(12, 600);
            Sit(g);
            Ref(g, ModelIds.Plane);         // free tutorial sheet, plane ★3 normal on day 12 (popular B6) = 9
            var r = Night(g);
            Assert.AreEqual(9, r.Settlement.Total);
            Assert.AreEqual(609, r.Settlement.Quota.MoneyBefore);
            Assert.AreEqual(QuotaStatus.Failed, r.Settlement.Quota.Status, "609 < 610");
            Assert.AreEqual(RunEndReason.QuotaFailed, r.Settlement.EndReason);
            Assert.AreEqual(609, g.Snapshot.Money);
            Assert.AreEqual(12, g.Snapshot.Day);

            var h = Day(12, 601);
            Sit(h);
            Ref(h, ModelIds.Plane);
            var paid = Night(h);
            Assert.AreEqual(QuotaStatus.Paid, paid.Settlement.Quota.Status);
            Assert.AreEqual(0, h.Snapshot.Money);
            Assert.AreEqual(13, h.Snapshot.Day);
            Assert.AreEqual(1, h.Snapshot.Sales.Get(ModelIds.Plane));
        }
    }
}
