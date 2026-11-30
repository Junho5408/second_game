using System;
using System.Collections.Generic;
using NUnit.Framework;
using Origami.Core.Book;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Game;
using Origami.Core.Recognition;
using Origami.Core.Screens;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Game
{
    // ARCHITECTURE §15.6 / A3-3: the Runtime compatibility shims behave as documented ("예외 없이 그럴듯하게 동작"). Core tests never
    // compile a call to a shim (0 × CS0618 in GT/): every shim is reached through reflection (ShimAssert.Invoke).
    public class V3ShimTests
    {
        private static readonly Type[] None = Type.EmptyTypes;
        private static readonly Type[] OneString = { typeof(string) };

        [Test]
        public void OrigamiGame_OpenBook_IsOpenBookNull()
        {
            var g = new OrigamiGame();
            Sit(g);
            var r = (CommandResult)ShimAssert.Invoke(typeof(OrigamiGame), g, "OpenBook", None);
            Assert.IsTrue(r.Accepted);
            Assert.IsTrue(g.Snapshot.BookOpen);
            Assert.AreEqual(BookIds.B1, g.Snapshot.CurrentBookId);
            Stand(g);
            var w = (CommandResult)ShimAssert.Invoke(typeof(OrigamiGame), g, "OpenBook", None);
            Assert.AreEqual(RejectReason.WrongMode, w.Reason);
        }

        [Test]
        public void OrigamiGame_BuyPage_BuysTheModelsBook()
        {
            var g = Day(2, 100);
            Shelf(g);
            var r = (CommandResult)ShimAssert.Invoke(typeof(OrigamiGame), g, "BuyPage", OneString, ModelIds.Dog);
            Assert.IsTrue(r.Accepted);
            CollectionAssert.AreEqual(new[] { BookIds.B1, BookIds.B3 }, g.Snapshot.OwnedBookIds);
            Assert.AreEqual(40, g.Snapshot.Money);
            Assert.AreEqual(RejectReason.AlreadyOwned,
                ((CommandResult)ShimAssert.Invoke(typeof(OrigamiGame), g, "BuyPage", OneString, ModelIds.Plane)).Reason);
            Assert.AreEqual(RejectReason.UnknownBook,
                ((CommandResult)ShimAssert.Invoke(typeof(OrigamiGame), g, "BuyPage", OneString, "unicorn")).Reason);
            Assert.AreEqual(RejectReason.UnknownBook,
                ((CommandResult)ShimAssert.Invoke(typeof(OrigamiGame), g, "BuyPage", OneString, new object[] { null })).Reason);
            Assert.AreEqual(RejectReason.NotEnoughMoney,
                ((CommandResult)ShimAssert.Invoke(typeof(OrigamiGame), g, "BuyPage", OneString, ModelIds.Tulip)).Reason);
        }

        [Test]
        public void ScreenFlow_OpenBookAndBuyPage_ForwardToV3()
        {
            var f = new ScreenFlow();
            f.AcknowledgeStory();          // S1
            Assert.IsTrue(f.Interact(InteractTargets.Table).Accepted);
            Assert.IsTrue(((CommandResult)ShimAssert.Invoke(typeof(ScreenFlow), f, "OpenBook", None)).Accepted);
            Assert.IsTrue(f.Snapshot.BookOpen);
            var r = (CommandResult)ShimAssert.Invoke(typeof(ScreenFlow), f, "BuyPage", OneString, ModelIds.Tulip);
            Assert.AreEqual(RejectReason.NotEnoughMoney, r.Reason);
            Assert.AreEqual(Origami.Core.Texts.GameTexts.RejectMessage(RejectReason.NotEnoughMoney, Origami.Core.Folding.FoldError.None),
                f.Message.Text);
            r = (CommandResult)ShimAssert.Invoke(typeof(ScreenFlow), f, "BuyPage", OneString, ModelIds.House);
            Assert.AreEqual(RejectReason.AlreadyOwned, r.Reason);
        }

        [Test]
        public void GameSnapshot_PopularModelId_IsAlwaysNull()
        {
            var g = new OrigamiGame();
            Assert.IsNull(ShimAssert.Invoke(typeof(GameSnapshot), g.Snapshot, "PopularModelId", None));
            Night(g);
            Assert.IsNull(ShimAssert.Invoke(typeof(GameSnapshot), g.Snapshot, "PopularModelId", None));
        }

        private static int OldPrice(string id, Grade grade, int day) =>
            (int)ShimAssert.Invoke(typeof(Pricing), null, "SalePrice", new[] { typeof(string), typeof(Grade), typeof(int) }, id, grade, day);

        [Test]
        public void Pricing_ModelGradeDay_IsTheFirstCopyPriceWithThePopularBook()
        {
            Assert.AreEqual(13, OldPrice(ModelIds.Plane, Grade.Star3, 1), "day 1 popular B1");
            Assert.AreEqual(9, OldPrice(ModelIds.Plane, Grade.Star3, 2), "day 2 popular B2");
            Assert.AreEqual(40, OldPrice(ModelIds.Dog, Grade.Star3, 4), "day 4 popular B3");
            Assert.AreEqual(27, OldPrice(ModelIds.Dog, Grade.Star3, 5));
            Assert.AreEqual(81, OldPrice(ModelIds.Tulip, Grade.Star3, 10), "B6 popular: 36 × 1.5 × 1.5");
            Assert.AreEqual(9, OldPrice(ModelIds.Plane, Grade.Star3, 13), "day 13: no popular book");
            for (int day = 1; day <= RuleConstants.BossDay; day++)
                foreach (var m in ModelCatalog.Models)
                    if (m.Sellable)
                        Assert.AreEqual(Pricing.SalePrice(m.BasePrice, Grade.Star2, m.BookId == BookCatalog.PopularBookId(day), 1),
                            OldPrice(m.Id, Grade.Star2, day), m.Id + " day " + day);
            Assert.Throws<ArgumentException>(() => OldPrice("unicorn", Grade.Star3, 1));
            Assert.Throws<ArgumentException>(() => OldPrice(null, Grade.Star3, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => OldPrice(ModelIds.Plane, Grade.Star3, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => OldPrice(ModelIds.Plane, Grade.Star3, 14));
            Assert.Throws<ArgumentOutOfRangeException>(() => OldPrice(ModelIds.Plane, Grade.None, 1));
        }

        // By name: typeof(BookLayout) would compile a use of the [Obsolete] shim.
        private static readonly Type LayoutType = typeof(BookCatalog).Assembly.GetType("Origami.Core.Catalog.BookLayout", true);

        private static object Layout(string member, Type[] types, params object[] args) =>
            ShimAssert.Invoke(LayoutType, null, member, types, args);

        [Test]
        public void BookLayout_IsTheB1View()
        {
            var b1 = BookCatalog.Find(BookIds.B1);
            var oneInt = new[] { typeof(int) };
            Assert.AreEqual(27, Layout("PageCount", None));
            Assert.AreEqual(0, Layout("ContentsPage", None));
            Assert.AreEqual(1, Layout("SymbolsPage", None));
            Assert.AreEqual(2, Layout("CoverPage", OneString, ModelIds.Plane));
            Assert.AreEqual(10, Layout("CoverPage", OneString, ModelIds.House));
            Assert.AreEqual(0, Layout("CoverPage", OneString, ModelIds.Dog), "not in B1 → 0");
            Assert.Throws<ArgumentException>(() => Layout("CoverPage", OneString, "unicorn"));
            Assert.Throws<ArgumentException>(() => Layout("CoverPage", OneString, new object[] { null }));
            for (int p = 0; p < b1.PageCount; p++)
            {
                Assert.AreEqual(b1.KindOf(p), Layout("KindOf", oneInt, p), "page " + p);
                Assert.AreEqual(b1.ModelAt(p), Layout("ModelAt", oneInt, p), "page " + p);
                Assert.AreEqual(b1.StepAt(p), Layout("StepAt", oneInt, p), "page " + p);
            }
            Assert.AreEqual(26, Layout("ClampToSpread", oneInt, 99));
            Assert.AreEqual(16, Layout("ClampToSpread", oneInt, 17));
            Assert.AreEqual(0, Layout("ClampToSpread", oneInt, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Layout("KindOf", oneInt, 27));
        }

        private static BookPage OldGet(int page, IEnumerable<string> models) =>
            (BookPage)ShimAssert.Invoke(typeof(BookPages), null, "Get", new[] { typeof(int), typeof(IEnumerable<string>) }, page, models);

        [Test]
        public void BookPages_PageOwnedModels_IsTheB1Page()
        {
            var owned = new[] { ModelIds.Plane, ModelIds.House };
            for (int p = 0; p < BookCatalog.Find(BookIds.B1).PageCount; p++)
            {
                var a = OldGet(p, owned);
                var b = BookPages.Get(BookIds.B1, p, new[] { BookIds.B1 });
                Assert.AreEqual(BookIds.B1, a.BookId);
                Assert.AreEqual(b.Kind, a.Kind, "page " + p);
                Assert.AreEqual(b.ModelId, a.ModelId, "page " + p);
                Assert.AreEqual(b.Sealed, a.Sealed, "page " + p);
                Assert.AreEqual(b.StepLabel, a.StepLabel, "page " + p);
                Assert.AreEqual(b.Diagram == null, a.Diagram == null, "page " + p);
                Assert.AreEqual(b.Cover == null, a.Cover == null, "page " + p);
            }
            var cover = OldGet(2, new string[0]).Cover;
            Assert.IsNotNull(cover, "B1 is always readable through the shim (BoardView passes no models)");
            Assert.AreEqual(ModelIds.Plane, cover.ModelId);
            Assert.AreEqual(0, ShimAssert.Invoke(typeof(CoverInfo), cover, "PagePrice", None), "B1 price");
            Assert.AreEqual(true, ShimAssert.Invoke(typeof(CoverInfo), cover, "Owned", None));
            Assert.AreEqual(false, ShimAssert.Invoke(typeof(CoverInfo), cover, "Buyable", None));
            var entry = OldGet(0, owned).Contents[0];
            Assert.AreEqual(true, ShimAssert.Invoke(typeof(ContentsEntry), entry, "Owned", None));
            Assert.AreEqual(0, ShimAssert.Invoke(typeof(ContentsEntry), entry, "PagePrice", None));
            var locked = BookPages.Get(BookIds.B6, 0, new[] { BookIds.B1 }).Contents[0];
            Assert.AreEqual(false, ShimAssert.Invoke(typeof(ContentsEntry), locked, "Owned", None));
            Assert.AreEqual(200, ShimAssert.Invoke(typeof(ContentsEntry), locked, "PagePrice", None));
            Assert.Throws<ArgumentOutOfRangeException>(() => OldGet(27, owned));
            Assert.Throws<ArgumentOutOfRangeException>(() => OldGet(-1, owned));
            Assert.Throws<ArgumentNullException>(() => OldGet(0, null));
        }
    }
}
