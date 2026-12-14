using System.Collections.Generic;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.State;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// F-028 "공격 대상" (IC-21d, review 057 R-3): the one wild the attack tag, Q, the board marker and the aim / F4 preferred target
    /// use. Runtime only — never saved, never a rule input (Core's "last target" still changes only when a skill is used). The order
    /// is Core's <see cref="Targeting.Wilds"/> (distance → hp% → creation order); this class never sorts on its own.
    /// <list type="bullet">
    /// <item><see cref="Refresh"/>: ① a chosen wild that is not a living wild in party vision any more (left the sight, fainted,
    /// recruited, other floor) is forgotten; ② <see cref="Id"/> = the chosen wild, else <c>World.LastHeroTargetId</c> when it is a
    /// visible living wild, else the first of <see cref="Targeting.Wilds"/>, else null (F-022 default target rule).</item>
    /// <item><see cref="Next"/> (Tab, danger tag, NextTarget): the wild after the current one in that list (wraps; current not in
    /// the list → the first) becomes the chosen one. No visible wild → nothing.</item>
    /// <item><see cref="Forget"/>: floor arrival, run end, AttachHost, back to the title.</item>
    /// </list>
    /// </summary>
    public sealed class AttackTarget
    {
        /// <summary>The attack target now; null only when no wild is in party vision (or there is no world).</summary>
        public int? Id { get; private set; }

        /// <summary>The wild chosen with Tab / the danger tag / NextTarget; none → null.</summary>
        public int? ChosenId { get; private set; }

        /// <summary>Recomputes <see cref="Id"/> from the world of now (see class remarks). No world / hero / floor → both null.</summary>
        public void Refresh(World w)
        {
            if (w?.Hero == null || w.Floor == null)
            {
                Id = null;
                ChosenId = null;
                return;
            }
            IReadOnlyList<TargetCandidate> wilds = Targeting.Wilds(w);
            if (ChosenId.HasValue && IndexOf(wilds, ChosenId.Value) < 0) ChosenId = null;
            if (ChosenId.HasValue)
            {
                Id = ChosenId;
                return;
            }
            int? last = w.LastHeroTargetId;
            if (last.HasValue && IndexOf(wilds, last.Value) >= 0)
            {
                Id = last;
                return;
            }
            Id = wilds.Count > 0 ? wilds[0].CreatureId : (int?)null;
        }

        /// <summary>The next wild of <see cref="Targeting.Wilds"/> after the current target (wraps) becomes the chosen target.
        /// No visible wild → nothing changes.</summary>
        public void Next(World w)
        {
            Refresh(w);
            if (w?.Hero == null || w.Floor == null) return;
            IReadOnlyList<TargetCandidate> wilds = Targeting.Wilds(w);
            if (wilds.Count == 0) return;
            int i = Id.HasValue ? IndexOf(wilds, Id.Value) : -1;
            int next = i < 0 ? 0 : (i + 1) % wilds.Count;
            ChosenId = wilds[next].CreatureId;
            Id = ChosenId;
        }

        /// <summary>Forgets the chosen target and the current one (the next <see cref="Refresh"/> takes the default again).</summary>
        public void Forget()
        {
            ChosenId = null;
            Id = null;
        }

        private static int IndexOf(IReadOnlyList<TargetCandidate> list, int id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].CreatureId == id) return i;
            }
            return -1;
        }
    }
}
