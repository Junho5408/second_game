using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Status
{
    // The eleven R-009 status behaviours (CONTENT §4). Internal and stateless; one file because they are tiny
    // (CODING_CONVENTION §1.1 applies to public types). Numbers come from statuses.json params.

    /// <summary>Status IDs the rules refer to by name (R-009).</summary>
    internal static class StatusIds
    {
        internal const string Burn = "burn";
        internal const string Icebound = "icebound";
        internal const string Soaked = "soaked";
        internal const string Dazed = "dazed";
        internal const string Slowed = "slowed";
        internal const string Asleep = "asleep";
        internal const string Empowered = "empowered";
        internal const string Guarded = "guarded";
        internal const string Hasted = "hasted";
        internal const string Regrowth = "regrowth";
        internal const string Scared = "scared";
    }

    /// <summary>statuses.json param keys (DS-4).</summary>
    internal static class StatusParams
    {
        internal const string TickPct = "tickPct";
        internal const string BossTickPct = "bossTickPct";
        internal const string AgiDelta = "agiDelta";
        internal const string AtkPct = "atkPct";
        internal const string DefPct = "defPct";
        internal const string CostPct = "costPct";
        internal const string ImmuneTurns = "immuneTurns";

        internal static int Get(World w, string statusId, string key)
        {
            IReadOnlyDictionary<string, int> p = w.Content.Status(statusId).Params;
            if (p.TryGetValue(key, out int v)) return v;
            throw new KeyNotFoundException("statuses.json " + statusId + ".params." + key + " missing");
        }
    }

    /// <summary>Defaults: no effect, percent 100, no flags. <see cref="Ticks"/> = OnTick does something (the tick phase
    /// schedules every t0 + k only for those; others only expire at t0 + d).</summary>
    internal abstract class StatusBehaviourBase : IStatusBehaviour
    {
        protected const int NoChange = 100;

        protected StatusBehaviourBase(string id)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
        }

        public string Id { get; }

        internal virtual bool Ticks => false;

        public virtual void OnApplied(World w, Creature c, StatusInstance s)
        {
        }

        public virtual void OnTick(World w, Creature c, StatusInstance s)
        {
        }

        public virtual int AddModifier(World w, Creature c, StatKind stat) => 0;

        public virtual int PercentModifier(World w, Creature c, StatKind stat) => NoChange;

        public virtual int CostPercent(World w, Creature c, ActionKind kind) => NoChange;

        public virtual bool BlocksMove => false;

        public virtual bool ForcesWait => false;

        public virtual bool RemovedByDamage => false;

        public virtual bool MakesTargetAlwaysHit => false;
    }

    /// <summary>burn: each tick max(1, floor(max HP × tickPct / 100)) damage (bosses bossTickPct), HpCause.Burn, no source.
    /// Removed by shallow water (Rules/Movement) and by soaked.</summary>
    internal sealed class BurnBehaviour : StatusBehaviourBase
    {
        internal BurnBehaviour() : base(StatusIds.Burn)
        {
        }

        internal override bool Ticks => true;

        public override void OnTick(World w, Creature c, StatusInstance s)
        {
            int pct = StatusParams.Get(w, Id, c.IsBoss ? StatusParams.BossTickPct : StatusParams.TickPct);
            int amount = Math.Max(1, IntMath.Pct(c.MaxHp, pct));
            // AD-35: a burn tick is immediate (not deferred); cause Burn, no source, no detail.
            w.Rules.Combat.ApplyDamage(w, c, amount, HpCause.Burn, null, null, false);
        }
    }

    /// <summary>regrowth: each tick max(1, floor(max HP × tickPct / 100)) healing (stops at max HP).</summary>
    internal sealed class RegrowthBehaviour : StatusBehaviourBase
    {
        internal RegrowthBehaviour() : base(StatusIds.Regrowth)
        {
        }

        internal override bool Ticks => true;

        public override void OnTick(World w, Creature c, StatusInstance s)
        {
            int amount = Math.Max(1, IntMath.Pct(c.MaxHp, StatusParams.Get(w, Id, StatusParams.TickPct)));
            w.Rules.Combat.Heal(w, c, amount, HpCause.Regrowth);
        }
    }

    /// <summary>soaked: AGI + agiDelta (−4; the stat pipeline floors at 0). Applying it removes burn (RemoveReason.Soaked).</summary>
    internal sealed class SoakedBehaviour : StatusBehaviourBase
    {
        internal SoakedBehaviour() : base(StatusIds.Soaked)
        {
        }

        public override void OnApplied(World w, Creature c, StatusInstance s)
        {
            if (c.HasStatus(StatusIds.Burn)) w.Rules.Status.Remove(w, c, StatusIds.Burn, RemoveReason.Soaked);
        }

        public override int AddModifier(World w, Creature c, StatKind stat) =>
            stat == StatKind.Agi ? StatusParams.Get(w, Id, StatusParams.AgiDelta) : 0;
    }

    /// <summary>icebound: no Move (R-003; Rules/Movement checks the ID).</summary>
    internal sealed class IceboundBehaviour : StatusBehaviourBase
    {
        internal IceboundBehaviour() : base(StatusIds.Icebound)
        {
        }

        public override bool BlocksMove => true;
    }

    /// <summary>dazed / asleep: actions-timed forced waits; attacks on the bearer always hit; asleep also ends on damage.</summary>
    internal sealed class ForcedWaitBehaviour : StatusBehaviourBase
    {
        private readonly bool _removedByDamage;

        internal ForcedWaitBehaviour(string id, bool removedByDamage) : base(id)
        {
            _removedByDamage = removedByDamage;
        }

        public override bool ForcesWait => true;

        public override bool RemovedByDamage => _removedByDamage;

        public override bool MakesTargetAlwaysHit => true;
    }

    /// <summary>empowered (ATK × atkPct) / guarded (DEF × defPct): R-005 stage 7.</summary>
    internal sealed class StatPercentBehaviour : StatusBehaviourBase
    {
        private readonly StatKind _stat;
        private readonly string _param;

        internal StatPercentBehaviour(string id, StatKind stat, string param) : base(id)
        {
            _stat = stat;
            _param = param;
        }

        public override int PercentModifier(World w, Creature c, StatKind stat) =>
            stat == _stat ? StatusParams.Get(w, Id, _param) : NoChange;
    }

    /// <summary>hasted / slowed: every action costs × costPct (R-002).</summary>
    internal sealed class CostBehaviour : StatusBehaviourBase
    {
        internal CostBehaviour(string id) : base(id)
        {
        }

        public override int CostPercent(World w, Creature c, ActionKind kind) => StatusParams.Get(w, Id, StatusParams.CostPct);
    }

    /// <summary>scared: no rule effect here — the wild AI flees while it lasts (P06, R-017).</summary>
    internal sealed class MarkerBehaviour : StatusBehaviourBase
    {
        internal MarkerBehaviour(string id) : base(id)
        {
        }
    }
}
