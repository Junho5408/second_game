using SpiritDepths.Core.Gen;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    /// <summary>P07 install (IC-08, CODING_CONVENTION §1.3): the dungeon generator replaces FallbackFloorBuilder, the room
    /// painter catalog is announced to the validator, and the respawn time phase (R-002 ① (d)) is added.</summary>
    public static partial class RuleSetFactory
    {
        static partial void InstallGen(RuleSet r)
        {
            r.MarkInstalled("gen");
            var generator = new DungeonGenerator();
            r.Floors = generator;
            r.SubCatalogs.Add(generator.Painters);
            r.TimePhases.Add(new RespawnPhase());
        }
    }
}
