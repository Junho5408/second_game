using SpiritDepths.Core.Save;

namespace SpiritDepths.Core.Session
{
    public static partial class HostWiring
    {
        /// <summary>P10 host install (IC-14a, AD-33): the "persistence" marker and the real save/record codec.</summary>
        static partial void InstallPersistence(GameHost h)
        {
            h.MarkInstalled("persistence");
            h.Persistence = new RunPersistence();
        }
    }
}
