namespace Origami.Core.Boss
{
    /// <summary>Boss night phase (C-355, R-025).</summary>
    public enum BossPhase
    {
        /// <summary>Phase 1: the window shadow shows the current demand; candidates = models of the owned books.</summary>
        Demands = 1,
        /// <summary>Phase 2 (HP 0): the dragon waits; candidates = owned models + dragon, BOSS pages readable.</summary>
        Dragon = 2,
    }
}
