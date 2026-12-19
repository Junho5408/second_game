using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-085 (081 completion report, CODING_CONVENTION §3 "프레임마다 할당하지 않는다"): the P-29 display pick of the board —
    /// the first two present statuses in the priority order, which <c>BoardView.Tick</c> makes for every shown creature every frame,
    /// and the "is this status displayed" check the per-frame status look (dazed dots, ice overlay, scared jitter, asleep crouch) asks —
    /// allocates nothing. The board's public queries run exactly that code: <see cref="BoardView.StatusDisplays"/> (the pick) and
    /// <see cref="BoardView.StatusJitterAp"/> (the displayed check of "scared"). Measured with the Unity profiler's GC.Alloc recorder on
    /// this thread (the HudFollowUpTests W-8 way); the recorder is first checked with a known allocation and the test is ignored only
    /// when this player records none. 1280×720; no command is played (the rules check still closes each test). The look itself
    /// (the dazed dots' cached pixel, review 085 W-1) is measured through <see cref="BoardView.Tick"/> by
    /// <see cref="BoardTickAllocTests"/> (088).
    /// </summary>
    public class StatusLookAllocTests
    {
        private const int W = 1280, H = 720;
        private const float Dt = 1f / 60f;

        private static object _sink;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>A known 9×5 room: the hero sparknut at (2, 3), a waiting wild clodpup at (5, 3) (its turn at t = 100) with
        /// <paramref name="statuses"/> (5 turns / actions each).</summary>
        private static Func<ContentDb, ScenarioBuilder> Room(params string[] statuses)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                PutSpec wild = b.Put("clodpup", 3, Side.Wild, 5, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                foreach (string s in statuses) wild.Status(s, 5);
                return b;
            };
        }

        private static FxRig Start(Func<ContentDb, ScenarioBuilder> scenario, out int wild)
        {
            FxRig rig = FxRig.Start(scenario);
            rig.App.Services.Ui.ScreenSize = new Vector2Int(W, H);
            for (int i = 0; i < 6; i++) rig.Frame(Dt);
            wild = 0;
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Wild) wild = c.Id;
            }
            Assert.IsTrue(rig.Board.IsCreatureShown(wild), "premise: the board shows the wild");
            return rig;
        }

        /// <summary>
        /// P-29 table (display priority icebound &gt; asleep &gt; burn &gt; dazed &gt; scared &gt; …, at most two): dazed + scared → both are
        /// displayed, so the scared jitter runs (±1 ap); icebound + burn + scared → scared is the third and gets no display (no jitter).
        /// Guards the 085 list-free displayed check.
        /// </summary>
        [TestCase(new[] { "dazed", "scared" }, new[] { "dazed", "scared" }, true)]
        [TestCase(new[] { "scared", "burn", "icebound" }, new[] { "icebound", "burn" }, false)]
        public void W081_TheDisplayPickAndTheDisplayedCheck(string[] statuses, string[] displays, bool jitter)
        {
            FxRig rig = Start(Room(statuses), out int wild);
            CollectionAssert.AreEqual(displays, rig.Board.StatusDisplays(wild), "the first two present statuses by priority");
            int ap = rig.Board.StatusJitterAp(wild);
            if (jitter) Assert.AreEqual(1, Mathf.Abs(ap), "scared is displayed: the jitter is ±1 ap");
            else Assert.AreEqual(0, ap, "scared is the third status: no display, no jitter");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// 081 report: the display pick and the displayed check allocate nothing — 100 calls of each query on a wild with three
        /// statuses (dazed, scared shown; empowered not) record no GC allocation; the pick is the actor's own list, the same instance
        /// on every call and after board frames (before 085 every call made a new list, and every displayed check made one too).
        /// </summary>
        [Test]
        public void W081_TheDisplayPickAndCheckAllocateNothing()
        {
            FxRig rig = Start(Room("empowered", "scared", "dazed"), out int wild);
            BoardView board = rig.Board;
            IReadOnlyList<string> first = board.StatusDisplays(wild);
            CollectionAssert.AreEqual(new[] { "dazed", "scared" }, first, "premise: dazed and scared are displayed, empowered is not");
            Assert.AreEqual(1, Mathf.Abs(board.StatusJitterAp(wild)), "premise: the scared jitter runs");
            Assert.Greater(board.DazeDotsShown(wild), 0, "premise: the dazed dots are drawn");
            for (int i = 0; i < 10; i++) rig.Frame(Dt);
            Assert.AreSame(first, board.StatusDisplays(wild), "the same list after board frames (refilled, not made again)");
            CollectionAssert.AreEqual(new[] { "dazed", "scared" }, first, "and it still holds the pick");

            int sum = 0;
            Action queries = () =>
            {
                for (int i = 0; i < 100; i++)
                {
                    sum += board.StatusDisplays(wild).Count;
                    sum += board.StatusJitterAp(wild);
                }
            };
            queries();   // warm up
            if (AllocSamples(() => _sink = new object[4]) == 0)
                Assert.Ignore("the GC.Alloc recorder records nothing in this player — the allocation cannot be measured here");
            Assert.AreEqual(0, AllocSamples(queries), "the display pick and the displayed check allocate nothing");
            Assert.Greater(sum, 0, "the queries ran");
            rig.AssertRulesUnchanged();
        }

        /// <summary>GC.Alloc samples recorded on this thread while <paramref name="body"/> runs (the Unity Test Framework's
        /// AllocatingGCMemory way: disabling the recorder flushes its data).</summary>
        private static int AllocSamples(Action body)
        {
            UnityEngine.Profiling.Recorder rec = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            rec.enabled = false;
            rec.FilterToCurrentThread();
            rec.enabled = true;
            body();
            rec.enabled = false;
            rec.CollectFromAllThreads();
            return rec.sampleBlockCount;
        }
    }
}
