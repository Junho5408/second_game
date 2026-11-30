using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Tests.Folding;

namespace Origami.Tests.Boss
{
    // C-355 [T6]: pins the public surface of Origami.Core.Boss (INTERFACE_CONTRACTS — a change needs a contract change request).
    public class BossSurfaceTests
    {
        [Test]
        public void Namespace_ContainsOnlyContractTypes()
        {
            SurfaceAssert.NamespaceHasOnly(typeof(BossRules).Assembly, "Origami.Core.Boss",
                "BossPhase", "BossRules", "BossState", "BossTurn", "BossTurnKind");
        }

        [Test]
        public void BossPhase_Values() => SurfaceAssert.EnumIs(typeof(BossPhase), "Demands=1", "Dragon=2");

        [Test]
        public void BossTurnKind_Values() =>
            SurfaceAssert.EnumIs(typeof(BossTurnKind), "Hit=1", "Miss=2", "TooWeak=3", "Won=4", "Discarded=5");

        [Test]
        public void BossState_Surface()
        {
            var t = typeof(BossState);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            Assert.AreEqual(0, t.GetConstructors().Length, "no public constructor (BossRules.Start)");
            SurfaceAssert.Is(t,
                "BossPhase Phase {get;}", "Int32 Hp {get;}", "Int32 Lamps {get;}", "Int32 SheetsLeft {get;}", "Int32 SheetsTotal {get;}",
                "IReadOnlyList`1 Demands {get;}", "Int32 DemandIndex {get;}", "String CurrentDemandId {get;}",
                "Int32 Hits {get;}", "Int32 SheetsUsed {get;}", "Int32 LampsLost {get;}", "Grade DragonGrade {get;}",
                "Boolean Won {get;}", "Boolean Lost {get;}", "Boolean IsOver {get;}");
        }

        [Test]
        public void BossTurn_Surface()
        {
            var t = typeof(BossTurn);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            Assert.AreEqual(0, t.GetConstructors().Length);
            SurfaceAssert.Is(t, "BossState State {get;}", "BossTurnKind Kind {get;}", "Boolean EnteredDragonPhase {get;}");
        }

        [Test]
        public void BossRules_Surface()
        {
            var t = typeof(BossRules);
            Assert.IsTrue(t.IsSealed && t.IsAbstract, "static");
            SurfaceAssert.Is(t,
                "static IReadOnlyList`1 DemandList(SalesCounts)",
                "static BossState Start(SalesCounts,Boolean)",
                "static BossState TakeSheet(BossState)",
                "static BossTurn Finish(BossState,RecognitionResult)",
                "static BossTurn Discard(BossState)");
        }
    }
}
