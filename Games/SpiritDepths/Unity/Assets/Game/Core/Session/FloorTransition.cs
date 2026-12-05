using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// New run setup and floor changes (R-001, R-019, ARCHITECTURE §4.2). FloorEntered is the last rule event of the step
    /// (Descend is time 0 and keeps the hero's next time, so the hero acts right after arrival).
    /// </summary>
    internal static class FloorTransition
    {
        /// <summary>
        /// A new run's world: RunStarted → rules.Floors.SetupRun → start bag (item_decks.json startBag) → hero (starter, Lv 1,
        /// next time 0, Id 1) → floor 1 (<see cref="EnterFloor"/>). Light starts at balance.lightStart (World.CreateBlank).
        /// A species that is not a starter → <see cref="ArgumentException"/>.
        /// </summary>
        internal static World CreateNewRun(ContentDb db, uint seed, string starterId, RuleSet rules)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (starterId == null) throw new ArgumentNullException(nameof(starterId));
            if (!db.Species(starterId).IsStarter) throw new ArgumentException("'" + starterId + "' is not a starter", nameof(starterId));
            World w = World.CreateBlank(db, rules, seed, starterId);
            w.Emit(new RunStartedEvent(w.Now, seed, starterId));
            rules.Floors.SetupRun(w);
            for (int i = 0; i < db.ItemDecks.StartBag.Count; i++)
            {
                ItemCount ic = db.ItemDecks.StartBag[i];
                int put = w.Bag.Add(ic.ItemId, ic.Count, db.Item(ic.ItemId).StackMax);
                if (put != ic.Count) throw new InvalidOperationException("the start bag does not fit");
            }
            w.AddCreature(new CreatureInit(starterId, 1, Side.Hero, default(Pos), w.Now));
            EnterFloor(w, 1);
            return w;
        }

        /// <summary>Descend (R-019): the wilds of the floor left behind disappear silently, a focus on one of them is cleared
        /// (FocusChanged(null)), then the next floor is entered. Time does not change.</summary>
        internal static void Descend(World w)
        {
            int next = w.Floor.Number + 1;
            for (int i = w.Creatures.Count - 1; i >= 0; i--)
            {
                Creature c = w.Creatures[i];
                // The removal reason is not stored and no event is emitted: the wild simply stays on the old floor.
                if (c.Side == Side.Wild) w.RemoveCreature(c, RemovalReason.Released);
            }
            if (w.Party.FocusId.HasValue)
            {
                w.Party.FocusId = null;
                w.Party.FocusUnseenTurns = 0;
                w.Emit(new FocusChangedEvent(w.Now, null));
            }
            EnterFloor(w, next);
        }

        /// <summary>rules.Floors.Build → SetFloor → max floor → R-019 arrival placement → memory + VisionChanged → FloorEntered.</summary>
        internal static void EnterFloor(World w, int number)
        {
            FloorState f = w.Rules.Floors.Build(w, number) ?? throw new InvalidOperationException("the floor builder returned null");
            w.SetFloor(f);
            if (number > w.Run.MaxFloorReached) w.Run.MaxFloorReached = number;
            MovementRules.PlaceArrivals(w);
            w.UpdateMemory();
            w.Emit(new VisionChangedEvent(w.Now));
            w.Emit(new FloorEnteredEvent(w.Now, f.Number, f.RegionId, f.Kind == FloorKind.Boss, f.Arrival));
        }
    }
}
