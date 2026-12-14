using System.Globalization;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Commands
{
    /// <summary>
    /// Immutable player command. Factories do not validate rule ranges — the session rejects invalid commands (R-029).
    /// Integer fields that a kind does not use are −1 (<see cref="Slot"/>, <see cref="BagSlot"/>, <see cref="CreatureId"/>);
    /// <see cref="Cell"/> is null, <see cref="Target"/> is <see cref="TargetRef.None"/>, <see cref="Dir"/> is N,
    /// <see cref="Mode"/> is Follow and <see cref="Choice"/> is default when unused.
    /// </summary>
    public sealed class Command
    {
        /// <summary>LearnChoice slot value meaning "do not learn".</summary>
        public const int LearnSkip = 0;

        private const int Unused = -1;

        private Command(CommandKind kind, Dir dir = Dir.N, int slot = Unused, Pos? cell = null, int bagSlot = Unused,
            TargetRef target = default, int creatureId = Unused, PartyMode mode = PartyMode.Follow, ChoiceRef choice = default,
            bool pickup = false)
        {
            Kind = kind;
            Pickup = pickup;
            Dir = dir;
            Slot = slot;
            Cell = cell;
            BagSlot = bagSlot;
            Target = target;
            CreatureId = creatureId;
            Mode = mode;
            Choice = choice;
        }

        public CommandKind Kind { get; }

        /// <summary>Move.</summary>
        public Dir Dir { get; }

        /// <summary>UseMove 1..3; LearnChoice 1..3 or <see cref="LearnSkip"/>.</summary>
        public int Slot { get; }

        /// <summary>UseMove target cell, Throw, Travel. Null when absent (no memory: "없으면 null").</summary>
        public Pos? Cell { get; }

        /// <summary>UseItem, Throw, Drop, Equip (0..15).</summary>
        public int BagSlot { get; }

        /// <summary>UseItem.</summary>
        public TargetRef Target { get; }

        /// <summary>Equip/Unequip (party member), Focus (wild), Release (ally), LearnChoice (party member).</summary>
        public int CreatureId { get; }

        /// <summary>SetPartyMode.</summary>
        public PartyMode Mode { get; }

        /// <summary>ChooseItemTarget.</summary>
        public ChoiceRef Choice { get; }

        /// <summary>
        /// Move only (IC-19a, AD-81): the player's move input also picks up the entered cell (R-031 ① — the session behaviour is
        /// SPIRITDEPTHS-059; until then <c>Move(d, true)</c> plays exactly like <c>Move(d)</c>). False for every other kind and for
        /// <see cref="Move(Dir)"/>.
        /// </summary>
        public bool Pickup { get; }

        /// <summary>= <c>Move(d, false)</c>: the meaning bots, tests and windows always used.</summary>
        public static Command Move(Dir d) => new Command(CommandKind.Move, dir: d);

        /// <summary>The player's move input (keys, clicks, buffer, hold-to-walk) is always <c>pickup = true</c> (InputMapper, IC-19a).</summary>
        public static Command Move(Dir d, bool pickup) => new Command(CommandKind.Move, dir: d, pickup: pickup);

        public static Command UseMove(int slot, Pos? target = null) => new Command(CommandKind.UseMove, slot: slot, cell: target);

        public static Command Wait() => new Command(CommandKind.Wait);

        public static Command Rest() => new Command(CommandKind.Rest);

        public static Command Search() => new Command(CommandKind.Search);

        public static Command PickUp() => new Command(CommandKind.PickUp);

        public static Command UseItem(int bagSlot, TargetRef target = default) =>
            new Command(CommandKind.UseItem, bagSlot: bagSlot, target: target);

        public static Command ChooseItemTarget(ChoiceRef choice) => new Command(CommandKind.ChooseItemTarget, choice: choice);

        public static Command Throw(int bagSlot, Pos cell) => new Command(CommandKind.Throw, bagSlot: bagSlot, cell: cell);

        public static Command Drop(int bagSlot) => new Command(CommandKind.Drop, bagSlot: bagSlot);

        public static Command Equip(int bagSlot, int memberId) => new Command(CommandKind.Equip, bagSlot: bagSlot, creatureId: memberId);

        public static Command Unequip(int memberId) => new Command(CommandKind.Unequip, creatureId: memberId);

        public static Command Descend() => new Command(CommandKind.Descend);

        public static Command Travel(Pos cell) => new Command(CommandKind.Travel, cell: cell);

        public static Command SetPartyMode(PartyMode m) => new Command(CommandKind.SetPartyMode, mode: m);

        public static Command Focus(int wildId) => new Command(CommandKind.Focus, creatureId: wildId);

        public static Command Release(int allyId) => new Command(CommandKind.Release, creatureId: allyId);

        public static Command LearnChoice(int memberId, int slotOrSkip) =>
            new Command(CommandKind.LearnChoice, slot: slotOrSkip, creatureId: memberId);

        /// <summary>
        /// Log / failure message form: "Move(E)", "Move(E,pickup)" (IC-19a — only when <see cref="Pickup"/>), "UseMove(1)", "UseMove(1,(4,2))", "UseItem(3,#5)", "Throw(3,(4,2))",
        /// "Equip(3,#1)", "Travel((4,2))", "SetPartyMode(Fight)", "LearnChoice(#1,0)", "Wait()".
        /// </summary>
        public override string ToString()
        {
            switch (Kind)
            {
                case CommandKind.Move:
                    return Pickup ? "Move(" + Dir + ",pickup)" : "Move(" + Dir + ")";
                case CommandKind.UseMove:
                    return Cell.HasValue ? "UseMove(" + I(Slot) + "," + Cell.Value + ")" : "UseMove(" + I(Slot) + ")";
                case CommandKind.UseItem:
                    return Target.Kind == TargetKind.None ? "UseItem(" + I(BagSlot) + ")" : "UseItem(" + I(BagSlot) + "," + Target + ")";
                case CommandKind.ChooseItemTarget:
                    return "ChooseItemTarget(" + Choice + ")";
                case CommandKind.Throw:
                    return "Throw(" + I(BagSlot) + "," + Cell + ")";
                case CommandKind.Drop:
                    return "Drop(" + I(BagSlot) + ")";
                case CommandKind.Equip:
                    return "Equip(" + I(BagSlot) + ",#" + I(CreatureId) + ")";
                case CommandKind.Unequip:
                case CommandKind.Focus:
                case CommandKind.Release:
                    return Kind + "(#" + I(CreatureId) + ")";
                case CommandKind.Travel:
                    return "Travel(" + Cell + ")";
                case CommandKind.SetPartyMode:
                    return "SetPartyMode(" + Mode + ")";
                case CommandKind.LearnChoice:
                    return "LearnChoice(#" + I(CreatureId) + "," + I(Slot) + ")";
                default:
                    return Kind + "()";
            }
        }

        private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);
    }
}
