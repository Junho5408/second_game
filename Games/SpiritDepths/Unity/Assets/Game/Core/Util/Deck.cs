using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.Util
{
    /// <summary>
    /// Weighted deck (R-021, R-024, R-025, CONTENT §7.2, §8, §9). Card order = definition order.
    /// Drawing the last card refills the deck immediately (AD-04, F-012 AC-01), so <see cref="Remaining"/> is never 0.
    /// </summary>
    public sealed class Deck
    {
        private readonly DeckCard[] _cards;
        private readonly IReadOnlyList<DeckCard> _cardsView;

        /// <summary>Copies the cards (their Remaining starts full). Empty deck → <see cref="ArgumentException"/>.</summary>
        public Deck(IEnumerable<DeckCard> cards)
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            var list = new List<DeckCard>();
            int size = 0;
            foreach (DeckCard c in cards)
            {
                if (c == null) throw new ArgumentException("null deck card", nameof(cards));
                list.Add(new DeckCard(c.Id, c.Weight));
                size = checked(size + c.Weight);
            }
            if (size <= 0) throw new ArgumentException("deck weight sum must be > 0", nameof(cards));
            _cards = list.ToArray();
            _cardsView = Array.AsReadOnly(_cards);
            Size = size;
            Remaining = size;
        }

        private Deck(Deck other)
        {
            _cards = new DeckCard[other._cards.Length];
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i] = new DeckCard(other._cards[i].Id, other._cards[i].Weight) { Remaining = other._cards[i].Remaining };
            }
            _cardsView = Array.AsReadOnly(_cards);
            Size = other.Size;
            Remaining = other.Remaining;
            DrawCount = other.DrawCount;
            RefillCount = other.RefillCount;
        }

        public IReadOnlyList<DeckCard> Cards => _cardsView;

        /// <summary>Sum of weights.</summary>
        public int Size { get; }

        /// <summary>Cards left in the current cycle (1..Size).</summary>
        public int Remaining { get; private set; }

        /// <summary>Cards drawn so far (C-02 diagnostics, saved).</summary>
        public int DrawCount { get; private set; }

        /// <summary>How many times the deck was refilled.</summary>
        public int RefillCount { get; private set; }

        /// <summary>r = rng.Below(Remaining) → walk the cards in definition order by Remaining → take one →
        /// refill immediately when the deck became empty (AD-04).</summary>
        public string Draw(RngStream rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            int r = rng.Below(Remaining);
            DeckCard chosen = null;
            for (int i = 0; i < _cards.Length; i++)
            {
                if (r < _cards[i].Remaining)
                {
                    chosen = _cards[i];
                    break;
                }
                r -= _cards[i].Remaining;
            }
            if (chosen == null) throw new InvalidOperationException("deck state is inconsistent");
            chosen.Remaining--;
            Remaining--;
            DrawCount++;
            if (Remaining == 0)
            {
                for (int i = 0; i < _cards.Length; i++) _cards[i].Remaining = _cards[i].Weight;
                Remaining = Size;
                RefillCount++;
            }
            return chosen.Id;
        }

        /// <summary>Deep copy including remaining counts and counters.</summary>
        public Deck Clone() => new Deck(this);

        /// <summary>Save restore. One remaining count per card (0..Weight, sum ≥ 1), counters ≥ 0; otherwise <see cref="ArgumentException"/>.</summary>
        public void Restore(IReadOnlyList<int> remaining, int drawCount, int refillCount)
        {
            if (remaining == null) throw new ArgumentNullException(nameof(remaining));
            if (remaining.Count != _cards.Length)
                throw new ArgumentException("remaining count list length " + remaining.Count + " != card count " + _cards.Length);
            if (drawCount < 0 || refillCount < 0) throw new ArgumentException("deck counters must be >= 0");
            int sum = 0;
            for (int i = 0; i < _cards.Length; i++)
            {
                if (remaining[i] < 0 || remaining[i] > _cards[i].Weight)
                    throw new ArgumentException("remaining[" + i + "] = " + remaining[i] + " is outside 0.." + _cards[i].Weight);
                sum += remaining[i];
            }
            if (sum == 0) throw new ArgumentException("restored deck must have at least one card left");
            for (int i = 0; i < _cards.Length; i++) _cards[i].Remaining = remaining[i];
            Remaining = sum;
            DrawCount = drawCount;
            RefillCount = refillCount;
        }
    }
}
