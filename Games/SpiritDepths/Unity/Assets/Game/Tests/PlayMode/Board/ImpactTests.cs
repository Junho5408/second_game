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
    /// SPIRITDEPTHS-060 WP2 impact feel: the impact frame (P-08), the white hit flash (P-09), hit sparks (P-10), screen shake (P-11)
    /// and the hero's red hurt flash (P-12). Every test that plays a step ends with the rules-unchanged check (CODING_CONVENTION §4).
    /// </summary>
    public class ImpactTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>Hero sparknut Lv5 at (4,2), a tough clodpup (200 HP, bump only, waits) to the east; hit d100 1, V 100.</summary>
        private static ScenarioBuilder Duel(ContentDb db, params int[] rolls) => Duel(db, 1, rolls);

        private static ScenarioBuilder Duel(ContentDb db, int wildLevel, params int[] rolls)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 4, 2);
            b.Put("clodpup", wildLevel, Side.Wild, 5, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Roll(rolls.Length > 0 ? rolls : new[] { 1, 100, 1, 100 });
            return b;
        }

        /// <summary><see cref="Duel(ContentDb, int[])"/> with the hero above the clodpup: hero (5,1), clodpup (5,2).</summary>
        private static ScenarioBuilder DuelFromAbove(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 5, 1);
            b.Put("clodpup", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100, 1, 100);
            return b;
        }

        private static int WildId(FxRig rig)
        {
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Wild) return c.Id;
            }
            return 0;
        }

        // ------------------------------------------------------------------ P-08

        /// <summary>
        /// P-08 AC-01 + AC-06: the hit sound request, the damage number, the target's white flash and the sparks all start on the frame
        /// the clip time first reaches the impact (0.10 s; fast 0.05 s, clip 0.10 s) — none of them before.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void P08_AC01_AC06_EverythingHappensOnTheImpactFrame(bool fast)
        {
            FxRig rig = FxRig.Start(db => Duel(db), fx => fx.Fast = fast);
            int wild = WildId(rig);
            float impact = fast ? 0.05f : 0.10f, step = fast ? 0.015f : 0.03f;
            int req0 = rig.Sound.Requests.Count, shown0 = rig.Board.Text.Shown, sparks0 = rig.Board.Particles.SpawnedOf("spark");
            rig.Press(GameKey.D);
            Assert.AreEqual("melee", rig.Player.Current?.Kind, "premise: the attack clip");
            Assert.AreEqual(fast ? 0.10f : 0.20f, rig.Player.ClipLength, 1e-4f, "AC-06: the clip length");
            int frames = 0;
            while (rig.Player.ClipTime < impact - 1e-4f)
            {
                Assert.AreEqual(0, rig.RequestsOf("sfx_hit", req0), "no hit sound before the impact (t " + rig.Player.ClipTime + ")");
                Assert.AreEqual(shown0, rig.Board.Text.Shown, "no number before the impact");
                Assert.IsFalse(rig.Board.IsWhite(wild), "no flash before the impact");
                Assert.AreEqual(sparks0, rig.Board.Particles.SpawnedOf("spark"), "no sparks before the impact");
                rig.Frame(step);
                Assert.Less(++frames, 20);
            }
            Assert.AreEqual(1, rig.RequestsOf("sfx_hit", req0), "the hit sound on the impact frame");
            Assert.AreEqual(shown0 + 1, rig.Board.Text.Shown, "the number on the impact frame");
            Assert.IsTrue(rig.Board.IsWhite(wild), "the flash on the impact frame");
            Assert.Greater(rig.Board.Particles.SpawnedOf("spark"), sparks0, "the sparks on the impact frame");
            Assert.Less(rig.Player.ClipTime, impact + step + 1e-4f, "the first frame at or after the impact");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-08 AC-02: an attacker without an attack picture is pulled back 2 ap at 0.05 s, 5 ap towards the target at the
        /// 0.10 s impact and back at 0 at 0.20 s. Diagonal: each axis round(v × 0.707) (−1, +4).</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void P08_AC02_TheLungeCurve(bool diagonal)
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 4, 2);
                b.Put("clodpup", 1, Side.Wild, 5, diagonal ? 1 : 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                b.Roll(1, 100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);   // the no-attack-picture curve, whatever the shipped art has (063)
            int hero = rig.Session.World.Hero.Id;
            rig.Press(diagonal ? GameKey.Num9 : GameKey.D);
            Assert.AreEqual("melee", rig.Player.Current?.Kind, "premise: the attack clip");
            rig.Frame(0.05f);
            Vector2Int back = rig.Board.LungeOffsetAp(hero);
            rig.Frame(0.05f);
            Vector2Int hit = rig.Board.LungeOffsetAp(hero);
            rig.Frame(0.10f);
            Vector2Int end = rig.Board.LungeOffsetAp(hero);
            if (diagonal)
            {
                Assert.AreEqual(new Vector2Int(-1, -1), back, "0.05 s: −2 ap → round(−2 × 0.707) = −1 per axis (towards NE is +x, +y)");
                Assert.AreEqual(new Vector2Int(4, 4), hit, "0.10 s: +5 → +4 per axis");
            }
            else
            {
                Assert.AreEqual(new Vector2Int(-2, 0), back, "0.05 s: pulled back 2 ap");
                Assert.AreEqual(new Vector2Int(5, 0), hit, "0.10 s: 5 ap towards the target");
            }
            Assert.AreEqual(Vector2Int.zero, end, "0.20 s: back at 0");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-08 AC-03: at clip time 0 only the swing is requested, not the hit.</summary>
        [Test]
        public void P08_AC03_OnlyTheSwingAtTheClipStart()
        {
            FxRig rig = FxRig.Start(db => Duel(db));
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.D);
            Assert.AreEqual(0f, rig.Player.ClipTime, 1e-5f, "premise: clip time 0");
            Assert.AreEqual(1, rig.RequestsOf("sfx_swing", req0), "sfx_swing at 0 s");
            Assert.AreEqual(0, rig.RequestsOf("sfx_hit", req0), "no sfx_hit at 0 s");
            rig.Frame(0.10f);
            Assert.AreEqual(1, rig.RequestsOf("sfx_hit", req0), "the hit at the impact");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-08 AC-04: a miss → at 0.10 s the "빗나감" word and sfx_miss, no flash, no sparks; at 0.15 s the target stands
        /// 2 ap to the side of the attack direction (here north / south of an eastward attack).</summary>
        [Test]
        public void P08_AC04_AMissDodges()
        {
            FxRig rig = FxRig.Start(db => Duel(db, 9, 100));   // accuracy 90 + 3 × (5 − 9) = 78 < 100
            int wild = WildId(rig);
            int req0 = rig.Sound.Requests.Count, sparks0 = rig.Board.Particles.SpawnedOf("spark");
            rig.Press(GameKey.D);
            AttackResolvedEvent a = FxRig.First<AttackResolvedEvent>(rig.Session.LastResult);
            Assert.IsFalse(a.Hit, "premise: a miss");
            rig.Frame(0.05f);
            Assert.IsNull(rig.TextOf(wild, FloatTexts.MissWord), "no word before the impact");
            rig.Frame(0.05f);
            FloatingText word = rig.TextOf(wild, FloatTexts.MissWord);
            Assert.IsNotNull(word, "the miss word at 0.10 s");
            Assert.AreEqual(FloatSize.Word, word.Size);
            Assert.AreEqual((Color32)FxColors.Miss, word.Color);
            Assert.AreEqual(1, rig.RequestsOf("sfx_miss", req0), "sfx_miss at 0.10 s");
            Assert.IsFalse(rig.Board.IsWhite(wild), "no flash");
            Assert.AreEqual(sparks0, rig.Board.Particles.SpawnedOf("spark"), "no sparks");
            rig.Frame(0.05f);
            Vector2Int off = rig.Board.EffectOffsetAp(wild);
            Assert.AreEqual(0, off.x, "sideways only");
            Assert.AreEqual(2, Math.Abs(off.y), "2 ap to the side at 0.15 s");
            rig.Settle();
            rig.Frame(0.10f);   // the dodge is an overlay: back 0.07 s after 0.15 s (past the clip end)
            Assert.AreEqual(Vector2Int.zero, rig.Board.EffectOffsetAp(wild), "back in place");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-08 AC-05: a hit that burns (cinder_nip, effect roll 1 ≤ 30) → the status name appears at 0.20 s (impact + 0.10) and its
        /// bottom is at least 2 ap above the top of the same creature's damage number.
        /// </summary>
        [Test]
        public void P08_AC05_TheStatusWordComesAboveTheNumberAtImpactPlus0_10()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Hero("sparknut", 5, 4, 2).Moves("cinder_nip");
                b.Put("clodpup", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                b.Roll(1, 100, 1);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int wild = WildId(rig);
            string burn = rig.Db.Status("burn").Name;
            rig.Press(GameKey.Alpha1);
            rig.Press(GameKey.Alpha1);
            Assert.AreEqual(CommandKind.UseMove, rig.Issued[rig.Issued.Count - 1].Kind, "premise: cinder_nip used");
            Assert.IsNotNull(FxRig.First<StatusAppliedEvent>(rig.Session.LastResult, e => e.Id == wild && e.StatusId == "burn"), "premise: burned");
            AttackResolvedEvent a = FxRig.First<AttackResolvedEvent>(rig.Session.LastResult);
            string number = a.Damage.ToString(System.Globalization.CultureInfo.InvariantCulture);
            rig.Frame(0.10f);
            Assert.IsNotNull(rig.TextOf(wild, number), "the number at the impact");
            rig.Frame(0.05f);
            Assert.IsNull(rig.TextOf(wild, burn), "no status word at 0.15 s");
            rig.Frame(0.05f);
            FloatingText word = rig.TextOf(wild, burn), num = rig.TextOf(wild, number);
            Assert.IsNotNull(word, "the status word at 0.20 s");
            Assert.AreEqual((Color32)FxColors.BadStatus, word.Color);
            Assert.IsNotNull(num, "the number is still there");
            float numTop = num.World.y + rig.Board.Text.HeightAp(num.Size) * FxRig.Ap;
            Assert.GreaterOrEqual(word.World.y, numTop + 2f * FxRig.Ap - 1e-4f, "the word's bottom ≥ the number's top + 2 ap");
            rig.Frame(0.3f);
            word = rig.TextOf(wild, burn);
            num = rig.TextOf(wild, number);
            Assert.GreaterOrEqual(word.World.y, num.World.y + rig.Board.Text.HeightAp(num.Size) * FxRig.Ap + 2f * FxRig.Ap - 1e-4f, "still above later");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ P-09

        /// <summary>P-09 AC-01: a normal hit is white from the impact to 0.04 s after it and back to the picture at 0.06 s — on the
        /// board too (review 060 M-4: <see cref="BoardView.ComposeRegion"/>). The hero bumps from the row above, so the target (the
        /// lower row, P-49) is drawn over the hero's lunge.</summary>
        [Test]
        public void P09_AC01_AWhiteFlashOf0_05s()
        {
            FxRig rig = FxRig.Start(db => DuelFromAbove(db));
            int wild = WildId(rig);
            rig.Press(GameKey.S);
            rig.Frame(0.05f);
            Assert.IsFalse(rig.Board.IsWhite(wild));
            Assert.IsTrue(DrawnAsPicture(rig, wild), "drawn: the picture before the impact");
            rig.Frame(0.05f);
            Assert.IsTrue(rig.Board.IsWhite(wild), "white at the impact");
            Assert.IsTrue(DrawnWhite(rig, wild), "drawn: every opaque pixel #FFFFFF at the impact");
            rig.Frame(0.04f);
            Assert.IsTrue(rig.Board.IsWhite(wild), "white at +0.04 s");
            Assert.IsTrue(DrawnWhite(rig, wild), "drawn: white at +0.04 s");
            rig.Frame(0.02f);
            Assert.IsFalse(rig.Board.IsWhite(wild), "the picture again at +0.06 s");
            Assert.IsTrue(DrawnAsPicture(rig, wild), "drawn: the normal picture at +0.06 s");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-09 AC-02: a strong hit (cinder_nip, fire on the ice frostcap) flashes 0.00–0.05 white, 0.05–0.09 normal,
        /// 0.09–0.14 white after the impact.</summary>
        [Test]
        public void P09_AC02_AStrongHitFlashesTwice()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Hero("sparknut", 5, 5, 1).Moves("cinder_nip");   // above the target: the target is drawn over the hero (P-49)
                b.Put("frostcap", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                b.Roll(1, 100, 100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int wild = WildId(rig);
            rig.Press(GameKey.Alpha1);
            rig.Press(GameKey.Alpha1);
            AttackResolvedEvent a = FxRig.First<AttackResolvedEvent>(rig.Session.LastResult);
            Assert.IsTrue(a.Hit && a.Effectiveness > 100, "premise: a strong hit");
            rig.Frame(0.10f);
            Assert.IsTrue(rig.Board.IsWhite(wild), "+0.00 white");
            Assert.IsTrue(DrawnWhite(rig, wild), "drawn: +0.00 white");
            rig.Frame(0.02f);
            Assert.IsTrue(rig.Board.IsWhite(wild), "+0.02 white");
            rig.Frame(0.05f);
            Assert.IsFalse(rig.Board.IsWhite(wild), "+0.07 the picture");
            Assert.IsTrue(DrawnAsPicture(rig, wild), "drawn: +0.07 the picture");
            rig.Frame(0.04f);
            Assert.IsTrue(rig.Board.IsWhite(wild), "+0.11 white again");
            Assert.IsTrue(DrawnWhite(rig, wild), "drawn: +0.11 white again");
            rig.Frame(0.04f);
            Assert.IsFalse(rig.Board.IsWhite(wild), "+0.15 the picture");
            Assert.IsTrue(DrawnAsPicture(rig, wild), "drawn: +0.15 the picture");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Review 060 M-4: <see cref="BoardView.ComposeRegion"/> (AD-78) of a creature at rest is its picture — every fully opaque
        /// texel of its sprite at its ap position — and, while <see cref="BoardView.Flash"/> runs, the same texels are #FFFFFF.
        /// </summary>
        [Test]
        public void P09_ComposeRegionDrawsTheCreatureAndItsWhiteFlash()
        {
            FxRig rig = FxRig.Start(db => Duel(db));
            int wild = WildId(rig);
            rig.Frame(0f);
            Assert.IsTrue(DrawnAsPicture(rig, wild), "the picture at rest");
            Assert.IsFalse(DrawnWhite(rig, wild), "not white at rest");
            rig.Board.Flash(wild, BoardView.HitFlashSeconds);
            Assert.IsTrue(rig.Board.IsWhite(wild), "premise: flashing");
            Assert.IsTrue(DrawnWhite(rig, wild), "white while flashing");
            Assert.IsFalse(DrawnAsPicture(rig, wild), "not the picture while flashing");
            rig.Frame(0f);   // a flash started between frames is not aged by the next one (fresh)
            Assert.IsTrue(DrawnWhite(rig, wild), "still white");
            rig.Frame(BoardView.HitFlashSeconds + 0.01f);
            Assert.IsTrue(DrawnAsPicture(rig, wild), "the picture after the flash");
        }

        /// <summary>How far (ap) the drawn picture may be off its rest rectangle: the flinch and lunge offsets (P-08).</summary>
        private const int Slack = 2;

        /// <summary>The creature's rest picture rectangle (16×16 ap, centred on <see cref="BoardView.SpriteCenter"/> + its P-49 lift) grown by
        /// <see cref="Slack"/> on every side.</summary>
        private static RectInt PictureArea(BoardView b, int id)
        {
            Vector2 c = b.SpriteCenter(id);
            float lift = b.LiftOf(id);   // P-49: the picture rests 3 ap above its cell's bottom-aligned place
            return new RectInt(Mathf.RoundToInt(c.x * 16f) - 8 - Slack, Mathf.RoundToInt(c.y * 16f + lift) - 8 - Slack, 16 + 2 * Slack, 16 + 2 * Slack);
        }

        /// <summary>
        /// At some offset within <see cref="Slack"/> and facing either way, every fully opaque texel of <paramref name="sprite"/> (16×16)
        /// meets <paramref name="match"/> at its pixel of the composed board. Particles are cleared and the attack target marker
        /// (P-57, drawn over its creature's corners) is hidden first — the next frame shows the marker again.
        /// </summary>
        private static bool DrawnSo(FxRig rig, int id, Sprite sprite, Func<Color32, Color32, bool> match)
        {
            rig.Board.Particles.Clear();
            rig.Board.SetTargetMarker(rig.App.Services.Router.Target.Id, true);
            uint[] tex = SpriteBank.PixelsOf(sprite, out int w, out int h);
            Assert.IsNotNull(tex, "premise: the sprite is readable");
            Assert.AreEqual(16, w, "premise: a 16×16 creature");
            Assert.AreEqual(16, h);
            RectInt area = PictureArea(rig.Board, id);
            Color32[] px = rig.Board.ComposeRegion(area, BoardLayers.Fog);   // under the P-48 light above the fog (066)
            for (int oy = 0; oy <= 2 * Slack; oy++)
            {
                for (int ox = 0; ox <= 2 * Slack; ox++)
                {
                    for (int flip = 0; flip < 2; flip++)
                    {
                        bool all = true;
                        int opaque = 0;
                        for (int ty = 0; ty < h && all; ty++)
                        {
                            for (int tx = 0; tx < w && all; tx++)
                            {
                                Color32 t = SpriteBank.Unpack(tex[ty * w + tx]);
                                if (t.a < 255) continue;
                                opaque++;
                                // texels: top row first; the composition: bottom row first
                                int x = ox + (flip == 1 ? w - 1 - tx : tx), y = oy + h - 1 - ty;
                                if (!match(px[y * area.width + x], t)) all = false;
                            }
                        }
                        if (all && opaque > 0) return true;
                    }
                }
            }
            return false;
        }

        private static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        /// <summary>Drawn white: every opaque texel of the creature's picture is #FFFFFF on the board.</summary>
        private static bool DrawnWhite(FxRig rig, int id) =>
            DrawnSo(rig, id, rig.Board.CreatureSprite(id), (p, t) => Same(p, new Color32(255, 255, 255, 255)));

        /// <summary>Drawn as the picture: the board shows the sprite's own colour at every opaque texel, and they are not all white.</summary>
        private static bool DrawnAsPicture(FxRig rig, int id) =>
            DrawnSo(rig, id, rig.Board.CreatureSprite(id), (p, t) => Same(p, t)) && !DrawnWhite(rig, id);

        // ------------------------------------------------------------------ P-10

        /// <summary>P-10 AC-01 (the formula): 6/24 → 5, 24/24 → 9, 1/100 → 2, 6/24 strong → 8.</summary>
        [Test]
        public void P10_AC01_SparkCounts()
        {
            Assert.AreEqual(5, ParticlePool.HitSparkCount(6, 24, 100));
            Assert.AreEqual(9, ParticlePool.HitSparkCount(24, 24, 100));
            Assert.AreEqual(2, ParticlePool.HitSparkCount(1, 100, 100));
            Assert.AreEqual(8, ParticlePool.HitSparkCount(6, 24, 150));
        }

        /// <summary>P-10 AC-01 (played) + AC-02: a played hit spawns exactly the formula's count of sparks, every first velocity
        /// within ±50° of the attack direction (east here, and north-east for the diagonal).</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void P10_AC01_AC02_PlayedSparksCountAndFan(bool diagonal)
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 4, 2);
                b.Put("clodpup", 1, Side.Wild, 5, diagonal ? 1 : 2).Stats(40, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                b.Roll(1, 100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int wild = WildId(rig);
            int max = rig.Session.World.Get(wild).MaxHp;
            rig.Press(diagonal ? GameKey.Num9 : GameKey.D);
            AttackResolvedEvent a = FxRig.First<AttackResolvedEvent>(rig.Session.LastResult);
            Assert.IsTrue(a.Hit && a.Damage > 0, "premise: a damaging hit");
            int sparks0 = rig.Board.Particles.SpawnedOf("spark");
            rig.Frame(0.10f);
            Assert.AreEqual(ParticlePool.HitSparkCount(a.Damage, max, a.Effectiveness), rig.Board.Particles.SpawnedOf("spark") - sparks0,
                "n = clamp(round(9 √(" + a.Damage + "/" + max + ")), 2, 9)");
            float centre = diagonal ? 45f : 0f;
            int seen = 0;
            foreach (ParticleView p in rig.Board.Particles.Live)
            {
                if (p.Kind != "spark") continue;
                seen++;
                float deg = Mathf.Atan2(p.Velocity.y, p.Velocity.x) * Mathf.Rad2Deg;
                float diff = Mathf.Abs(Mathf.DeltaAngle(centre, deg));
                Assert.LessOrEqual(diff, 50f + 1e-3f, "spark direction " + deg + "° within ±50° of " + centre + "°");
            }
            Assert.Greater(seen, 0);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-10 AC-03: 200 combat particles requested in one frame → at most 96 alive.</summary>
        [Test]
        public void P10_AC03_TheCombatCap()
        {
            FxRig rig = FxRig.Start(db => Duel(db));
            string before = rig.Session.Fingerprint();
            rig.Board.Particles.Burst(ParticleSpec.Spark, Vector2.zero, 200);
            Assert.LessOrEqual(rig.Board.Particles.CombatCount, ParticlePool.CombatCap);
            rig.Frame(0.016f);
            Assert.LessOrEqual(rig.Board.Particles.CombatCount, 96);
            int live = 0;
            foreach (ParticleView p in rig.Board.Particles.Live)
            {
                if (!p.Ambient) live++;
            }
            Assert.LessOrEqual(live, 96);
            Assert.AreEqual(before, rig.Session.Fingerprint());
        }

        /// <summary>
        /// P-10 방울(drip) 1×2 ap, "바닥에서 사라짐" (review 060 L-4): one drip right after its burst is drawn as exactly two board
        /// pixels (ap) of its colour, one above the other (<see cref="BoardView.ComposeRegion"/>); it keeps full alpha while it falls
        /// and is gone once its life — the fall to the floor — ends.
        /// </summary>
        [TestCase("drip")]
        [TestCase("wall_drip")]
        public void P10_DripsAre1x2AndVanishAtTheFloor(string kind)
        {
            ParticleSpec spec = kind == "drip" ? ParticleSpec.Drip : ParticleSpec.WallDrip;
            FxRig rig = FxRig.Start(db => Duel(db));
            string before = rig.Session.Fingerprint();
            rig.Frame(0f);
            rig.Board.Particles.Clear();
            Vector2 at = BoardView.CellCenter(new Pos(2, 1));   // an empty floor cell
            rig.Board.Particles.Burst(spec, at, 1);
            ParticleView v = rig.Board.Particles.Live[0];
            Assert.AreEqual(kind, v.Kind);
            Assert.AreEqual(1, v.SizeAp, "1 ap wide");
            Assert.AreEqual(2, v.HeightAp, "2 ap tall");
            Color32[] px = rig.Board.ComposeRegion(new RectInt(2 * 16, -2 * 16, 16, 16), BoardLayers.Fog);   // under the P-48 light (066)
            var hits = new List<int>();
            for (int i = 0; i < px.Length; i++)
            {
                if (Math.Abs(px[i].r - spec.Color.r) <= 1 && Math.Abs(px[i].g - spec.Color.g) <= 1 && Math.Abs(px[i].b - spec.Color.b) <= 1) hits.Add(i);
            }
            Assert.AreEqual(2, hits.Count, "two ap of the drip colour are drawn");
            Assert.AreEqual(hits[0] % 16, hits[1] % 16, "in one column");
            Assert.AreEqual(1, hits[1] / 16 - hits[0] / 16, "one above the other");
            rig.Frame(0f);   // a burst from test code is fresh: the next frame does not age it
            float life = spec.LifeMax, t = 0f;
            for (; t + 0.05f < life - 0.01f; t += 0.05f)
            {
                rig.Frame(0.05f);
                Assert.AreEqual(1, rig.Board.Particles.CountOf(kind), "falling at " + (t + 0.05f));
                Assert.AreEqual(1f, rig.Board.Particles.Live[0].Alpha, 1e-4f, "full alpha while falling");
                Assert.Less(rig.Board.Particles.Live[0].Position.y, at.y, "it falls");
            }
            rig.Frame(life - t + 0.01f);
            Assert.AreEqual(0, rig.Board.Particles.CountOf(kind), "gone at the floor (end of its fall)");
            Assert.AreEqual(before, rig.Session.Fingerprint());
        }

        /// <summary>P-10 잎(leaf) "옆 10~30 ap/초" (review 060 L-4): every start velocity is within 20° of east or west, both sides
        /// occur, speed 10–30 ap/s.</summary>
        [Test]
        public void P10_LeavesFlySideways()
        {
            FxRig rig = FxRig.Start(db => Duel(db));
            rig.Frame(0f);
            rig.Board.Particles.Clear();
            rig.Board.Particles.Burst(ParticleSpec.Leaf, Vector2.zero, 60);
            int east = 0, west = 0;
            foreach (ParticleView p in rig.Board.Particles.Live)
            {
                float speed = p.Velocity.magnitude;
                Assert.GreaterOrEqual(speed, 10f - 1e-3f);
                Assert.LessOrEqual(speed, 30f + 1e-3f);
                float deg = Mathf.Atan2(p.Velocity.y, Mathf.Abs(p.Velocity.x)) * 180f / Mathf.PI;
                Assert.LessOrEqual(Math.Abs(deg), 20f + 1e-3f, "sideways (±20° of the horizontal)");
                if (p.Velocity.x > 0f) east++;
                else west++;
            }
            Assert.AreEqual(60, east + west);
            Assert.Greater(east, 0, "some fly east");
            Assert.Greater(west, 0, "some fly west");
        }

        // ------------------------------------------------------------------ P-11

        /// <summary>Hero sparknut with mound_quake (burst r2) next to two tough wilds; hit rolls for both.</summary>
        private static ScenarioBuilder Quake(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 5, 4, 2).Moves("mound_quake");
            b.Put("clodpup", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Put("clodpup", 1, Side.Wild, 3, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100, 1, 100);
            return b;
        }

        /// <summary>P-11 AC-01 + AC-03: right after the mound_quake impact |x|, |y| ≤ 3 ap, 0.30 s later ≤ 2 ap, 0.60 s later 0;
        /// the offset is always whole ap.</summary>
        [Test]
        public void P11_AC01_AC03_TheQuakeShake()
        {
            FxRig rig = FxRig.Start(Quake);
            int impacts = 0;
            rig.Player.Impact += c => impacts++;
            rig.Press(GameKey.Alpha1);
            rig.Press(GameKey.Alpha1);
            Assert.AreEqual("burst", rig.Player.Current?.Kind, "premise: the burst clip");
            int frames = 0;
            while (impacts == 0)
            {
                rig.Frame(0.01f);
                Assert.Less(++frames, 100, "the impact came");
            }
            ShakeState shake = rig.Board.Shake;
            Assert.AreEqual(3, shake.Magnitude, "m = 3 at the impact");
            Assert.LessOrEqual(Math.Abs(shake.Offset.x), 3);
            Assert.LessOrEqual(Math.Abs(shake.Offset.y), 3);
            float t = 0f;
            bool moved = shake.Offset != Vector2Int.zero;
            while (t < 0.30f - 1e-4f)
            {
                rig.Frame(0.01f);
                t += 0.01f;
                CameraRig camRig = rig.App.Services.Camera;
                Vector3 cam = camRig.Camera.transform.position;
                float ox = (cam.x - camRig.PixelPosition.x) * BoardView.CellPixels, oy = (cam.y - camRig.PixelPosition.y) * BoardView.CellPixels;
                Assert.AreEqual(Mathf.Round(ox), ox, 1e-3f, "AC-03: whole ap (x)");
                Assert.AreEqual(Mathf.Round(oy), oy, 1e-3f, "AC-03: whole ap (y)");
                Assert.AreEqual(shake.Offset, camRig.ShakeOffset, "the camera adds the shake offset");
                Assert.LessOrEqual(Math.Abs(shake.Offset.x), 3);
                Assert.LessOrEqual(Math.Abs(shake.Offset.y), 3);
                moved |= shake.Offset != Vector2Int.zero;
            }
            Assert.IsTrue(moved, "the camera did shake");
            Assert.LessOrEqual(Math.Abs(shake.Offset.x), 2, "≤ 2 ap after 0.30 s");
            Assert.LessOrEqual(Math.Abs(shake.Offset.y), 2);
            Assert.LessOrEqual(shake.Magnitude, 2);
            rig.Frame(0.30f);
            Assert.AreEqual(Vector2Int.zero, shake.Offset, "0 after 0.60 s");
            Assert.AreEqual(Vector2Int.zero, rig.App.Services.Camera.ShakeOffset);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-11 AC-02: with the screen effects off the offset is always 0 — a boss quake, a strong hurt of the hero
        /// (s ≥ 0.25) and an icebound rejection.</summary>
        [Test]
        public void P11_AC02_OffMeansNoShakeAtAll()
        {
            FxRig rig = FxRig.Start(Quake, fx => fx.ScreenFx = ScreenFxLevel.Off);
            rig.Press(GameKey.Alpha1);
            rig.Press(GameKey.Alpha1);
            int started = rig.Board.Shake.Started;
            for (int i = 0; i < 80; i++)
            {
                rig.Frame(0.01f);
                Assert.AreEqual(Vector2Int.zero, rig.App.Services.Camera.ShakeOffset, "frame " + i);
            }
            Assert.Greater(rig.Board.Shake.Started, 0, "premise: a shake was started (and scaled to 0)");
            rig.Settle();
            rig.AssertRulesUnchanged();

            FxRig hurt = FxRig.Start(db => Hurt(db, 0), fx => fx.ScreenFx = ScreenFxLevel.Off);
            hurt.Session.Testing.SetHp(hurt.Session.World.Hero.Id, hurt.Session.World.Hero.MaxHp);
            hurt.Session.Testing.ApplyAt(0, hurt.Session.World.Hero.Id, "icebound", 3);
            hurt.Press(GameKey.Space);
            for (int i = 0; i < 60; i++)
            {
                hurt.Frame(0.01f);
                Assert.AreEqual(Vector2Int.zero, hurt.App.Services.Camera.ShakeOffset);
            }
            hurt.Settle();
            hurt.Press(GameKey.D);
            Assert.AreEqual(RejectReason.Icebound, hurt.Session.LastResult.Reject, "premise: an icebound rejection");
            for (int i = 0; i < 40; i++)
            {
                hurt.Frame(0.01f);
                Assert.AreEqual(Vector2Int.zero, hurt.App.Services.Camera.ShakeOffset);
            }
            Assert.Greater(hurt.Board.Shake.Started, 0, "premise: shakes were started");
        }

        // ------------------------------------------------------------------ P-12

        /// <summary>The hero (sparknut Lv1) at (2,2) and a hunting clodpup with the given ATK at (3,2) that bumps it once (Next 0.5).</summary>
        private static ScenarioBuilder Hurt(ContentDb db, int atk, int heroHp = 0, bool ally = false)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 4);
            PutSpec hero = b.Hero("sparknut", 1, 1, 2).Stats(null, null, 20, null);   // DEF 20: bump damage = floor((4 + ATK) / 3)
            if (ally)
            {
                PutSpec al = b.Put("sparknut", 1, Side.Ally, 2, 2).Stats(null, null, 20, null).Next(100);   // the ally does not act
                if (heroHp > 0) al.Hp(heroHp);
            }
            else if (heroHp > 0) hero.Hp(heroHp);
            PutSpec w = b.Put("clodpup", 5, Side.Wild, ally ? 3 : 2, ally ? 2 : 3).Moves().Ai(WildAiState.Hunting).Next(0.5);
            if (atk > 0) w.Stats(null, atk, null, null);
            b.Roll(1, 100, 1, 100, 1, 100);
            return b;
        }

        /// <summary>The wild ATK whose bump deals exactly <paramref name="damage"/> to its first party target (searched with bare
        /// sessions — the rules decide, the test only looks for the value).</summary>
        private static int AtkFor(ContentDb db, int damage, bool ally)
        {
            for (int atk = 1; atk < 400; atk++)
            {
                GameSession bare = Hurt(db, atk, 0, ally).Build();
                StepResult r = bare.Submit(Command.Wait());
                AttackResolvedEvent a = FxRig.First<AttackResolvedEvent>(r, x => bare.World.Get(x.UserId)?.Side == Side.Wild);
                if (a != null && a.Hit && a.Damage == damage) return atk;
                if (a != null && a.Damage > damage) break;
            }
            Assert.Fail("no ATK gives " + damage + " damage");
            return 0;
        }

        /// <summary>
        /// P-12 AC-01 / AC-02 / AC-03: the hero 24 → 12 → s 0.225, overlay alpha 0.225, 0.1125 after 0.4 s, 0 after 0.8 s, one
        /// sfx_hurt_warn at volume 0.85; 24 → 4 → s capped 0.35, sfx_hurt_critical 0.95 and a 2 ap shake; 24 → 22 → nothing.
        /// </summary>
        [TestCase(12, 0.225f, "sfx_hurt_warn", 0.85f)]
        [TestCase(20, 0.35f, "sfx_hurt_critical", 0.95f)]
        [TestCase(2, 0f, null, 0f)]
        public void P12_AC01_AC02_AC03_TheHurtFlash(int damage, float severity, string sound, float volume)
        {
            int atk = 0;
            FxRig rig = FxRig.Start(db => Hurt(db, atk = atk == 0 ? AtkFor(db, damage, false) : atk));
            Assert.AreEqual(24, rig.Session.World.Hero.MaxHp, "premise: max HP 24");
            int req0 = rig.Sound.Requests.Count, flashes0 = rig.App.Services.Flash.Flashes, shakes0 = rig.Board.Shake.Started;
            rig.Press(GameKey.Space);
            AttackResolvedEvent a = FxRig.First<AttackResolvedEvent>(rig.Session.LastResult);
            Assert.AreEqual(damage, a.Damage, "premise: the damage");
            Assert.AreEqual(rig.Session.World.Hero.Id, a.TargetId);
            int impacts = 0;
            rig.Player.Impact += c => impacts++;
            for (int i = 0; impacts == 0 && i < 100; i++) rig.Frame(0.01f);
            ScreenFlash flash = rig.App.Services.Flash;
            if (sound == null)
            {
                Assert.AreEqual(flashes0, flash.Flashes, "AC-03: no flash");
                Assert.AreEqual(0f, flash.Alpha);
                Assert.AreEqual(0, rig.RequestsOf("sfx_hurt_warn", req0) + rig.RequestsOf("sfx_hurt_critical", req0), "AC-03: no warning");
                rig.Settle();
                rig.AssertRulesUnchanged();
                return;
            }
            Assert.AreEqual(severity, flash.Alpha, 0.005f, "the overlay alpha = s");
            Assert.AreEqual((Color32)FxColors.HurtRed, flash.Color);
            Assert.AreEqual(1, rig.RequestsOf(sound, req0), "one " + sound);
            Assert.AreEqual(volume, rig.LastRequest(sound).Value.VolumeScale, 0.01f, "its volume");
            if (severity >= 0.25f) Assert.Greater(rig.Board.Shake.Started, shakes0, "AC-02: the 2 ap shake");
            else Assert.AreEqual(shakes0, rig.Board.Shake.Started, "no shake under 0.25");
            for (int i = 0; i < 40; i++) rig.Frame(0.01f);
            Assert.AreEqual(severity / 2f, flash.Alpha, 0.005f, "half after 0.4 s");
            for (int i = 0; i < 41; i++) rig.Frame(0.01f);
            Assert.AreEqual(0f, flash.Alpha, 1e-4f, "gone after 0.8 s");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Review 060 M-1: a wild out of sight (wall at x 4) uses its self move hearth_glow at 4.5 when the hero steps into view; the
        /// light-out tick at 5 (light 0, interval 5) costs the hero 1 HP in the same step. The hidden self clip takes only its own
        /// effects, so the hero's "1", the HP bar and the red flash (4 → 3: s = 0.13) are still shown.
        /// </summary>
        [Test]
        public void M1_AHiddenSelfMoveDoesNotSwallowTheLightOutTick()
        {
            FxRig rig = FxRig.Start(LightOutBehindAWall);
            int hero = rig.Session.World.Hero.Id, wild = WildId(rig);
            Assert.IsFalse(rig.Board.IsCreatureShown(wild), "premise: the wild is out of sight");
            int flashes0 = rig.App.Services.Flash.Flashes;
            var clips = new List<Clip>();
            rig.Player.ClipStarted += c => clips.Add(c);
            rig.Press(GameKey.D);
            MoveUsedEvent used = FxRig.First<MoveUsedEvent>(rig.Session.LastResult);
            Assert.IsNotNull(used, "premise: a move was used");
            Assert.AreEqual(wild, used.UserId, "premise: by the wild");
            Assert.AreEqual("hearth_glow", used.MoveId, "premise: its self move");
            HpChangedEvent light = FxRig.First<HpChangedEvent>(rig.Session.LastResult, h => h.Cause == HpCause.Light);
            Assert.IsNotNull(light, "premise: the light-out tick in the same step");
            Assert.AreEqual(hero, light.Id);
            Assert.AreEqual(3, light.HpAfter, "premise: 4 → 3");
            Assert.IsTrue(light.Time > used.Time, "premise: the tick comes after the move");
            FloatingText number = null;
            for (int i = 0; number == null && i < 60; i++)
            {
                rig.Frame(0.01f);
                number = rig.TextOf(hero, "1");
            }
            Assert.IsNotNull(number, "the hero's light-out number is shown");
            Assert.AreEqual((Color32)FxColors.Damage, number.Color);
            HpBarView bar = rig.Board.HpBar(hero);
            Assert.AreEqual(BoardView.FillAp(3, 4, bar.WidthAp), bar.FillAp, "the hero's bar shows 3 / 4");
            Assert.AreEqual(flashes0 + 1, rig.App.Services.Flash.Flashes, "the red flash");
            Assert.AreEqual(ScreenFlash.HurtSeverity(1, 3, 4), rig.App.Services.Flash.Alpha, 0.005f);
            Clip self = clips.Find(c => Has(c, e => e == used));
            Assert.IsNotNull(self, "premise: the self clip was played");
            Assert.AreEqual("self", self.Kind);
            Assert.AreEqual(-1f, self.ImpactAt, "premise: hidden (no impact)");
            Assert.IsFalse(Has(self, e => e == light), "the self clip does not take the later light-out tick");
            Assert.IsTrue(Has(self, e => e is StatusAppliedEvent st && st.Id == wild), "it keeps its own effect");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        private static bool Has(Clip c, Func<GameEvent, bool> match)
        {
            foreach (GameEvent e in c.Events)
            {
                if (match(e)) return true;
            }
            return false;
        }

        /// <summary>Light 0 at 4, hero sparknut (4 HP) at (3,5) behind a wall column x 4 (y 1..4); a hunting wild sparknut with
        /// hearth_glow at (5,3) acts at 4.5 and sees the hero only after its step to (4,5).</summary>
        private static ScenarioBuilder LightOutBehindAWall(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 5);
            b.Wall((4, 1), (4, 2), (4, 3), (4, 4));
            b.Time(4);
            b.Light(0);
            b.Hero("sparknut", 1, 3, 5).Stats(4, null, null, null);
            b.Put("sparknut", 1, Side.Wild, 5, 3).Moves("hearth_glow").Ai(WildAiState.Hunting).Next(4.5);
            return b;
        }

        /// <summary>P-12 AC-04: screen effects off → 24 → 12 gives the overlay alpha 0.225 × 0.3 = 0.0675.</summary>
        [Test]
        public void P12_AC04_OffScalesTheFlash()
        {
            int atk = 0;
            FxRig rig = FxRig.Start(db => Hurt(db, atk = atk == 0 ? AtkFor(db, 12, false) : atk), fx => fx.ScreenFx = ScreenFxLevel.Off);
            rig.Press(GameKey.Space);
            int impacts = 0;
            rig.Player.Impact += c => impacts++;
            for (int i = 0; impacts == 0 && i < 100; i++) rig.Frame(0.01f);
            Assert.AreEqual(0.0675f, rig.App.Services.Flash.Alpha, 0.002f);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-12 AC-05: an ally 24 → 4 gives no screen flash and no warning sound.</summary>
        [Test]
        public void P12_AC05_AnAllyHurtIsNotFlashed()
        {
            int atk = 0;
            FxRig rig = FxRig.Start(db => Hurt(db, atk = atk == 0 ? AtkFor(db, 20, true) : atk, 0, true));
            int req0 = rig.Sound.Requests.Count, flashes0 = rig.App.Services.Flash.Flashes;
            rig.Press(GameKey.Space);
            AttackResolvedEvent a = FxRig.First<AttackResolvedEvent>(rig.Session.LastResult);
            Assert.AreEqual(Side.Ally, rig.Session.World.Get(a.TargetId).Side, "premise: the ally was hit");
            Assert.AreEqual(4, a.HpAfter, "premise: 24 → 4");
            for (int i = 0; i < 40; i++) rig.Frame(0.01f);
            Assert.AreEqual(flashes0, rig.App.Services.Flash.Flashes, "no flash");
            Assert.AreEqual(0, rig.RequestsOf("sfx_hurt_warn", req0) + rig.RequestsOf("sfx_hurt_critical", req0), "no warning");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }
    }
}
