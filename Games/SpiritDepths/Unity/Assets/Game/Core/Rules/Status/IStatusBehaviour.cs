using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Status
{
    /// <summary>
    /// Behaviour of one status ID (IC-10b, R-009), registered in <see cref="StatusRules"/> (reported to the content validator
    /// through <see cref="RuleSet.SubCatalogs"/> as <see cref="BehaviourKind.StatusBehaviour"/>). Stateless: every value comes
    /// from the World (statuses.json params) or the instance.
    /// <para>Deviation from IC-10b (reported): <see cref="AddModifier"/>, <see cref="PercentModifier"/> and
    /// <see cref="CostPercent"/> take the World and the creature, because their numbers are statuses.json params
    /// (agiDelta, atkPct, defPct, costPct — CODING_CONVENTION §1.6: no rule literals) and a behaviour has no content of its own.</para>
    /// </summary>
    public interface IStatusBehaviour
    {
        /// <summary>statuses.json ID.</summary>
        string Id { get; }

        /// <summary>Right after the status was applied or restarted (soaked removes burn).</summary>
        void OnApplied(World w, Creature c, StatusInstance s);

        /// <summary>One tick at t0 + k (burn damage, regrowth heal). Called only for ticking statuses.</summary>
        void OnTick(World w, Creature c, StatusInstance s);

        /// <summary>R-005 stage 6 value to add (soaked AGI −4); 0 = none.</summary>
        int AddModifier(World w, Creature c, StatKind stat);

        /// <summary>R-005 stage 7 percent (empowered ATK 130, guarded DEF 150); 100 = none.</summary>
        int PercentModifier(World w, Creature c, StatKind stat);

        /// <summary>R-002 action cost percent (hasted 50, slowed 200); 100 = none.</summary>
        int CostPercent(World w, Creature c, ActionKind kind);

        /// <summary>Icebound: no Move. Descriptive (review W-1): Rules/Movement checks the "icebound" ID itself, because it may
        /// not reference Rules/Status; the flag documents the behaviour and is checked by the status tests.</summary>
        bool BlocksMove { get; }

        /// <summary>Dazed, asleep: the next actions are waits (actions-timed).</summary>
        bool ForcesWait { get; }

        /// <summary>Asleep: removed by damage ≥ 1.</summary>
        bool RemovedByDamage { get; }

        /// <summary>Asleep, dazed: attacks on the bearer always hit (R-006). Descriptive (review W-1): Combat's HitRules checks
        /// the "asleep"/"dazed" IDs itself (Combat may not reference Rules/Status).</summary>
        bool MakesTargetAlwaysHit { get; }
    }
}
