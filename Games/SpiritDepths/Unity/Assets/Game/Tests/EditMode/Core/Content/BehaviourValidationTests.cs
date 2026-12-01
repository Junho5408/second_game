using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Content
{
    public class BehaviourValidationTests
    {
        private sealed class FakeCatalog : IBehaviourCatalog
        {
            private readonly HashSet<string> _ids = new HashSet<string>();

            internal FakeCatalog Add(BehaviourKind kind, params string[] ids)
            {
                foreach (string id in ids) _ids.Add(kind + ":" + id);
                return this;
            }

            internal FakeCatalog Remove(BehaviourKind kind, string id)
            {
                _ids.Remove(kind + ":" + id);
                return this;
            }

            public bool Has(BehaviourKind kind, string id) => _ids.Contains(kind + ":" + id);
        }

        private static FakeCatalog Full() => new FakeCatalog()
            .Add(BehaviourKind.MoveEffect, "status", "selfStatus", "healPct", "drain", "summon")
            .Add(BehaviourKind.ItemEffect, "glow_fruit", "small_glow_fruit", "bond_ribbon",
                "dew_heal", "dew_sturdy", "dew_cleanse", "dew_haste", "dew_insight", "dew_cinder", "dew_slumber",
                "charm_temper", "charm_map", "charm_identify", "charm_blink", "charm_dread", "charm_lure")
            .Add(BehaviourKind.StatusBehaviour, "burn", "icebound", "soaked", "dazed", "slowed", "asleep", "empowered", "guarded", "hasted", "regrowth", "scared")
            .Add(BehaviourKind.TrapEffect, "trap_spike", "trap_bog", "trap_alarm", "trap_warp")
            .Add(BehaviourKind.RoomPainter, "room_empty", "room_pillars", "room_grass", "room_pond", "room_ash", "room_shrine", "room_nest", "room_vault", "room_secret")
            .Add(BehaviourKind.BossScript, "moundmother", "bellcrab");

        [Test]
        public void DS16_AllBehaviourIdsRegistered()
        {
            IReadOnlyList<ContentError> errors = ContentValidator.ValidateBehaviours(FixtureSource.ValidDb(), Full());
            Assert.AreEqual(0, errors.Count, ContentAssert.Describe(errors));
        }

        [TestCase(BehaviourKind.MoveEffect, "drain", "moves", "moves[14].effects[0].type")]
        [TestCase(BehaviourKind.ItemEffect, "dew_heal", "items", "items[7].id")]
        [TestCase(BehaviourKind.StatusBehaviour, "scared", "statuses", "statuses[10].id")]
        [TestCase(BehaviourKind.TrapEffect, "trap_warp", "traps", "traps[3].id")]
        [TestCase(BehaviourKind.RoomPainter, "room_vault", "rooms", "roomTypes[7].id")]
        [TestCase(BehaviourKind.BossScript, "bellcrab", "species", "species[15].boss.script")]
        public void DS16_MissingBehaviourIsReported(BehaviourKind kind, string id, string file, string path)
        {
            IReadOnlyList<ContentError> errors = ContentValidator.ValidateBehaviours(FixtureSource.ValidDb(), Full().Remove(kind, id));
            Assert.AreEqual(1, errors.Count, ContentAssert.Describe(errors));
            ContentAssert.Has(errors, file, path, "not registered");
        }

        [Test]
        public void DS16_KnotsAndLampNeedNoItemEffect()
        {
            FakeCatalog c = Full();
            foreach (string id in new[] { "sturdy_knot", "nimble_knot", "resonance_knot", "revival_lamp" })
                Assert.IsFalse(c.Has(BehaviourKind.ItemEffect, id), id + " must not be registered for this test");
            Assert.AreEqual(0, ContentValidator.ValidateBehaviours(FixtureSource.ValidDb(), c).Count);
            // Contrast: a usable item without a registered effect is reported.
            Assert.AreEqual(1, ContentValidator.ValidateBehaviours(FixtureSource.ValidDb(), Full().Remove(BehaviourKind.ItemEffect, "dew_cleanse")).Count);
        }

        [Test]
        public void DS16_KindsFilterLimitsTheCheck()
        {
            ContentDb db = FixtureSource.ValidDb();
            var onlyStatuses = new FakeCatalog().Add(BehaviourKind.StatusBehaviour,
                "burn", "icebound", "soaked", "dazed", "slowed", "asleep", "empowered", "guarded", "hasted", "regrowth", "scared");
            Assert.AreEqual(0, ContentValidator.ValidateBehaviours(db, onlyStatuses, BehaviourKind.StatusBehaviour).Count);
            IReadOnlyList<ContentError> errors = ContentValidator.ValidateBehaviours(db, onlyStatuses, BehaviourKind.StatusBehaviour, BehaviourKind.TrapEffect);
            Assert.AreEqual(4, errors.Count, ContentAssert.Describe(errors));
            Assert.Greater(ContentValidator.ValidateBehaviours(db, onlyStatuses).Count, 4);
        }
    }
}
