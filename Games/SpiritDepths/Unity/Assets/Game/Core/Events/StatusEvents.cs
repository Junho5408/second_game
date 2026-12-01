using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>Amount = 턴 또는 행동 수</summary>
    public sealed class StatusAppliedEvent : GameEvent
    {
        public StatusAppliedEvent(GameTime time, int id, string statusId, int amount, bool restarted)
            : base(time)
        {
            Id = id;
            StatusId = statusId;
            Amount = amount;
            Restarted = restarted;
        }

        public override EventKind Kind => EventKind.StatusApplied;

        public int Id { get; }

        public string StatusId { get; }

        public int Amount { get; }

        public bool Restarted { get; }
    }

    /// <summary>Immune(속성·보스), DazeImmune(멍함 면역 구간) — 로그 "면역". Weaker는 로그 없음</summary>
    public sealed class StatusResistedEvent : GameEvent
    {
        public StatusResistedEvent(GameTime time, int id, string statusId, ResistReason reason)
            : base(time)
        {
            Id = id;
            StatusId = statusId;
            Reason = reason;
        }

        public override EventKind Kind => EventKind.StatusResisted;

        public int Id { get; }

        public string StatusId { get; }

        public ResistReason Reason { get; }
    }

    /// <summary>Expired/Water/Soaked/Damage/Item/Shrine/Revive/Recruit/Phase</summary>
    public sealed class StatusRemovedEvent : GameEvent
    {
        public StatusRemovedEvent(GameTime time, int id, string statusId, RemoveReason reason)
            : base(time)
        {
            Id = id;
            StatusId = statusId;
            Reason = reason;
        }

        public override EventKind Kind => EventKind.StatusRemoved;

        public int Id { get; }

        public string StatusId { get; }

        public RemoveReason Reason { get; }
    }

    /// <summary>그을음·재생 틱 (HP는 HpChanged)</summary>
    public sealed class StatusTickedEvent : GameEvent
    {
        public StatusTickedEvent(GameTime time, int id, string statusId)
            : base(time)
        {
            Id = id;
            StatusId = statusId;
        }

        public override EventKind Kind => EventKind.StatusTicked;

        public int Id { get; }

        public string StatusId { get; }
    }
}
