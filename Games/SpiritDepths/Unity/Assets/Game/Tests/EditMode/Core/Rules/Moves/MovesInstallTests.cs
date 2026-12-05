using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Rules.Moves;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Tests.Rules.Combat;

namespace SpiritDepths.Tests.Rules.Moves
{
    /// <summary>AD-23 install marker and the four P05 move effects; the content's effect IDs pass ValidateBehaviours except
    /// "summon" (P10).</summary>
    public class MovesInstallTests
    {
        [Test]
        public void AD23_MovesIsInstalledWithFourEffects()
        {
            RuleSet r = RuleSetFactory.CreateDefault();
            CollectionAssert.Contains(r.InstalledModules, "moves");
            Assert.IsTrue(r.MoveEffects["status"] is StatusMoveEffect);
            Assert.IsTrue(r.MoveEffects["selfStatus"] is SelfStatusMoveEffect);
            Assert.IsTrue(r.MoveEffects["healPct"] is HealPctMoveEffect);
            Assert.IsTrue(r.MoveEffects["drain"] is DrainMoveEffect);
        }

        [Test]
        public void DS16_TheContentsP05EffectTypesAreRegistered()
        {
            IReadOnlyList<ContentError> errors =
                ContentValidator.ValidateBehaviours(BattleFixtures.Db, RuleSetFactory.CreateDefault(), BehaviourKind.MoveEffect);
            var used = new HashSet<string>();
            foreach (MoveDef m in BattleFixtures.Db.MoveList)
            {
                foreach (MoveEffectDef fx in m.Effects) used.Add(fx.Type);
            }
            foreach (string type in new[] { "status", "selfStatus", "healPct", "drain" })
            {
                Assert.IsTrue(used.Contains(type), "the content uses " + type);
                foreach (ContentError e in errors) Assert.IsFalse(e.Message.Contains("\"" + type + "\""), e.ToString());
            }
            foreach (ContentError e in errors) StringAssert.Contains("\"summon\"", e.Message, "only P10's summon may be missing");
        }
    }
}
