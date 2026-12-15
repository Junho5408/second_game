using NUnit.Framework;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>AD-23: the P15 install marks itself (a partial method without a body silently disappears) and registers its windows.</summary>
    public class WindowsInstallTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        [Test]
        public void AD23_InstalledModulesHasScreensAndWindows()
        {
            GameApp app = AppRig.Boot();
            AppServices s = app.Services;
            Assert.IsTrue(AppRig.Contains(s.InstalledModules, "screens"), string.Join(",", s.InstalledModules));
            Assert.IsTrue(AppRig.Contains(s.InstalledModules, "windows"), string.Join(",", s.InstalledModules));

            WindowId[] p15 =
            {
                WindowId.Bag, WindowId.ItemMenu, WindowId.Party, WindowId.ItemChoice, WindowId.LearnChoice, WindowId.ReleaseConfirm,
                WindowId.EscMenu, WindowId.Settings, WindowId.Info, WindowId.Cursor,
                WindowId.KeyBind,   // 067 (P-67): the key settings window
                WindowId.SkillInfo,   // 067 (F-027 6, review F-3): the HUD skill info panel
            };
            foreach (WindowId id in p15)
            {
                Assert.IsTrue(s.Windows.IsRegistered(id), id + " registered");
                Assert.IsNotNull(s.Windows.Get(id) as WindowBase, id + " is a P15 window");
            }
            Assert.IsNotNull(s.Windows.Get(WindowId.Log) as LogWindow, "the full log stays P14's LogWindow");
            WindowContext ctx = WinRig.Ctx(app);
            Assert.AreEqual(p15.Length, ctx.Windows.Count);
            Assert.IsNotNull(ctx.Tooltip);
            Assert.IsNotNull(ctx.Toast);
            Assert.IsNotNull(ctx.BossBar);
            Assert.IsNotNull(s.Windows.Get(WindowId.KeyBind) as KeyBindWindow, "P-67");
        }
    }
}
