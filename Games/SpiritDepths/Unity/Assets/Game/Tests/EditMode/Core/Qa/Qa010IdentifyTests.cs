using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Inventory;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 010 — R-023 identification: real run assignments (shown name = log name for every kind, review W-4b), permanence
    /// across floors and a fresh run (F-014 AC-06), elimination for every possible last kind, identification by UseItem
    /// (stand-in item effects — the real dew/charm effects are P09's) and its event order, no identification on a rejected
    /// use, identification in the fingerprint (saved state).
    /// </summary>
    public class Qa010IdentifyTests
    {
        private static readonly string[] Dews = { "dew_heal", "dew_sturdy", "dew_cleanse", "dew_haste", "dew_insight", "dew_cinder", "dew_slumber" };
        private static readonly string[] Charms = { "charm_temper", "charm_map", "charm_identify", "charm_blink", "charm_dread", "charm_lure" };

        /// <summary>Stand-in: no target, no effect; any target → InvalidItemTarget.</summary>
        private sealed class NoOpEffect : IItemEffect
        {
            internal int Applied;

            public RejectReason ValidateTarget(World w, ItemDef item, TargetRef target) =>
                target.Kind == TargetKind.None ? RejectReason.None : RejectReason.InvalidItemTarget;

            public void Apply(World w, ItemDef item, TargetRef target) => Applied++;

            public void ApplyChoice(World w, ItemDef item, ChoiceRef choice) => throw new InvalidOperationException();
        }

        private static IEnumerable<string> All()
        {
            foreach (string d in Dews) yield return d;
            foreach (string c in Charms) yield return c;
        }

        [Test]
        public void R023_RealRuns_ShownNameEqualsLogName_DistinctNames_ThenRealNames([Range(1u, 30u)] uint seed)
        {
            GameSession s = GameSession.NewRun(Qa008.Db, seed, "sparknut");
            World w = s.World;
            var dewNames = new HashSet<string>();
            var charmNames = new HashSet<string>();
            foreach (string id in All())
            {
                Assert.IsFalse(w.Identify.IsIdentified(id), id + " starts unidentified");
                string shown = Identification.DisplayName(w, id);
                Assert.AreEqual(Texts.ItemName(w, id), shown, "W-4b: one name for " + id);
                Assert.AreNotEqual(Qa008.Db.Item(id).Name, shown, id + " must not show its real name");
                bool dew = id.StartsWith("dew_", StringComparison.Ordinal);
                StringAssert.EndsWith(dew ? " 이슬" : " 부적", shown);
                Assert.IsTrue((dew ? dewNames : charmNames).Add(shown), "duplicate shown name " + shown);
            }
            Assert.AreEqual(7, dewNames.Count);
            Assert.AreEqual(6, charmNames.Count);
            foreach (string id in All()) Identification.Identify(w, id);
            foreach (string id in All())
            {
                Assert.AreEqual(Qa008.Db.Item(id).Name, Identification.DisplayName(w, id));
                Assert.AreEqual(Texts.ItemName(w, id), Identification.DisplayName(w, id));
            }
        }

        /// <summary>F-014 AC-06: identified kinds stay identified after Descend (session command) and in the new floor's
        /// items; a new run with the same seed starts with everything unidentified again.</summary>
        [Test]
        public void R023_IdentificationSurvivesDescend_NewRunStartsUnidentified()
        {
            GameSession s = null;
            uint seed = 0;
            for (uint k = 1; k <= 40 && s == null; k++)
            {
                Pos? stairs = GameSession.NewRun(Qa008.Db, k, "puddlit").World.Floor.StairsDown;
                if (!stairs.HasValue) continue;
                try
                {
                    s = ScenarioBuilder.FromNewRun(Qa008.Db, k, "puddlit").MoveHero(stairs.Value.X, stairs.Value.Y).Build();
                    seed = k;
                }
                catch (InvalidOperationException)
                {
                    s = null; // the stairs cell is taken on this seed
                }
            }
            Assert.IsNotNull(s, "a seed with free stairs");
            World w = s.World;
            Identification.Identify(w, "dew_heal");
            Identification.Identify(w, "charm_map");
            string healName = Identification.DisplayName(w, "dew_heal");

            StepResult r = s.Submit(Command.Descend());

            Assert.IsTrue(r.Accepted, "Descend: " + r.Reject);
            Assert.AreEqual(2, w.Floor.Number);
            Assert.IsTrue(w.Identify.IsIdentified("dew_heal"));
            Assert.IsTrue(w.Identify.IsIdentified("charm_map"));
            Assert.IsFalse(w.Identify.IsIdentified("dew_sturdy"));
            Assert.AreEqual("회복 이슬", healName);
            Assert.AreEqual("회복 이슬", Identification.DisplayName(w, "dew_heal"));
            CollectionAssert.AreEqual(new[] { "dew_heal", "charm_map" }, w.Identify.IdentifiedIds);

            World fresh = GameSession.NewRun(Qa008.Db, seed, "puddlit").World;
            CollectionAssert.IsEmpty(fresh.Identify.IdentifiedIds, "a new run starts unidentified");
            foreach (string id in All()) Assert.AreEqual(w.Identify.AssignedName[id], fresh.Identify.AssignedName[id], "same seed → same names");
        }

        /// <summary>For every kind X of each category: identifying all the others (in reverse order) identifies X by
        /// elimination exactly when the second to last is identified — never earlier.</summary>
        [Test]
        public void R023_Elimination_EveryPossibleLastKind([Values(true, false)] bool dews)
        {
            string[] set = dews ? Dews : Charms;
            string[] other = dews ? Charms : Dews;
            foreach (string last in set)
            {
                ScenarioBuilder b = Qa010.NoAi();
                b.Room(5, 5);
                b.Hero("sparknut", 1, 1, 1);
                World w = b.Build().World;
                w.TakeEvents();
                var rest = new List<string>(set);
                rest.Remove(last);
                rest.Reverse();
                for (int i = 0; i < rest.Count; i++)
                {
                    Identification.Identify(w, rest[i]);
                    List<ItemIdentifiedEvent> ev = Qa010.Of<ItemIdentifiedEvent>(w.TakeEvents());
                    bool final = i == rest.Count - 1;
                    Assert.AreEqual(final, w.Identify.IsIdentified(last), last + " after " + (i + 1));
                    Assert.AreEqual(final ? 2 : 1, ev.Count);
                    Assert.AreEqual(rest[i], ev[0].ItemId);
                    Assert.IsFalse(ev[0].ByElimination);
                    if (final)
                    {
                        Assert.AreEqual(last, ev[1].ItemId);
                        Assert.IsTrue(ev[1].ByElimination);
                    }
                }
                foreach (string o in other) Assert.IsFalse(w.Identify.IsIdentified(o), "the other category is untouched");
            }
        }

        /// <summary>UseItem identifies the used kind before its effect (ItemUsed → ItemIdentified → effect); the 6th dew kind
        /// used also identifies the 7th by elimination (in the bag too); every use costs 1.0.</summary>
        [Test]
        public void R023_UseItemIdentifies_SixthUseEliminatesTheSeventh()
        {
            var effect = new NoOpEffect();
            var rules = Qa008.DefaultWith(r =>
            {
                r.Brains.Clear();
                foreach (string d in Dews) r.ItemEffects[d] = effect;
            });
            var b = new ScenarioBuilder(Qa008.Db, rules);
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            foreach (string d in Dews) b.Bag(d, 2);
            GameSession s = b.Build();

            for (int i = 0; i < 6; i++)
            {
                StepResult r = s.Submit(Command.UseItem(i));
                Assert.IsTrue(r.Accepted, Dews[i] + ": " + r.Reject);
                List<EventKind> kinds = Qa010.Kinds(r.Events);
                var expected = new List<EventKind> { EventKind.ItemUsed, EventKind.ItemIdentified };
                if (i == 5) expected.Add(EventKind.ItemIdentified);
                CollectionAssert.AreEqual(expected, kinds.GetRange(0, expected.Count), Dews[i]);
                Assert.AreEqual(1, s.World.Bag[i].Count);
            }
            Assert.AreEqual(6, effect.Applied);
            Assert.IsTrue(s.World.Identify.IsIdentified("dew_slumber"), "7th by elimination");
            Assert.AreEqual(2, s.World.Bag[6].Count, "the 7th was not used");
            Assert.AreEqual("잠 이슬", Identification.DisplayName(s.World, s.World.Bag[6].ItemId));
            Assert.AreEqual(GameTime.FromTurns(6), s.World.Hero.NextTime);
        }

        [Test]
        public void R029_ARejectedUseIdentifiesNothing()
        {
            var rules = Qa008.DefaultWith(r =>
            {
                r.Brains.Clear();
                r.ItemEffects["dew_heal"] = new NoOpEffect();
            });
            var b = new ScenarioBuilder(Qa008.Db, rules);
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            b.Bag("dew_heal", 1);
            GameSession s = b.Build();

            Qa010.Rejected(s, Command.UseItem(0, TargetRef.Creature(hero.Id)), RejectReason.InvalidItemTarget);
            Assert.IsFalse(s.World.Identify.IsIdentified("dew_heal"));
        }

        /// <summary>R-028 groundwork: identification is part of the world state (fingerprint = saved JSON).</summary>
        [Test]
        public void R023_IdentificationIsInTheFingerprint()
        {
            GameSession s = GameSession.NewRun(Qa008.Db, 7, "frostbun");
            string before = s.Fingerprint();
            Identification.Identify(s.World, "charm_lure");
            string after = s.Fingerprint();
            Assert.AreNotEqual(before, after);
            StringAssert.Contains("charm_lure", after);
        }
    }
}
