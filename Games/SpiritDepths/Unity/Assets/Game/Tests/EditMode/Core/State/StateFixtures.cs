using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.State
{
    /// <summary>
    /// State test helpers. Worlds are built with the internal construction API (AD-21 — P03 comes before ScenarioBuilder, P04).
    /// Content is the P01 inline fixture (the real data files are written in parallel by P02).
    /// </summary>
    internal static class StateFixtures
    {
        private static readonly Lazy<ContentDb> LazyDb = new Lazy<ContentDb>(FixtureSource.ValidDb);

        internal static ContentDb Db => LazyDb.Value;

        internal static RuleSet FrozenBare()
        {
            RuleSet r = RuleSet.CreateBare();
            r.Freeze();
            return r;
        }

        internal static World Blank(RuleSet rules = null, uint seed = 1) => World.CreateBlank(Db, rules ?? FrozenBare(), seed, "sparknut");

        /// <summary>FEATURE_SPECS Room(w, h): interior (1,1)..(w,h) floor, border walls, floor 1 of region "moss".</summary>
        internal static FloorState Room(int w, int h)
        {
            var g = new TileGrid(w + 2, h + 2, Tile.Wall);
            for (int y = 1; y <= h; y++)
            {
                for (int x = 1; x <= w; x++) g.SetTile(new Pos(x, y), Tile.Floor);
            }
            return new FloorState(1, "moss", FloorKind.Normal, g);
        }

        internal static World WithRoom(int w, int h, RuleSet rules = null)
        {
            World world = Blank(rules);
            world.SetFloor(Room(w, h));
            return world;
        }

        internal static Creature Put(World w, string speciesId, int level, Side side, int x, int y) =>
            w.AddCreature(new CreatureInit(speciesId, level, side, new Pos(x, y), GameTime.Zero));
    }
}
