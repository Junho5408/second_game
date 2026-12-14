using System;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>What a raw input is (IC-21d).</summary>
    public enum RawKind
    {
        /// <summary>A key action found through the key table.</summary>
        Action,
        /// <summary>A board cell (its coordinates — not the creature drawn there, F-027 2).</summary>
        Click,
        /// <summary>A HUD command button (by item name).</summary>
        Button,
    }

    /// <summary>Why the buffer was emptied (IC-21d; tests read <see cref="InputBuffer.LastDrop"/>).</summary>
    public enum BufferDrop
    {
        None,
        StopEvent,
        FloorArrival,
        RunEnded,
        ChoiceWindow,
        ScreenChange,
        WindowKey,
    }

    /// <summary>
    /// A raw input kept until the input-ready moment (F-027 2): which command it becomes is decided then, with the World of that
    /// moment (<see cref="InputMapper.Resolve"/>).
    /// </summary>
    public readonly struct RawInput
    {
        private RawInput(RawKind kind, KeyAction action, Pos cell, string button)
        {
            Kind = kind;
            Action = action;
            Cell = cell;
            ButtonName = button;
        }

        public RawKind Kind { get; }

        public KeyAction Action { get; }

        public Pos Cell { get; }

        public string ButtonName { get; }

        public static RawInput OfAction(KeyAction action) => new RawInput(RawKind.Action, action, default, null);

        public static RawInput OfClick(Pos cell) => new RawInput(RawKind.Click, default, cell, null);

        /// <summary>A HUD command button; null → ArgumentNullException.</summary>
        public static RawInput OfButton(string name) =>
            new RawInput(RawKind.Button, default, default, name ?? throw new ArgumentNullException(nameof(name)));

        public override string ToString() =>
            Kind == RawKind.Action ? "Action(" + Action + ")" : Kind == RawKind.Click ? "Click(" + Cell + ")" : "Button(" + ButtonName + ")";
    }

    /// <summary>
    /// The one-slot input buffer of F-027 2 (IC-21d): the last input wins. The router fills it while playback blocks input and empties
    /// it at the input-ready moment or by a drop rule.
    /// </summary>
    public sealed class InputBuffer
    {
        private RawInput _value;

        public bool HasValue { get; private set; }

        public RawInput Value => _value;

        /// <summary>Last reason the buffer was dropped (tests). <see cref="BufferDrop.None"/> until the first drop.</summary>
        public BufferDrop LastDrop { get; private set; }

        /// <summary>Inputs put so far (tests).</summary>
        public int Puts { get; private set; }

        /// <summary>Replaces the slot (last input wins).</summary>
        public void Put(RawInput input)
        {
            _value = input;
            HasValue = true;
            Puts++;
        }

        /// <summary>Takes the input and empties the slot; empty → false.</summary>
        public bool TryTake(out RawInput input)
        {
            input = _value;
            if (!HasValue) return false;
            HasValue = false;
            _value = default;
            return true;
        }

        /// <summary>Empties the slot and records <paramref name="reason"/> (also when it was already empty).</summary>
        public void Drop(BufferDrop reason)
        {
            HasValue = false;
            _value = default;
            LastDrop = reason;
        }
    }
}
