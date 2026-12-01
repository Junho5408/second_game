namespace SpiritDepths.Core.State
{
    /// <summary>Called when a wild creature faints (not for bosses or summons), ordered by Order. Stateless.</summary>
    public interface IKillReward
    {
        int Order { get; }

        /// <param name="killer">May be null.</param>
        void OnWildFainted(World w, Creature wild, Creature killer);
    }
}
