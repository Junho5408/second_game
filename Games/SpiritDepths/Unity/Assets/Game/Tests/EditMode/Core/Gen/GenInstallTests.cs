using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>The gen install (IC-08, AD-23) and the room painter registry (IC-12).</summary>
    public class GenInstallTests
    {
        [Test]
        public void IC08_DefaultRuleSetHasTheGenModule()
        {
            RuleSet r = RuleSetFactory.CreateDefault();

            CollectionAssert.Contains(r.InstalledModules, "gen");
            Assert.IsTrue(r.Floors is DungeonGenerator, "the generator replaces FallbackFloorBuilder");
            bool respawn = false;
            foreach (ITimePhase p in r.TimePhases)
            {
                if (!(p is RespawnPhase)) continue;
                respawn = true;
                Assert.AreEqual(RuleOrder.Respawn, p.Order);
            }
            Assert.IsTrue(respawn, "R-002 ① (d) respawn phase installed");
        }

        [Test]
        public void IC12_NineRoomPaintersAreRegisteredForEveryRoomType()
        {
            RuleSet r = RuleSetFactory.CreateDefault();

            Assert.AreEqual(9, GenFixtures.Db.RoomTypes.Count);
            foreach (RoomTypeDef t in GenFixtures.Db.RoomTypes) Assert.IsTrue(r.Has(BehaviourKind.RoomPainter, t.Id), t.Id);
            Assert.IsFalse(r.Has(BehaviourKind.RoomPainter, "room_unknown"));
            Assert.IsFalse(r.Has(BehaviourKind.TrapEffect, "room_empty"), "painters answer only for their kind");
            IReadOnlyList<ContentError> errors = ContentValidator.ValidateBehaviours(GenFixtures.Db, r, BehaviourKind.RoomPainter);
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void IC12_PainterCatalogListsTheNineIdsInRoomsJsonOrder()
        {
            var g = new DungeonGenerator();
            var ids = new List<string>();
            foreach (RoomTypeDef t in GenFixtures.Db.RoomTypes) ids.Add(t.Id);

            CollectionAssert.AreEqual(ids, g.Painters.Ids);
            Assert.Throws<KeyNotFoundException>(() => g.Painters.Get("room_unknown"));
        }
    }
}
