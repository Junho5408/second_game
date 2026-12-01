using System.Collections.Generic;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>정수 시각마다·열매. Crossed = 이번에 경계를 넘음</summary>
    public sealed class LightChangedEvent : GameEvent
    {
        public LightChangedEvent(GameTime time, int value, LightBand band, bool crossed)
            : base(time)
        {
            Value = value;
            Band = band;
            Crossed = crossed;
        }

        public override EventKind Kind => EventKind.LightChanged;

        public int Value { get; }

        public LightBand Band { get; }

        public bool Crossed { get; }
    }

    /// <summary>함정 발동</summary>
    public sealed class TrapTriggeredEvent : GameEvent
    {
        public TrapTriggeredEvent(GameTime time, Pos cell, string trapId, int creatureId)
            : base(time)
        {
            Cell = cell;
            TrapId = trapId;
            CreatureId = creatureId;
        }

        public override EventKind Kind => EventKind.TrapTriggered;

        public Pos Cell { get; }

        public string TrapId { get; }

        public int CreatureId { get; }
    }

    /// <summary>Manual/Search/Trigger</summary>
    public sealed class TrapRevealedEvent : GameEvent
    {
        public TrapRevealedEvent(GameTime time, Pos cell, string trapId, RevealReason reason)
            : base(time)
        {
            Cell = cell;
            TrapId = trapId;
            Reason = reason;
        }

        public override EventKind Kind => EventKind.TrapRevealed;

        public Pos Cell { get; }

        public string TrapId { get; }

        public RevealReason Reason { get; }
    }

    /// <summary>비밀 문 드러남</summary>
    public sealed class SecretDoorRevealedEvent : GameEvent
    {
        public SecretDoorRevealedEvent(GameTime time, Pos cell)
            : base(time)
        {
            Cell = cell;
        }

        public override EventKind Kind => EventKind.SecretDoorRevealed;

        public Pos Cell { get; }
    }

    /// <summary>지도 부적</summary>
    public sealed class MapRevealedEvent : GameEvent
    {
        public MapRevealedEvent(GameTime time)
            : base(time)
        {
        }

        public override EventKind Kind => EventKind.MapRevealed;
    }

    /// <summary>경보 함정·부름 부적</summary>
    public sealed class AlarmRaisedEvent : GameEvent
    {
        public AlarmRaisedEvent(GameTime time, Pos cell, IReadOnlyList<int> affectedIds)
            : base(time)
        {
            Cell = cell;
            AffectedIds = EventLists.Copy(affectedIds);
        }

        public override EventKind Kind => EventKind.AlarmRaised;

        public Pos Cell { get; }

        public IReadOnlyList<int> AffectedIds { get; }
    }
}
