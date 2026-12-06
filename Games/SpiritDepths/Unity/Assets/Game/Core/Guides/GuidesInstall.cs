using SpiritDepths.Core.Guides;

namespace SpiritDepths.Core.Session
{
    public static partial class HostWiring
    {
        /// <summary>P11 host install (IC-14a, AD-33): the "guides" marker and the guide observer.</summary>
        static partial void InstallGuides(GameHost h)
        {
            h.MarkInstalled("guides");
            h.Observers.Add(new GuideTracker());
        }
    }
}
