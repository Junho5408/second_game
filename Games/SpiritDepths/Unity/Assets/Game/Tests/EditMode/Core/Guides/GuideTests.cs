using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Guides;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Guides
{
    /// <summary>F-021 / IC-15 situation guides: the host install (AD-33), the tracker (first time per profile, off, reset,
    /// across runs, no effect on the world) and each CONTENT §12 condition G01..G12.</summary>
    public class GuideTests
    {
        private static ContentDb Db => TestContent.Db;

        private static ScenarioBuilder B() => new ScenarioBuilder(Db);

        /// <summary>A step result with exactly <paramref name="events"/> (the conditions read only events and the world).</summary>
        private static StepResult Step(GameSession s, params GameEvent[] events) =>
            new StepResult(true, RejectReason.None, events, s.State, null);

        private static List<string> Guides(StepResult r)
        {
            var ids = new List<string>();
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is GuideTriggeredEvent g) ids.Add(g.GuideId);
            }
            return ids;
        }

        /// <summary>A wild in sight from the start, nothing else that triggers a guide.</summary>
        private static GameSession WildInSight()
        {
            ScenarioBuilder b = B().Room(9, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 6, 4).Ai(WildAiState.Sleeping).Next(1000);
            return b.Build();
        }

        // ---- install (AD-33) ----

        [Test]
        public void GuidesInstall_MarksTheNameAndAddsAGuideTracker()
        {
            var h = new GameHost(Db, new MemorySaveStore());

            CollectionAssert.Contains(h.InstalledModules, "guides");
            int trackers = 0;
            for (int i = 0; i < h.Observers.Count; i++)
            {
                if (h.Observers[i] as GuideTracker != null) trackers++;
            }
            Assert.AreEqual(1, trackers);
        }

        // ---- tracker ----

        [Test]
        public void F021_AC01_FirstWildSightingTriggersG01OnceAcrossRuns()
        {
            var store = new MemorySaveStore();
            GameHost h = GameHost.Attach(WildInSight(), store);
            CollectionAssert.IsEmpty(h.Profile.GuidesSeen, "premise: empty record");

            StepResult first = h.Submit(Command.Wait());
            StepResult second = h.Submit(Command.Wait());

            CollectionAssert.AreEqual(new[] { "G01" }, Guides(first));
            CollectionAssert.IsEmpty(Guides(second), "same run: no second trigger");
            CollectionAssert.AreEqual(new[] { "G01" }, h.Profile.GuidesSeen);
            Assert.IsNotNull(store.ReadProfile(), "the profile was saved");

            // The next run (a new host reading the same store) does not trigger it again.
            GameHost next = GameHost.Attach(WildInSight(), store);
            CollectionAssert.AreEqual(new[] { "G01" }, next.Profile.GuidesSeen);
            CollectionAssert.IsEmpty(Guides(next.Submit(Command.Wait())));
        }

        [Test]
        public void F021_AC01_NewRunThroughTheHostKeepsTheRecord()
        {
            var store = new MemorySaveStore();
            GameHost h = GameHost.Attach(WildInSight(), store);
            h.Submit(Command.Wait());
            CollectionAssert.Contains(h.Profile.GuidesSeen, "G01");

            h.NewRun(1, "sparknut");

            CollectionAssert.Contains(h.Profile.GuidesSeen, "G01", "the record survives the run");
        }

        [Test]
        public void F021_AC02_GuidesOffTriggerNothingAndRecordNothing()
        {
            var store = new MemorySaveStore();
            GameHost h = GameHost.Attach(WildInSight(), store);
            h.SetGuidesEnabled(false);

            StepResult r = h.Submit(Command.Wait());

            CollectionAssert.IsEmpty(Guides(r));
            CollectionAssert.IsEmpty(h.Profile.GuidesSeen);
            GameHost reread = GameHost.Attach(WildInSight(), store);
            CollectionAssert.IsEmpty(reread.Profile.GuidesSeen);
            Assert.IsFalse(reread.Profile.GuidesEnabled, "the setting itself is saved");
        }

        [Test]
        public void F021_AC03_ResetClearsTheRecordAndGuidesTriggerAgain()
        {
            var store = new MemorySaveStore();
            GameHost h = GameHost.Attach(WildInSight(), store);
            CollectionAssert.AreEqual(new[] { "G01" }, Guides(h.Submit(Command.Wait())));

            h.ResetGuides();

            CollectionAssert.IsEmpty(h.Profile.GuidesSeen);
            CollectionAssert.AreEqual(new[] { "G01" }, Guides(h.Submit(Command.Wait())));
        }

        [Test]
        public void F021_AC05_GuidesChangeNeitherTimeNorTheWorldAndRejectNothing()
        {
            GameSession plain = WildInSight();
            GameSession hosted = WildInSight();
            GameHost h = GameHost.Attach(hosted, new MemorySaveStore());

            StepResult a = plain.Submit(Command.Wait());
            StepResult b = h.Submit(Command.Wait());

            Assert.IsTrue(b.Accepted);
            Assert.AreEqual(RejectReason.None, b.Reject);
            CollectionAssert.AreEqual(new[] { "G01" }, Guides(b), "premise: a guide triggered");
            Assert.AreEqual(plain.World.Now, hosted.World.Now);
            Assert.AreEqual(plain.Fingerprint(), hosted.Fingerprint());
            Assert.AreEqual(a.Events.Count + 1, b.Events.Count, "only the GuideTriggered event is added");
            var g = (GuideTriggeredEvent)b.Events[b.Events.Count - 1];
            Assert.AreEqual(hosted.World.Now, g.Time);
        }

        [Test]
        public void F021_SeveralGuidesInOneStepComeInIdOrder()
        {
            ScenarioBuilder b = B().Room(9, 5).Item(3, 1, "glow_fruit").Light(90);
            b.Hero("sparknut", 1, 1, 1).Hp(5);
            b.Put("clodpup", 1, Side.Wild, 6, 4).Ai(WildAiState.Sleeping).Next(1000);
            GameHost h = GameHost.Attach(b.Build(), new MemorySaveStore());

            StepResult r = h.Submit(Command.Wait());

            CollectionAssert.AreEqual(new[] { "G01", "G02", "G06", "G12" }, Guides(r));
        }

        /// <summary>Review 013 W-2: the step that ends the run triggers nothing (G12 / G01 would only be used up on the result
        /// screen) and records nothing.</summary>
        [Test]
        public void F021_TheRunEndingStepTriggersNoGuide()
        {
            ScenarioBuilder b = B().Room(5, 5).Roll(1, 100);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Moves();
            var store = new MemorySaveStore();
            GameHost h = GameHost.Attach(b.Build(), store);

            StepResult r = h.Submit(Command.Wait());

            Assert.IsTrue(h.Session.World.Run.Ended, "premise: F-001 AC-05 defeat in this step");
            CollectionAssert.IsEmpty(Guides(r));
            CollectionAssert.IsEmpty(h.Profile.GuidesSeen);
        }

        [Test]
        public void F021_TrackerWithoutASessionDoesNothing()
        {
            var h = new GameHost(Db, new MemorySaveStore());
            var t = new GuideTracker();
            StepResult r = Step(WildInSight());

            Assert.DoesNotThrow(() => t.OnStep(h, null, r));
            CollectionAssert.IsEmpty(Guides(r));
            CollectionAssert.IsEmpty(h.Profile.GuidesSeen);
        }

        // ---- conditions G01..G12 ----

        [Test]
        public void G01_AVisibleWild()
        {
            GameSession s = WildInSight();
            CollectionAssert.Contains(GuideConditions.Evaluate(null, s, Step(s)), "G01");

            ScenarioBuilder b = B().Room(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Wild, 15, 2).Ai(WildAiState.Sleeping); // out of sight
            GameSession far = b.Build();
            CollectionAssert.IsEmpty(GuideConditions.Evaluate(null, far, Step(far)));
        }

        [Test]
        public void G02_AVisibleItem()
        {
            ScenarioBuilder b = B().Room(5, 3).Item(3, 2, "glow_fruit");
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            CollectionAssert.AreEqual(new[] { "G02" }, GuideConditions.Evaluate(null, s, Step(s)));

            ScenarioBuilder b2 = B().Room(15, 3).Item(15, 2, "glow_fruit");
            b2.Hero("sparknut", 1, 1, 2);
            GameSession far = b2.Build();
            CollectionAssert.IsEmpty(GuideConditions.Evaluate(null, far, Step(far)));
        }

        [Test]
        public void G03_PickingUpAnUnidentifiedKind()
        {
            ScenarioBuilder b = B().Room(5, 3).Item(1, 2, "dew_heal").Item(1, 2, "glow_fruit");
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            StepResult fruit = s.Submit(Command.PickUp()); // the top: glow_fruit (never unidentified)
            CollectionAssert.DoesNotContain(GuideConditions.Evaluate(null, s, fruit), "G03");
            StepResult dew = s.Submit(Command.PickUp());
            Assert.IsTrue(dew.Accepted);
            CollectionAssert.Contains(GuideConditions.Evaluate(null, s, dew), "G03");

            ScenarioBuilder b2 = B().Room(5, 3).Item(1, 2, "dew_heal").Identified("dew_heal");
            b2.Hero("sparknut", 1, 1, 2);
            GameSession known = b2.Build();
            StepResult r = known.Submit(Command.PickUp());
            Assert.IsTrue(r.Accepted);
            CollectionAssert.DoesNotContain(GuideConditions.Evaluate(null, known, r), "G03");
        }

        [TestCase(50, 1, true)]
        [TestCase(51, 1, false)]
        [TestCase(50, 0, false)]
        public void F021_AC04_G04_RibbonAndAWeakRecruitableWild(int hpPct, int ribbons, bool expected)
        {
            ScenarioBuilder b = B().Room(9, 5);
            if (ribbons > 0) b.Bag("bond_ribbon", ribbons);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 5, 3).Stats(100, null, null, null).Hp(hpPct).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();

            IReadOnlyList<string> ids = GuideConditions.Evaluate(null, s, Step(s));

            Assert.AreEqual(expected, Contains(ids, "G04"));
        }

        [Test]
        public void G04_ABossDoesNotCount()
        {
            ScenarioBuilder b = B().Room(15, 12).Floor(5).Bag("bond_ribbon", 1);
            b.Hero("hearthtail", 8, 10, 10);
            b.Put("moundmother", 1, Side.Wild, 10, 7).Hp(10).Ai(WildAiState.Sleeping).Next(1000);
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(10, 7)), "premise: the weak boss is in sight");

            IReadOnlyList<string> ids = GuideConditions.Evaluate(null, s, Step(s));

            CollectionAssert.Contains(ids, "G01", "premise: a wild in sight");
            CollectionAssert.DoesNotContain(ids, "G04");
        }

        [Test]
        public void G04_ASummonDoesNotCount()
        {
            ScenarioBuilder b = B().Room(9, 5).Bag("bond_ribbon", 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 5, 3).Hp(4).Summon().Ai(WildAiState.Sleeping);
            GameSession s = b.Build();

            CollectionAssert.DoesNotContain(GuideConditions.Evaluate(null, s, Step(s)), "G04");
        }

        [Test]
        public void G05_ARecruitSuccess()
        {
            ScenarioBuilder b = B().Room(5, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            GameTime t = s.World.Now;

            CollectionAssert.Contains(GuideConditions.Evaluate(null, s, Step(s, new RecruitAttemptedEvent(t, 9, 65, true, 1))), "G05");
            CollectionAssert.DoesNotContain(GuideConditions.Evaluate(null, s, Step(s, new RecruitAttemptedEvent(t, 9, 65, false, 1))), "G05");
        }

        // G06: light ≤ balance.lightDim = 150 (CONTENT §12, R-011 — SPIRITDEPTHS-043).
        [TestCase(150, true)]
        [TestCase(151, false)]
        [TestCase(0, true)]
        public void G06_LightAtMostDim(int light, bool expected)
        {
            ScenarioBuilder b = B().Room(5, 3).Light(light);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            Assert.AreEqual(expected, Contains(GuideConditions.Evaluate(null, s, Step(s)), "G06"));
        }

        [Test]
        public void G07_To_G11_FromTheStepEvents()
        {
            ScenarioBuilder b = B().Room(5, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            GameTime t = s.World.Now;
            int normal = Db.Elements.Normal;

            CollectionAssert.AreEqual(new[] { "G07" }, GuideConditions.Evaluate(null, s, Step(s, new LearnChoiceRequiredEvent(t, 1, "cinder_nip"))));
            CollectionAssert.AreEqual(new[] { "G08" }, GuideConditions.Evaluate(null, s, Step(s, new EvolvedEvent(t, 1, "sparknut", "hearthtail"))));
            CollectionAssert.AreEqual(new[] { "G09" },
                GuideConditions.Evaluate(null, s, Step(s, new TrapRevealedEvent(t, new Pos(2, 2), "trap_spike", RevealReason.Search))));
            CollectionAssert.AreEqual(new[] { "G09" },
                GuideConditions.Evaluate(null, s, Step(s, new TrapTriggeredEvent(t, new Pos(2, 2), "trap_spike", 1))));
            CollectionAssert.AreEqual(new[] { "G10" },
                GuideConditions.Evaluate(null, s, Step(s, new AttackResolvedEvent(t, 1, 2, "spark_flick", true, false, 9, normal + 50, 1))));
            CollectionAssert.AreEqual(new[] { "G10" },
                GuideConditions.Evaluate(null, s, Step(s, new AttackResolvedEvent(t, 1, 2, "spark_flick", true, false, 3, normal - 50, 1))));
            CollectionAssert.IsEmpty(GuideConditions.Evaluate(null, s,
                Step(s, new AttackResolvedEvent(t, 1, 2, "spark_flick", true, false, 6, normal, 1))), "normal multiplier");
            CollectionAssert.IsEmpty(GuideConditions.Evaluate(null, s,
                Step(s, new AttackResolvedEvent(t, 1, 2, "spark_flick", false, false, 0, normal + 50, 1))), "a miss shows no matchup text");
            CollectionAssert.AreEqual(new[] { "G11" },
                GuideConditions.Evaluate(null, s, Step(s, new FloorEnteredEvent(t, 5, "region_a", true, new Pos(1, 1)))));
            CollectionAssert.IsEmpty(GuideConditions.Evaluate(null, s, Step(s, new FloorEnteredEvent(t, 4, "region_a", false, new Pos(1, 1)))));
        }

        [Test]
        public void G10_ARealSuperEffectiveHit()
        {
            ScenarioBuilder b = B().Room(9, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("frostcap", 1, Side.Wild, 3, 1).Stats(200, null, null, null).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();
            s.Testing.Roll(100); // variance 100 (a sleeping target is always hit)

            StepResult r = s.Submit(Command.UseMove(1, new Pos(3, 1)));

            Assert.IsTrue(r.Accepted);
            CollectionAssert.Contains(GuideConditions.Evaluate(null, s, r), "G10");
        }

        [TestCase(30, true)]
        [TestCase(31, false)]
        public void G12_HeroHpAtMost30Pct(int hp, bool expected)
        {
            ScenarioBuilder b = B().Room(5, 3);
            b.Hero("sparknut", 1, 1, 2).Stats(100, null, null, null).Hp(hp);
            GameSession s = b.Build();

            Assert.AreEqual(expected, Contains(GuideConditions.Evaluate(null, s, Step(s)), "G12"));
        }

        [Test]
        public void Evaluate_NullArgumentsThrow()
        {
            GameSession s = WildInSight();
            Assert.Throws<System.ArgumentNullException>(() => GuideConditions.Evaluate(null, null, Step(s)));
            Assert.Throws<System.ArgumentNullException>(() => GuideConditions.Evaluate(null, s, null));
        }

        [Test]
        public void EveryGuideIdHasContent()
        {
            for (int i = 1; i <= 12; i++)
            {
                string id = "G" + i.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
                Assert.IsTrue(HasGuide(id), id);
            }
        }

        private static bool HasGuide(string id)
        {
            IReadOnlyList<GuideDef> list = Db.Guides;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == id) return true;
            }
            return false;
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id) return true;
            }
            return false;
        }
    }
}
