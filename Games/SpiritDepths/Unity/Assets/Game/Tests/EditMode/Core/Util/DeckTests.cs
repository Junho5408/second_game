using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Util
{
    public class DeckTests
    {
        private static Deck Abc() => new Deck(new[] { new DeckCard("a", 2), new DeckCard("b", 1), new DeckCard("c", 3) });

        private static RngStream Rng(uint seed = 3) => new RngStream(StreamKind.Gen, Seeds.Create(seed, StreamKind.Gen));

        [Test]
        public void IC01_DeckSizeAndOrder()
        {
            Deck d = Abc();
            Assert.AreEqual(6, d.Size);
            Assert.AreEqual(6, d.Remaining);
            Assert.AreEqual(0, d.DrawCount);
            Assert.AreEqual(0, d.RefillCount);
            Assert.AreEqual("a", d.Cards[0].Id);
            Assert.AreEqual("c", d.Cards[2].Id);
            Assert.AreEqual(3, d.Cards[2].Remaining);
        }

        [Test]
        public void IC01_DeckDrawWalksDefinitionOrder()
        {
            // r = Below(Remaining) walks a(2) b(1) c(3): r 0..1 → a, 2 → b, 3..5 → c.
            Deck d = Abc();
            RngStream rng = Rng();
            RngStream mirror = Rng();
            int r = mirror.Below(6);
            string expected = r < 2 ? "a" : (r < 3 ? "b" : "c");
            Assert.AreEqual(expected, d.Draw(rng));
            Assert.AreEqual(5, d.Remaining);
            Assert.AreEqual(1, d.DrawCount);
        }

        [Test]
        public void AD04_DeckRefillsImmediatelyAfterLastCard()
        {
            Deck d = Abc();
            RngStream rng = Rng();
            var counts = new Dictionary<string, int> { { "a", 0 }, { "b", 0 }, { "c", 0 } };
            for (int i = 0; i < 5; i++) counts[d.Draw(rng)]++;
            Assert.AreEqual(1, d.Remaining);
            Assert.AreEqual(0, d.RefillCount);
            counts[d.Draw(rng)]++;
            // One full cycle drew exactly the weights, and the deck is full again at once.
            Assert.AreEqual(2, counts["a"]);
            Assert.AreEqual(1, counts["b"]);
            Assert.AreEqual(3, counts["c"]);
            Assert.AreEqual(6, d.Remaining);
            Assert.AreEqual(1, d.RefillCount);
            Assert.AreEqual(6, d.DrawCount);
            Assert.AreEqual(2, d.Cards[0].Remaining);
        }

        [Test]
        public void IC01_DeckDrawCountAcrossCycles()
        {
            Deck d = Abc();
            RngStream rng = Rng(11);
            for (int i = 0; i < 20; i++) d.Draw(rng);
            Assert.AreEqual(20, d.DrawCount);
            Assert.AreEqual(3, d.RefillCount);
            Assert.AreEqual(4, d.Remaining);
        }

        [Test]
        public void IC01_DeckCloneIsIndependent()
        {
            Deck d = Abc();
            RngStream rng = Rng(5);
            for (int i = 0; i < 8; i++) d.Draw(rng); // past one refill (review L-05)
            Deck copy = d.Clone();
            Assert.AreEqual(1, d.RefillCount);
            Assert.AreEqual(1, copy.RefillCount);
            Assert.AreEqual(6, copy.Size);
            Assert.AreEqual(d.Remaining, copy.Remaining);
            Assert.AreEqual(8, copy.DrawCount);
            for (int i = 0; i < 3; i++) Assert.AreEqual(d.Cards[i].Remaining, copy.Cards[i].Remaining);

            // Same rolls → same draws; drawing from the copy leaves the original unchanged.
            RngStream r1 = Rng(8);
            RngStream r2 = Rng(8);
            Assert.AreEqual(d.Draw(r1), copy.Draw(r2));
            copy.Draw(r2);
            Assert.AreEqual(9, d.DrawCount);
            Assert.AreEqual(10, copy.DrawCount);
        }

        [Test]
        public void IC01_DeckRestore()
        {
            Deck d = Abc();
            d.Restore(new[] { 0, 1, 0 }, 17, 2);
            Assert.AreEqual(1, d.Remaining);
            Assert.AreEqual(17, d.DrawCount);
            Assert.AreEqual(2, d.RefillCount);
            Assert.AreEqual("b", d.Draw(Rng()));
            Assert.AreEqual(6, d.Remaining);
            Assert.AreEqual(3, d.RefillCount);

            Assert.Throws<ArgumentException>(() => d.Restore(new[] { 0, 0, 0 }, 0, 0));
            Assert.Throws<ArgumentException>(() => d.Restore(new[] { 3, 1, 0 }, 0, 0));
            Assert.Throws<ArgumentException>(() => d.Restore(new[] { 1, 1 }, 0, 0));
            Assert.Throws<ArgumentException>(() => d.Restore(new[] { 1, 1, 1 }, -1, 0));
        }

        [Test]
        public void IC01_DeckRejectsEmptyOrBadWeights()
        {
            Assert.Throws<ArgumentException>(() => new Deck(new DeckCard[0]));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DeckCard("x", 0));
        }

        [Test]
        public void IC01_DeckDoesNotMutateGivenCards()
        {
            var card = new DeckCard("only", 2);
            var d = new Deck(new[] { card });
            d.Draw(Rng());
            Assert.AreEqual(2, card.Remaining);
            Assert.AreEqual(1, d.Cards[0].Remaining);
        }
    }
}
