using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Rules.Stats
{
    /// <summary>Stat test helpers: inline fixture content (P01) and worlds built with the internal API (AD-21).</summary>
    internal static class StatsFixtures
    {
        private static readonly Lazy<ContentDb> LazyDb = new Lazy<ContentDb>(FixtureSource.ValidDb);

        internal static ContentDb Db => LazyDb.Value;

        /// <summary>Room(5,5) world; <paramref name="sources"/> go into a bare RuleSet that is then frozen.</summary>
        internal static World MakeWorld(params IStatModifierSource[] sources)
        {
            RuleSet rules = RuleSet.CreateBare();
            foreach (IStatModifierSource s in sources) rules.StatSources.Add(s);
            rules.Freeze();
            World w = World.CreateBlank(Db, rules, 1, "sparknut");
            var g = new TileGrid(7, 7, Tile.Wall);
            for (int y = 1; y <= 5; y++)
            {
                for (int x = 1; x <= 5; x++) g.SetTile(new Pos(x, y), Tile.Floor);
            }
            w.SetFloor(new FloorState(1, "moss", FloorKind.Normal, g));
            return w;
        }

        internal static Creature Put(World w, string speciesId, int level, Side side, int x = 1, int y = 1) =>
            w.AddCreature(new CreatureInit(speciesId, level, side, new Pos(x, y), GameTime.Zero));
    }

    /// <summary>Fake R-005 stage 4–7 source: fixed add / percent for one stat.</summary>
    internal sealed class FakeStatSource : IStatModifierSource
    {
        private readonly StatKind _stat;
        private readonly int _value;

        /// <param name="value">Stages 4–6: amount to add; stage 7: percent.</param>
        internal FakeStatSource(int order, StatStage stage, StatKind stat, int value)
        {
            Order = order;
            Stage = stage;
            _stat = stat;
            _value = value;
        }

        public int Order { get; }

        public StatStage Stage { get; }

        public int AddFor(World w, Creature c, StatKind stat) => stat == _stat && Stage != StatStage.StatusMul ? _value : 0;

        public int PercentFor(World w, Creature c, StatKind stat) => stat == _stat && Stage == StatStage.StatusMul ? _value : 100;
    }
}
