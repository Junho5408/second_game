using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Commands
{
    /// <summary>Item use target. <c>default(TargetRef)</c> equals <see cref="None"/>.</summary>
    public readonly struct TargetRef
    {
        private TargetRef(TargetKind kind, int creatureId, Pos cell)
        {
            Kind = kind;
            CreatureId = creatureId;
            Cell = cell;
        }

        public TargetKind Kind { get; }

        /// <summary>Creature id when Kind is Creature, otherwise 0.</summary>
        public int CreatureId { get; }

        /// <summary>Cell when Kind is Cell, otherwise (0,0).</summary>
        public Pos Cell { get; }

        public static TargetRef None => default;

        public static TargetRef Creature(int id) => new TargetRef(TargetKind.Creature, id, default);

        public static TargetRef At(Pos cell) => new TargetRef(TargetKind.Cell, 0, cell);

        public override string ToString()
        {
            switch (Kind)
            {
                case TargetKind.Creature: return "#" + CreatureId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                case TargetKind.Cell: return Cell.ToString();
                default: return "none";
            }
        }
    }
}
