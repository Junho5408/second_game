using System;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Items
{
    // The seven dew effects of CONTENT §5.2 (drinking). Internal and stateless; one file because they are tiny
    // (CODING_CONVENTION §1.1 applies to public types). Every dew shares the R-022 target rule (the hero, or an ally at
    // distance 1 — by Id or cell; target none = the hero) through DewEffect; InventoryRules.Use has already consumed and
    // identified the dew and spends the 1.0 afterwards, so an effect without result ("효과 없음") still uses it up. Values
    // come from items.json params. Throwing (shattering) is ItemRules.Throw; only StatusDewEffect has a shatter effect.

    /// <summary>Base of the dew effects: the R-022 drinker rule and "no target choice".</summary>
    internal abstract class DewEffect : IItemEffect
    {
        public RejectReason ValidateTarget(World w, ItemDef item, TargetRef target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            return ItemRules.Drinker(w, target) == null ? RejectReason.InvalidItemTarget : RejectReason.None;
        }

        public void Apply(World w, ItemDef item, TargetRef target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (item == null) throw new ArgumentNullException(nameof(item));
            Creature drinker = ItemRules.Drinker(w, target) ?? throw new InvalidOperationException("invalid dew target");
            Drink(w, item, drinker);
        }

        /// <summary>A dew never creates a pending choice.</summary>
        public void ApplyChoice(World w, ItemDef item, ChoiceRef choice) =>
            throw new InvalidOperationException("a dew has no target choice");

        protected abstract void Drink(World w, ItemDef item, Creature drinker);

        protected static int Param(ItemDef item, string key) => item.Params.TryGetValue(key, out int v) ? v : 0;
    }

    /// <summary>"dew_heal": heal max(1, floor(max HP × healPct / 100)) (HpCause.Dew), then the burn is removed (RemoveReason.Item).</summary>
    internal sealed class HealDewEffect : DewEffect
    {
        protected override void Drink(World w, ItemDef item, Creature drinker)
        {
            int amount = Math.Max(1, IntMath.Pct(drinker.MaxHp, Param(item, "healPct")));
            w.Rules.Combat.Heal(w, drinker, amount, HpCause.Dew);
            if (drinker.HasStatus(StatusIds.Burn)) w.Rules.Status.Remove(w, drinker, StatusIds.Burn, RemoveReason.Item);
        }
    }

    /// <summary>"dew_sturdy": permanent max HP + params.maxHp, current HP + the same (R-005 "최대 HP가 바뀌면"), HpChanged(Dew).
    /// The permanent boost stops at <see cref="World.MaxStatBoost"/> and HP at <see cref="World.HpLimit"/> (SPIRITDEPTHS-041:
    /// only an edited save gets there; the event carries the HP actually gained).</summary>
    internal sealed class SturdyDewEffect : DewEffect
    {
        protected override void Drink(World w, ItemDef item, Creature drinker)
        {
            int add = Param(item, "maxHp");
            if (add == 0) return;
            int oldMax = drinker.MaxHp;
            drinker.PermHp = World.SaturatingAdd(drinker.PermHp, add, World.MaxStatBoost);
            int newMax = drinker.MaxHp;
            int delta = newMax - oldMax;
            if (delta == 0) return;
            int oldHp = drinker.Hp;
            drinker.Hp = Math.Max(1, World.SaturatingAdd(oldHp, delta, World.HpLimit));
            w.Emit(new HpChangedEvent(w.Now, drinker.Id, drinker.Hp - oldHp, drinker.Hp, newMax, HpCause.Dew));
        }
    }

    /// <summary>"dew_cleanse": every bad status removed (RemoveReason.Item; removing daze starts the daze immunity, R-009).</summary>
    internal sealed class CleanseDewEffect : DewEffect
    {
        protected override void Drink(World w, ItemDef item, Creature drinker) =>
            w.Rules.Status.RemoveAllBad(w, drinker, RemoveReason.Item);
    }

    /// <summary>
    /// "dew_insight": experience + (need(L) − current experience) → exactly one level. No effect at the maximum level, or when
    /// the drinker is an ally whose level is ≥ the hero's.
    /// </summary>
    internal sealed class InsightDewEffect : DewEffect
    {
        protected override void Drink(World w, ItemDef item, Creature drinker)
        {
            ContentDb db = w.Content;
            if (drinker.Level >= db.Progression.MaxLevel) return;
            Creature hero = w.Hero;
            if (drinker != hero && hero != null && drinker.Level >= hero.Level) return;
            int amount = db.NeedExp(drinker.Level) - drinker.Exp;
            if (amount <= 0) return;
            w.Rules.Growth.GiveExp(w, drinker, amount);
        }
    }

    /// <summary>
    /// A dew whose drinking applies one status for params[drinkTurns or turns] turns/actions: "dew_haste" (hasted, turns),
    /// "dew_cinder" (burn, drinkTurns) and "dew_slumber" (asleep, drinkTurns). Cinder and slumber also have a shatter status
    /// (<see cref="ShatterTurnsParam"/>) used by <see cref="ItemRules.Throw"/>; haste has none.
    /// </summary>
    internal sealed class StatusDewEffect : DewEffect
    {
        internal const string ShatterTurnsParam = "shatterTurns";

        private readonly string _drinkParam;

        internal StatusDewEffect(string statusId, string drinkParam)
        {
            StatusId = statusId ?? throw new ArgumentNullException(nameof(statusId));
            _drinkParam = drinkParam ?? throw new ArgumentNullException(nameof(drinkParam));
        }

        /// <summary>The status applied by drinking and by shattering.</summary>
        internal string StatusId { get; }

        protected override void Drink(World w, ItemDef item, Creature drinker)
        {
            int amount = Param(item, _drinkParam);
            if (amount < 1) return;
            w.Rules.Status.Apply(w, drinker, StatusId, amount, null);
        }
    }
}
