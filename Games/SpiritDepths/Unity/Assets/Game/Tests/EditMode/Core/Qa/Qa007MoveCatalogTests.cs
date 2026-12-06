using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 007: every one of the 31 moves of the real data (CONTENT §3) — data matches the spec table, each is usable without
    /// exception against a valid target of its shape (hero through the session, wild through MoveUse), range edges, the
    /// cooldown window, and the NoTarget / NoMove / OnCooldown rejections of R-008.
    /// </summary>
    public class Qa007MoveCatalogTests
    {
        /// <summary>CONTENT §3 transcription: element, shape, range, power, accuracy (null = "—"), cooldown, effect
        /// ("type:status:turns:chance" / "healPct:30" / "drain:50" / "summon" / "").</summary>
        private static readonly Dictionary<string, (string el, MoveShape shape, int range, int p, int? acc, int cd, string fx)> Spec =
            new Dictionary<string, (string, MoveShape, int, int, int?, int, string)>
            {
                ["bump"] = ("plain", MoveShape.Melee, 1, 4, 90, 0, ""),
                ["spark_flick"] = ("fire", MoveShape.Bolt, 4, 6, 90, 2, ""),
                ["cinder_nip"] = ("fire", MoveShape.Melee, 1, 9, 95, 3, "status:burn:3:30"),
                ["hearth_glow"] = ("fire", MoveShape.Self, 0, 0, null, 12, "selfStatus:empowered:5"),
                ["ash_wave"] = ("fire", MoveShape.Burst, 1, 10, 85, 6, "status:burn:3:20"),
                ["bonfire_lance"] = ("fire", MoveShape.Beam, 5, 16, 85, 8, "status:burn:3:30"),
                ["splash_shot"] = ("water", MoveShape.Bolt, 4, 6, 95, 2, ""),
                ["drench"] = ("water", MoveShape.Bolt, 3, 5, 100, 4, "status:soaked:4:100"),
                ["spring_mend"] = ("water", MoveShape.Ally, 3, 0, null, 10, "healPct:30"),
                ["ripple_ring"] = ("water", MoveShape.Burst, 1, 9, 90, 6, "status:soaked:4:30"),
                ["geyser"] = ("water", MoveShape.Beam, 5, 16, 85, 8, ""),
                ["frost_flick"] = ("ice", MoveShape.Bolt, 2, 7, 95, 2, ""),
                ["frost_snare"] = ("ice", MoveShape.Bolt, 4, 3, 90, 5, "status:icebound:3:100"),
                ["snow_lull"] = ("ice", MoveShape.Burst, 1, 0, 75, 12, "status:asleep:4:100"),
                ["warmth_steal"] = ("ice", MoveShape.Melee, 1, 9, 95, 5, "drain:50"),
                ["hail_burst"] = ("ice", MoveShape.Burst, 1, 15, 85, 8, ""),
                ["snow_quilt"] = ("ice", MoveShape.Self, 0, 0, null, 15, "selfStatus:regrowth:6"),
                ["mud_toss"] = ("earth", MoveShape.Bolt, 4, 6, 90, 2, "status:slowed:3:20"),
                ["clay_shell"] = ("earth", MoveShape.Self, 0, 0, null, 10, "selfStatus:guarded:5"),
                ["sludge_snare"] = ("earth", MoveShape.Bolt, 4, 4, 95, 6, "status:slowed:4:100"),
                ["quake_stomp"] = ("earth", MoveShape.Burst, 1, 11, 90, 6, ""),
                ["boulder_ram"] = ("earth", MoveShape.Melee, 1, 14, 85, 5, ""),
                ["zap_shot"] = ("electric", MoveShape.Bolt, 5, 6, 95, 2, ""),
                ["static_tap"] = ("electric", MoveShape.Melee, 1, 8, 90, 4, "status:dazed:2:25"),
                ["quick_current"] = ("electric", MoveShape.Self, 0, 0, null, 14, "selfStatus:hasted:5"),
                ["bolt_line"] = ("electric", MoveShape.Beam, 6, 11, 90, 6, ""),
                ["crackle_ring"] = ("electric", MoveShape.Burst, 2, 13, 85, 9, "status:dazed:2:30"),
                ["mound_quake"] = ("earth", MoveShape.Burst, 2, 12, 90, 5, ""),
                ["burrow_call"] = ("earth", MoveShape.Summon, 0, 0, null, 15, "summon"),
                ["bell_storm"] = ("electric", MoveShape.Burst, 3, 14, 85, 6, "status:dazed:1:40"),
                ["molten_rain"] = ("fire", MoveShape.Beam, 7, 18, 85, 5, "status:burn:3:50"),
            };

        private static string Fx(MoveDef m)
        {
            if (m.Effects.Count == 0) return "";
            Assert.AreEqual(1, m.Effects.Count, m.Id + " has one effect in the spec");
            MoveEffectDef e = m.Effects[0];
            switch (e.Type)
            {
                case "status": return "status:" + e.StatusId + ":" + e.Turns + ":" + e.ChancePct;
                case "selfStatus": return "selfStatus:" + e.StatusId + ":" + e.Turns + (e.ChancePct.HasValue ? ":" + e.ChancePct : "");
                case "healPct": return "healPct:" + e.Pct + (e.ChancePct.HasValue ? ":" + e.ChancePct : "");
                case "drain": return "drain:" + e.Pct + (e.ChancePct.HasValue ? ":" + e.ChancePct : "");
                default: return e.Type;
            }
        }

        [Test]
        public void Content3_All31MovesMatchTheSpecTable()
        {
            Assert.AreEqual(31, Qa007.Db.MoveList.Count);
            foreach (MoveDef m in Qa007.Db.MoveList)
            {
                Assert.IsTrue(Spec.ContainsKey(m.Id), "unexpected move " + m.Id);
                var s = Spec[m.Id];
                Assert.AreEqual(s.el, m.ElementId, m.Id + " element");
                Assert.AreEqual(s.shape, m.Shape, m.Id + " shape");
                if (s.shape != MoveShape.Self && s.shape != MoveShape.Summon) Assert.AreEqual(s.range, m.Range, m.Id + " range");
                Assert.AreEqual(s.p, m.Power, m.Id + " power");
                Assert.AreEqual(s.acc, m.Accuracy, m.Id + " accuracy");
                Assert.AreEqual(s.cd, m.Cooldown, m.Id + " cooldown");
                Assert.AreEqual(s.fx, Fx(m), m.Id + " effect");
            }
        }

        public static IEnumerable<string> AllMoveIds()
        {
            foreach (string id in Spec.Keys) yield return id;
        }

        /// <summary>Puts a valid target for <paramref name="m"/> around a user at (8,8) in a 15×15 room. Returns the aim cell.</summary>
        private static Pos? Arrange(ScenarioBuilder b, MoveDef m, bool heroUser, out PutSpec user, out PutSpec other, int distance = -1)
        {
            int d = distance >= 0 ? distance : (m.Shape == MoveShape.Melee ? 1 : m.Range);
            if (heroUser)
            {
                user = b.Hero("sparknut", 5, 8, 8).Moves(m.Id).Stats(500, null, null, null);
                if (m.Shape == MoveShape.Ally)
                {
                    other = b.Put("puddlit", 3, Side.Ally, 8 + d, 8).Hp(1);
                    return new Pos(8 + d, 8);
                }
                other = b.Put("clodpup", 3, Side.Wild, 8 + d, 8 - (d > 0 ? d : 1)).Stats(500, null, null, null);
                return m.Shape == MoveShape.Self || m.Shape == MoveShape.Burst || m.Shape == MoveShape.Summon
                    ? (Pos?)null
                    : new Pos(8 + d, 8 - (d > 0 ? d : 1));
            }
            other = b.Hero("puddlit", 5, 8 + (d > 0 ? d : 1), 8).Stats(500, null, null, null);
            user = b.Put("clodpup", 5, Side.Wild, 8, 8).Moves(m.Id).Stats(500, null, null, null);
            if (m.Shape == MoveShape.Self || m.Shape == MoveShape.Burst || m.Shape == MoveShape.Summon || m.Shape == MoveShape.Ally) return null;
            return new Pos(8 + d, 8);
        }

        [TestCaseSource(nameof(AllMoveIds))]
        public void R008_EveryMoveIsUsableByTheHeroAgainstAValidTarget(string id)
        {
            MoveDef m = Qa007.Db.Move(id);
            if (m.IsBump) Assert.Pass("bump is used through Move (covered in the fuzz)");
            for (uint seed = 1; seed <= 12; seed++)
            {
                ScenarioBuilder b = Qa007.Builder();
                b.Room(15, 15).Seed(seed);
                Pos? aim = Arrange(b, m, true, out PutSpec user, out PutSpec other);
                GameSession s = b.Build();
                World w = s.World;
                RejectReason v = MoveUse.Validate(w, w.Get(user.Id), 1, aim);
                if (m.Shape == MoveShape.Summon)
                {
                    // D-2 (ratified, DECISIONS 2026-12-06): the summon effect is registered by P10 — NotSupported until then.
                    Assert.AreEqual(RejectReason.NotSupported, v);
                    StepResult rej = s.Submit(Command.UseMove(1, aim));
                    Assert.IsFalse(rej.Accepted);
                    Assert.AreEqual(RejectReason.NotSupported, rej.Reject);
                    return;
                }
                Assert.AreEqual(RejectReason.None, v, id + " validate");
                StepResult r = s.Submit(Command.UseMove(1, aim));
                Assert.IsTrue(r.Accepted, id + " accepted");
                List<MoveUsedEvent> used = Qa007.Of<MoveUsedEvent>(r.Events);
                Assert.AreEqual(1, used.Count);
                Assert.AreEqual(id, used[0].MoveId);
                List<AttackResolvedEvent> ar = Qa007.Of<AttackResolvedEvent>(r.Events);
                bool attack = m.Shape == MoveShape.Melee || m.Shape == MoveShape.Bolt || m.Shape == MoveShape.Beam || m.Shape == MoveShape.Burst;
                Assert.AreEqual(attack ? 1 : 0, ar.Count, id + " AttackResolved count (D-1: none for self/ally)");
                if (attack) Assert.AreEqual(other.Id, ar[0].TargetId);
                // 1.0 × speed multipliers; quick_current's own action already runs hasted (R-009 [t0, t0+d) includes t0)
                Assert.AreEqual(new GameTime(id == "quick_current" ? 2 : 4), w.Get(user.Id).NextTime, id + " action cost");
                Assert.AreEqual(GameTime.FromTurns(m.Cooldown), w.Get(user.Id).CooldownReadyAt(id), id + " ready at t + N");
                Assert.AreEqual(0, w.PendingFaints.Count);
                if (m.Shape == MoveShape.Self)
                    Assert.IsTrue(w.Get(user.Id).HasStatus(m.Effects[0].StatusId), id + " self status");
                if (m.Shape == MoveShape.Ally)
                    Assert.AreEqual(1 + System.Math.Max(1, w.Get(other.Id).MaxHp * 30 / 100), w.Get(other.Id).Hp, "spring_mend heals floor(max × 30/100)");
            }
        }

        [TestCaseSource(nameof(AllMoveIds))]
        public void R008_EveryMoveIsUsableByAWildWithoutException(string id)
        {
            MoveDef m = Qa007.Db.Move(id);
            for (uint seed = 1; seed <= 12; seed++)
            {
                ScenarioBuilder b = Qa007.Builder();
                b.Room(15, 15).Seed(seed);
                Pos? aim = Arrange(b, m, false, out PutSpec user, out PutSpec hero);
                World w = b.Build().World;
                Creature u = w.Get(user.Id);
                RejectReason v = MoveUse.ValidateMove(w, u, id, aim);
                if (m.Shape == MoveShape.Summon)
                {
                    Assert.AreEqual(RejectReason.NotSupported, v, "D-2 until P10");
                    Assert.DoesNotThrow(() => MoveUse.Execute(w, u, id, aim), "an unregistered effect is skipped, not thrown");
                    continue;
                }
                Assert.AreEqual(RejectReason.None, v, id);
                Assert.DoesNotThrow(() => MoveUse.Execute(w, u, id, aim));
                Assert.AreEqual(GameTime.FromTurns(m.Cooldown), u.CooldownReadyAt(id));
                Assert.AreEqual(m.Cooldown > 0 ? RejectReason.OnCooldown : RejectReason.None, MoveUse.ValidateMove(w, u, id, aim), id + " cooldown after use");
                if (m.Shape == MoveShape.Ally) Assert.AreEqual(u.MaxHp, u.Hp, "a wild's ally move targets itself");
            }
        }

        [TestCaseSource(nameof(AllMoveIds))]
        public void R008_CooldownWindowThroughTheSession(string id)
        {
            MoveDef m = Qa007.Db.Move(id);
            if (m.IsBump || m.Shape == MoveShape.Summon || m.Cooldown == 0) Assert.Pass("no cooldown window to test");
            ScenarioBuilder b = Qa007.Builder();
            b.Room(15, 15);
            Pos? aim = Arrange(b, m, true, out PutSpec user, out _);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.UseMove(1, aim)).Accepted);
            s.Testing.WaitUntil(m.Cooldown - 1);
            Assert.AreEqual(GameTime.FromTurns(m.Cooldown - 1), s.World.Now);
            string fp = s.Fingerprint();
            StepResult rej = s.Submit(Command.UseMove(1, aim));
            Assert.IsFalse(rej.Accepted);
            Assert.AreEqual(RejectReason.OnCooldown, rej.Reject, id + " at t + N − 1");
            Assert.AreEqual(fp, s.Fingerprint(), "a rejection changes nothing");
            s.Submit(Command.Wait());
            Assert.AreEqual(GameTime.FromTurns(m.Cooldown), s.World.Now);
            if (m.Shape == MoveShape.Ally) s.Testing.SetHp(s.World.Allies[0].Id, 1);
            Assert.IsTrue(s.Submit(Command.UseMove(1, aim)).Accepted, id + " usable again at t + N");
        }

        [TestCaseSource(nameof(AllMoveIds))]
        public void R008_RangeEdgesAndTargetRules(string id)
        {
            MoveDef m = Qa007.Db.Move(id);
            if (m.Shape == MoveShape.Self || m.Shape == MoveShape.Summon || m.IsBump) Assert.Pass("no target");
            int far = (m.Shape == MoveShape.Melee ? 1 : m.Range) + 1;
            // one beyond the range (orthogonal and diagonal): NoTarget
            foreach (bool diagonal in new[] { false, true })
            {
                ScenarioBuilder b = Qa007.Builder();
                b.Room(19, 19);
                PutSpec hero = b.Hero("sparknut", 5, 9, 9).Moves(id);
                Pos cell = diagonal ? new Pos(9 - far, 9 - far) : new Pos(9, 9 + far);
                if (m.Shape == MoveShape.Ally) b.Put("puddlit", 1, Side.Ally, cell.X, cell.Y);
                else b.Put("clodpup", 1, Side.Wild, cell.X, cell.Y);
                GameSession s = b.Build();
                if (m.Shape == MoveShape.Burst)
                {
                    // a burst needs no target: allowed, nobody hit, the cooldown and 1.0 are spent (R-008)
                    StepResult r = s.Submit(Command.UseMove(1));
                    Assert.IsTrue(r.Accepted);
                    Assert.AreEqual(0, Qa007.Of<AttackResolvedEvent>(r.Events).Count, id + " hits nobody at distance " + far);
                    Assert.AreEqual(GameTime.FromTurns(m.Cooldown), s.World.Hero.CooldownReadyAt(id));
                    continue;
                }
                if (m.Shape == MoveShape.Ally)
                {
                    // out of range → NoTarget (R-008 아군(R))
                    AssertRejected(s, Command.UseMove(1, cell), RejectReason.NoTarget);
                    continue;
                }
                AssertRejected(s, Command.UseMove(1, cell), RejectReason.NoTarget);
                AssertRejected(s, Command.UseMove(1, s.World.Hero.Pos), RejectReason.NoTarget);
                AssertRejected(s, Command.UseMove(1), RejectReason.NoTarget);
                AssertRejected(s, Command.UseMove(1, new Pos(10, 10)), RejectReason.NoTarget); // in range, nothing to hit
                AssertRejected(s, Command.UseMove(2, cell), RejectReason.NoMove);
                AssertRejected(s, Command.UseMove(0, cell), RejectReason.NoMove);
                AssertRejected(s, Command.UseMove(4, cell), RejectReason.NoMove);
            }
        }

        [Test]
        public void R008_BoltStopsAtWallsAndClosedDoorsPassesAlliesAndGrass()
        {
            // wall between → NoTarget
            ScenarioBuilder b = Qa007.Builder();
            b.Room(9, 9).Wall((3, 1));
            b.Hero("sparknut", 1, 1, 1).Moves("spark_flick");
            b.Put("clodpup", 1, Side.Wild, 4, 1);
            GameSession s = b.Build();
            AssertRejected(s, Command.UseMove(1, new Pos(4, 1)), RejectReason.NoTarget);

            // closed door between (nobody on it) → NoTarget; tall grass does not stop the line
            b = Qa007.Builder();
            b.Room(9, 9).Door((3, 1)).Grass((3, 3));
            b.Hero("sparknut", 1, 1, 1).Moves("spark_flick");
            b.Put("clodpup", 1, Side.Wild, 4, 1);
            PutSpec behindGrass = b.Put("clodpup", 1, Side.Wild, 4, 4).Stats(99, null, null, null);
            b.Roll(1, 100);
            s = b.Build();
            AssertRejected(s, Command.UseMove(1, new Pos(4, 1)), RejectReason.NoTarget);
            StepResult r = s.Submit(Command.UseMove(1, new Pos(4, 4)));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(behindGrass.Id, Qa007.Of<AttackResolvedEvent>(r.Events)[0].TargetId);

            // an ally on the line is passed (not hostile); the wild behind it is hit
            b = Qa007.Builder();
            b.Room(9, 9);
            b.Hero("sparknut", 1, 1, 1).Moves("spark_flick");
            b.Put("puddlit", 1, Side.Ally, 2, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 1).Stats(99, null, null, null);
            b.Roll(1, 100);
            s = b.Build();
            r = s.Submit(Command.UseMove(1, new Pos(4, 1)));
            Assert.IsTrue(r.Accepted);
            List<AttackResolvedEvent> ar = Qa007.Of<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, ar.Count);
            Assert.AreEqual(wild.Id, ar[0].TargetId);
        }

        [Test]
        public void R008_BeamHitsEveryHostileUpToItsRangeBeyondTheAimedCell()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(12, 5);
            b.Hero("wellfawn", 13, 1, 1).Moves("geyser");
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 3, 1).Stats(99, null, null, null);
            b.Put("puddlit", 1, Side.Ally, 4, 1);
            PutSpec c = b.Put("clodpup", 1, Side.Wild, 6, 1).Stats(99, null, null, null);  // distance 5 = R
            b.Put("clodpup", 1, Side.Wild, 7, 1).Stats(99, null, null, null);               // distance 6 > R
            b.Roll(1, 100, 1, 100);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(2, 1))); // aimed one cell away, the beam continues to R
            List<AttackResolvedEvent> ar = Qa007.Of<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(2, ar.Count);
            Assert.AreEqual(a.Id, ar[0].TargetId);
            Assert.AreEqual(c.Id, ar[1].TargetId);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void R008_BurstNeedsSightAndHitsOnlyHostiles()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(9, 9).Wall((4, 3), (4, 4), (4, 5), (3, 5), (5, 5));
            b.Hero("stormjelly", 12, 5, 4).Moves("crackle_ring");
            PutSpec seen = b.Put("clodpup", 1, Side.Wild, 6, 5).Stats(99, null, null, null);
            b.Put("clodpup", 1, Side.Wild, 3, 4).Stats(99, null, null, null); // behind the wall column
            b.Put("puddlit", 1, Side.Ally, 6, 4);
            b.Roll(1, 100, 100);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1));
            List<AttackResolvedEvent> ar = Qa007.Of<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, ar.Count, "the wild behind the wall and the ally are not targets");
            Assert.AreEqual(seen.Id, ar[0].TargetId);
        }

        private static void AssertRejected(GameSession s, Command c, RejectReason reason)
        {
            string before = s.Fingerprint();
            StepResult r = s.Submit(c);
            Assert.IsFalse(r.Accepted, c + " accepted");
            Assert.AreEqual(reason, r.Reject, c.ToString());
            Assert.AreEqual(before, s.Fingerprint(), c + ": a rejection changes nothing");
        }
    }
}
