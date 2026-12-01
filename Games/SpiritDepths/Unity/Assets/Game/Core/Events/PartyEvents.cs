using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>영입 시도</summary>
    public sealed class RecruitAttemptedEvent : GameEvent
    {
        public RecruitAttemptedEvent(GameTime time, int targetId, int chancePct, bool success, int newLevel)
            : base(time)
        {
            TargetId = targetId;
            ChancePct = chancePct;
            Success = success;
            NewLevel = newLevel;
        }

        public override EventKind Kind => EventKind.RecruitAttempted;

        public int TargetId { get; }

        public int ChancePct { get; }

        public bool Success { get; }

        public int NewLevel { get; }
    }

    /// <summary>보내기</summary>
    public sealed class AllyReleasedEvent : GameEvent
    {
        public AllyReleasedEvent(GameTime time, int id)
            : base(time)
        {
            Id = id;
        }

        public override EventKind Kind => EventKind.AllyReleased;

        public int Id { get; }
    }

    /// <summary>파티 명령</summary>
    public sealed class PartyModeChangedEvent : GameEvent
    {
        public PartyModeChangedEvent(GameTime time, PartyMode mode)
            : base(time)
        {
            Mode = mode;
        }

        public override EventKind Kind => EventKind.PartyModeChanged;

        public PartyMode Mode { get; }
    }

    /// <summary>집중 지정·해제</summary>
    public sealed class FocusChangedEvent : GameEvent
    {
        public FocusChangedEvent(GameTime time, int? targetId)
            : base(time)
        {
            TargetId = targetId;
        }

        public override EventKind Kind => EventKind.FocusChanged;

        public int? TargetId { get; }
    }
}
