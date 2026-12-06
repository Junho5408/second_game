using System;

namespace SpiritDepths.Core.Query
{
    /// <summary>One known move of an inspected creature (F-020 "아는 기술(이름·속성·준비 여부)").</summary>
    public sealed class MoveInfo
    {
        internal MoveInfo(int slot, string moveId, string name, string elementId, bool ready, int cooldownTurnsLeft)
        {
            Slot = slot;
            MoveId = moveId ?? throw new ArgumentNullException(nameof(moveId));
            Name = name;
            ElementId = elementId;
            Ready = ready;
            CooldownTurnsLeft = cooldownTurnsLeft;
        }

        /// <summary>Move slot 1..3 (the UseMove numbering).</summary>
        public int Slot { get; }

        public string MoveId { get; }

        public string Name { get; }

        public string ElementId { get; }

        /// <summary>Not cooling down now (World.Now ≥ the ready time).</summary>
        public bool Ready { get; }

        /// <summary>Whole turns until ready, rounded up; 0 when <see cref="Ready"/>.</summary>
        public int CooldownTurnsLeft { get; }
    }
}
