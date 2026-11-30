using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Run;
using Origami.Core.Screens;
using Origami.Core.Story;
using Origami.Runtime.Book;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Origami.Tests.PlayMode.BookTests
{
    /// <summary>
    /// C-392 (v3, ORIGAMI-051): BookPanel spine row (B1..B6, BOSS when available; owned bright, locked dark + padlock), per-book
    /// spreads from <c>BookPages.Get(book, page, owned books)</c>, the locked cover (name, line, grey silhouettes, price, money, next
    /// quota, "사기" dimmed below the price), sealed pages, the B3 S4 margin and the BOSS note page, Click… → IBookHost callbacks,
    /// the texture cache. Page numbers come from <c>BookDefinition</c> (A3-15) except B1's CONTENT §3.1 numbers (plane 2–9, house
    /// 10–16, 27 pages). Plain [Test]s: no frame waits, no screen pixels.
    /// </summary>
    public class BookPanelTests
    {
        // CONTENT §3.2 fixed book texts, copied verbatim from the spec (review ORIGAMI-011 W-2) — not from BookTexts.
        private const string SealedText = "봉인됨 — 이 책을 사세요";
        private const string BuyText = "사기";

        private GameObject _go;
        private BookPanel _panel;
        private FakeBookHost _host;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("BookPanelTest");
            _panel = _go.AddComponent<BookPanel>();
            _host = new FakeBookHost();
            _panel.Bind(_host);
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
            _go = null;
        }

        private static BookDefinition B(string id) => BookCatalog.Find(id);

        private void At(int page, string book = BookIds.B1)
        {
            _host.Book = book;
            _host.Page = page;
            _panel.Prepare();
        }

        /// <summary>The prepared view showing page <paramref name="page"/> (left or right).</summary>
        private BookPageView ViewOf(int page)
        {
            if (_panel.LeftPage.Index == page) return _panel.LeftView;
            Assert.IsNotNull(_panel.RightPage, "page " + page + " is on the spread");
            Assert.AreEqual(page, _panel.RightPage.Index);
            return _panel.RightView;
        }

        private void Show(int page, string book = BookIds.B1)
        {
            At(page - page % 2, book);
            ViewOf(page);
        }

        // ------------------------------------------------------------------ spreads of B1

        [Test]
        public void F007_B1FirstSpread_IsContentsAndSymbols()
        {
            At(0);
            Assert.AreEqual(BookIds.B1, _panel.ShownBookId);
            Assert.AreEqual(0, _panel.LeftPage.Index);
            Assert.AreEqual(BookPageKind.Contents, _panel.LeftPage.Kind);
            Assert.AreEqual(1, _panel.RightPage.Index);
            Assert.AreEqual(BookPageKind.Symbols, _panel.RightPage.Kind);
            Assert.AreEqual("「첫걸음」", _panel.LeftView.Title, "book name (CONTENT §3.1)");
            CollectionAssert.Contains(_panel.LeftView.Lines, "기법: " + B(BookIds.B1).Teaches, "the line it teaches (CONTENT §3.2)");
            Assert.AreEqual(6, _panel.RightView.Lines.Count, "six symbol rows");
            Assert.IsNull(_panel.DiagramTexture(0), "contents page has no picture");
            Assert.IsNotNull(_panel.DiagramTexture(1), "symbols page of an owned book");
            Assert.AreEqual(0, _panel.LeftView.Silhouettes.Count, "an owned book's contents are buttons");
            Assert.IsFalse(_panel.LeftView.HasMargin);
        }

        [Test]
        public void F007_B1Contents_OneButtonPerModel_TurnsToItsCoverPage()
        {
            At(0);
            var book = B(BookIds.B1);
            var buttons = _panel.LeftView.Buttons;
            Assert.AreEqual(book.Models.Count, buttons.Count);
            Assert.IsTrue(buttons.All(b => b.Kind == BookButtonKind.Contents));
            CollectionAssert.AreEqual(book.Models.Select(m => m.Id).ToArray(), buttons.Select(b => b.ModelId).ToArray(), "book order");
            Assert.AreEqual("종이비행기  2쪽", buttons[0].Label, "plane cover page 2 (CONTENT §3.1)");
            Assert.AreEqual("집  10쪽", buttons[1].Label, "house cover page 10");
            for (int i = 0; i < buttons.Count; i++)
                Assert.AreEqual(book.Models[i].DisplayName + "  " + book.CoverPage(book.Models[i].Id) + "쪽", buttons[i].Label);
        }

        [Test]
        public void R010_ContentsClick_TurnsToCoverSpread()
        {
            At(0);
            _panel.Press(_panel.LeftView.Buttons[1]);   // house
            CollectionAssert.AreEqual(new[] { 10 }, _host.TurnCalls);
            _panel.Prepare();
            Assert.AreEqual(10, _panel.LeftPage.Index);
            Assert.AreEqual(BookPageKind.Cover, _panel.LeftPage.Kind);
            Assert.AreEqual(ModelIds.House, _panel.LeftPage.ModelId);
            Assert.AreEqual(11, _panel.RightPage.Index);
        }

        [Test]
        public void ClickContents_UnknownNullOrAnotherBooksModel_DoesNotCallHost()
        {
            _panel.ClickContents("unicorn");
            _panel.ClickContents(null);
            _panel.ClickContents("");
            _panel.ClickContents(ModelIds.Tulip);   // a B6 model while B1 is open
            Assert.AreEqual(0, _host.TurnCalls.Count);
            _panel.ClickContents(ModelIds.Hat);
            CollectionAssert.AreEqual(new[] { B(BookIds.B1).CoverPage(ModelIds.Hat) }, _host.TurnCalls);
        }

        [Test]
        public void F007_CreaseStep_ShowsFoldAndUnfold()
        {
            Show(3);   // plane step 1 = page 3, a crease (F-007 AC-02)
            var v = ViewOf(3);
            CollectionAssert.Contains(v.Lines, "접었다 펴기 · 전체");
            Assert.AreEqual("종이비행기  1 / 6", v.Title);
        }

        [Test]
        public void F007_CompletePage_ShowsFixedBasePriceText()
        {
            Show(9);   // plane complete = page 9
            var v = ViewOf(9);
            Assert.AreEqual(BookPageKind.Complete, v.Page.Kind);
            CollectionAssert.AreEqual(new[] { "판매대에서 기본 6원" }, v.Lines);
            Assert.AreEqual("종이비행기 완성", v.Title);
            Assert.IsNotNull(_panel.DiagramTexture(9));

            Show(16);   // house complete = page 16
            v = ViewOf(16);
            Assert.AreEqual(BookPageKind.Complete, v.Page.Kind);
            CollectionAssert.AreEqual(new[] { "판매대에서 기본 8원" }, v.Lines);
        }

        [Test]
        public void F007_OwnedCover_ShowsNameStarsActionsBasePrice_NoBuyButton()
        {
            Show(2);
            var v = ViewOf(2);
            Assert.AreEqual(BookPageKind.Cover, v.Page.Kind);
            Assert.AreEqual("종이비행기", v.Title);
            CollectionAssert.Contains(v.Lines, "동작 6번");
            CollectionAssert.Contains(v.Lines, "기본가 6원");
            Assert.AreEqual(0, v.Buttons.Count, "v3: books are bought on page 0, not per model");
            Assert.IsNotNull(_panel.DiagramTexture(2), "cover picture");
        }

        [Test]
        public void R010_OddHostPage_ShowsItsSpread_LastPageOfB1StandsAlone()
        {
            At(17);
            Assert.AreEqual(16, _panel.LeftPage.Index);
            Assert.AreEqual(17, _panel.RightPage.Index);
            Assert.AreEqual(27, B(BookIds.B1).PageCount, "B1 27 pages (CONTENT §3.1)");
            At(26);
            Assert.AreEqual(26, _panel.LeftPage.Index);
            Assert.IsNull(_panel.RightPage, "27 pages: the last spread has one page");
            Assert.IsNull(_panel.RightView);
            Assert.IsFalse(_panel.CanTurnForward);
            At(99);
            Assert.AreEqual(26, _panel.LeftPage.Index, "clamped to the book (R-010)");
        }

        [Test]
        public void TurnButtons_CallHostWithCurrentPlusMinusTwo()
        {
            At(0);
            Assert.IsFalse(_panel.CanTurnBack);
            Assert.IsTrue(_panel.CanTurnForward);
            _panel.Press(_panel.SpreadButtons[1]);
            CollectionAssert.AreEqual(new[] { 2 }, _host.TurnCalls);
            _panel.Press(_panel.SpreadButtons[0]);
            CollectionAssert.AreEqual(new[] { 2, 0 }, _host.TurnCalls);
            _panel.ClickTurn(-2);
            CollectionAssert.AreEqual(new[] { 2, 0, -2 }, _host.TurnCalls, "the panel forwards; Core clamps (R-010)");

            At(24);
            Assert.IsTrue(_panel.CanTurnBack);
            Assert.IsTrue(_panel.CanTurnForward, "24 → 26");
            At(26);
            Assert.IsFalse(_panel.CanTurnForward);
        }

        [Test]
        public void ClickTurn_SaturatesInsteadOfOverflowing()
        {
            _host.Page = int.MaxValue;
            _panel.ClickTurn(2);
            Assert.AreEqual(int.MaxValue, _host.TurnCalls[0]);
        }

        // ------------------------------------------------------------------ spine row

        [Test]
        public void C392_SpineRow_B1ToB6_OwnedBrightLockedDarkWithPadlock_BossOnlyWhenAvailable()
        {
            At(0);
            CollectionAssert.AreEqual(BookIds.Shelf.ToArray(), _panel.SpineBookIds.ToArray(), "F-007 AC-08: six spines B1..B6");
            var spines = _panel.Spines;
            Assert.IsTrue(spines[0].Owned && !spines[0].Locked, "B1 owned");
            Assert.IsTrue(spines[0].Current, "B1 open");
            for (int i = 1; i < 6; i++)
            {
                Assert.IsTrue(spines[i].Locked, BookIds.Shelf[i] + " locked (padlock)");
                Assert.AreEqual((i + 1).ToString(), spines[i].Label, "shelf number");
                Assert.Less(BookColors.Luma(spines[i].Color), BookColors.Luma(BookColors.Of(BookIds.Shelf[i])) * 0.5f, "locked = dark");
                Assert.IsFalse(spines[i].Current);
            }
            AssertColour(BookColors.Of(BookIds.B1), spines[0].Color, "owned = the book colour (ColorHex)");
            Assert.IsNotNull(_panel.LockTexture);
            Assert.IsTrue(Pixels.Contains(_panel.LockTexture, DiagramRaster.LockBrass), "padlock icon");

            _host.Owned.Add(BookIds.B4);
            _host.Boss = true;
            _panel.Prepare();
            CollectionAssert.AreEqual(BookIds.Shelf.Concat(new[] { BookIds.Boss }).ToArray(), _panel.SpineBookIds.ToArray(), "BOSS last");
            Assert.IsTrue(_panel.Spines[3].Owned, "B4 bought → bright");
            Assert.IsTrue(_panel.Spines[6].Owned, "BOSS pages are readable");
            Assert.AreEqual(BookTexts.BossSpineLabel, _panel.Spines[6].Label);
        }

        [Test]
        public void C392_ClickSpine_OpensThatBook_OnlyForSpinesOfTheRow()
        {
            At(0);
            _panel.ClickSpine(BookIds.B2);
            CollectionAssert.AreEqual(new[] { BookIds.B2 }, _host.OpenCalls);
            _panel.ClickSpine("B7");
            _panel.ClickSpine(null);
            _panel.ClickSpine(BookIds.Boss);   // not on the row before boss phase 2
            CollectionAssert.AreEqual(new[] { BookIds.B2 }, _host.OpenCalls);
            _host.Boss = true;
            _panel.Prepare();
            _panel.ClickSpine(BookIds.Boss);
            CollectionAssert.AreEqual(new[] { BookIds.B2, BookIds.Boss }, _host.OpenCalls);

            _panel.Prepare();
            Assert.AreEqual(BookIds.Boss, _panel.ShownBookId);
            Assert.IsTrue(_panel.Spines.Single(s => s.Current).BookId == BookIds.Boss);
        }

        // ------------------------------------------------------------------ locked book

        [Test]
        public void F007_AC09_LockedB2Cover_Price30_Silhouettes_Buy_NextQuota3_30_Day4_6_100()
        {
            At(0, BookIds.B2);
            var book = B(BookIds.B2);
            var v = _panel.LeftView;
            Assert.AreEqual(BookPageKind.Contents, v.Page.Kind);
            Assert.IsFalse(v.Page.Book.Owned);
            Assert.AreEqual("「문방구」", v.Title);
            CollectionAssert.Contains(v.Lines, "기법: " + book.Teaches);
            CollectionAssert.Contains(v.Lines, "책값 30원", "F-007 AC-09 \"30\"");
            CollectionAssert.Contains(v.Lines, "가진 돈 20원");
            CollectionAssert.Contains(v.Lines, "다음 빚: 3일 밤 30원", "F-007 AC-09 next quota \"3 · 30\"");
            Assert.AreEqual(book.Models.Count, v.Silhouettes.Count, "one grey silhouette per model (4 with the B2 models, CONTENT §3.1)");
            for (int i = 0; i < v.Silhouettes.Count; i++)
            {
                var tex = _panel.EntryTexture(i);
                Assert.IsNotNull(tex, "silhouette " + i);
                Assert.IsTrue(Pixels.Contains(tex, DiagramRaster.Grey), "grey");
                Assert.IsFalse(Pixels.Contains(tex, DiagramRaster.Front), "not in paper colours");
            }
            var buy = v.Buttons.Single();
            Assert.AreEqual(BookButtonKind.Buy, buy.Kind);
            Assert.AreEqual(BuyText, buy.Label);
            Assert.AreEqual(BookIds.B2, buy.BookId);
            Assert.IsFalse(buy.Enabled, "20 < 30: dimmed");
            var symbols = _panel.RightView;
            Assert.IsTrue(symbols.Page.Sealed, "page 1 sealed");
            CollectionAssert.AreEqual(new[] { SealedText }, symbols.Lines);
            Assert.IsNull(_panel.DiagramTexture(1));

            _host.Quota = RunCalendar.NextQuota(4);
            _host.Cash = 42;
            _panel.Prepare();
            CollectionAssert.Contains(_panel.LeftView.Lines, "다음 빚: 6일 밤 100원", "F-007 AC-09 4th morning \"6 · 100\"");
            CollectionAssert.Contains(_panel.LeftView.Lines, "가진 돈 42원");
            Assert.IsTrue(_panel.LeftView.Buttons.Single().Enabled, "42 ≥ 30: not dimmed");

            _host.Quota = null;   // day 13
            _panel.Prepare();
            Assert.IsFalse(_panel.LeftView.Lines.Any(l => l.StartsWith("다음 빚")), "no quota on day 13");
        }

        [Test]
        public void F008_ClickBuy_CallsHostBuyBookWithTheCurrentBook()
        {
            At(0, BookIds.B2);
            _panel.Press(_panel.LeftView.Buttons.Single(b => b.Kind == BookButtonKind.Buy));
            CollectionAssert.AreEqual(new[] { BookIds.B2 }, _host.BuyCalls);
            At(0, BookIds.B1);
            _panel.ClickBuy();   // Core decides (AlreadyOwned)
            CollectionAssert.AreEqual(new[] { BookIds.B2, BookIds.B1 }, _host.BuyCalls);
            Assert.AreEqual(0, _host.TurnCalls.Count);
        }

        [Test]
        public void F007_LockedBook_EveryPageButZeroIsSealed_NoPictures()
        {
            var b6 = B(BookIds.B6);
            int tulip = b6.CoverPage(ModelIds.Tulip);
            foreach (int page in new[] { tulip, tulip + 1, tulip + 4, tulip + 6 })
            {
                Show(page, BookIds.B6);
                var v = ViewOf(page);
                Assert.IsTrue(v.Page.Sealed, "page " + page);
                CollectionAssert.AreEqual(new[] { SealedText }, v.Lines, "page " + page);
                Assert.AreEqual("", v.Title);
                Assert.AreEqual(0, v.Buttons.Count);
                Assert.IsNull(_panel.DiagramTexture(page), "no picture on a sealed page");
            }
            Assert.AreEqual(BookPageKind.Complete, b6.KindOf(tulip + 6), "tulip complete page");
        }

        [Test]
        public void F007_AfterOwning_StepPageShowsDiagramLabelAndText_TopLayersLabel()
        {
            var b6 = B(BookIds.B6);
            int step1 = b6.CoverPage(ModelIds.Tulip) + 1;
            Show(step1, BookIds.B6);
            Assert.IsTrue(ViewOf(step1).Page.Sealed);
            _host.Owned.Add(BookIds.B6);
            _panel.Prepare();
            var v = ViewOf(step1);
            Assert.IsFalse(v.Page.Sealed);
            Assert.IsNotNull(v.Page.Diagram);
            Assert.IsNotNull(_panel.DiagramTexture(step1));
            Assert.AreEqual("튤립  1 / 5", v.Title);
            CollectionAssert.Contains(v.Lines, v.Page.Diagram.Text);
            CollectionAssert.Contains(v.Lines, "골접기 · 전체");

            int step4 = step1 + 3;   // tulip step 4: top 2 layers (F-007 AC-02)
            Show(step4, BookIds.B6);
            v = ViewOf(step4);
            Assert.AreEqual(2, v.Page.Diagram.Step.Layers);
            CollectionAssert.Contains(v.Lines, "골접기 · 위 2겹");
        }

        [Test]
        public void F007_B3Contents_CarriesTheS4MarginNote_WithTheCraneMark_LockedOrOwned()
        {
            At(0, BookIds.B3);
            var s4 = StoryCatalog.Find(StoryBeatIds.S4).Text;
            Assert.IsTrue(_panel.LeftView.HasMargin, "B3 page 0 margin (CONTENT §3.4)");
            Assert.AreEqual(s4, _panel.LeftView.MarginText);
            Assert.IsNotNull(_panel.CraneTexture);
            Assert.IsTrue(Pixels.Contains(_panel.CraneTexture, DiagramRaster.PencilGrey), "crane mark");
            _host.Owned.Add(BookIds.B3);
            _panel.Prepare();
            Assert.AreEqual(s4, _panel.LeftView.MarginText, "always on B3 page 0 (F-007)");
            At(0, BookIds.B2);
            Assert.IsFalse(_panel.LeftView.HasMargin, "only B3");
        }

        [Test]
        public void F007_BossNotePage_LastPageTitle_AndS10()
        {
            _host.Boss = true;
            At(0, BookIds.Boss);
            var v = _panel.LeftView;
            Assert.AreEqual(BookPageKind.Note, v.Page.Kind, "A3-12");
            Assert.AreEqual(StoryCatalog.LastPageTitle, v.Title);
            CollectionAssert.Contains(v.Lines, StoryCatalog.Find(StoryBeatIds.S10).Text);
            Assert.IsFalse(v.Buttons.Any(b => b.Kind == BookButtonKind.Buy), "the BOSS pages are not sold");
            Assert.IsFalse(_panel.RightView.Page.Sealed, "readable without buying");
        }

        // ------------------------------------------------------------------ cache, textures, unbound

        [Test]
        public void Prepare_IsCachedUntilBookPageOwnedMoneyOrQuotaChanges()
        {
            At(0, BookIds.B2);
            var left = _panel.LeftPage;
            _panel.Prepare();
            Assert.AreSame(left, _panel.LeftPage);

            _host.Cash = 35;
            _panel.Prepare();
            Assert.AreNotSame(left, _panel.LeftPage);
            CollectionAssert.Contains(_panel.LeftView.Lines, "가진 돈 35원");

            left = _panel.LeftPage;
            _host.Owned.Add(BookIds.B2);
            _panel.Prepare();
            Assert.AreNotSame(left, _panel.LeftPage);
            Assert.IsTrue(_panel.LeftPage.Book.Owned, "bought → contents");
            Assert.IsFalse(_panel.Spines[1].Locked, "F-008 AC-06: the spine brightens, the padlock goes");
            Assert.IsFalse(_panel.RightPage.Sealed, "F-008 AC-06: page 1 opens");
            Assert.IsNotNull(_panel.DiagramTexture(1));
        }

        [Test]
        public void Textures_AreCachedPerBookPageAndReadableState()
        {
            At(6);
            var step = _panel.DiagramTexture(6);
            Assert.IsNotNull(step);
            Assert.AreEqual(BookPanel.TextureSize, step.width);
            At(16);
            Assert.AreSame(step, _panel.DiagramTexture(6), "same page + same state → cached texture");

            int tulip = B(BookIds.B6).CoverPage(ModelIds.Tulip);
            At(0, BookIds.B6);
            Assert.IsNull(_panel.DiagramTexture(tulip), "locked cover page: sealed, no picture");
            var grey = _panel.EntryTexture(0);
            Assert.IsTrue(Pixels.Contains(grey, DiagramRaster.Grey));
            _host.Owned.Add(BookIds.B6);
            _panel.Prepare();
            var cover = _panel.DiagramTexture(tulip);
            Assert.IsNotNull(cover);
            Assert.IsFalse(Pixels.Contains(cover, DiagramRaster.Grey));
            Assert.IsTrue(Pixels.Contains(cover, DiagramRaster.Front) || Pixels.Contains(cover, DiagramRaster.Back));
            var coloured = _panel.EntryTexture(0);
            Assert.AreNotSame(grey, coloured, "the entry picture follows the readable state");
            Assert.IsFalse(Pixels.Contains(coloured, DiagramRaster.Grey));
            At(6, BookIds.B1);
            Assert.AreSame(step, _panel.DiagramTexture(6), "buying B6 does not change B1 pictures");
        }

        [Test]
        public void DiagramTexture_OutOfRange_IsNull()
        {
            At(0);
            Assert.IsNull(_panel.DiagramTexture(-1));
            Assert.IsNull(_panel.DiagramTexture(B(BookIds.B1).PageCount));
            Assert.IsNull(_panel.EntryTexture(-1));
            Assert.IsNull(_panel.EntryTexture(B(BookIds.B1).Models.Count));
        }

        [Test]
        public void UnknownCurrentBook_IsShownAsB1()
        {
            At(0, "B7");
            Assert.AreEqual(BookIds.B1, _panel.ShownBookId);
            At(0, null);
            Assert.AreEqual(BookIds.B1, _panel.LeftPage.BookId);
        }

        [Test]
        public void Unbound_Panel_DoesNothingAndDoesNotThrow()
        {
            var go = new GameObject("BookPanelUnbound");
            try
            {
                var panel = go.AddComponent<BookPanel>();
                Assert.DoesNotThrow(() =>
                {
                    panel.Prepare();
                    panel.ClickBuy();
                    panel.ClickContents(ModelIds.Plane);
                    panel.ClickSpine(BookIds.B2);
                    panel.ClickTurn(2);
                });
                Assert.IsNull(panel.DiagramTexture(6));
                Assert.IsNull(panel.EntryTexture(0));

                panel.Bind(_host);
                panel.Bind(null);
                panel.ClickBuy();
                panel.ClickSpine(BookIds.B2);
                Assert.AreEqual(0, _host.BuyCalls.Count);
                Assert.AreEqual(0, _host.OpenCalls.Count);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // ------------------------------------------------------------------ with a real ScreenFlow

        /// <summary>F-011 AC-01 on the flow: day 1 Sit, Ref(plane) × 6, Night → day 2, money 42.</summary>
        private static void To42(ScreenFlow f)
        {
            Assert.IsTrue(f.Interact(InteractTargets.Table).Accepted);
            for (int i = 0; i < 6; i++)
            {
                Assert.IsTrue(f.TakeSheet().Accepted);
                foreach (var step in ModelCatalog.Find(ModelIds.Plane).Steps)
                {
                    CommandResult r;
                    switch (step.Kind)
                    {
                        case FoldStepKind.Crease: r = f.Crease(step.Grab, step.Drop, step.Layers); break;
                        case FoldStepKind.Flip: r = f.Flip(); break;
                        default: r = f.Fold(step.Grab, step.Drop, step.Mountain, step.Layers); break;
                    }
                    Assert.IsTrue(r.Accepted);
                }
                Assert.IsTrue(f.Finish().Accepted);
            }
            Assert.IsTrue(f.StandUp().Accepted);
            Assert.IsTrue(f.Interact(InteractTargets.Bed).Accepted);
            Assert.IsTrue(f.Sleep(true).Accepted);
            f.AcknowledgeSettlement();
            Assert.AreEqual(Overlay.None, f.Overlay);
            Assert.AreEqual(42, f.Snapshot.Money);
        }

        [Test]
        public void F008_AC06_WithScreenFlow_BuyOnTheLockedCover_SpineBrightens_Page1Opens()
        {
            var flowHost = new FlowBookHost();
            To42(flowHost.Flow);
            Assert.IsTrue(flowHost.Flow.Interact(InteractTargets.Bookshelf).Accepted);
            _panel.Bind(flowHost);
            _panel.Prepare();
            _panel.ClickSpine(BookIds.B2);
            Assert.AreEqual(BookIds.B2, flowHost.Flow.Snapshot.CurrentBookId);
            _panel.Prepare();
            Assert.IsTrue(_panel.Spines[1].Locked);
            Assert.IsTrue(_panel.RightPage.Sealed);
            var buy = _panel.LeftView.Buttons.Single(b => b.Kind == BookButtonKind.Buy);
            Assert.IsTrue(buy.Enabled, "42 ≥ 30");

            _panel.Press(buy);
            Assert.AreEqual(12, flowHost.Flow.Snapshot.Money, "F-008 AC-02");
            CollectionAssert.Contains(flowHost.Flow.Snapshot.OwnedBookIds, BookIds.B2);
            Assert.AreEqual(30, flowHost.Flow.Snapshot.TotalBookCost);

            _panel.Prepare();   // the next frame's Draw
            Assert.IsFalse(_panel.Spines[1].Locked, "F-008 AC-06: spine bright, padlock gone");
            AssertColour(BookColors.Of(BookIds.B2), _panel.Spines[1].Color, "B2 bright");
            Assert.IsFalse(_panel.LeftView.Buttons.Any(b => b.Kind == BookButtonKind.Buy), "no buy button any more");
            Assert.AreEqual(0, _panel.LeftView.Silhouettes.Count, "contents instead of the locked cover");
            Assert.IsFalse(_panel.RightPage.Sealed, "F-008 AC-06: page 1 \"봉인됨\" → the symbol picture");
            Assert.IsNotNull(_panel.DiagramTexture(1));
        }

        [Test]
        public void F008_WithScreenFlow_NotEnoughMoney_StaysLocked_TurnPageStaysOn0()
        {
            var flowHost = new FlowBookHost();
            Assert.IsTrue(flowHost.Flow.Interact(InteractTargets.Bookshelf).Accepted);
            _panel.Bind(flowHost);
            _panel.ClickSpine(BookIds.B2);
            _panel.Prepare();
            Assert.AreEqual(0, _panel.LeftPage.Index);
            _panel.Press(_panel.LeftView.Buttons.Single(b => b.Kind == BookButtonKind.Buy));
            Assert.AreEqual(20, flowHost.Flow.Snapshot.Money, "F-008 AC-01");
            _panel.Prepare();
            Assert.AreEqual(1, _panel.LeftView.Buttons.Count, "still the buy button");
            CollectionAssert.AreEqual(new[] { SealedText }, _panel.RightView.Lines);
            _panel.ClickTurn(10);
            Assert.AreEqual(0, flowHost.Flow.Snapshot.BookPage, "F-007 AC-03: a locked book stays on page 0");
        }

        [Test]
        public void OnDestroy_DestroysCachedTextures()
        {
            At(6);
            var tex = _panel.DiagramTexture(6);
            Assert.IsNotNull(tex);
            Assert.Greater(_panel.CachedTextureCount, 0);
            Object.DestroyImmediate(_go);
            _go = null;
            Assert.IsTrue(tex == null, "texture destroyed with the panel");
        }

        private static void AssertColour(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-3f, what + " r");
            Assert.AreEqual(expected.g, actual.g, 1e-3f, what + " g");
            Assert.AreEqual(expected.b, actual.b, 1e-3f, what + " b");
        }
    }
}
