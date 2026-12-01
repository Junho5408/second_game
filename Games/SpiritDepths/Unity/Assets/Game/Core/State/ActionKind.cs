namespace SpiritDepths.Core.State
{
    /// <summary>Action kind (cost multipliers, log). Lives in State because IStatusRules uses it (IC-08).</summary>
    public enum ActionKind
    {
        Move,
        Attack,
        Item,
        Wait,
        Search,
        Other,
    }
}
