namespace SpiritDepths.Core.Commands
{
    /// <summary>Player commands — 1:1 with GAME_RULES "명령 목록".</summary>
    public enum CommandKind
    {
        Move,
        UseMove,
        Wait,
        Rest,
        Search,
        PickUp,
        UseItem,
        ChooseItemTarget,
        Throw,
        Drop,
        Equip,
        Unequip,
        Descend,
        Travel,
        SetPartyMode,
        Focus,
        Release,
        LearnChoice,
    }
}
