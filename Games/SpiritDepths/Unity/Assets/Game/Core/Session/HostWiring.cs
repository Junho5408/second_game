namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// Host install entry (IC-14a, AD-33). P10 implements <c>InstallPersistence</c> in Core/Save/SaveInstall.cs and P11
    /// <c>InstallGuides</c> in Core/Guides/GuidesInstall.cs; the first line of each is <c>h.MarkInstalled("persistence"|"guides")</c>
    /// (the RuleSet is already frozen, so the marker goes on the host).
    /// </summary>
    public static partial class HostWiring
    {
        /// <summary>Called only by the GameHost constructor and <see cref="GameHost.Attach"/>, before the profile is read.</summary>
        internal static void Install(GameHost h)
        {
            InstallPersistence(h);
            InstallGuides(h);
        }

        static partial void InstallPersistence(GameHost h);   // P10  Core/Save/SaveInstall.cs
        static partial void InstallGuides(GameHost h);        // P11  Core/Guides/GuidesInstall.cs
    }
}
