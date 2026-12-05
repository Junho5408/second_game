using System;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// Runtime install entry (IC-18, review 002 M-11, AD-23). <see cref="Install"/> is called only by <see cref="GameApp.Boot"/>.
    /// P14 implements <c>InstallScreens</c> in Scripts/UI/Screens/ScreensInstall.cs, P15 <c>InstallWindows</c> in
    /// Scripts/UI/Windows/WindowsInstall.cs (first line <c>s.MarkInstalled("screens"|"windows")</c>). A partial without an
    /// implementation silently disappears, so installs are tested through <see cref="AppServices.InstalledModules"/>.
    /// </summary>
    public static partial class AppWiring
    {
        internal static void Install(AppServices s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            InstallScreens(s);
            InstallWindows(s);
        }

        static partial void InstallScreens(AppServices s);

        static partial void InstallWindows(AppServices s);
    }
}
