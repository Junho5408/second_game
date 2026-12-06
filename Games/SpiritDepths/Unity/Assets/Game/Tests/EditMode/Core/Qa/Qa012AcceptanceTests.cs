using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Qa.Qa012;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 012 acceptance checks that complement the developer's tests (task SPIRITDEPTHS-012 criteria): the host install
    /// without a rule-set argument, the LoadResult type (AD-30), F-001 AC-05 with non-zero wins, the bellcrab one-hit kill,
    /// summons and the ribbon, victory before a pending tick, and F-019 AC-08 pending choices in the middle of a boss fight
    /// (a learn choice created by the boss's kill experience, an item choice with summons alive) — saved, loaded and continued
    /// in lock-step.
    /// </summary>
    public sealed class Qa012AcceptanceTests
    {
        /// <summary>AD-33 / IC-14a exactly as the criterion writes it: <c>new GameHost(db, new MemorySaveStore())</c> — no rule
        /// set argument — has the "persistence" marker and a RunPersistence.</summary>
        [Test]
        public void AD33_HostWithoutRulesArgument_InstallsPersistence()
        {
            var h = new GameHost(Db, new MemorySaveStore());
            CollectionAssert.Contains(h.InstalledModules, "persistence");
            Assert.AreEqual(1, h.InstalledModules.Count(m => m == "persistence"));
            Assert.IsTrue(h.Persistence is RunPersistence, h.Persistence.GetType().Name);
        }

        /// <summary>AD-30: SaveCodec.Decode returns the Session's LoadResult (Save → Session, not its own type).</summary>
        [Test]
        public void AD30_DecodeReturnsTheSessionLoadResult()
        {
            System.Reflection.MethodInfo m = typeof(SaveCodec).GetMethod("Decode");
            Assert.AreEqual(typeof(LoadResult), m.ReturnType);
            Assert.AreEqual("SpiritDepths.Core.Session", m.ReturnType.Namespace);
            Assert.AreEqual(typeof(LoadResult), typeof(RunPersistence).GetMethod("DecodeRun").ReturnType);
        }

        /// <summary>F-001 AC-05 through the host with a profile that already has wins: defeat → no save, total runs +1, wins
        /// (and each starter's wins) unchanged, cause "흙강아지 · 기본 공격", then Move(E) → RunEnded.</summary>
        [Test]
        public void F001_AC05_DefeatKeepsNonZeroWins()
        {
            var store = new MemorySaveStore();
            store.WriteProfile("{\"profileVersion\":1,\"totalRuns\":4,\"wins\":2,\"winsByStarter\":[[\"sparknut\",1],[\"puddlit\",1],[\"frostbun\",0]],\"bestFloor\":10,\"recent\":[],\"guidesSeen\":[],\"guidesEnabled\":true,\"settings\":{\"bgmVolume\":80,\"sfxVolume\":80,\"fastMoves\":false,\"fullscreen\":false}}");
            ScenarioBuilder b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Hunting(1, 1).Moves();
            b.Roll(1, 100);
            GameHost h = GameHost.Attach(b.Build(), store);
            h.SaveNow();

            h.Submit(Command.Wait());

            Assert.AreEqual(RunResult.Defeat, h.Session.World.Run.Result);
            Assert.IsFalse(store.HasRun);
            Profile p = new GameHost(Db, store, DefaultRules).Profile;
            Assert.AreEqual(5, p.TotalRuns);
            Assert.AreEqual(2, p.Wins);
            Assert.AreEqual(1, p.WinsOf("sparknut"));
            Assert.AreEqual(1, p.WinsOf("puddlit"));
            Assert.AreEqual(10, p.BestFloor);
            Assert.AreEqual("흙강아지 · 기본 공격", p.Recent[0].Cause);
            Assert.AreEqual(RejectReason.RunEnded, h.Submit(Command.Move(Dir.E)).Reject);
        }

        /// <summary>R-026 + R-027: a phase-1 bellcrab killed from above 50 % in one hit skips phase 2 and is still a victory.</summary>
        [Test]
        public void F018_AC06_Bellcrab_OneHitFromFullIsVictoryWithoutPhase2()
        {
            ScenarioBuilder b = Builder().Room(15, 12).Floor(10);
            b.Hero("sparknut", 1, 10, 8).Stats(null, 9999, null, null);
            PutSpec boss = b.Put("bellcrab", 1, Side.Wild, 10, 7).Hunting(10, 8);
            b.Roll(1, 100);
            GameSession s = b.Build();
            Assert.AreEqual(360, s.World.Get(boss.Id).Hp, "premise: full HP");

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.IsNull(s.World.Get(boss.Id));
            Assert.AreEqual(0, Of<BossPhaseChangedEvent>(r.Events).Count);
            Assert.AreEqual(RunResult.Victory, s.World.Run.Result);
            Assert.AreEqual(1, Of<RunEndedEvent>(r.Events).Count);
        }

        /// <summary>F-018 edge "리본 사용": a summon is not recruitable either (NotRecruitable, nothing changes).</summary>
        [Test]
        public void F018_RibbonOnASummonIsRejected()
        {
            ScenarioBuilder b = Builder().Room(6, 6).Floor(5).Bag("bond_ribbon", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec summon = b.Put("clodpup", 5, Side.Wild, 2, 1).Summon().Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            string fp = s.Fingerprint();

            StepResult r = s.Submit(Command.UseItem(0, TargetRef.Creature(summon.Id)));

            Assert.IsFalse(r.Accepted);
            Assert.AreEqual(RejectReason.NotRecruitable, r.Reject);
            Assert.AreEqual(fp, s.Fingerprint());
        }

        /// <summary>F-001 edge "승리 직후 그을음 틱(승리가 먼저)": the hero (HP 1, burning) kills the bellcrab at 4.5; the run ends in
        /// victory and the burn tick at 5 never runs.</summary>
        [Test]
        public void R027_VictoryComesBeforeTheHerosBurnTick()
        {
            ScenarioBuilder b = Builder().Room(15, 12).Floor(10).Time(4.5);
            b.Hero("sparknut", 1, 10, 8).Hp(1).Status("burn", 5);
            PutSpec boss = b.Put("bellcrab", 1, Side.Wild, 10, 7).Phase(2).Hp(1).Hunting(10, 8);
            b.Roll(1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.IsNull(s.World.Get(boss.Id));
            Assert.AreEqual(RunResult.Victory, s.World.Run.Result);
            Assert.AreEqual(1, s.World.Hero.Hp, "no tick after the victory");
            Assert.AreEqual(1, Of<RunEndedEvent>(r.Events).Count);
            Assert.AreEqual(RunResult.Victory, Of<RunEndedEvent>(r.Events)[0].Result);
        }

        /// <summary>F-019 AC-08 on a boss floor: the moundmother's kill experience (40) opens a learn choice in the same step as
        /// the defeat (summon dispelled, reward placed). Saved during the choice through the host → loaded in the same choice →
        /// the same answer gives the same world.</summary>
        [Test]
        public void F019_AC08_LearnChoiceFromTheBossKill_SavesAndLoads()
        {
            ScenarioBuilder b = Builder().Room(15, 12).Floor(5);
            PutSpec hero = b.Hero("hearthtail", 8, 10, 8).Exp(5);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 10, 7).Phase(2).Hp(1).Hunting(10, 8);
            b.Put("clodpup", 5, Side.Wild, 3, 3).Summon().Ai(WildAiState.Sleeping).Next(100);
            b.Roll(1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.AreEqual(1, Of<BossDefeatedEvent>(r.Events).Count);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.State, "premise: the kill exp opens a learn choice");
            Assert.AreEqual(0, Summons(s.World).Count);
            Assert.IsNotNull(s.World.Floor.PileAt(new Pos(10, 7)));

            var store = new MemorySaveStore();
            GameHost.Attach(s, store).SaveNow();
            var h = new GameHost(Db, store, DefaultRules);
            LoadResult lr = h.ContinueRun();
            Assert.IsTrue(lr.Ok, lr.Message);
            GameSession loaded = h.Session;
            Assert.AreEqual(SessionState.AwaitingLearnChoice, loaded.State);
            Assert.AreEqual(s.World.Pending.CurrentLearn.MemberId, loaded.World.Pending.CurrentLearn.MemberId);
            Assert.AreEqual(s.World.Pending.CurrentLearn.MoveId, loaded.World.Pending.CurrentLearn.MoveId);
            Assert.AreEqual(s.Fingerprint(), loaded.Fingerprint());

            StepResult ra = s.Submit(Command.LearnChoice(hero.Id, 2));
            StepResult rb = loaded.Submit(Command.LearnChoice(hero.Id, 2));
            Assert.IsTrue(ra.Accepted && rb.Accepted);
            Assert.AreEqual(s.Fingerprint(), loaded.Fingerprint());
            for (int i = 0; i < 10; i++)
            {
                s.Submit(Command.Wait());
                loaded.Submit(Command.Wait());
                Assert.AreEqual(s.Fingerprint(), loaded.Fingerprint(), "wait " + i);
            }
        }

        /// <summary>R-026 + F-019 AC-01: saved in the window between the phase change and the moundmother's next turn (the forced
        /// burrow_call is pending, guarded 10 on): the load keeps phase 2, the forced move and the status; continuing in
        /// lock-step the boss's next action is burrow_call in both runs.</summary>
        [Test]
        public void R026_SaveBetweenPhaseChangeAndTheForcedSummon_LockStep()
        {
            ScenarioBuilder b = Builder().Room(15, 12).Floor(5);
            b.Hero("sparknut", 1, 10, 8).Stats(400, 1, 60, null).Hp(400);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 10, 7).Hp(91).Hunting(10, 8).Next(3);
            b.Roll(1, 90); // 1 damage → HP 90 = 50 %
            GameSession s = b.Build();
            s.Submit(Command.Move(Dir.N));
            Creature m = s.World.Get(boss.Id);
            Assert.AreEqual(2, m.BossPhase, "premise: phase 2");
            Assert.AreEqual("burrow_call", m.ForcedMoveId, "premise: the forced move waits for the boss's turn at 3");

            var store = new MemorySaveStore();
            GameHost.Attach(s, store).SaveNow();
            var h = new GameHost(Db, store, DefaultRules);
            Assert.IsTrue(h.ContinueRun().Ok);
            Creature lm = h.Session.World.Get(boss.Id);
            Assert.AreEqual(2, lm.BossPhase);
            Assert.AreEqual("burrow_call", lm.ForcedMoveId);
            Assert.AreEqual(10, lm.FindStatus("guarded").Duration);
            CollectionAssert.AreEqual(m.MoveSlots, lm.MoveSlots);
            Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint());

            StepResult ra = null, rb = null;
            for (int i = 0; i < 6 && Summons(s.World).Count == 0; i++)
            {
                ra = s.Submit(Command.Wait());
                rb = h.Submit(Command.Wait());
                Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint(), "wait " + i);
            }
            Assert.AreEqual("burrow_call", Of<MoveUsedEvent>(ra.Events).Single(e => e.UserId == boss.Id).MoveId);
            Assert.AreEqual("burrow_call", Of<MoveUsedEvent>(rb.Events).Single(e => e.UserId == boss.Id).MoveId);
            Assert.AreEqual(2, Summons(h.Session.World).Count);
        }

        /// <summary>F-019 AC-08 mid-fight: an item choice (charm_temper) opened while the phase-2 moundmother and two summons
        /// are awake; saved and loaded through the host; the same choice and 30 waits keep both runs equal (the boss and the
        /// summons act on the restored random stream).</summary>
        [Test]
        public void F019_AC08_ItemChoiceWithSummonsAlive_LockStep()
        {
            ScenarioBuilder b = FromNewRun(8, "frostbun", 5).Bag("charm_temper", 1);
            b.FindFirst("moundmother").Hp(80).Phase(2).Hunting(10, 9);
            b.MoveHero(10, 9);
            b.Put("clodpup", 5, Side.Wild, 10, 6).Summon().Hunting(10, 9);
            b.Put("clodpup", 5, Side.Wild, 11, 6).Summon().Hunting(10, 9);
            PutSpec ally = b.Put("puddlit", 4, Side.Ally, 9, 10);
            GameSession s = b.Build();
            s.World.Hero.Override = new StatOverride(800, null, 60, null);
            s.World.Hero.Hp = 800;
            int slot = -1;
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (s.World.Bag[i] != null && s.World.Bag[i].ItemId == "charm_temper") slot = i;
            }
            Assert.IsTrue(s.Submit(Command.UseItem(slot)).Accepted);
            Assert.AreEqual(SessionState.AwaitingItemChoice, s.State);

            var store = new MemorySaveStore();
            GameHost.Attach(s, store).SaveNow();
            var h = new GameHost(Db, store, DefaultRules);
            Assert.IsTrue(h.ContinueRun().Ok);
            Assert.AreEqual(SessionState.AwaitingItemChoice, h.Session.State);
            CollectionAssert.AreEqual(s.World.Pending.Item.Candidates, h.Session.World.Pending.Item.Candidates);

            h.Submit(Command.ChooseItemTarget(ChoiceRef.Creature(ally.Id)));
            s.Submit(Command.ChooseItemTarget(ChoiceRef.Creature(ally.Id)));
            Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint());
            for (int i = 0; i < 30 && !s.World.Run.Ended; i++)
            {
                s.Submit(Command.Wait());
                h.Submit(Command.Wait());
                Assert.AreEqual(s.Fingerprint(), h.Session.Fingerprint(), "wait " + i);
            }
        }
    }
}
