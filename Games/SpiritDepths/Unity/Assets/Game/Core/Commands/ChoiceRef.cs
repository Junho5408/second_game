using System;
using System.Globalization;

namespace SpiritDepths.Core.Commands
{
    /// <summary>A candidate of an item target choice (R-022): a party member (단련 부적) or an item kind (감정 부적).</summary>
    public readonly struct ChoiceRef : IEquatable<ChoiceRef>
    {
        private ChoiceRef(ChoiceKind kind, int creatureId, string itemId)
        {
            Kind = kind;
            CreatureId = creatureId;
            ItemId = itemId;
        }

        public ChoiceKind Kind { get; }

        /// <summary>Creature id for Kind Creature, otherwise 0.</summary>
        public int CreatureId { get; }

        /// <summary>Item id for Kind ItemKind, otherwise null.</summary>
        public string ItemId { get; }

        public static ChoiceRef Creature(int id) => new ChoiceRef(ChoiceKind.Creature, id, null);

        public static ChoiceRef ItemKind(string itemId)
        {
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            return new ChoiceRef(ChoiceKind.ItemKind, 0, itemId);
        }

        public bool Equals(ChoiceRef other) =>
            Kind == other.Kind && CreatureId == other.CreatureId && string.Equals(ItemId, other.ItemId, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is ChoiceRef other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = (int)Kind * 397 ^ CreatureId;
                return ItemId == null ? h : h * 31 ^ StringComparer.Ordinal.GetHashCode(ItemId);
            }
        }

        public static bool operator ==(ChoiceRef a, ChoiceRef b) => a.Equals(b);
        public static bool operator !=(ChoiceRef a, ChoiceRef b) => !a.Equals(b);

        public override string ToString() =>
            Kind == ChoiceKind.Creature ? "#" + CreatureId.ToString(CultureInfo.InvariantCulture) : ItemId;
    }
}
