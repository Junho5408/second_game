using SpiritDepths.Core.Session;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>Screen flow seam (IC-18): defined by P12, implemented by P14 and put into <see cref="AppServices.Screens"/>.</summary>
    public interface IScreenFlow
    {
        /// <summary>Right after <see cref="GameApp.Boot"/>.</summary>
        void ShowTitle();

        /// <summary>After <see cref="GameApp.AttachHost"/> (ended run → result screen, otherwise the game screen).</summary>
        void OnHostAttached(GameHost host);

        /// <summary>After the playback of a step containing RunEnded finished → result screen.</summary>
        void OnRunEnded(StepResult r);
    }
}
