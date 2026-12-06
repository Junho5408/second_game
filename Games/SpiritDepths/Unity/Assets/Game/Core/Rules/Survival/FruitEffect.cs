using System;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Survival
{
    /// <summary>
    /// Item effect of the glow fruits "glow_fruit" / "small_glow_fruit" (R-011, R-022 table): the hero eats it — target none
    /// or the hero (by creature Id or by the hero's cell); anything else → InvalidItemTarget (a fruit cannot be fed to an
    /// ally). Apply = <see cref="SurvivalRules.AddLight"/>(item.params.light). Lives in Rules/Survival, not Rules/Items,
    /// because the light gauge is Survival's and Items may not depend on Survival (ARCHITECTURE §2.1). Stateless.
    /// </summary>
    internal sealed class FruitEffect : IItemEffect
    {
        internal const string LightParam = "light";

        public RejectReason ValidateTarget(World w, ItemDef item, TargetRef target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero;
            if (hero == null) return RejectReason.InvalidItemTarget;
            switch (target.Kind)
            {
                case TargetKind.None: return RejectReason.None;
                case TargetKind.Creature: return target.CreatureId == hero.Id ? RejectReason.None : RejectReason.InvalidItemTarget;
                default: return target.Cell == hero.Pos ? RejectReason.None : RejectReason.InvalidItemTarget;
            }
        }

        public void Apply(World w, ItemDef item, TargetRef target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (item == null) throw new ArgumentNullException(nameof(item));
            SurvivalRules.AddLight(w, item.Params.TryGetValue(LightParam, out int light) ? light : 0);
        }

        /// <summary>A fruit never creates a pending choice.</summary>
        public void ApplyChoice(World w, ItemDef item, ChoiceRef choice) =>
            throw new InvalidOperationException("a glow fruit has no target choice");
    }
}
