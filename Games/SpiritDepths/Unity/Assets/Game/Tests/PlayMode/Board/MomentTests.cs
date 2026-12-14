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
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>SPIRITDEPTHS-064 (WP4) P-32 transforms, P-33 growth, the P-12 flashes and P-22 small notifies of those moments.</summary>
    public class MomentTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>Frames of <paramref name="dt"/> until the playing clip is of <paramref name="kind"/> (or <paramref name="max"/> frames).</summary>
        private static Clip RunTo(FxRig rig, string kind, float dt = 0.001f, int max = 3000)
        {
            for (int i = 0; i < max; i++)
            {
                if (rig.Player.Current != null && rig.Player.Current.Kind == kind) return rig.Player.Current;
                rig.Frame(dt);
            }
            return rig.Player.Current != null && rig.Player.Current.Kind == kind ? rig.Player.Current : null;
        }

        /// <summary>To clip time <paramref name="t"/> of the playing clip (one frame).</summary>
        private static void To(FxRig rig, float t) => rig.Frame(Math.Max(0f, t - rig.Player.ClipTime));

        private static int Find(FxRig rig, Side side)
        {
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == side) return c.Id;
            }
            return 0;
        }

        /// <summary>P-32 AC-01: a shown creature steps on a warp trap → its body is at alpha 0.5 at 0.075 s, the clip ends at 0.15 s and
        /// the arrival is at alpha 1 at 0.45 s (0.30 s fade in). Wilds never trigger traps (Core: WildBrain "walk over traps without
        /// triggering them"), so the shown creature is the hero here.</summary>
        [Test]
        public void P32_AC01_TeleportOutAndIn()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                b.Trap("trap_warp", 3, 3, true);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int id = rig.Session.World.Hero.Id;
            rig.Press(GameKey.D);
            CreatureMovedEvent warp = FxRig.First<CreatureMovedEvent>(rig.Session.LastResult, e => e.Id == id && e.How == MoveKind.Teleport);
            Assert.IsNotNull(warp, "premise: warped");
            Clip clip = RunTo(rig, "teleport");
            Assert.IsNotNull(clip, "a teleport clip");
            Assert.AreEqual(0.15f, clip.Seconds, 1e-4f);
            Assert.AreEqual(MorphKind.TeleportOut, rig.Board.MorphOf(id));
            To(rig, 0.075f);
            Assert.AreEqual(0.5f, rig.Board.BodyAlpha(id), 0.02f, "alpha 0.5 at 0.075 s");
            To(rig, 0.149f);
            rig.Frame(0.001f);
            Assert.IsFalse(ReferenceEquals(rig.Player.Current, clip), "the clip ended at 0.15 s");
            Assert.AreEqual(MorphKind.TeleportIn, rig.Board.MorphOf(id), "arriving");
            rig.Frame(0.15f);
            Assert.AreEqual(0.5f, rig.Board.BodyAlpha(id), 0.02f, "half way in at 0.30 s");
            rig.Frame(0.15f);
            Assert.AreEqual(1f, rig.Board.BodyAlpha(id), 1e-4f, "alpha 1 at 0.45 s");
            rig.Settle();
            Assert.AreEqual(BoardView.CellCenter(warp.To).x, rig.Board.SpriteCenter(id).x, 0.01f, "on the arrival cell");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-12 (064): the hero's teleport flashes #B08AF0 0.25 / 0.40.</summary>
        [Test]
        public void P12_HeroTeleportFlash()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                b.Trap("trap_warp", 3, 3, true);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            ScreenFlash flash = rig.App.Services.Flash;
            rig.Press(GameKey.D);
            Assert.IsNotNull(FxRig.First<CreatureMovedEvent>(rig.Session.LastResult, e => e.How == MoveKind.Teleport), "premise: warped");
            Assert.IsNotNull(RunTo(rig, "teleport"), "a teleport clip");
            Assert.AreEqual(new Color32(0xB0, 0x8A, 0xF0, 255), (Color32)flash.Color);
            Assert.AreEqual(0.25f, flash.Alpha, 0.01f, "peak 0.25");
            rig.Frame(0.20f);
            Assert.AreEqual(0.25f / 2f, flash.Alpha, 0.01f, "half at 0.20 s of 0.40");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-32 AC-02: the hero revived by the lamp — one 0.90 s revive clip (faint 0.30 + revive 0.60), busy all along, no
        /// fading body and no souls, the gold flash peaks at 0.35.</summary>
        [Test]
        public void P32_AC02_LampRevive()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Bag("revival_lamp", 1).Roll(1, 100);
                b.Hero("sparknut", 5, 2, 3).Hp(1);
                b.Put("clodpup", 3, Side.Wild, 3, 3).Moves().Ai(WildAiState.Hunting).Next(0.5);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            ScreenFlash flash = rig.App.Services.Flash;
            int souls0 = rig.Board.Particles.SpawnedOf("mote");
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.Space);
            Assert.IsNotNull(FxRig.First<CreatureRevivedEvent>(rig.Session.LastResult), "premise: revived");
            Clip clip = RunTo(rig, "revive");
            Assert.IsNotNull(clip, "a revive clip");
            Assert.AreEqual(0.90f, clip.Seconds, 1e-4f, "0.30 + 0.60");
            Assert.AreEqual(0, rig.RequestsOf("sfx_revive", req0), "no revive sound at the clip start (review W-2)");
            float peak = 0f, reviveAt = -1f;
            bool goldSeen = false;
            for (int i = 0; i < 89; i++)
            {
                rig.Frame(0.01f);
                if (reviveAt < 0f && rig.RequestsOf("sfx_revive", req0) > 0) reviveAt = rig.Player.ClipTime;
                Assert.IsTrue(rig.Player.Busy, "busy at " + (i + 1) * 0.01f);
                Assert.AreEqual(0, rig.Board.GhostCount, "no fading body");
                if (flash.Alpha > 0f && ((Color32)flash.Color).Equals((Color32)FxColors.Gold))
                {
                    goldSeen = true;
                    peak = Math.Max(peak, flash.Alpha);
                }
            }
            Assert.IsTrue(goldSeen, "a gold flash");
            Assert.AreEqual(0.35f, peak, 0.01f, "gold peak 0.35");
            Assert.AreEqual(0.30f, reviveAt, 0.011f, "sfx_revive with the revive at 0.30 s (§9.2 row 16, P-32)");
            Assert.AreEqual(1, rig.RequestsOf("sfx_revive", req0), "once");
            Assert.AreEqual(souls0, rig.Board.Particles.SpawnedOf("mote"), "no souls");
            rig.Settle();
            Assert.IsTrue(rig.Board.IsCreatureShown(rig.Session.World.Hero.Id));
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-32 AC-03: a summon of two → one sfx_summon, both rise over 0.30 s.</summary>
        [Test]
        public void P32_AC03_SummonRises()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                b.Put("moundmother", 8, Side.Wild, 6, 3).Moves("burrow_call").Phase(2).Ai(WildAiState.Hunting).Next(0.5);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.Space);
            var spawned = new List<int>();
            foreach (GameEvent e in rig.Session.LastResult.Events)
            {
                if (e is CreatureSpawnedEvent sp && sp.Reason == SpawnReason.Summon) spawned.Add(sp.Id);
            }
            Assert.AreEqual(2, spawned.Count, "premise: two summoned");
            for (int i = 0; i < 400 && !(rig.Board.IsCreatureShown(spawned[0]) && rig.Board.IsCreatureShown(spawned[1])); i++) rig.Frame(0.001f);
            foreach (int id in spawned)
            {
                Assert.AreEqual(MorphKind.Summon, rig.Board.MorphOf(id), "rising");
                Assert.Less(rig.Board.MorphOffsetAp(id).y, 0, "below its cell");
            }
            rig.Frame(0.15f);
            foreach (int id in spawned) Assert.AreEqual(MorphKind.Summon, rig.Board.MorphOf(id), "still rising at 0.15 s");
            rig.Frame(0.16f);
            foreach (int id in spawned)
            {
                Assert.AreEqual(MorphKind.None, rig.Board.MorphOf(id), "risen at 0.30 s");
                Assert.AreEqual(1f, rig.Board.BodyAlpha(id), 1e-4f);
            }
            Assert.AreEqual(1, rig.RequestsOf("sfx_summon", req0), "one sfx_summon");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-32 AC-04: releasing an ally → its picture is gone 0.90 s later (drawn until then).</summary>
        [Test]
        public void P32_AC04_Release()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                b.Put("clodpup", 3, Side.Ally, 3, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int ally = Find(rig, Side.Ally);
            int req0 = rig.Sound.Requests.Count;
            rig.Submit(Command.Release(ally));
            Assert.IsNotNull(FxRig.First<AllyReleasedEvent>(rig.Session.LastResult), "premise: released");
            Clip clip = RunTo(rig, "release");
            Assert.IsNotNull(clip, "a release clip");
            Assert.AreEqual(0.90f, clip.Seconds, 1e-4f);
            To(rig, 0.85f);
            Assert.IsTrue(rig.Board.IsCreatureShown(ally), "drawn at 0.85 s");
            Assert.Less(rig.Board.BodyAlpha(ally), 0.2f, "fading");
            To(rig, 0.899f);
            rig.Frame(0.002f);
            Assert.IsFalse(rig.Board.IsCreatureShown(ally), "gone at 0.90 s");
            Assert.AreEqual(1, rig.RequestsOf("sfx_release", req0));
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-33 AC-01 / AC-02 / P-22: an evolve clip lasts 1.40 s, the old picture shows at 0.89 s, the new one (white) at
        /// 0.91 s; a D pressed at 0.50 s does not cut it and no command follows (the buffer is dropped); the small notify
        /// "불씨톨 → 화롯다람쥐" queues on the banner.</summary>
        [Test]
        public void P33_AC01_AC02_Evolve()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 9, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int hero = rig.Session.World.Hero.Id;
            string old = rig.Board.ShownPictureKey(hero);
            rig.Settle();
            rig.Frame(1f);
            StepResult r = rig.Outside(s => s.Testing.GiveExp(hero, 400));
            EvolvedEvent ev = FxRig.First<EvolvedEvent>(r);
            Assert.IsNotNull(ev, "premise: evolved");
            Clip clip = RunTo(rig, "evolve");
            Assert.IsNotNull(clip, "an evolve clip");
            Assert.AreEqual(1.40f, clip.Seconds, 1e-4f, "1.40 s");
            To(rig, 0.50f);
            Command lastBefore = rig.App.Services.Router.LastIssued;
            int commands = AppRig.Commands(rig.App);
            rig.Press(GameKey.D);
            Assert.IsTrue(ReferenceEquals(clip, rig.Player.Current), "the clip goes on");
            Assert.IsTrue(rig.App.Services.Router.Buffer.HasValue, "premise: the D waits in the buffer");
            To(rig, 0.89f);
            Assert.AreEqual(old, rig.Board.ShownPictureKey(hero), "the old picture at 0.89 s");
            To(rig, 0.91f);
            Assert.AreNotEqual(old, rig.Board.ShownPictureKey(hero), "the new picture at 0.91 s");
            Assert.IsTrue(rig.Board.IsWhite(hero), "white silhouette");
            To(rig, 1.0f);   // the notify fades in from 0
            bool notified = false;
            foreach (BannerLine line in rig.App.Services.Banner.Lines)
            {
                if (line.Text == "불씨톨 → 화롯다람쥐") notified = true;
            }
            string lines = "";
            foreach (BannerLine line in rig.App.Services.Banner.Lines) lines += "|" + line.Text;
            Assert.IsTrue(notified, "the small notify" + lines);
            To(rig, 1.39f);
            Assert.IsTrue(ReferenceEquals(clip, rig.Player.Current), "still the evolve clip at 1.39 s");
            rig.Settle();
            Assert.IsFalse(rig.App.Services.Router.Buffer.HasValue, "the buffer was dropped (F-027 2)");
            Assert.IsTrue(ReferenceEquals(lastBefore, rig.App.Services.Router.LastIssued), "no command issued after the clip");
            Assert.AreEqual(commands, AppRig.Commands(rig.App), "no command from the key");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-33 AC-03 / P-22: a recruit success — a 0.50 s clip, 6 hearts, the gold flash at 0.25 s is 0.25 × (1 − 0.25/0.60)
        /// and the small notify "새 동료: 진흙강아지".</summary>
        [Test]
        public void P33_AC03_RecruitSuccess()
        {
            FxRig rig = FxRig.Start(Recruit(1));
            int wild = Find(rig, Side.Wild);
            int hearts0 = rig.Board.Particles.SpawnedOf("heart");
            rig.Submit(Command.UseItem(0, TargetRef.Creature(wild)));
            RecruitAttemptedEvent ra = FxRig.First<RecruitAttemptedEvent>(rig.Session.LastResult);
            Assert.IsNotNull(ra, "premise: an attempt");
            Assert.IsTrue(ra.Success, "premise: success");
            Clip clip = RunTo(rig, "recruit");
            Assert.IsNotNull(clip);
            Assert.AreEqual(0.50f, clip.Seconds, 1e-4f, "0.50 s");
            Assert.AreEqual(6, rig.Board.Particles.SpawnedOf("heart") - hearts0, "6 hearts");
            To(rig, 0.25f);
            Assert.AreEqual(0.25f * (1f - 0.25f / 0.60f), rig.App.Services.Flash.Alpha, 0.02f, "gold flash");
            Assert.Greater(rig.Board.RecruitOutlineAlpha(wild), 0f, "the outline pulse");
            string name = rig.Db.TryGetSpecies("clodpup", out SpeciesDef sp) ? sp.Name : "?";
            bool notified = false;
            foreach (BannerLine line in rig.App.Services.Banner.Lines)
            {
                if (line.Text == "새 동료: " + name) notified = true;
            }
            Assert.IsTrue(notified, "the small notify");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-33 recruit failure: a 0.30 s clip, 3 grey puffs and the head shake.</summary>
        [Test]
        public void P33_RecruitFailure()
        {
            FxRig rig = FxRig.Start(Recruit(100));
            int wild = Find(rig, Side.Wild);
            int puffs0 = rig.Board.Particles.SpawnedOf("puff");
            rig.Submit(Command.UseItem(0, TargetRef.Creature(wild)));
            RecruitAttemptedEvent ra = FxRig.First<RecruitAttemptedEvent>(rig.Session.LastResult);
            Assert.IsNotNull(ra, "premise: an attempt");
            Assert.IsFalse(ra.Success, "premise: failure");
            Clip clip = RunTo(rig, "recruit");
            Assert.IsNotNull(clip);
            Assert.AreEqual(0.30f, clip.Seconds, 1e-4f, "0.30 s");
            Assert.AreEqual(3, rig.Board.Particles.SpawnedOf("puff") - puffs0, "3 puffs");
            rig.Frame(0.01f);
            Assert.AreEqual(1, Math.Abs(rig.Board.MorphOffsetAp(wild).x), "±1 ap head shake");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        private static Func<ContentDb, ScenarioBuilder> Recruit(int roll)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Bag("bond_ribbon", 1).Roll(roll);
                b.Hero("sparknut", 5, 2, 3);
                b.Put("clodpup", 3, Side.Wild, 3, 3).Moves().Ai(WildAiState.Sleeping).Next(100);
                return b;
            };
        }

        /// <summary>P-33 AC-04: two levels in one step → one "레벨 업!" and one sfx_level_up.</summary>
        [Test]
        public void P33_AC04_OneLevelUpWordPerStep()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("frostcap", 1, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int hero = rig.Session.World.Hero.Id;
            rig.Settle();
            rig.Frame(1f);
            int req0 = rig.Sound.Requests.Count;
            StepResult r = rig.Outside(s => s.Testing.GiveExp(hero, 60));
            Assert.GreaterOrEqual(FxRig.Count<LeveledUpEvent>(r, e => e.Id == hero), 2, "premise: two levels or more");
            // every "레벨 업!" text ever made over the hero — looked up at each clip start too, since the P-13 cap of four texts per
            // creature can remove it within the same frame (three "+4" and "새 기술!" follow it)
            var words = new HashSet<FloatingText>();
            void Collect()
            {
                foreach (FloatingText t in rig.Board.Text.Items)
                {
                    if (t.CreatureId == hero && t.Text == FloatTexts.LevelUpWord) words.Add(t);
                }
            }
            rig.Player.ClipStarted += _ => Collect();
            for (int i = 0; i < 100; i++)
            {
                rig.Frame(i == 0 ? 0f : 0.01f);
                Collect();
            }
            Assert.AreEqual(1, words.Count, "one word");
            Assert.AreEqual(1, rig.RequestsOf("sfx_level_up", req0), "one sound");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-34 지도 부적 / P-12: the map charm flashes #8FD8FF 0.20 / 0.60.</summary>
        [Test]
        public void P12_MapCharmFlash()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.Room(9, 5);
                b.Bag("charm_map", 1);
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            ScreenFlash flash = rig.App.Services.Flash;
            int req0 = rig.Sound.Requests.Count;
            rig.Submit(Command.UseItem(0));
            Assert.IsNotNull(FxRig.First<MapRevealedEvent>(rig.Session.LastResult), "premise: the map");
            for (int i = 0; i < 100 && !(flash.Alpha > 0f && ((Color32)flash.Color).Equals(new Color32(0x8F, 0xD8, 0xFF, 255))); i++) rig.Frame(0.005f);
            Assert.AreEqual(new Color32(0x8F, 0xD8, 0xFF, 255), (Color32)flash.Color);
            Assert.AreEqual(0.20f, flash.Alpha, 0.01f, "peak 0.20");
            Assert.AreEqual(1, rig.RequestsOf("sfx_map_reveal", req0));
            rig.Settle();
            rig.AssertRulesUnchanged();
        }
    }
}
