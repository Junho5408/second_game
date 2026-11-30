using NUnit.Framework;
using Origami.Core.Story;
using Origami.Tests.Folding;

namespace Origami.Tests.Story
{
    // C-340: pins the public surface of Origami.Core.Story (INTERFACE_CONTRACTS — a change needs a contract change request).
    public class StorySurfaceTests
    {
        [Test]
        public void Namespace_ContainsOnlyContractTypes()
        {
            SurfaceAssert.NamespaceHasOnly(typeof(StoryCatalog).Assembly, "Origami.Core.Story",
                "StoryBeat", "StoryBeatIds", "StoryBeatKind", "StoryCatalog", "StoryTriggerKind");
        }

        [Test]
        public void StoryBeatIds_Surface()
        {
            var t = typeof(StoryBeatIds);
            Assert.IsTrue(t.IsSealed && t.IsAbstract, "static");
            SurfaceAssert.Is(t,
                "const String S1", "const String S2", "const String S3", "const String S4", "const String S5", "const String S6",
                "const String S7", "const String S8", "const String S9", "const String S10", "const String S11");
        }

        [Test]
        public void StoryTriggerKind_Values() => SurfaceAssert.EnumIs(typeof(StoryTriggerKind),
            "DayMorning=1", "QuotaPaid=2", "BookFirstOpen=3", "BossIntro=4", "BossPhase2=5", "BossWin=6");

        [Test]
        public void StoryBeatKind_Values() => SurfaceAssert.EnumIs(typeof(StoryBeatKind), "Overlay=1", "Prop=2", "Margin=3");

        [Test]
        public void StoryBeat_Surface()
        {
            var t = typeof(StoryBeat);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            SurfaceAssert.Is(t,
                "String Id {get;}", "Int32 Order {get;}", "StoryTriggerKind Trigger {get;}", "Int32 TriggerNumber {get;}",
                "String TriggerBookId {get;}", "StoryBeatKind Kind {get;}", "String Text {get;}", "Boolean Rereadable {get;}");
        }

        [Test]
        public void StoryCatalog_Surface()
        {
            var t = typeof(StoryCatalog);
            Assert.IsTrue(t.IsSealed && t.IsAbstract, "static");
            SurfaceAssert.Is(t,
                "const String LastPageTitle",
                "static IReadOnlyList`1 Beats {get;}",
                "static StoryBeat Find(String)",
                "static IReadOnlyList`1 Fire(StoryTriggerKind,Int32,String,IEnumerable`1)");
        }
    }
}
