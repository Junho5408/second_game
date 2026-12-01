using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>새 런</summary>
    public sealed class RunStartedEvent : GameEvent
    {
        public RunStartedEvent(GameTime time, uint seed, string starterId)
            : base(time)
        {
            Seed = seed;
            StarterId = starterId;
        }

        public override EventKind Kind => EventKind.RunStarted;

        public uint Seed { get; }

        public string StarterId { get; }
    }

    /// <summary>층 도착(그 단계의 마지막 규칙 이벤트)</summary>
    public sealed class FloorEnteredEvent : GameEvent
    {
        public FloorEnteredEvent(GameTime time, int floor, string regionId, bool isBoss, Pos arrival)
            : base(time)
        {
            Floor = floor;
            RegionId = regionId;
            IsBoss = isBoss;
            Arrival = arrival;
        }

        public override EventKind Kind => EventKind.FloorEntered;

        public int Floor { get; }

        public string RegionId { get; }

        public bool IsBoss { get; }

        public Pos Arrival { get; }
    }

    /// <summary>보스 페이즈</summary>
    public sealed class BossPhaseChangedEvent : GameEvent
    {
        public BossPhaseChangedEvent(GameTime time, int bossId, int phase, string elementId)
            : base(time)
        {
            BossId = bossId;
            Phase = phase;
            ElementId = elementId;
        }

        public override EventKind Kind => EventKind.BossPhaseChanged;

        public int BossId { get; }

        public int Phase { get; }

        public string ElementId { get; }
    }

    /// <summary>보스 처치</summary>
    public sealed class BossDefeatedEvent : GameEvent
    {
        public BossDefeatedEvent(GameTime time, int bossId, string speciesId)
            : base(time)
        {
            BossId = bossId;
            SpeciesId = speciesId;
        }

        public override EventKind Kind => EventKind.BossDefeated;

        public int BossId { get; }

        public string SpeciesId { get; }
    }

    /// <summary>Victory/Defeat (Abandon은 호스트 기록만)</summary>
    public sealed class RunEndedEvent : GameEvent
    {
        public RunEndedEvent(GameTime time, RunResult result, string cause)
            : base(time)
        {
            Result = result;
            Cause = cause;
        }

        public override EventKind Kind => EventKind.RunEnded;

        public RunResult Result { get; }

        public string Cause { get; }
    }
}
