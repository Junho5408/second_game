using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Bot
{
    /// <summary>
    /// M4 completeness (SPIRITDEPTHS-013, AD-23 / AD-33): with every module installed (P11 is the last Core install) the
    /// default rule set handles every command kind, registers every behaviour id the content uses (no NotSupported), and the
    /// install markers are exactly the thirteen rule modules and the two host modules. These are the only tests allowed to
    /// assert the full install lists (IC-08: earlier modules' tests must not).
    /// </summary>
    public class CompletenessTests
    {
        private static ContentDb Db => TestContent.Db;

        [Test]
        public void EveryCommandKindHasAHandler()
        {
            RuleSet r = RuleSetFactory.CreateDefault();
            foreach (CommandKind k in Enum.GetValues(typeof(CommandKind)))
            {
                Assert.IsTrue(r.CommandHandlers.TryGetValue(k, out ICommandHandler h), k.ToString());
                Assert.IsNotNull(h, k.ToString());
            }
        }

        [Test]
        public void EveryContentBehaviourIdIsRegistered()
        {
            IReadOnlyList<ContentError> errors = ContentValidator.ValidateBehaviours(Db, RuleSetFactory.CreateDefault());

            var text = new List<string>();
            for (int i = 0; i < errors.Count; i++) text.Add(errors[i].ToString());
            Assert.AreEqual(0, errors.Count, string.Join("\n", text));
        }

        [Test]
        public void InstalledModulesAreAllThirteen()
        {
            RuleSet r = RuleSetFactory.CreateDefault();

            CollectionAssert.AreEqual(new[]
            {
                "session", "combat", "status", "moves", "ai", "gen", "growth", "recruit", "inventory", "items", "survival", "traps", "boss",
            }, r.InstalledModules);
        }

        [Test]
        public void HostInstalledModulesArePersistenceAndGuides()
        {
            var h = new GameHost(Db, new MemorySaveStore());

            CollectionAssert.AreEqual(new[] { "persistence", "guides" }, h.InstalledModules);
        }
    }
}
