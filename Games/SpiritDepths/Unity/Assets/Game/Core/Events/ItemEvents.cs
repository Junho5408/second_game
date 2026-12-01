using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>줍기</summary>
    public sealed class ItemPickedUpEvent : GameEvent
    {
        public ItemPickedUpEvent(GameTime time, string itemId, int count, int leftOnFloor)
            : base(time)
        {
            ItemId = itemId;
            Count = count;
            LeftOnFloor = leftOnFloor;
        }

        public override EventKind Kind => EventKind.ItemPickedUp;

        public string ItemId { get; }

        public int Count { get; }

        public int LeftOnFloor { get; }
    }

    /// <summary>Drop/Loot/KnotFall/Reward/Thrown/BagOverflow</summary>
    public sealed class ItemPlacedEvent : GameEvent
    {
        public ItemPlacedEvent(GameTime time, Pos cell, string itemId, int count, PlaceReason reason)
            : base(time)
        {
            Cell = cell;
            ItemId = itemId;
            Count = count;
            Reason = reason;
        }

        public override EventKind Kind => EventKind.ItemPlaced;

        public Pos Cell { get; }

        public string ItemId { get; }

        public int Count { get; }

        public PlaceReason Reason { get; }
    }

    /// <summary>마시기·먹이기·먹기·읽기·건네기</summary>
    public sealed class ItemUsedEvent : GameEvent
    {
        public ItemUsedEvent(GameTime time, int userId, string itemId, int? targetId)
            : base(time)
        {
            UserId = userId;
            ItemId = itemId;
            TargetId = targetId;
        }

        public override EventKind Kind => EventKind.ItemUsed;

        public int UserId { get; }

        public string ItemId { get; }

        public int? TargetId { get; }
    }

    /// <summary>던지기</summary>
    public sealed class ItemThrownEvent : GameEvent
    {
        public ItemThrownEvent(GameTime time, string itemId, Pos from, IReadOnlyList<Pos> path, Pos landing)
            : base(time)
        {
            ItemId = itemId;
            From = from;
            Path = EventLists.Copy(path);
            Landing = landing;
        }

        public override EventKind Kind => EventKind.ItemThrown;

        public string ItemId { get; }

        public Pos From { get; }

        public IReadOnlyList<Pos> Path { get; }

        public Pos Landing { get; }
    }

    /// <summary>던진 이슬</summary>
    public sealed class ItemShatteredEvent : GameEvent
    {
        public ItemShatteredEvent(GameTime time, Pos center, string itemId, IReadOnlyList<int> affectedIds)
            : base(time)
        {
            Center = center;
            ItemId = itemId;
            AffectedIds = EventLists.Copy(affectedIds);
        }

        public override EventKind Kind => EventKind.ItemShattered;

        public Pos Center { get; }

        public string ItemId { get; }

        public IReadOnlyList<int> AffectedIds { get; }
    }

    /// <summary>식별</summary>
    public sealed class ItemIdentifiedEvent : GameEvent
    {
        public ItemIdentifiedEvent(GameTime time, string itemId, bool byElimination)
            : base(time)
        {
            ItemId = itemId;
            ByElimination = byElimination;
        }

        public override EventKind Kind => EventKind.ItemIdentified;

        public string ItemId { get; }

        public bool ByElimination { get; }
    }

    /// <summary>아이템 대상 선택 대기</summary>
    public sealed class ItemChoiceRequiredEvent : GameEvent
    {
        public ItemChoiceRequiredEvent(GameTime time, string itemId, IReadOnlyList<ChoiceRef> candidates)
            : base(time)
        {
            ItemId = itemId;
            Candidates = EventLists.Copy(candidates);
        }

        public override EventKind Kind => EventKind.ItemChoiceRequired;

        public string ItemId { get; }

        public IReadOnlyList<ChoiceRef> Candidates { get; }
    }

    /// <summary>Equip·Unequip</summary>
    public sealed class KnotChangedEvent : GameEvent
    {
        public KnotChangedEvent(GameTime time, int memberId, string newKnotId, string oldKnotId)
            : base(time)
        {
            MemberId = memberId;
            NewKnotId = newKnotId;
            OldKnotId = oldKnotId;
        }

        public override EventKind Kind => EventKind.KnotChanged;

        public int MemberId { get; }

        public string NewKnotId { get; }

        public string OldKnotId { get; }
    }
}
