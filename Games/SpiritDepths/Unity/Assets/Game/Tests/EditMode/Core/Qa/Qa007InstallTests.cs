using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 007: the QA rule set (<see cref="Qa007.Rules"/>) holds the same P05 pieces as the real default rule set, so the
    /// QA results carry over. Only the P05 namespaces are compared (later modules may add their own pieces — IC-08).
    /// </summary>
    public class Qa007InstallTests
    {
        private static bool IsP05(object o)
        {
            string ns = o.GetType().Namespace ?? "";
            return ns.EndsWith(".Rules.Combat") || ns.EndsWith(".Rules.Status") || ns.EndsWith(".Rules.Moves");
        }

        private static List<string> P05Types<T>(IEnumerable<T> items)
        {
            var list = new List<string>();
            foreach (T x in items)
                if (IsP05(x)) list.Add(x.GetType().FullName);
            list.Sort(System.StringComparer.Ordinal);
            return list;
        }

        [Test]
        public void QaRulesMirrorTheDefaultP05Install()
        {
            RuleSet def = RuleSetFactory.CreateDefault();
            RuleSet qa = Qa007.Rules();
            foreach (string m in new[] { "combat", "status", "moves" }) CollectionAssert.Contains(def.InstalledModules, m);
            Assert.AreEqual(def.Combat.GetType(), qa.Combat.GetType());
            Assert.AreEqual(def.Status.GetType(), qa.Status.GetType());
            Assert.AreEqual(def.CommandHandlers[CommandKind.UseMove].GetType(), qa.CommandHandlers[CommandKind.UseMove].GetType());
            CollectionAssert.AreEqual(P05Types(def.TimePhases), P05Types(qa.TimePhases));
            CollectionAssert.AreEqual(P05Types(def.StatSources), P05Types(qa.StatSources));
            CollectionAssert.AreEqual(P05Types(def.DamageListeners), P05Types(qa.DamageListeners));
            CollectionAssert.AreEqual(P05Types(def.SubCatalogs), P05Types(qa.SubCatalogs));
            foreach (string k in new[] { "status", "selfStatus", "healPct", "drain" })
                Assert.AreEqual(def.MoveEffects[k].GetType(), qa.MoveEffects[k].GetType(), k);
        }

        [Test]
        public void ContentStatusIdsAreAllRegisteredInTheDefaultRules()
        {
            IReadOnlyList<ContentError> errors = ContentValidator.ValidateBehaviours(Qa007.Db, RuleSetFactory.CreateDefault(), BehaviourKind.StatusBehaviour);
            Assert.IsEmpty(errors);
            foreach (StatusDef s in Qa007.Db.StatusList)
                Assert.IsTrue(RuleSetFactory.CreateDefault().Has(BehaviourKind.StatusBehaviour, s.Id), s.Id);
        }
    }
}
