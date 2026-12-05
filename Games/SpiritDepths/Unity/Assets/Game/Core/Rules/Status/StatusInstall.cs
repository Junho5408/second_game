using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P05 status module (IC-08, IC-10b): the status slot and behaviour registry, the R-002 ① (a) tick phase,
        /// the R-005 stage 6/7 stat sources and the asleep-on-damage listener.</summary>
        static partial void InstallStatus(RuleSet r)
        {
            r.MarkInstalled("status");
            var rules = new StatusRules();
            r.Status = rules;
            r.SubCatalogs.Add(rules);
            r.TimePhases.Add(new StatusTickPhase(rules));
            r.StatSources.Add(new StatusStatSource(rules, StatStage.StatusAdd));
            r.StatSources.Add(new StatusStatSource(rules, StatStage.StatusMul));
            r.DamageListeners.Add(new StatusDamageListener(rules));
        }
    }
}
