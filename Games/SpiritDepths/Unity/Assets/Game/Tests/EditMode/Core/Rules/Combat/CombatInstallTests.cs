using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Tests.Rules.Combat
{
    /// <summary>AD-23 install marker and the objects CombatInstall puts into the default rule set (the test fixture mirrors them).</summary>
    public class CombatInstallTests
    {
        [Test]
        public void AD23_CombatIsInstalled()
        {
            RuleSet r = RuleSetFactory.CreateDefault();
            CollectionAssert.Contains(r.InstalledModules, "combat");
            Assert.IsTrue(r.Combat is CombatRules);
            Assert.IsTrue(r.CommandHandlers[CommandKind.UseMove] is UseMoveHandler);
        }
    }
}
