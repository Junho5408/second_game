using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Gen
{
    /// <summary>Sim / test helper (IC-12): floors 1..N of a run generated in a row without any play.</summary>
    public static class GenPreview
    {
        /// <summary>
        /// A blank world of (seed, starter) → rules.Floors.SetupRun → for each floor 1..upToFloor: the previous floor's wilds
        /// leave, rules.Floors.Build, the floor becomes current. Each entry holds the floor and its wilds right after generation.
        /// The floors equal those of a played run with the same seed and starter (R-001). db/rules/starter null →
        /// <see cref="ArgumentNullException"/>; upToFloor outside 1..last floor → <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public static IReadOnlyList<PreviewFloor> Generate(ContentDb db, RuleSet rules, uint seed, string starterId, int upToFloor)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (starterId == null) throw new ArgumentNullException(nameof(starterId));
            int last = 0;
            for (int i = 0; i < db.Floors.Count; i++) last = Math.Max(last, db.Floors[i].Floor);
            if (upToFloor < 1 || upToFloor > last) throw new ArgumentOutOfRangeException(nameof(upToFloor), "floors.json has floors 1.." + last);
            World w = World.CreateBlank(db, rules, seed, starterId);
            rules.Floors.SetupRun(w);
            var result = new List<PreviewFloor>(upToFloor);
            for (int n = 1; n <= upToFloor; n++)
            {
                for (int i = w.Creatures.Count - 1; i >= 0; i--)
                {
                    Creature c = w.Creatures[i];
                    if (c.Side == Side.Wild) w.RemoveCreature(c, RemovalReason.Released);
                }
                FloorState f = rules.Floors.Build(w, n);
                w.SetFloor(f);
                var wilds = new List<Creature>();
                for (int i = 0; i < w.Creatures.Count; i++)
                {
                    if (w.Creatures[i].Side == Side.Wild) wilds.Add(w.Creatures[i]);
                }
                result.Add(new PreviewFloor(f, wilds.AsReadOnly()));
            }
            w.TakeEvents();
            return result.AsReadOnly();
        }
    }
}
