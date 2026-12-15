namespace SpiritDepths.Runtime.Systems
{
    /// <summary>Windows registered by P15 (IC-18).</summary>
    public enum WindowId
    {
        Bag,
        ItemMenu,
        Party,
        ItemChoice,
        LearnChoice,
        ReleaseConfirm,
        EscMenu,
        Settings,
        Info,
        Cursor,
        Log,
        Records,

        /// <summary>067 (P-67): the key settings screen (order 460, over the settings window).</summary>
        KeyBind,

        /// <summary>067 (F-027 6, review F-3): the HUD skill info panel (not modal, order 360).</summary>
        SkillInfo,
    }
}
