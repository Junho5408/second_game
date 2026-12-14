using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// P-58 / F-027 9 / F-028 AC-20 (SPIRITDEPTHS-067): what a left click on a cell would do, as the info panel's top line
    /// "클릭하면: {할 일}" (CONTENT §16.7). The command is <c>InputMapper.ClickCommand</c> (the F-028 click rules — the same mapping
    /// the board uses), read on the world as it is now; the text then follows the §16.7 table. No command (unknown cell, wall, own cell
    /// with nothing to do) → null (no line). Pure.
    /// </summary>
    public static class ClickLine
    {
        public const string Prefix = "클릭하면:";
        public const string Descend = "내려가기", PickUp = "줍기", Attack = "공격하기", ApproachAttack = "가서 공격하기",
                            TravelDescend = "가서 내려가기", Swap = "자리 바꾸기", GoPickUp = "가서 줍기", Move = "이동하기", Travel = "여기로 가기";

        /// <summary>The action part for a left click on <paramref name="cell"/>; none → null.</summary>
        public static string ActionOf(World w, Pos cell)
        {
            Creature hero = w?.Hero;
            if (hero == null) return null;
            Command c = InputMapper.ClickCommand(w, hero.Pos, cell);
            if (c == null) return null;
            switch (c.Kind)
            {
                case CommandKind.Descend: return Descend;
                case CommandKind.PickUp: return PickUp;
                case CommandKind.Approach: return ApproachAttack;
                case CommandKind.Travel:
                    if (c.ThenDescend) return TravelDescend;
                    return HasItems(w, cell) ? GoPickUp : Travel;
                case CommandKind.Move:
                {
                    Creature there = w.IsPartyVisible(cell) ? w.CreatureAt(cell) : null;
                    if (there != null && there.Hp > 0)
                    {
                        if (there.Side == Side.Wild) return Attack;
                        if (there.Side != Side.Wild && there.Id != hero.Id) return Swap;
                    }
                    if (HasItems(w, cell) && StepAlerts.VisibleWilds(w).Count == 0) return GoPickUp;
                    return Move;
                }
                default: return null;
            }
        }

        /// <summary>The whole line ("클릭하면: 공격하기"); none → null.</summary>
        public static string LineOf(World w, Pos cell)
        {
            string a = ActionOf(w, cell);
            return a == null ? null : Prefix + " " + a;
        }

        /// <summary>
        /// Whether the party knows of an item on <paramref name="cell"/> (review 067 W-4): a visible cell → its real pile; an unseen
        /// remembered cell → the remembered top item (the board and the info panel show the same; a pile that appeared out of sight does
        /// not leak). Never seen → false.
        /// </summary>
        private static bool HasItems(World w, Pos cell)
        {
            FloorState f = w.Floor;
            if (f == null || !f.Grid.InBounds(cell)) return false;
            if (w.IsPartyVisible(cell))
            {
                ItemPile p = f.PileAt(cell);
                return p != null && p.Top != null;
            }
            return f.IsRemembered(cell) && f.RememberedTopItem[f.Grid.Index(cell)] != null;
        }
    }
}
