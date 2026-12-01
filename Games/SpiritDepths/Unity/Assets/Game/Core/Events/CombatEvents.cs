using System.Collections.Generic;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>기술·기본 공격 시작 (연출용 범위·경로)</summary>
    public sealed class MoveUsedEvent : GameEvent
    {
        public MoveUsedEvent(GameTime time, int userId, string moveId, Pos? targetCell, IReadOnlyList<Pos> area)
            : base(time)
        {
            UserId = userId;
            MoveId = moveId;
            TargetCell = targetCell;
            Area = EventLists.Copy(area);
        }

        public override EventKind Kind => EventKind.MoveUsed;

        public int UserId { get; }

        public string MoveId { get; }

        public Pos? TargetCell { get; }

        public IReadOnlyList<Pos> Area { get; }
    }

    /// <summary>대상마다(빗나감 포함). Effectiveness = 150/100/67</summary>
    public sealed class AttackResolvedEvent : GameEvent
    {
        public AttackResolvedEvent(GameTime time, int userId, int targetId, string moveId, bool hit, bool alwaysHit, int damage, int effectiveness, int hpAfter)
            : base(time)
        {
            UserId = userId;
            TargetId = targetId;
            MoveId = moveId;
            Hit = hit;
            AlwaysHit = alwaysHit;
            Damage = damage;
            Effectiveness = effectiveness;
            HpAfter = hpAfter;
        }

        public override EventKind Kind => EventKind.AttackResolved;

        public int UserId { get; }

        public int TargetId { get; }

        public string MoveId { get; }

        public bool Hit { get; }

        public bool AlwaysHit { get; }

        public int Damage { get; }

        public int Effectiveness { get; }

        public int HpAfter { get; }
    }

    /// <summary>모든 HP 변화</summary>
    public sealed class HpChangedEvent : GameEvent
    {
        public HpChangedEvent(GameTime time, int id, int delta, int hpAfter, int maxHp, HpCause cause)
            : base(time)
        {
            Id = id;
            Delta = delta;
            HpAfter = hpAfter;
            MaxHp = maxHp;
            Cause = cause;
        }

        public override EventKind Kind => EventKind.HpChanged;

        public int Id { get; }

        public int Delta { get; }

        public int HpAfter { get; }

        public int MaxHp { get; }

        public HpCause Cause { get; }
    }
}
