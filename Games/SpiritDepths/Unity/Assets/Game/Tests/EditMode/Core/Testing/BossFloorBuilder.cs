using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Testing
{
    /// <summary>Floor builder fake for the IC-13 boss row: the fallback room, plus the floor's boss (bosses.json floor) at
    /// (5,5) in phase 1, created at now with next time now + 1.0.</summary>
    internal sealed class BossFloorBuilder : IFloorBuilder
    {
        private readonly FallbackFloorBuilder _room = new FallbackFloorBuilder();

        public void SetupRun(World w)
        {
        }

        public FloorState Build(World w, int floor)
        {
            FloorState f = _room.Build(w, floor);
            string boss = w.Content.Floor(floor).BossSpeciesId;
            if (boss != null) w.AddCreature(new CreatureInit(boss, 1, Side.Wild, new Pos(5, 5), w.Now + GameTime.FromTurns(1)));
            return f;
        }
    }
}
