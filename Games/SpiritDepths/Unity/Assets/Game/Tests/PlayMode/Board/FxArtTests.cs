using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Media;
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
    /// <summary>
    /// SPIRITDEPTHS-077 (reviews 065 W-1 … W-6, 066 W2-1): the 065 effect pictures at runtime — the ice overlay above the status tint
    /// (P-29), sparkle / heart particles from <c>fx_sparkle</c> / <c>fx_heart</c> (P-10), <c>fx_spike</c> frame 1 at the peak (P-35),
    /// the "z" standing on its anchor (P-30), the art path told from the fallback for icebound and the emotion icons, and the move
    /// clip sorted by the row of the picture's feet (P-37 / P-49). Tests of an art path state the shipped picture as a premise; tests
    /// of a fallback use clip-less art (<see cref="ShippedArt.ClipLess"/>, every DS-33 set id dropped) or a library made in the test.
    /// Pixel checks go through <see cref="BoardView.ComposeRegion(RectInt, int)"/> (AD-78). Tests that play steps end with the rules
    /// check (CODING_CONVENTION §4). Numbers are the spec's (P-10 / P-29 / P-30 / P-35 / P-37 / P-49, DECISIONS 065 ruling).
    /// </summary>
    public class FxArtTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static readonly Color32 Outline = new Color32(0x1B, 0x14, 0x26, 0xFF);

        /// <summary>A known 9×5 room: the hero at (2, 3), a waiting wild clodpup at (5, 3) (its turn at t = 100) with
        /// <paramref name="status"/> (null = none) and AI <paramref name="ai"/>.</summary>
        private static Func<ContentDb, ScenarioBuilder> Room(string status, WildAiState ai = WildAiState.Hunting)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                PutSpec wild = b.Put("clodpup", 3, Side.Wild, 5, 3).Stats(200, null, null, null).Moves().Ai(ai).Next(100);
                if (status != null) wild.Status(status, 5);
                return b;
            };
        }

        /// <summary>Icebound applied to the wild during the hero's wait (an event, played).</summary>
        private static ScenarioBuilder IceboundEvent(ContentDb db)
        {
            ScenarioBuilder b = Room(null)(db);
            b.ApplyAt(0.5, b.FindFirst("clodpup"), "icebound", 3);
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

        private static List<SpriteRenderer> Named(FxRig rig, string name)
        {
            var list = new List<SpriteRenderer>();
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.enabled && r.gameObject.name == name) list.Add(r);
            }
            return list;
        }

        private static uint[] Pixels(Sprite s, out int w, out int h) => SpriteBank.PixelsOf(s, out w, out h);

        private static bool SamePixels(Sprite a, Sprite b)
        {
            uint[] pa = Pixels(a, out int wa, out int ha), pb = Pixels(b, out int wb, out int hb);
            if (pa == null || pb == null || wa != wb || ha != hb) return false;
            for (int i = 0; i < pa.Length; i++)
            {
                if (pa[i] != pb[i]) return false;
            }
            return true;
        }

        /// <summary>The white pattern (rows top first, '#' white, '.' clear) as RGBA top first.</summary>
        private static uint[] Pattern(string rows)
        {
            var px = new uint[rows.Length];
            for (int i = 0; i < rows.Length; i++) px[i] = rows[i] == '#' ? 0xFFFFFFFFu : 0u;
            return px;
        }

        private static void AssertPixels(uint[] expected, Sprite actual, string what)
        {
            uint[] px = Pixels(actual, out int w, out int h);
            Assert.IsNotNull(px, what + ": readable");
            Assert.AreEqual(expected.Length, w * h, what + ": size");
            CollectionAssert.AreEqual(expected, px, what);
        }

        private static Color32 Rgb(Color c) =>
            new Color32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f), (byte)Mathf.RoundToInt(c.b * 255f), 255);

        // ------------------------------------------------------------------ W-1: the ice overlay above the tint

        /// <summary>
        /// Review 065 W-1 (P-29 "얼음 모서리 덮개", DECISIONS 065 ruling "얼음 덮개는 상태 틴트·빛 위"): icebound applied as an event
        /// (the overlay is made before the tint) — at the full 60 % tint every #1B1426 outline texel of the overlay in its lower half that
        /// lies over a tinted body pixel composes to #1B1426 (the tint is under the overlay).
        /// </summary>
        [Test]
        public void W1_TheIceOverlayDrawsAboveTheTint_AppliedAsAnEvent()
        {
            FxRig rig = FxRig.Start(IceboundEvent);
            int id = WildId(rig);
            Assert.IsTrue(rig.App.Services.Sprites.Has(SpriteKeys.FxStatusIcebound), "premise: the shipped 065 ice overlay");
            rig.Press(GameKey.Space);
            Assert.IsNotNull(FxRig.First<StatusAppliedEvent>(rig.Session.LastResult, e => e.Id == id && e.StatusId == "icebound"), "premise: applied");
            for (int i = 0; i < 100 && rig.Board.ShownStatuses(id).Count == 0; i++) rig.Frame(0.01f);
            for (int i = 0; i < 8; i++) rig.Frame(0.05f);
            Assert.AreEqual(0.6f, rig.Board.StatusTintStrength(id), 0.01f, "premise: the tint at 60 %");
            AssertOverlayOutlinesOverTheTint(rig, id);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>Review 065 W-1, the sync path: a wild seen already icebound (the tint is made before the overlay) — the same check.</summary>
        [Test]
        public void W1_TheIceOverlayDrawsAboveTheTint_AtTheSync()
        {
            FxRig rig = FxRig.Start(Room("icebound"));
            int id = WildId(rig);
            Assert.IsTrue(rig.App.Services.Sprites.Has(SpriteKeys.FxStatusIcebound), "premise: the shipped 065 ice overlay");
            rig.Frame(0.02f);
            Assert.AreEqual(0.6f, rig.Board.StatusTintStrength(id), 0.01f, "premise: the tint at 60 %");
            AssertOverlayOutlinesOverTheTint(rig, id);
        }

        private static void AssertOverlayOutlinesOverTheTint(FxRig rig, int id)
        {
            Assert.IsTrue(rig.Board.IceOverlayShown(id), "premise: the overlay is drawn");
            Assert.AreEqual(3f, rig.Board.LiftOf(id), 1e-4f, "premise: P-49 3 ap lift");
            uint[] body = Pixels(rig.Board.CreatureSprite(id), out int bw, out int bh);
            uint[] ice = Pixels(rig.App.Services.Sprites.Get(SpriteKeys.FxStatusIcebound), out int iw, out int ih);
            Assert.AreEqual(16, bw, "premise: a 16 ap picture");
            Assert.AreEqual(16, bh);
            Assert.AreEqual(16, iw, "premise: the 16×16 overlay");
            Assert.AreEqual(16, ih);
            bool flip = rig.Board.IsFlipped(id) == true;
            rig.Board.Particles.Clear();   // the "걸릴 때" sparkles
            // cell (5, 3): ap x 80 … 96; the picture's bottom is the cell bottom (−64) + 3 → ap y −61 … −45 (row 0 from the top = −46)
            Color32[] drawn = rig.Board.ComposeRegion(new RectInt(80, -61, 16, 16), BoardLayers.Effect);
            int checkedPx = 0;
            for (int row = 8; row < 16; row++)   // the lower half (clear of the HP bar over the head)
            {
                for (int x = 0; x < 16; x++)
                {
                    if (SpriteBank.Unpack(ice[row * 16 + x]).Equals(Outline) == false) continue;
                    Color32 under = SpriteBank.Unpack(body[row * 16 + (flip ? 15 - x : x)]);
                    if (under.a != 255 || under.Equals(Outline)) continue;   // a tinted body pixel (the tint skips outlines)
                    Assert.AreEqual(Outline, drawn[(15 - row) * 16 + x], "overlay outline over the tinted body at (" + x + ", " + row + ")");
                    checkedPx++;
                }
            }
            Assert.Greater(checkedPx, 0, "premise: overlay outline texels over tinted body pixels");
        }

        // ------------------------------------------------------------------ W-5: art path / fallback for icebound and the icons

        /// <summary>Review 065 W-5 (P-29): with 065's <c>fx_status_icebound</c> the overlay is drawn and icebound has no glow.</summary>
        [Test]
        public void W5_IceboundWithTheArtShowsTheOverlayAndNoGlow()
        {
            FxRig rig = FxRig.Start(Room("icebound"));
            int id = WildId(rig);
            Assert.IsTrue(rig.App.Services.Sprites.Has(SpriteKeys.FxStatusIcebound), "premise: the shipped 065 ice overlay");
            rig.Frame(0.02f);
            Assert.IsTrue(rig.Board.IceOverlayShown(id), "the overlay");
            Assert.IsNull(rig.Board.StatusGlowColour(id), "no glow with the picture");
        }

        /// <summary>Review 065 W-5 (P-29 "없으면 외곽 빛 #DDF4FF"): without the picture there is no overlay and the glow is #DDF4FF.</summary>
        [Test]
        public void W5_IceboundWithoutTheArtGlowsDDF4FF()
        {
            FxRig rig = FxRig.Start(Room("icebound"), clipLessArt: true);
            int id = WildId(rig);
            Assert.IsFalse(rig.App.Services.Sprites.Has(SpriteKeys.FxStatusIcebound), "premise: no ice overlay picture");
            rig.Frame(0.02f);
            Assert.IsFalse(rig.Board.IceOverlayShown(id), "no overlay");
            Assert.AreEqual((Color32?)new Color32(0xDD, 0xF4, 0xFF, 0xFF), rig.Board.StatusGlowColour(id), "the #DDF4FF glow");
        }

        /// <summary>Review 065 W-5 (P-30): "!" over a woken wild — 065's coloured <c>emo_alert</c> drawn untinted (white), the code glyph
        /// #FFE36A without it.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void W5_TheAlertIconTint(bool art)
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3).Moves("spark_flick");
                b.Put("clodpup", 3, Side.Wild, 5, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Sleeping).Next(100);
                b.Roll(100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: !art);
            Assert.AreEqual(art, rig.App.Services.Sprites.Has(SpriteKeys.EmoAlert), "premise: " + (art ? "the shipped emo_alert" : "no emo_alert"));
            int id = WildId(rig);
            rig.Submit(Command.UseMove(1, new Pos(5, 3)));
            Assert.IsNotNull(FxRig.First<AiStateChangedEvent>(rig.Session.LastResult, e => e.Id == id && e.To == WildAiState.Hunting), "premise: woken");
            for (int i = 0; i < 200 && rig.Board.EmoShown(id) != EmoKind.Alert; i++) rig.Frame(0.005f);
            Assert.AreEqual(EmoKind.Alert, rig.Board.EmoShown(id), "premise: \"!\"");
            Color32 expected = art ? new Color32(0xFF, 0xFF, 0xFF, 0xFF) : new Color32(0xFF, 0xE3, 0x6A, 0xFF);
            Assert.AreEqual((Color32?)expected, rig.Board.EmoTint(id), art ? "the picture carries its colours" : "the glyph is #FFE36A");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>Review 065 W-5 (P-30): "?" over an alarmed wild — 065's <c>emo_lost</c> untinted, the code glyph #BFE3FF without it.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void W5_TheLostIconTint(bool art)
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
            FxRig rig = FxRig.Start(Scenario, clipLessArt: !art);
            Assert.AreEqual(art, rig.App.Services.Sprites.Has(SpriteKeys.EmoLost), "premise: " + (art ? "the shipped emo_lost" : "no emo_lost"));
            int id = WildId(rig);
            rig.Press(GameKey.D);
            Assert.IsNotNull(FxRig.First<AlarmRaisedEvent>(rig.Session.LastResult), "premise: the alarm");
            for (int i = 0; i < 100 && rig.Board.EmoShown(id) != EmoKind.Lost; i++) rig.Frame(0.01f);
            Assert.AreEqual(EmoKind.Lost, rig.Board.EmoShown(id), "premise: \"?\"");
            Color32 expected = art ? new Color32(0xFF, 0xFF, 0xFF, 0xFF) : new Color32(0xBF, 0xE3, 0xFF, 0xFF);
            Assert.AreEqual((Color32?)expected, rig.Board.EmoTint(id), art ? "the picture carries its colours" : "the glyph is #BFE3FF");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ W-6: the "z" stands on its anchor

        /// <summary>
        /// Review 065 W-6 (P-30 "그림 위 끝에서 1 ap 위"): a sleeping wild seen at the floor arrival — in that frame its first "z" (5 ap
        /// tall) has its bottom row 1 ap above the picture's top: the picture (16 ap, its bottom 3 ap above the cell's, P-49) ends at ap
        /// y −45, the gap row −45 … −44 is clear, the "z" fills rows −44 … −40. The "z" pixels are those the "z" layer (Effect + 1) adds.
        /// With 065's <c>emo_z</c> they include its #B8B4D8 shade; the code glyph (clip-less art) is plain #F4F1E8.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void W6_TheSleepZStandsOneApAboveThePicture(bool art)
        {
            FxRig rig = FxRig.Start(Room(null, WildAiState.Sleeping), clipLessArt: !art);
            int id = WildId(rig);
            Assert.AreEqual(art, rig.App.Services.Sprites.Has(SpriteKeys.EmoZ), "premise: " + (art ? "the shipped emo_z" : "no emo_z"));
            Assert.AreEqual(1, rig.Board.SleepZCount(id), "premise: the first z at the sync");
            Assert.AreEqual(3f, rig.Board.LiftOf(id), 1e-4f, "premise: P-49 3 ap lift");
            Assert.AreEqual(16f, rig.Board.CreatureSprite(id).rect.height, "premise: a 16 ap picture");
            // x: the picture's centre (88) + 4 ap = 92, 5 ap wide; y: rows −47 … −39
            var rect = new RectInt(84, -47, 16, 9);
            Color32[] withZ = rig.Board.ComposeRegion(rect, BoardLayers.Effect + 1), without = rig.Board.ComposeRegion(rect, BoardLayers.Effect);
            var rows = new int[rect.height];
            bool shade = false, onlyCream = true;
            for (int y = 0; y < rect.height; y++)
            {
                for (int x = 0; x < rect.width; x++)
                {
                    int i = y * rect.width + x;
                    if (withZ[i].Equals(without[i])) continue;
                    rows[y]++;
                    if (withZ[i].Equals(new Color32(0xB8, 0xB4, 0xD8, 0xFF))) shade = true;
                    if (!withZ[i].Equals(new Color32(0xF4, 0xF1, 0xE8, 0xFF))) onlyCream = false;
                }
            }
            Assert.AreEqual(0, rows[0], "no z pixel in the picture's row 1 (ap y −47)");
            Assert.AreEqual(0, rows[1], "no z pixel in the picture's top row (ap y −46)");
            Assert.AreEqual(0, rows[2], "no z pixel in the 1 ap gap above the picture (ap y −45)");
            for (int y = 3; y <= 7; y++) Assert.Greater(rows[y], 0, "the z's row " + (y - 3) + " from the bottom (ap y " + (rect.y + y) + ")");
            Assert.AreEqual(0, rows[8], "nothing above the 5 ap z (ap y −39)");
            if (art) Assert.IsTrue(shade, "065's emo_z with its #B8B4D8 shade");
            else Assert.IsTrue(onlyCream && !shade, "the code glyph is #F4F1E8 only");
        }

        // ------------------------------------------------------------------ W-2: sparkle / heart particles

        /// <summary>
        /// Review 065 W-2 (P-10 "065가 … 그리면 그것을 쓴다"), through the board: icebound applied as an event bursts 3 sparkles #DDF4FF.
        /// With the shipped <c>fx_sparkle</c> (premise: 3 frames) each draws its frame 0 tinted #DDF4FF; with clip-less art they are the
        /// code 3×3 cross.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void W2_IceboundSparklesUseTheSparklePicture(bool art)
        {
            FxRig rig = FxRig.Start(IceboundEvent, clipLessArt: !art);
            SpriteBank bank = rig.App.Services.Sprites;
            Assert.AreEqual(art ? 3 : 0, bank.FrameCount(SpriteKeys.FxSparkle), "premise: " + (art ? "the shipped 3-frame fx_sparkle" : "no fx_sparkle"));
            int id = WildId(rig);
            rig.Board.Particles.Clear();
            rig.Press(GameKey.Space);
            Assert.IsNotNull(FxRig.First<StatusAppliedEvent>(rig.Session.LastResult, e => e.Id == id && e.StatusId == "icebound"), "premise: applied");
            var ice = new Color32(0xDD, 0xF4, 0xFF, 0xFF);
            List<SpriteRenderer> sparkles = null;
            for (int i = 0; i < 300; i++)
            {
                rig.Frame(0.002f);
                sparkles = new List<SpriteRenderer>();
                foreach (SpriteRenderer r in Named(rig, "Particle"))
                {
                    if (Rgb(r.color).Equals(ice)) sparkles.Add(r);
                }
                if (sparkles.Count >= 3) break;
            }
            Assert.AreEqual(3, sparkles.Count, "3 sparkles #DDF4FF");
            foreach (SpriteRenderer r in sparkles)
            {
                if (art) Assert.IsTrue(r.sprite == bank.Get(SpriteKeys.FxSparkle, 0), "fx_sparkle frame 0");
                else AssertPixels(Pattern(".#.###.#."), r.sprite, "the code cross");
            }
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>Inline art: a 3-frame <c>fx_sparkle</c> whose frames differ in shape (cross, X, one corner) and a ring <c>fx_heart</c>
        /// (so the frame and picture drawn are told from the code shapes), white based.</summary>
        private const string InjectedFx =
            "{\"version\": 1, \"palette\": {\".\": null, \"w\": \"#FFFFFF\"}, \"sprites\": [" +
            "{\"id\": \"fx_sparkle\", \"w\": 3, \"h\": 3, \"frames\": [[\".w.\", \"www\", \".w.\"], [\"w.w\", \".w.\", \"w.w\"], [\"w..\", \"...\", \"...\"]]}," +
            "{\"id\": \"fx_heart\", \"w\": 3, \"h\": 3, \"frames\": [[\"www\", \"w.w\", \"www\"]]}]}";

        private sealed class Pool : IDisposable
        {
            public readonly GameObject Root = new GameObject("PoolRoot");
            public readonly SpriteBank Bank;
            public readonly ParticlePool Particles;

            public Pool(PixelArtLibrary art)
            {
                Bank = new SpriteBank(art);
                Particles = new ParticlePool(Root.transform, Bank, new FxRandom(7UL));
            }

            public SpriteRenderer Only()
            {
                SpriteRenderer found = null;
                int n = 0;
                foreach (SpriteRenderer r in Root.transform.GetComponentsInChildren<SpriteRenderer>(false))
                {
                    found = r;
                    n++;
                }
                Assert.AreEqual(1, n, "one particle drawn");
                return found;
            }

            public void Dispose()
            {
                UnityEngine.Object.Destroy(Root);
                Bank.Destroy();
            }
        }

        /// <summary>
        /// Review 065 W-2 / DECISIONS 065 ruling (P-10 sparkle "십자 → 점 → 없음", 0.60 s): a sparkle particle with an injected 3-frame
        /// <c>fx_sparkle</c> draws frame 0 (cross) while age &lt; 0.30 s (life × 0.5), frame 1 (the dimmer cross) until 0.39 s (× 0.65),
        /// frame 2 (dot) until 0.48 s (× 0.8), then it is gone; the renderer colour is the use colour.
        /// </summary>
        [Test]
        public void W2_ASparkleDrawsTheSparkleFramesByAge()
        {
            using (var pool = new Pool(PixelArtLibrary.Parse(InjectedFx)))
            {
                Assert.AreEqual(3, pool.Bank.FrameCount(SpriteKeys.FxSparkle), "premise: the injected 3 frames");
                var use = new Color32(0xFF, 0xE3, 0x6A, 0xFF);
                pool.Particles.EmitAt(ParticleSpec.Sparkle.WithColor(use), Vector2.zero, Vector2.zero, 0.60f);
                var ages = new[] { 0f, 0.10f, 0.29f, 0.31f, 0.38f, 0.40f, 0.47f };
                var frames = new[] { 0, 0, 0, 1, 1, 2, 2 };
                string[] shapes = { ".#.###.#.", "#.#.#.#.#", "#........" };
                pool.Particles.Tick(0.01f);   // the fresh frame: not aged
                float age = 0f;
                for (int k = 0; k < ages.Length; k++)
                {
                    if (ages[k] > age) pool.Particles.Tick(ages[k] - age);
                    age = ages[k];
                    SpriteRenderer r = pool.Only();
                    AssertPixels(Pattern(shapes[frames[k]]), r.sprite, "frame " + frames[k] + " at " + ages[k] + " s");
                    Assert.AreEqual(use, Rgb(r.color), "the use colour at " + ages[k] + " s");
                }
                pool.Particles.Tick(0.49f - age);
                Assert.AreEqual(0, pool.Particles.CombatCount, "gone at 0.49 s");
            }
        }

        /// <summary>Review 065 W-2 (P-10 heart #FF9EC8): with an injected <c>fx_heart</c> a heart particle draws that picture tinted
        /// #FF9EC8, or the <see cref="ParticleSpec.WithColor"/> colour.</summary>
        [Test]
        public void W2_AHeartDrawsTheHeartPicture()
        {
            using (var pool = new Pool(PixelArtLibrary.Parse(InjectedFx)))
            {
                Assert.IsTrue(pool.Bank.Has(SpriteKeys.FxHeart), "premise: the injected heart");
                pool.Particles.EmitAt(ParticleSpec.Heart, Vector2.zero, Vector2.zero, 0.70f);
                SpriteRenderer r = pool.Only();
                AssertPixels(Pattern("####.####"), r.sprite, "the fx_heart picture");
                Assert.AreEqual(new Color32(0xFF, 0x9E, 0xC8, 0xFF), Rgb(r.color), "#FF9EC8");
                pool.Particles.Clear();
                var other = new Color32(0x7C, 0xE6, 0x8A, 0xFF);
                pool.Particles.EmitAt(ParticleSpec.Heart.WithColor(other), Vector2.zero, Vector2.zero, 0.70f);
                r = pool.Only();
                AssertPixels(Pattern("####.####"), r.sprite, "the fx_heart picture (recoloured use)");
                Assert.AreEqual(other, Rgb(r.color), "the WithColor colour");
            }
        }

        /// <summary>Review 065 W-2: without the pictures the code shapes stay — the 3×3 cross, then the 1 ap dot (size 1) from life × 0.5,
        /// and the 3×3 code heart.</summary>
        [Test]
        public void W2_WithoutThePicturesTheCodeShapesStay()
        {
            using (var pool = new Pool(PixelArtLibrary.Parse()))
            {
                Assert.IsFalse(pool.Bank.Has(SpriteKeys.FxSparkle) || pool.Bank.Has(SpriteKeys.FxHeart), "premise: no fx pictures");
                pool.Particles.EmitAt(ParticleSpec.Sparkle, Vector2.zero, Vector2.zero, 0.60f);
                AssertPixels(Pattern(".#.###.#."), pool.Only().sprite, "the code cross");
                pool.Particles.Tick(0.01f);
                pool.Particles.Tick(0.33f);
                AssertPixels(Pattern("#"), pool.Only().sprite, "the code dot");
                pool.Particles.Clear();
                pool.Particles.EmitAt(ParticleSpec.Heart, Vector2.zero, Vector2.zero, 0.70f);
                AssertPixels(Pattern("#.####.#."), pool.Only().sprite, "the code heart");
            }
        }

        /// <summary>Review 065 W-2: a pool over the shipped art (premise: fx_sparkle 3 frames, fx_heart) draws them — the sprites the
        /// bank gives for those ids.</summary>
        [Test]
        public void W2_TheShippedPicturesAreDrawn()
        {
            GameApp app = AppRig.Boot();
            PixelArtLibrary shipped = app.Services.Sprites.Library;
            using (var pool = new Pool(shipped))
            {
                Assert.AreEqual(3, pool.Bank.FrameCount(SpriteKeys.FxSparkle), "premise: the shipped 3-frame fx_sparkle");
                Assert.IsTrue(pool.Bank.Has(SpriteKeys.FxHeart), "premise: the shipped fx_heart");
                pool.Particles.EmitAt(ParticleSpec.Sparkle, Vector2.zero, Vector2.zero, 0.60f);
                Assert.IsTrue(pool.Only().sprite == pool.Bank.Get(SpriteKeys.FxSparkle, 0), "fx_sparkle frame 0");
                pool.Particles.Tick(0.01f);
                pool.Particles.Tick(0.33f);
                Assert.IsTrue(pool.Only().sprite == pool.Bank.Get(SpriteKeys.FxSparkle, 1), "fx_sparkle frame 1 at 0.33 s");
                pool.Particles.Tick(0.09f);
                Assert.IsTrue(pool.Only().sprite == pool.Bank.Get(SpriteKeys.FxSparkle, 2), "fx_sparkle frame 2 at 0.42 s");
                pool.Particles.Clear();
                pool.Particles.EmitAt(ParticleSpec.Heart, Vector2.zero, Vector2.zero, 0.70f);
                Assert.IsTrue(pool.Only().sprite == pool.Bank.Get(SpriteKeys.FxHeart), "fx_heart");
            }
        }

        // ------------------------------------------------------------------ W-2: fx_spike frame 1 at the peak

        /// <summary>
        /// Review 065 W-2 / DECISIONS 065 ruling (P-35: 3 spikes 3×5 ap rise by 0.05 s, back over 0.10 s): with the shipped
        /// <c>fx_spike</c> (premise: 2 frames) the spikes show frame 1 at the peak (0.05 s, 5 ap out) and frame 0 while rising (0.02 s)
        /// and going back (0.08 s on); without it every frame is the one code spike.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void W2_TheSpikeShowsFrameOneAtThePeak(bool art)
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Trap("trap_spike", 3, 3, true);
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: !art);
            SpriteBank bank = rig.App.Services.Sprites;
            Assert.AreEqual(art ? 2 : 0, bank.FrameCount(SpriteKeys.FxSpike), "premise: " + (art ? "the shipped 2-frame fx_spike" : "no fx_spike"));
            var cell = new Pos(3, 3);
            rig.Press(GameKey.D);
            Assert.IsNotNull(FxRig.First<TrapTriggeredEvent>(rig.Session.LastResult), "premise: triggered");
            for (int i = 0; i < 3000 && CountSpikes(rig) == 0; i++) rig.Frame(0.001f);
            Assert.AreEqual(3, CountSpikes(rig), "premise: three spikes (age 0)");
            Sprite first = null;
            for (int step = 1; step <= 14; step++)
            {
                rig.Frame(0.01f);
                float age = step * 0.01f;
                List<SpriteRenderer> shown = Named(rig, "Fx spike");
                if (age < 0.035f || age > 0.075f || Mathf.Abs(age - 0.05f) < 0.001f)
                    Assert.AreEqual(3, shown.Count, "three spikes drawn at " + age + " s");
                foreach (SpriteRenderer r in shown)
                {
                    if (first == null) first = r.sprite;
                    if (!art)
                    {
                        Assert.IsTrue(r.sprite == first, "one code spike picture at " + age + " s");
                        continue;
                    }
                    if (Mathf.Abs(age - 0.05f) < 0.001f)
                    {
                        Assert.AreEqual(5, rig.Board.SpikeHeightAp(cell), "premise: the peak, 5 ap out");
                        Assert.IsTrue(r.sprite == bank.Get(SpriteKeys.FxSpike, 1), "frame 1 at the peak (0.05 s)");
                    }
                    else if (age < 0.035f || age > 0.075f)
                        Assert.IsTrue(r.sprite == bank.Get(SpriteKeys.FxSpike, 0), "frame 0 at " + age + " s");
                }
            }
            if (!art) Assert.IsFalse(first == null, "premise: spikes were drawn");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>All spike pictures (drawn or not yet out of the ground).</summary>
        private static int CountSpikes(FxRig rig)
        {
            int n = 0;
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.gameObject.name == "Fx spike") n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ 066 W2-1: the move clip sorted by the feet's row

        /// <summary>Clip-less art with a one-colour (#D8453A, tiles.json 'z') moss <c>grass_front_0</c> / <c>_1</c> in place of two pictures
        /// no grass map draws, so a leaf pixel is known by its colour.</summary>
        private static PixelArtLibrary RedLeaves(ContentDb db) => ShippedArt.ClipLess(db, s =>
        {
            switch (s["id"].AsString)
            {
                case "tile_moss_ash": return Solid(SpriteKeys.Tile("moss", "grass_front_0"), 16, 8, 'z', 2);
                case "tile_moss_spring_dry": return Solid(SpriteKeys.Tile("moss", "grass_front_1"), 16, 8, 'z', 2);
                default: return s;
            }
        });

        private static JsonValue Solid(string id, int w, int h, char key, int frames)
        {
            var frame = new System.Text.StringBuilder("[");
            for (int y = 0; y < h; y++) frame.Append(y > 0 ? ", " : "").Append('"').Append(key, w).Append('"');
            frame.Append(']');
            var all = new System.Text.StringBuilder();
            for (int f = 0; f < frames; f++) all.Append(f > 0 ? ", " : "").Append(frame);
            return JsonReader.Parse("{\"id\": \"" + id + "\", \"w\": " + w + ", \"h\": " + h + ", \"frames\": [" + all + "]}");
        }

        /// <summary>
        /// Review 066 W2-1 (P-37 "앞 잎", P-49 rows, ruling E-3): the hero walks north from (4, 3) into the visible tall grass at (4, 2).
        /// Half way through the move clip its feet are still in row 3, so it is drawn over (4, 2)'s leaves (they are under every body
        /// pixel). In the clip's last frames (t ≥ 0.9, before the step-end sync) its feet are in row 2, and the leaves (the cell's
        /// bottom 8 ap, fading out as the grass is trampled) are drawn over its bottom rows: each body pixel there composes as the
        /// leaf colour at the leaves' alpha over the body. ComposeRegion through <see cref="BoardLayers.Effect"/>.
        /// </summary>
        [Test]
        public void W2_1_WalkingNorthIntoTallGrassTheLeavesCoverTheFeetDuringTheMove()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Grass((4, 2));
                b.Hero("sparknut", 5, 4, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, art: RedLeaves);
            Assert.IsTrue(rig.App.Services.Sprites.Has(SpriteKeys.Tile("moss", "grass_front_0")), "premise: the injected leaves");
            int hero = rig.Session.World.Hero.Id;
            Assert.AreEqual(3f, rig.Board.LiftOf(hero), 1e-4f, "premise: P-49 3 ap lift");
            rig.Settle();
            rig.Press(GameKey.W);
            Assert.IsNotNull(FxRig.First<CreatureMovedEvent>(rig.Session.LastResult, e => e.Id == hero && e.To == new Pos(4, 2)), "premise: north into the grass");
            Clip move = null;
            for (int i = 0; i < 3000 && move == null; i++)
            {
                if (rig.Player.Current != null && rig.Player.Current.Kind == "move") move = rig.Player.Current;
                else rig.Frame(0.001f);
            }
            Assert.IsNotNull(move, "premise: a move clip");
            float length = move.Seconds;
            // half way: the feet in row 3 — the body is in front of row 2's leaves
            while (rig.Player.Current == move && rig.Player.ClipTime < 0.5f * length) rig.Frame(0.002f);
            Assert.IsTrue(rig.Player.Current == move, "premise: still in the clip at half way");
            Cover(rig, hero, out int body, out int covered, out _);
            Assert.Greater(body, 0, "premise: body pixels over the leaves' area half way");
            Assert.AreEqual(0, covered, "half way (feet in row 3): no leaf over the body");
            // the last frames before the sync
            while (rig.Player.Current == move && rig.Player.ClipTime < 0.9f * length) rig.Frame(0.002f);
            Assert.IsTrue(rig.Player.Current == move, "premise: still in the clip (before the sync) at t ≥ 0.9");
            Cover(rig, hero, out body, out covered, out int wrong);
            Assert.Greater(body, 0, "premise: body pixels in the leaves' rows (the bottom rows of the picture)");
            Assert.AreEqual(body, covered, "every body pixel in the leaves' rows is under the leaf colour");
            Assert.AreEqual(0, wrong, "leaf colour at the leaves' alpha over the body");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Over the leaves of (4, 2) (ap x 64 … 80, y −48 … −40): <paramref name="body"/> = pixels where the hero's body is drawn (the
        /// composition with the leaves off differs from the one with the leaves and the hero off), <paramref name="covered"/> = those of
        /// them the leaves change, <paramref name="wrong"/> = covered pixels that are not the leaf colour at the leaves' alpha over the body.
        /// </summary>
        private static void Cover(FxRig rig, int hero, out int body, out int covered, out int wrong)
        {
            SpriteRenderer leaves = null, actor = null;
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.enabled && r.gameObject.name == "FrontLeaves" && Mathf.Abs(r.transform.localPosition.x - 4.5f) < 0.2f) leaves = r;
                if (r.enabled && r.gameObject.name == "Creature " + hero) actor = r;
            }
            Assert.IsNotNull(leaves, "premise: the leaves of (4, 2)");
            Assert.IsNotNull(actor, "premise: the hero's picture");
            rig.Board.Particles.Clear();   // the trample's leaf particles
            var rect = new RectInt(64, -48, 16, 8);
            Color32[] all = rig.Board.ComposeRegion(rect, BoardLayers.Effect);
            leaves.enabled = false;
            Color32[] noLeaves = rig.Board.ComposeRegion(rect, BoardLayers.Effect);
            actor.enabled = false;
            Color32[] neither = rig.Board.ComposeRegion(rect, BoardLayers.Effect);
            actor.enabled = true;
            leaves.enabled = true;
            float alpha = leaves.color.a;
            var red = new Color32(0xD8, 0x45, 0x3A, 0xFF);
            body = covered = wrong = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (noLeaves[i].Equals(neither[i])) continue;
                body++;
                if (all[i].Equals(noLeaves[i])) continue;
                covered++;
                Color32 b = noLeaves[i];
                bool near = Math.Abs(all[i].r - (red.r * alpha + b.r * (1f - alpha))) <= 2f && Math.Abs(all[i].g - (red.g * alpha + b.g * (1f - alpha))) <= 2f &&
                            Math.Abs(all[i].b - (red.b * alpha + b.b * (1f - alpha))) <= 2f;
                if (!near) wrong++;
            }
        }
    }
}
