using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-064 (WP4) P-29 status displays and P-30 emotion icons, played through the app (frames via ProcessFrame). Every test
    /// that plays steps ends with the rules check (CODING_CONVENTION §4).
    /// </summary>
    public class StatusFxTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>A known 9×5 room: the hero at (2, 3), a waiting wild clodpup at (5, 3) (its turn at t = 100) with
        /// <paramref name="status"/> (null = none).</summary>
        private static Func<ContentDb, ScenarioBuilder> Room(string status, string heroStatus = null, WildAiState ai = WildAiState.Hunting)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                PutSpec hero = b.Hero("sparknut", 5, 2, 3);
                if (heroStatus != null) hero.Status(heroStatus, 5);
                PutSpec wild = b.Put("clodpup", 3, Side.Wild, 5, 3).Stats(200, null, null, null).Moves().Ai(ai).Next(100);
                if (status != null) wild.Status(status, 5);
                return b;
            };
        }

        private static int WildId(FxRig rig)
        {
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Wild) return c.Id;
            }
            return 0;
        }

        private static void Frames(FxRig rig, float seconds, float dt = 0.05f)
        {
            int n = Mathf.RoundToInt(seconds / dt);
            for (int i = 0; i < n; i++) rig.Frame(dt);
        }

        /// <summary>P-29 AC-01: a shown wild with each status shows the table's display (one check per status).</summary>
        [TestCase("burn")]
        [TestCase("icebound")]
        [TestCase("soaked")]
        [TestCase("dazed")]
        [TestCase("slowed")]
        [TestCase("asleep")]
        [TestCase("empowered")]
        [TestCase("guarded")]
        [TestCase("hasted")]
        [TestCase("regrowth")]
        [TestCase("scared")]
        public void P29_AC01_EachStatusIsShownOnTheBody(string status)
        {
            FxRig rig = FxRig.Start(Room(status, status == "hasted" ? "hasted" : null));
            int id = WildId(rig);
            BoardView board = rig.Board;
            Assert.IsTrue(board.IsCreatureShown(id), "premise: shown");
            CollectionAssert.Contains(board.ShownStatuses(id), status, "the board took the World's status at the sync");
            ParticlePool p = board.Particles;
            switch (status)
            {
                case "burn":
                {
                    int before = p.SpawnedOf("status_ember");
                    Frames(rig, 1.0f);
                    Assert.GreaterOrEqual(p.SpawnedOf("status_ember") - before, 8, "8+ embers in 1.0 s");
                    break;
                }
                case "icebound":
                {
                    Assert.AreEqual(0.6f, board.StatusTintStrength(id), 0.01f, "60 % tint");
                    Assert.AreEqual((Color32)FxColors.Hex(0xB8E8FF), board.StatusTintColour(id));
                    int frame = board.IdleFrame(id);
                    for (int i = 0; i < 40; i++)
                    {
                        rig.Frame(0.05f);
                        Assert.AreEqual(frame, board.IdleFrame(id), "frozen at " + (i + 1) * 0.05f + " s");
                    }
                    Assert.AreEqual(0f, board.StatusTempo(id));
                    break;
                }
                case "soaked":
                {
                    int before = p.SpawnedOf("status_drop");
                    Frames(rig, 1.0f);
                    Assert.GreaterOrEqual(p.SpawnedOf("status_drop") - before, 2, "2+ drops in 1.0 s");
                    break;
                }
                case "dazed":
                    rig.Frame(0.05f);
                    Assert.AreEqual(3, board.DazeDotsShown(id), "three dots");
                    break;
                case "slowed":
                    Assert.AreEqual(2f * board.IdleCycle(id), board.IdleCycleNow(id), 1e-4f, "one idle cycle takes twice as long");
                    break;
                case "asleep":
                    Assert.GreaterOrEqual(board.SleepZCount(id), 1, "a z icon");
                    break;
                case "empowered":
                    rig.Frame(0.05f);
                    Assert.AreEqual((Color32?)FxColors.Hex(0xFF6B5A), board.StatusGlowColour(id));
                    break;
                case "guarded":
                    rig.Frame(0.05f);
                    Assert.AreEqual((Color32?)FxColors.Hex(0xE8ECF4), board.StatusGlowColour(id));
                    break;
                case "hasted":
                {
                    Assert.AreEqual(board.IdleCycle(id) / 2f, board.IdleCycleNow(id), 1e-4f, "one idle cycle takes half as long");
                    int hero = rig.Session.World.Hero.Id;
                    CollectionAssert.Contains(board.ShownStatuses(hero), "hasted", "premise: the hero is hasted too");
                    Assert.AreEqual(0, board.AfterimageCount);
                    rig.Press(GameKey.W);
                    Assert.AreEqual(CommandKind.Move, rig.Issued[rig.Issued.Count - 1].Kind, "premise: a step");
                    Assert.AreEqual(1, board.AfterimageCount, "one afterimage on the start cell");
                    rig.Settle();
                    rig.AssertRulesUnchanged();
                    break;
                }
                case "regrowth":
                {
                    int before = p.SpawnedOf("status_leaf");
                    Frames(rig, 1.0f);
                    Assert.GreaterOrEqual(p.SpawnedOf("status_leaf") - before, 2, "2+ leaves in 1.0 s (the sync gives no apply burst)");
                    break;
                }
                case "scared":
                {
                    rig.Frame(0f);
                    int first = board.StatusJitterAp(id);
                    Assert.AreEqual(1, Math.Abs(first), "±1 ap");
                    for (int i = 0; i < 6; i++)
                    {
                        rig.Frame(BoardView.JitterEvery);
                        int now = board.StatusJitterAp(id);
                        Assert.AreEqual(-first, now, "alternates every 0.06 s");
                        first = now;
                    }
                    break;
                }
            }
        }

        /// <summary>P-29 AC-01 (icebound as an event): applied during a played step → the tint rises 0 → 60 % over 0.30 s.</summary>
        [Test]
        public void P29_AC01_IceboundAppliedRampsTheTint()
        {
            Func<ContentDb, ScenarioBuilder> scenario = db =>
            {
                ScenarioBuilder b = Room(null)(db);
                b.ApplyAt(0.5, b.FindFirst("clodpup"), "icebound", 3);
                return b;
            };
            FxRig rig = FxRig.Start(scenario);
            int id = WildId(rig);
            int shards0 = rig.Board.Particles.SpawnedOf("sparkle");
            rig.Press(GameKey.Space);
            Assert.IsNotNull(FxRig.First<StatusAppliedEvent>(rig.Session.LastResult, e => e.Id == id && e.StatusId == "icebound"), "premise: applied");
            float t = 0f;
            for (int i = 0; i < 20 && rig.Board.StatusTintStrength(id) <= 0f && rig.Board.ShownStatuses(id).Count == 0; i++) rig.Frame(0.01f);
            Assert.Greater(rig.Board.Particles.SpawnedOf("sparkle") - shards0, 2, "3 sparkles when it is applied");
            Assert.Less(rig.Board.StatusTintStrength(id), 0.05f, "the tint starts at 0");
            rig.Frame(0.15f);
            t += 0.15f;
            Assert.AreEqual(0.3f, rig.Board.StatusTintStrength(id), 0.02f, "half way at 0.15 s");
            rig.Frame(0.15f);
            Assert.AreEqual(0.6f, rig.Board.StatusTintStrength(id), 0.01f, "60 % at 0.30 s");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-29 AC-02: a wild out of sight gets a status → no particle, no tint; the same status on a shown wild does
        /// (control).</summary>
        [Test]
        public void P29_AC02_NoDisplayOnAnUnseenWild()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(16, 3);
                b.Hero("sparknut", 5, 1, 2);
                PutSpec far = b.Put("clodpup", 3, Side.Wild, 15, 2).Moves().Ai(WildAiState.Hunting).Next(100);
                PutSpec near = b.Put("clodpup", 3, Side.Wild, 3, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                b.ApplyAt(0.5, far, "burn", 3);
                b.ApplyAt(0.5, near, "soaked", 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int far = 0, near = 0;
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side != Side.Wild) continue;
                if (c.Pos.X == 15) far = c.Id;
                else near = c.Id;
            }
            Assert.IsFalse(rig.Board.IsCreatureShown(far), "premise: the far wild is not shown");
            Assert.IsTrue(rig.Board.IsCreatureShown(near), "premise: the near wild is shown");
            rig.Press(GameKey.Space);
            Assert.IsNotNull(FxRig.First<StatusAppliedEvent>(rig.Session.LastResult, e => e.Id == far), "premise: the far wild got burn");
            Frames(rig, 1.0f);
            Assert.AreEqual(0, rig.Board.Particles.SpawnedOf("status_ember"), "no ember for the unseen burn");
            Assert.AreEqual(0, rig.Board.ShownStatuses(far).Count);
            Assert.GreaterOrEqual(rig.Board.Particles.SpawnedOf("status_drop"), 2, "control: the shown wild's drops");
            Assert.Greater(rig.Board.StatusTintStrength(near), 0f, "control: the shown wild's tint");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-29 AC-03: icebound + burn + soaked → the displays are icebound and burn (no drops), the tint #B8E8FF.</summary>
        [Test]
        public void P29_AC03_TwoDisplaysByPriority()
        {
            Func<ContentDb, ScenarioBuilder> scenario = db =>
            {
                ScenarioBuilder b = Room(null)(db);
                b.FindFirst("clodpup").Status("icebound", 5).Status("burn", 5).Status("soaked", 5);
                return b;
            };
            FxRig rig = FxRig.Start(scenario);
            int id = WildId(rig);
            CollectionAssert.AreEqual(new[] { "icebound", "burn" }, rig.Board.StatusDisplays(id));
            int drops = rig.Board.Particles.SpawnedOf("status_drop"), embers = rig.Board.Particles.SpawnedOf("status_ember");
            Frames(rig, 1.0f);
            Assert.AreEqual(drops, rig.Board.Particles.SpawnedOf("status_drop"), "no drop");
            Assert.Greater(rig.Board.Particles.SpawnedOf("status_ember"), embers, "embers");
            Assert.AreEqual((Color32)FxColors.Hex(0xB8E8FF), rig.Board.StatusTintColour(id));
            Assert.AreEqual(0.6f, rig.Board.StatusTintStrength(id), 0.01f);
        }

        /// <summary>P-29 AC-04: icebound wears off in a played step → 5 shards, the tint is 0 0.20 s later.</summary>
        [Test]
        public void P29_AC04_IceboundEnds()
        {
            Func<ContentDb, ScenarioBuilder> scenario = db =>
            {
                ScenarioBuilder b = Room(null)(db);
                b.FindFirst("clodpup").Status("icebound", 1);
                return b;
            };
            FxRig rig = FxRig.Start(scenario);
            int id = WildId(rig);
            Assert.AreEqual(0.6f, rig.Board.StatusTintStrength(id), 0.01f, "premise: icebound");
            bool removed = false;
            for (int i = 0; i < 30 && !removed; i++)
            {
                int shards = rig.Board.Particles.SpawnedOf("ice_shard");
                rig.Press(GameKey.Space);
                removed = FxRig.First<StatusRemovedEvent>(rig.Session.LastResult, e => e.Id == id && e.StatusId == "icebound") != null;
                if (!removed)
                {
                    rig.Settle();
                    continue;
                }
                for (int k = 0; k < 40 && rig.Board.Particles.SpawnedOf("ice_shard") == shards; k++) rig.Frame(0.01f);
                Assert.AreEqual(5, rig.Board.Particles.SpawnedOf("ice_shard") - shards, "5 shards");
                Assert.Greater(rig.Board.StatusTintStrength(id), 0.5f, "the tint fades from 60 %");
                rig.Frame(0.10f);
                Assert.AreEqual(0.3f, rig.Board.StatusTintStrength(id), 0.02f, "half at 0.10 s");
                rig.Frame(0.10f);
                Assert.AreEqual(0f, rig.Board.StatusTintStrength(id), 1e-4f, "0 at 0.20 s");
            }
            Assert.IsTrue(removed, "premise: icebound wore off");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-30 AC-01: a sleeping wild seen at the floor arrival sync has one "z" in that frame and never more than 2 over 2.0 s.</summary>
        [Test]
        public void P30_AC01_SleepZ()
        {
            FxRig rig = FxRig.Start(Room(null, null, WildAiState.Sleeping));
            int id = WildId(rig);
            Assert.AreEqual(1, rig.Board.SleepZCount(id), "a z at the sync");
            int most = 0;
            for (int i = 0; i < 40; i++)
            {
                rig.Frame(0.05f);
                most = Math.Max(most, rig.Board.SleepZCount(id));
            }
            Assert.AreEqual(BoardView.MaxZ, most, "at most two");
        }

        /// <summary>P-30 AC-02: a sleeping wild woken (Sleeping → Hunting, here by a hit) → "!" overshoots at 0.075 s, is 1.0 at
        /// 0.15 s, shows at 0.95 s and is gone at 1.10 s; its "z" go in the same frame.</summary>
        [Test]
        public void P30_AC02_AlertIcon()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3).Moves("spark_flick");
                b.Put("clodpup", 3, Side.Wild, 5, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Sleeping).Next(100);
                b.Roll(100);   // the variance (a sleeper is always hit)
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int id = WildId(rig);
            Assert.AreEqual(1, rig.Board.SleepZCount(id), "premise: asleep with a z");
            rig.Submit(Command.UseMove(1, new Pos(5, 3)));
            Assert.IsNotNull(FxRig.First<AiStateChangedEvent>(rig.Session.LastResult, e => e.Id == id && e.To == WildAiState.Hunting),
                "premise: woken");
            for (int i = 0; i < 200 && rig.Board.EmoShown(id) != EmoKind.Alert; i++) rig.Frame(0.005f);
            Assert.AreEqual(EmoKind.Alert, rig.Board.EmoShown(id), "\"!\" shows");
            Assert.AreEqual(0, rig.Board.SleepZCount(id), "the z went in the same frame");
            rig.Frame(0.075f);
            Assert.Greater(rig.Board.EmoScale(id), 1f, "overshoot at 0.075 s");
            rig.Frame(0.075f);
            Assert.AreEqual(1f, rig.Board.EmoScale(id), 1e-3f, "1.0 at 0.15 s");
            rig.Frame(0.80f);
            Assert.AreEqual(EmoKind.Alert, rig.Board.EmoShown(id), "shown at 0.95 s");
            Assert.Greater(rig.Board.EmoAlpha(id), 0f);
            rig.Frame(0.15f);
            Assert.AreEqual(EmoKind.None, rig.Board.EmoShown(id), "gone at 1.10 s");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-30 AC-03: "?" — an alarm's shown wild (경보로 살핌, the same icon) shows "?" for 1.10 s, with no sound of its own (the alarm
        /// row's sfx_alarm only, no sfx_alert).
        /// </summary>
        [Test]
        public void P30_AC03_LostIcon()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                b.Trap("trap_alarm", 3, 3, false);
                b.Put("clodpup", 3, Side.Wild, 6, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Wandering).Next(100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int id = WildId(rig);
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.D);
            Assert.IsNotNull(FxRig.First<AlarmRaisedEvent>(rig.Session.LastResult), "premise: the alarm");
            for (int i = 0; i < 100 && rig.Board.EmoShown(id) != EmoKind.Lost; i++) rig.Frame(0.01f);
            Assert.AreEqual(EmoKind.Lost, rig.Board.EmoShown(id), "\"?\"");
            rig.Frame(1.05f);
            Assert.AreEqual(EmoKind.Lost, rig.Board.EmoShown(id), "still shown at 1.05 s");
            rig.Frame(0.06f);
            Assert.AreEqual(EmoKind.None, rig.Board.EmoShown(id), "gone at 1.11 s");
            Assert.AreEqual(0, rig.RequestsOf("sfx_alert", req0), "no alert sound for \"?\"");
            Assert.AreEqual(1, rig.RequestsOf("sfx_alarm", req0), "the alarm's own sound");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-30 AC-03 mapping: Hunting → Investigating (the hero stepped out of sight) shows "?" on the wild while the board still
        /// shows it, with no sound request for it.</summary>
        [Test]
        public void P30_AC03_LostTrackShowsQuestionMark()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Wall((4, 2), (4, 3), (4, 4), (4, 5));   // a wall with a gap at (4, 1)
                b.Hero("sparknut", 5, 4, 1);
                b.Put("clodpup", 3, Side.Wild, 2, 4).Stats(200, null, null, null).Moves().Hunting(4, 1).Next(0.5);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int id = WildId(rig);
            Assert.IsTrue(rig.Board.IsCreatureShown(id), "premise: shown");
            int req0 = rig.Sound.Requests.Count;
            bool lost = false;
            rig.Player.EventStarted += e =>
            {
                if (e is AiStateChangedEvent ai && ai.Id == id && ai.From == WildAiState.Hunting) lost = true;
            };
            EmoKind seen = EmoKind.None;
            rig.Press(GameKey.D);   // east, behind the wall
            Assert.IsNotNull(FxRig.First<AiStateChangedEvent>(rig.Session.LastResult, e => e.Id == id && e.To == WildAiState.Investigating),
                "premise: it lost track: " + string.Join(", ", rig.Session.LastResult.Events) + " hero " + rig.Session.World.Hero.Pos
                + " visible " + rig.Session.World.IsPartyVisible(new Pos(2, 4)));
            seen = rig.Board.EmoShown(id);
            for (int i = 0; i < 40 && seen != EmoKind.Lost && rig.Board.IsCreatureShown(id); i++)
            {
                rig.Frame(0.005f);
                seen = rig.Board.EmoShown(id);
            }
            Assert.IsTrue(lost, "premise: the event was played");
            Assert.AreEqual(EmoKind.Lost, seen, "\"?\" while it is still drawn");
            Assert.AreEqual(0, rig.RequestsOf("sfx_alert", req0));
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-30 AC-04: while the hero rests a "z" rises over it; after the frame the rest ended no new "z" comes and the
        /// remaining ones are gone within 0.20 s.</summary>
        [Test]
        public void P30_AC04_RestZ()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3).Hp(10);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int hero = rig.Session.World.Hero.Id;
            Assert.AreEqual(0, rig.Board.SleepZCount(hero), "premise: no z");
            rig.Press(GameKey.Z);
            Assert.AreEqual(CommandKind.Rest, rig.Issued[rig.Issued.Count - 1].Kind, "premise: rest");
            int most = 0;
            for (int i = 0; i < 2000 && (rig.App.IsPlaying || rig.Session.State == SessionState.AutoActive || rig.App.Services.Router.AutoPhase); i++)
            {
                rig.Frame(0.05f);
                if (rig.Board.HeroResting) most = Math.Max(most, rig.Board.SleepZCount(hero));
            }
            Assert.GreaterOrEqual(most, 1, "a z while resting");
            Assert.IsFalse(rig.Board.HeroResting, "the rest ended");
            int left = rig.Board.SleepZCount(hero);
            for (int i = 0; i < 4; i++)
            {
                rig.Frame(0.05f);
                Assert.LessOrEqual(rig.Board.SleepZCount(hero), left, "no new z");
            }
            Assert.AreEqual(0, rig.Board.SleepZCount(hero), "gone 0.20 s after");
            // §4 with the router's Continue steps: the bare session rests the same way to its end.
            GameSession bare = Scenario(rig.Db).Build();
            bare.Submit(Command.Rest());
            for (int i = 0; i < 10000 && bare.State == SessionState.AutoActive; i++) bare.Continue();
            Assert.AreEqual(bare.Fingerprint(), rig.Session.Fingerprint(), "the presentation did not change the rules");
        }
    }
}
