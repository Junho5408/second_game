using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>Spawn deck and wild creation shared by generation, respawn and (P10) summons (IC-12, R-021).</summary>
    public static class SpawnRules
    {
        /// <summary>"@unchosen1" / "@unchosen2" → the starters the run did not choose, in starter order (DS-8); any other id is
        /// returned unchanged. w or deckId null → <see cref="ArgumentNullException"/>.</summary>
        public static string ResolveDeckId(World w, string deckId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (deckId == null) throw new ArgumentNullException(nameof(deckId));
            int k;
            if (string.Equals(deckId, FloorDef.Unchosen1, StringComparison.Ordinal)) k = 0;
            else if (string.Equals(deckId, FloorDef.Unchosen2, StringComparison.Ordinal)) k = 1;
            else return deckId;
            IReadOnlyList<SpeciesDef> starters = w.Content.Starters;
            for (int i = 0; i < starters.Count; i++)
            {
                if (string.Equals(starters[i].Id, w.Run.StarterId, StringComparison.Ordinal)) continue;
                if (k == 0) return starters[i].Id;
                k--;
            }
            throw new InvalidOperationException("cannot resolve " + deckId + " for starter " + w.Run.StarterId);
        }

        /// <summary>
        /// R-021 level of an initial or respawned wild: uniform in [LevelMin, LevelMax] (one Below roll) + <paramref name="bonus"/>.
        /// Nest and vault wilds do not roll — their level is LevelMax + levelBonus (CONTENT §8).
        /// </summary>
        public static int WildLevel(RngStream rng, FloorDef f, int bonus)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (f == null) throw new ArgumentNullException(nameof(f));
            if (f.LevelMax < f.LevelMin || f.LevelMin < 1) throw new ArgumentException("floor " + f.Floor + " has no wild level range");
            return f.LevelMin + rng.Below(f.LevelMax - f.LevelMin + 1) + bonus;
        }

        /// <summary>
        /// Adds a wild (R-021): a first-stage species at level ≥ progression.evolveLevel appears as its evolved form; known
        /// moves = the R-021 default (last three lineage moves at or below the level — <see cref="Creature"/> computes them);
        /// HP full; next action time = <paramref name="bornAt"/> + 1.0 (R-002). Ai is set as given (a Hunting caller sets
        /// LastSeen itself, R-017). Boss species become bosses (phase 1). Does not emit events (the caller does).
        /// Returns <b>null</b> (adds nothing) when the creature Id counter is at <see cref="World.MaxNextCreatureId"/> — only an
        /// edited save gets there (SPIRITDEPTHS-041, <see cref="World.AddCreature"/>); callers that use the wild skip it.
        /// </summary>
        public static Creature CreateWild(World w, string speciesId, int level, Pos cell, WildAiState ai, GameTime bornAt, bool summon)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (speciesId == null) throw new ArgumentNullException(nameof(speciesId));
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), "level must be >= 1");
            SpeciesDef species = w.Content.Species(speciesId);
            if (species.Stage == SpeciesStage.First && species.EvolvesToId != null && level >= w.Content.Progression.EvolveLevel)
                species = w.Content.Species(species.EvolvesToId);
            var init = new CreatureInit(species.Id, level, Side.Wild, cell, bornAt + GameTime.FromTurns(1))
            {
                Ai = ai,
                IsSummon = summon,
            };
            return w.AddCreature(init);
        }

        /// <summary>A fresh spawn deck of floor <paramref name="f"/> (R-021: card order = floors.json order, "@unchosen" resolved by
        /// the run's starter). No deck (boss floor) → null.</summary>
        internal static Deck CreateSpawnDeck(World w, FloorDef f)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (f == null) throw new ArgumentNullException(nameof(f));
            if (f.SpawnDeck.Count == 0) return null;
            var cards = new List<DeckCard>(f.SpawnDeck.Count);
            for (int i = 0; i < f.SpawnDeck.Count; i++) cards.Add(new DeckCard(ResolveDeckId(w, f.SpawnDeck[i].Id), f.SpawnDeck[i].Weight));
            return new Deck(cards);
        }
    }
}
