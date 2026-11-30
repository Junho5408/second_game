using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Game;
using Origami.Core.Recognition;
using Origami.Core.Run;
using Origami.Core.Story;

namespace Origami.Tests.Game
{
    // ARCHITECTURE §15.2 / A3-2: Run, Endings and Story do not reference Catalog, so their book IDs and counts are literals — the
    // T5 cross checks against BookIds / BookCatalog live here.
    public class CrossModuleTests
    {
        [Test]
        public void Story_S4BookAndMarginBeats_MatchTheCatalogue()
        {
            var s4 = StoryCatalog.Find(StoryBeatIds.S4);
            Assert.AreEqual(BookIds.B3, s4.TriggerBookId);
            Assert.AreEqual(StoryBeatIds.S4, BookCatalog.Find(BookIds.B3).MarginBeatId);
            Assert.AreEqual(StoryBeatIds.S10, BookCatalog.Find(BookIds.Boss).MarginBeatId);
            foreach (var b in StoryCatalog.Beats.Where(x => x.TriggerBookId != null))
                Assert.IsTrue(BookIds.IsKnown(b.TriggerBookId), b.Id);
            foreach (var book in BookCatalog.Books.Where(x => x.MarginBeatId != null))
                Assert.IsNotNull(StoryCatalog.Find(book.MarginBeatId), book.Id);
        }

        [Test]
        public void Story_LastPageTitle_IsNineCharacters()
        {
            // ORIGAMI-045 review W-1: "마지막 쪽 — 용" is 9 characters (the XML comment said 8).
            Assert.AreEqual(9, StoryCatalog.LastPageTitle.Length);
            Assert.AreEqual(BookCatalog.Find(BookIds.Boss).DisplayName, StoryCatalog.LastPageTitle.Substring(0, 5));
        }

        [Test]
        public void Endings_SixBooks_IsTheShelf()
        {
            // EndingRules' TRUE condition "보유 책 6" = every shelf book (B1..B6).
            Assert.AreEqual(6, BookIds.Shelf.Count);
            Assert.AreEqual(BookIds.Shelf.Count, BookCatalog.ShelfBooks.Count);
            Assert.AreEqual(EndingIds.RisingDragon,
                EndingRules.Evaluate(RunEndReason.BossWon, 0, BookIds.Shelf.Count, Grade.Star3, 0).EndingId);
            Assert.AreEqual(EndingIds.Dawn,
                EndingRules.Evaluate(RunEndReason.BossWon, 0, BookIds.Shelf.Count - 1, Grade.Star3, 0).EndingId);
        }

        [Test]
        public void Run_PopularBookIdsAndBasePrices_AreCatalogueValues()
        {
            // NightRules gets book IDs and base prices as plain values: the game passes the catalogue's.
            foreach (var id in BookCatalog.PopularBookByDay) Assert.IsTrue(BookIds.IsShelfBook(id), id);
            foreach (var m in ModelCatalog.Models.Where(x => x.Sellable))
            {
                var item = new SaleItem(m.Id, m.BookId, m.BasePrice, Grade.Star3);
                var priced = NightRules.Price(new[] { item }, m.BookId)[0];
                Assert.AreEqual(Pricing.SalePrice(m.BasePrice, Grade.Star3, true), priced.Price, m.Id);
                Assert.IsTrue(priced.Popular, m.Id);
            }
            Assert.AreEqual(RuleConstants.WorkDays, BookCatalog.PopularBookByDay.Count);
            Assert.IsNull(BookCatalog.PopularBookId(RuleConstants.BossDay));
        }

        [Test]
        public void Room_DayCount_IsTheBossDay()
        {
            // Interaction.Nearest(pos, day) keeps its own 13 (Room references only Geometry and Catalog).
            var bedPoint = Origami.Core.Room.RoomLayout.InteractPoint(InteractTargets.Bed);
            Assert.AreEqual(InteractTargets.Bed, Origami.Core.Room.Interaction.Nearest(bedPoint, RuleConstants.BossDay - 1));
            Assert.IsNull(Origami.Core.Room.Interaction.Nearest(bedPoint, RuleConstants.BossDay));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Origami.Core.Room.Interaction.Nearest(bedPoint, RuleConstants.BossDay + 1));
        }

        [Test]
        public void Snapshot_ChapterAndQuota_FollowTheCalendar()
        {
            for (int day = 1; day <= RuleConstants.BossDay; day++)
            {
                var s = new OrigamiGame(new RunSetup(day, 500, new[] { BookIds.B1 })).Snapshot;
                Assert.AreEqual(RunCalendar.ChapterOf(day), s.Chapter, "day " + day);
                Assert.AreEqual(RunCalendar.NextQuota(day), s.NextQuota, "day " + day);
                Assert.AreEqual(BookCatalog.PopularBookId(day), s.PopularBookId, "day " + day);
                Assert.AreEqual(RunCalendar.ChapterOf(day), s.RetryChapter, "day " + day);
            }
        }
    }
}
