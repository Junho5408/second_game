using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Rules.Items;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P09 items module (IC-10g): the knot stat source (400), the revival lamp (Reviver slot), the drop reward
        /// (KillReward 200), the Throw / Equip / Unequip handlers and the dew and charm item effects. The glow fruits are
        /// Survival's, the ribbon Inventory's.</summary>
        static partial void InstallItems(RuleSet r)
        {
            r.MarkInstalled("items");
            r.StatSources.Add(new KnotStatSource());
            r.Reviver = new LampReviver();
            r.KillRewards.Add(new DropReward());
            r.CommandHandlers[CommandKind.Throw] = new ThrowHandler();
            r.CommandHandlers[CommandKind.Equip] = new EquipHandler();
            r.CommandHandlers[CommandKind.Unequip] = new UnequipHandler();
            r.ItemEffects["dew_heal"] = new HealDewEffect();
            r.ItemEffects["dew_sturdy"] = new SturdyDewEffect();
            r.ItemEffects["dew_cleanse"] = new CleanseDewEffect();
            r.ItemEffects["dew_haste"] = new StatusDewEffect(StatusIds.Hasted, "turns");
            r.ItemEffects["dew_insight"] = new InsightDewEffect();
            r.ItemEffects["dew_cinder"] = new StatusDewEffect(StatusIds.Burn, "drinkTurns");
            r.ItemEffects["dew_slumber"] = new StatusDewEffect(StatusIds.Asleep, "drinkTurns");
            r.ItemEffects["charm_temper"] = new TemperCharmEffect();
            r.ItemEffects["charm_map"] = new MapCharmEffect();
            r.ItemEffects["charm_identify"] = new IdentifyCharmEffect();
            r.ItemEffects["charm_blink"] = new BlinkCharmEffect();
            r.ItemEffects["charm_dread"] = new DreadCharmEffect();
            r.ItemEffects["charm_lure"] = new LureCharmEffect();
        }
    }
}
