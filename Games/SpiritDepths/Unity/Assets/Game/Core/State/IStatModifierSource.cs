using SpiritDepths.Core.Content;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// R-005 stage 4–7 modifier (IC-08). Stages Knot/Terrain/StatusAdd use <see cref="AddFor"/>; the stat calculator adds the
    /// sum of a stage (minimum 0 after stage 6). Stage StatusMul uses <see cref="PercentFor"/>; all percents are multiplied and
    /// floored once (AD-18). Stateless.
    /// </summary>
    public interface IStatModifierSource
    {
        int Order { get; }

        StatStage Stage { get; }

        /// <summary>Value to add (0 = no change). Used for stages 4–6.</summary>
        int AddFor(World w, Creature c, StatKind stat);

        /// <summary>Percent (100 = no change). Used for stage 7.</summary>
        int PercentFor(World w, Creature c, StatKind stat);
    }
}
