using System;
using System.Collections.Generic;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Boss
{
    /// <summary>
    /// MoveEffect "summon" (IC-10h, R-026 burrow_call; moves.json effect {species, level, max, cap}). Places
    /// min(max, cap − living summons) wilds of effect.species at effect.level on the user's free neighbours in the fixed
    /// direction order (<see cref="BossSteps.FreeNeighbours"/>): summon, hunting (last seen = a visible party member's cell,
    /// else its own — R-017 ①/③), next action = now + 1.0 (<see cref="SpawnRules.CreateWild"/>), CreatureSpawned(Summon).
    /// <see cref="CanUse"/> is false when the summons are at the cap or no neighbour is free — the move is then unusable (no
    /// cooldown starts, R-026). At the creature Id limit (<see cref="World.MaxNextCreatureId"/>, edited saves only —
    /// SPIRITDEPTHS-041) the remaining summons are not placed (the move is still used). Stateless.
    /// </summary>
    public sealed class SummonMoveEffect : IMoveEffect
    {
        public bool CanUse(World w, Creature user, MoveDef move, MoveEffectDef effect)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (effect == null) throw new ArgumentNullException(nameof(effect));
            return BossSteps.AliveSummons(w) < effect.Cap && BossSteps.FreeNeighbours(w, user.Pos).Count > 0;
        }

        public void Apply(World w, Creature user, Creature target, MoveDef move, MoveEffectDef effect, int damageDealt, bool rolledSuccess)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (effect == null) throw new ArgumentNullException(nameof(effect));
            int n = Math.Min(effect.Max, effect.Cap - BossSteps.AliveSummons(w));
            List<Pos> cells = BossSteps.FreeNeighbours(w, user.Pos);
            for (int i = 0; i < n && i < cells.Count; i++)
            {
                Creature c = SpawnRules.CreateWild(w, effect.SpeciesId, effect.Level, cells[i], WildAiState.Hunting, w.Now, true);
                if (c == null) break; // creature Id limit reached (World.AddCreature): no later one fits either
                Perception.BecomeHunting(w, c, null); // already hunting: only the last seen cell, no event
                w.Emit(new CreatureSpawnedEvent(w.Now, c.Id, c.SpeciesId, c.Side, c.Pos, SpawnReason.Summon));
            }
        }
    }
}
