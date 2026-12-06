using System;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Items
{
    /// <summary>
    /// R-010 revival lamp (IC-10g, the <see cref="RuleSet.Reviver"/> slot): called by Combat when the hero faints. Without a
    /// "revival_lamp" in the bag → false (Combat then ends the run, AD-35). Otherwise one lamp is used up (the first bag slot
    /// holding one), HP = max(1, floor(max HP × items.json revival_lamp.params.hpPct / 100)) (AD-29) with HpChanged(Revive),
    /// then CreatureRevived, then every bad status is removed (RemoveReason.Revive; removing daze starts the daze immunity)
    /// → true. Never ends the run nor writes run results. Stateless.
    /// </summary>
    public sealed class LampReviver : IReviver
    {
        internal const string LampId = "revival_lamp";
        internal const string HpPctParam = "hpPct";

        public bool TryRevive(World w, Creature hero)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (hero == null) throw new ArgumentNullException(nameof(hero));
            int slot = -1;
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (w.Bag[i] != null && string.Equals(w.Bag[i].ItemId, LampId, StringComparison.Ordinal))
                {
                    slot = i;
                    break;
                }
            }
            if (slot < 0) return false;
            w.Bag.RemoveAt(slot, 1);
            int pct = w.Content.Item(LampId).Params.TryGetValue(HpPctParam, out int v) ? v : 0;
            int max = hero.MaxHp;
            int hp = Math.Max(1, IntMath.Pct(max, pct));
            int delta = hp - hero.Hp;
            hero.Hp = hp;
            w.Emit(new HpChangedEvent(w.Now, hero.Id, delta, hp, max, HpCause.Revive));
            w.Emit(new CreatureRevivedEvent(w.Now, hero.Id, hp));
            w.Rules.Status.RemoveAllBad(w, hero, RemoveReason.Revive);
            return true;
        }
    }
}
