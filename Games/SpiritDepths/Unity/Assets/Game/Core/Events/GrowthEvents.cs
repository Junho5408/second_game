using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>경험치</summary>
    public sealed class ExpGainedEvent : GameEvent
    {
        public ExpGainedEvent(GameTime time, int id, int amount, int expAfter)
            : base(time)
        {
            Id = id;
            Amount = amount;
            ExpAfter = expAfter;
        }

        public override EventKind Kind => EventKind.ExpGained;

        public int Id { get; }

        public int Amount { get; }

        public int ExpAfter { get; }
    }

    /// <summary>레벨업</summary>
    public sealed class LeveledUpEvent : GameEvent
    {
        public LeveledUpEvent(GameTime time, int id, int level, int maxHpDelta)
            : base(time)
        {
            Id = id;
            Level = level;
            MaxHpDelta = maxHpDelta;
        }

        public override EventKind Kind => EventKind.LeveledUp;

        public int Id { get; }

        public int Level { get; }

        public int MaxHpDelta { get; }
    }

    /// <summary>ReplacedMoveId = null이면 빈 칸에</summary>
    public sealed class MoveLearnedEvent : GameEvent
    {
        public MoveLearnedEvent(GameTime time, int id, string moveId, int slot, string replacedMoveId)
            : base(time)
        {
            Id = id;
            MoveId = moveId;
            Slot = slot;
            ReplacedMoveId = replacedMoveId;
        }

        public override EventKind Kind => EventKind.MoveLearned;

        public int Id { get; }

        public string MoveId { get; }

        public int Slot { get; }

        public string ReplacedMoveId { get; }
    }

    /// <summary>선택 대기 시작</summary>
    public sealed class LearnChoiceRequiredEvent : GameEvent
    {
        public LearnChoiceRequiredEvent(GameTime time, int id, string moveId)
            : base(time)
        {
            Id = id;
            MoveId = moveId;
        }

        public override EventKind Kind => EventKind.LearnChoiceRequired;

        public int Id { get; }

        public string MoveId { get; }
    }

    /// <summary>배우지 않음</summary>
    public sealed class LearnSkippedEvent : GameEvent
    {
        public LearnSkippedEvent(GameTime time, int id, string moveId, bool alreadyKnown)
            : base(time)
        {
            Id = id;
            MoveId = moveId;
            AlreadyKnown = alreadyKnown;
        }

        public override EventKind Kind => EventKind.LearnSkipped;

        public int Id { get; }

        public string MoveId { get; }

        public bool AlreadyKnown { get; }
    }

    /// <summary>진화</summary>
    public sealed class EvolvedEvent : GameEvent
    {
        public EvolvedEvent(GameTime time, int id, string fromSpeciesId, string toSpeciesId)
            : base(time)
        {
            Id = id;
            FromSpeciesId = fromSpeciesId;
            ToSpeciesId = toSpeciesId;
        }

        public override EventKind Kind => EventKind.Evolved;

        public int Id { get; }

        public string FromSpeciesId { get; }

        public string ToSpeciesId { get; }
    }
}
