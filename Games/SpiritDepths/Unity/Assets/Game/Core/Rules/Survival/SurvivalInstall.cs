using SpiritDepths.Core.Rules.Survival;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P09 survival module (IC-10g): natural regeneration (TimePhase 200), the light gauge (TimePhase 300), the
        /// shrine spring (MovementListener 200) and the two glow fruit item effects.</summary>
        static partial void InstallSurvival(RuleSet r)
        {
            r.MarkInstalled("survival");
            r.TimePhases.Add(new RegenPhase());
            r.TimePhases.Add(new LightPhase());
            r.MovementListeners.Add(new ShrineListener());
            r.ItemEffects["glow_fruit"] = new FruitEffect();
            r.ItemEffects["small_glow_fruit"] = new FruitEffect();
        }
    }
}
