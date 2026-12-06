using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Guides
{
    /// <summary>
    /// CONTENT §12 situation-guide conditions G01..G12 (F-021, IC-15), judged after one step from that step's events and the
    /// world at the end of the step. Pure: changes nothing. Whether a guide was already seen, and whether guides are on, is
    /// <see cref="GuideTracker"/>'s job — this only says which conditions hold now.
    /// <list type="table">
    /// <item>G01 a wild (boss/summon included) is in party vision.</item>
    /// <item>G02 an item pile lies on a cell in party vision.</item>
    /// <item>G03 this step picked up an item kind that is still unidentified (a dew or charm, R-023).</item>
    /// <item>G04 the bag holds a bond ribbon and a recruitable wild (F-020 CanRecruit) with hp% ≤ 50 is in party vision.</item>
    /// <item>G05 a recruit succeeded in this step.</item>
    /// <item>G06 light ≤ balance.lightDim (100).</item>
    /// <item>G07 a learn choice started (LearnChoiceRequired).</item>
    /// <item>G08 an evolution (Evolved).</item>
    /// <item>G09 a trap was revealed or triggered.</item>
    /// <item>G10 a hit with a non-normal multiplier — the log's "상성 유리!"/"상성 불리…" (AttackResolved, Hit, Effectiveness ≠ Normal).</item>
    /// <item>G11 a boss floor was entered (FloorEntered IsBoss).</item>
    /// <item>G12 the hero's hp% ≤ 30.</item>
    /// </list>
    /// </summary>
    public static class GuideConditions
    {
        /// <summary>CONTENT §12 G04 "hp% ≤ 50".</summary>
        private const int RecruitHintHpPct = 50;

        /// <summary>CONTENT §12 G12 "주인공 hp% ≤ 30".</summary>
        private const int DangerHpPct = 30;

        private const string Ribbon = "bond_ribbon";

        /// <summary>Guide ids whose condition holds for step <paramref name="r"/> of session <paramref name="s"/>, ascending
        /// (G01 first). <paramref name="h"/> is the host (not needed by the current conditions; may be null).
        /// <paramref name="s"/> or <paramref name="r"/> null → <see cref="ArgumentNullException"/>.</summary>
        public static IReadOnlyList<string> Evaluate(GameHost h, GameSession s, StepResult r)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (r == null) throw new ArgumentNullException(nameof(r));
            World w = s.World;
            bool pickedUnknown = false, recruited = false, learn = false, evolved = false, trap = false, matchup = false, bossFloor = false;
            int normal = w.Content.Elements.Normal;
            for (int i = 0; i < r.Events.Count; i++)
            {
                GameEvent e = r.Events[i];
                switch (e.Kind)
                {
                    case EventKind.ItemPickedUp:
                        pickedUnknown |= IsUnidentified(w, ((ItemPickedUpEvent)e).ItemId);
                        break;
                    case EventKind.RecruitAttempted:
                        recruited |= ((RecruitAttemptedEvent)e).Success;
                        break;
                    case EventKind.LearnChoiceRequired:
                        learn = true;
                        break;
                    case EventKind.Evolved:
                        evolved = true;
                        break;
                    case EventKind.TrapRevealed:
                    case EventKind.TrapTriggered:
                        trap = true;
                        break;
                    case EventKind.AttackResolved:
                    {
                        var a = (AttackResolvedEvent)e;
                        matchup |= a.Hit && a.Effectiveness != normal;
                        break;
                    }
                    case EventKind.FloorEntered:
                        bossFloor |= ((FloorEnteredEvent)e).IsBoss;
                        break;
                }
            }
            var ids = new List<string>();
            List<Creature> wilds = w.Floor != null ? Targeting.VisibleWilds(w) : new List<Creature>();
            if (wilds.Count > 0) ids.Add("G01");
            if (AnyVisiblePile(w)) ids.Add("G02");
            if (pickedUnknown) ids.Add("G03");
            if (w.Bag.Count(Ribbon) > 0 && AnyWeakRecruitable(w, wilds)) ids.Add("G04");
            if (recruited) ids.Add("G05");
            if (w.Light <= w.Content.Balance.Get("lightDim")) ids.Add("G06");
            if (learn) ids.Add("G07");
            if (evolved) ids.Add("G08");
            if (trap) ids.Add("G09");
            if (matchup) ids.Add("G10");
            if (bossFloor) ids.Add("G11");
            Creature hero = w.Hero;
            if (hero != null && Targeting.HpPct(hero) <= DangerHpPct) ids.Add("G12");
            return ids.AsReadOnly();
        }

        private static bool IsUnidentified(World w, string itemId) =>
            itemId != null && w.Content.TryGetItem(itemId, out ItemDef def) && def.Unidentified && !w.Identify.IsIdentified(itemId);

        private static bool AnyVisiblePile(World w)
        {
            if (w.Floor == null) return false;
            IReadOnlyList<ItemPile> piles = w.Floor.Piles;
            for (int i = 0; i < piles.Count; i++)
            {
                if (piles[i].Stacks.Count > 0 && w.IsPartyVisible(piles[i].Cell)) return true;
            }
            return false;
        }

        private static bool AnyWeakRecruitable(World w, List<Creature> visibleWilds)
        {
            for (int i = 0; i < visibleWilds.Count; i++)
            {
                Creature c = visibleWilds[i];
                if (Targeting.HpPct(c) <= RecruitHintHpPct && InfoQuery.Describe(w, c).CanRecruit) return true;
            }
            return false;
        }
    }
}
