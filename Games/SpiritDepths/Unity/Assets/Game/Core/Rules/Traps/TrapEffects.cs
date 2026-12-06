using System;
using System.Collections.Generic;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Traps
{
    // The four trap behaviours of CONTENT §5.4 (R-025) and their registry. Internal and stateless; one file because they are
    // tiny (CODING_CONVENTION §1.1 applies to public types). Values come from traps.json params.

    /// <summary>One trap's effect on the party member <paramref name="c"/> that triggered it on <paramref name="cell"/>
    /// (the trap is already gone and TrapTriggered already emitted).</summary>
    internal interface ITrapEffect
    {
        void Apply(World w, Creature c, Pos cell, TrapDef trap);
    }

    /// <summary>
    /// Trap behaviour registry (IC-10g), an <see cref="IBehaviourCatalog"/> for <see cref="BehaviourKind.TrapEffect"/> added to
    /// <see cref="RuleSet.SubCatalogs"/> so that the content validator sees every trap id. Fixed at construction.
    /// </summary>
    internal sealed class TrapEffectCatalog : IBehaviourCatalog
    {
        private readonly Dictionary<string, ITrapEffect> _effects = new Dictionary<string, ITrapEffect>(StringComparer.Ordinal);

        internal TrapEffectCatalog()
        {
            _effects["trap_spike"] = new SpikeTrapEffect();
            _effects["trap_bog"] = new BogTrapEffect();
            _effects["trap_alarm"] = new AlarmTrapEffect();
            _effects["trap_warp"] = new WarpTrapEffect();
        }

        public bool Has(BehaviourKind kind, string id) => kind == BehaviourKind.TrapEffect && id != null && _effects.ContainsKey(id);

        /// <summary>The behaviour of <paramref name="trapId"/>, null when none is registered.</summary>
        internal ITrapEffect Find(string trapId) =>
            trapId != null && _effects.TryGetValue(trapId, out ITrapEffect e) ? e : null;
    }

    /// <summary>"trap_spike": floor(max HP × damagePct / 100) damage, at least 1, through Combat (HpCause.Trap, detailId = the
    /// trap id — the death cause "가시 함정" is written by the Session, AD-35).</summary>
    internal sealed class SpikeTrapEffect : ITrapEffect
    {
        public void Apply(World w, Creature c, Pos cell, TrapDef trap)
        {
            int pct = trap.Params.TryGetValue("damagePct", out int v) ? v : 0;
            int dmg = Math.Max(1, IntMath.Pct(c.MaxHp, pct));
            w.Rules.Combat.ApplyDamage(w, c, dmg, HpCause.Trap, null, trap.Id, false);
        }
    }

    /// <summary>"trap_bog": slowed for params.turns turns (status rules decide immunity / re-application).</summary>
    internal sealed class BogTrapEffect : ITrapEffect
    {
        public void Apply(World w, Creature c, Pos cell, TrapDef trap)
        {
            int turns = trap.Params.TryGetValue("turns", out int v) ? v : 0;
            if (turns < 1) return;
            w.Rules.Status.Apply(w, c, StatusIds.Slowed, turns, null);
        }
    }

    /// <summary>"trap_alarm": R-017 alarm — non-boss wilds that are 자는 중 / 돌아다님 / 살핌 become 살핌 with the trap cell as
    /// goal (<see cref="AlarmRules.Raise"/> emits AlarmRaised).</summary>
    internal sealed class AlarmTrapEffect : ITrapEffect
    {
        public void Apply(World w, Creature c, Pos cell, TrapDef trap) => AlarmRules.Raise(w, cell, cell);
    }

    /// <summary>
    /// "trap_warp": the creature is teleported to a uniformly chosen floor-like cell without creature or trap (Progress stream
    /// <c>Below(count)</c> over the candidates in (y, x) order). <see cref="MovementRules.Teleport"/> runs the whole entering
    /// sequence there (listeners included — AD-26 nesting). No candidate → nothing (and no roll).
    /// </summary>
    internal sealed class WarpTrapEffect : ITrapEffect
    {
        public void Apply(World w, Creature c, Pos cell, TrapDef trap)
        {
            TileGrid g = w.Floor.Grid;
            var cells = new List<Pos>();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (!Tiles.IsFloorLike(g[p]) || w.CreatureAt(p) != null || w.Floor.TrapAt(p) != null) continue;
                    cells.Add(p);
                }
            }
            if (cells.Count == 0) return;
            MovementRules.Teleport(w, c, cells[w.Progress.Below(cells.Count)]);
        }
    }
}
