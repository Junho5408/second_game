using SpiritDepths.Core.Rules.Boss;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P10 boss module (IC-10h): the boss slot with the two scripts (also the BossScript sub-catalog), the phase
        /// listener (DamageListener 300), the phase ATK source (StatSource 710) and the "summon" move effect.</summary>
        static partial void InstallBoss(RuleSet r)
        {
            r.MarkInstalled("boss");
            var bosses = new BossRules();
            r.Boss = bosses;
            r.SubCatalogs.Add(bosses);
            r.DamageListeners.Add(new BossPhaseListener(bosses));
            r.StatSources.Add(new BossPhaseStatSource());
            r.MoveEffects["summon"] = new SummonMoveEffect();
        }
    }
}
