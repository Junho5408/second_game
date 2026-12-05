using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>재출현·소환 (층 생성 생물은 FloorEntered 뒤 World에서 읽음)</summary>
    public sealed class CreatureSpawnedEvent : GameEvent
    {
        public CreatureSpawnedEvent(GameTime time, int id, string speciesId, Side side, Pos cell, SpawnReason reason)
            : base(time)
        {
            Id = id;
            SpeciesId = speciesId;
            Side = side;
            Cell = cell;
            Reason = reason;
        }

        public override EventKind Kind => EventKind.CreatureSpawned;

        public int Id { get; }

        public string SpeciesId { get; }

        public Side Side { get; }

        public Pos Cell { get; }

        public SpawnReason Reason { get; }
    }

    /// <summary>Step/Swap/Teleport/Place(도착 배치)</summary>
    public sealed class CreatureMovedEvent : GameEvent
    {
        public CreatureMovedEvent(GameTime time, int id, Pos from, Pos to, MoveKind how)
            : base(time)
        {
            Id = id;
            From = from;
            To = to;
            How = how;
        }

        public override EventKind Kind => EventKind.CreatureMoved;

        public int Id { get; }

        public Pos From { get; }

        public Pos To { get; }

        public MoveKind How { get; }
    }

    /// <summary>쓰러짐. Cause = 그 HP를 0으로 만든 피해의 원인(AD-35 — 규칙은 문장을 만들지 않는다; 주인공 패배의 사인 문장은
    /// RunEnded.Cause·Run.DeathCause)</summary>
    public sealed class CreatureFaintedEvent : GameEvent
    {
        public CreatureFaintedEvent(GameTime time, int id, string speciesId, Side side, Pos cell, HpCause cause)
            : base(time)
        {
            Id = id;
            SpeciesId = speciesId;
            Side = side;
            Cell = cell;
            Cause = cause;
        }

        public override EventKind Kind => EventKind.CreatureFainted;

        public int Id { get; }

        public string SpeciesId { get; }

        public Side Side { get; }

        public Pos Cell { get; }

        public HpCause Cause { get; }
    }

    /// <summary>되살림 등잔</summary>
    public sealed class CreatureRevivedEvent : GameEvent
    {
        public CreatureRevivedEvent(GameTime time, int id, int hpAfter)
            : base(time)
        {
            Id = id;
            HpAfter = hpAfter;
        }

        public override EventKind Kind => EventKind.CreatureRevived;

        public int Id { get; }

        public int HpAfter { get; }
    }

    /// <summary>Fainted/Released/SummonDispelled</summary>
    public sealed class CreatureRemovedEvent : GameEvent
    {
        public CreatureRemovedEvent(GameTime time, int id, RemovalReason reason)
            : base(time)
        {
            Id = id;
            Reason = reason;
        }

        public override EventKind Kind => EventKind.CreatureRemoved;

        public int Id { get; }

        public RemovalReason Reason { get; }
    }

    /// <summary>야생·보스 AI 전환("!" 표시)</summary>
    public sealed class AiStateChangedEvent : GameEvent
    {
        public AiStateChangedEvent(GameTime time, int id, WildAiState from, WildAiState to)
            : base(time)
        {
            Id = id;
            From = from;
            To = to;
        }

        public override EventKind Kind => EventKind.AiStateChanged;

        public int Id { get; }

        public WildAiState From { get; }

        public WildAiState To { get; }
    }
}
