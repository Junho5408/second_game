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
    /// SPIRITDEPTHS-081 (review 077 W-A … W-I): overlay depth inside one ActorZ step and a lunge over an icebound creature, the emotion
    /// pictures drawn, the overlay orders during a move, the one-frame leaf cover switch, the spike at 30 fps, the particle view's
    /// drawn size, the ice depth itself and the boss ice art; the leaf colours come from the parsed palette (review 069 R-2).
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

        /// <summary>The id of the first creature of a species on the floor (0 = none).</summary>
        private static int IdOf(FxRig rig, string speciesId)
        {
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.SpeciesId == speciesId) return c.Id;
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

        /// <summary>The creature's body renderer (the actor object "Creature &lt;id&gt;").</summary>
        private static SpriteRenderer Body(FxRig rig, int id)
        {
            string name = "Creature " + id;
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.enabled && r.gameObject.name == name) return r;
            }
            Assert.Fail("premise: the body of creature " + id + " is drawn");
            return null;
        }

        /// <summary>An enabled overlay renderer <paramref name="name"/> attached to creature <paramref name="id"/> (a child of its
        /// actor object); null when there is none.</summary>
        private static SpriteRenderer Part(FxRig rig, int id, string name)
        {
            string actor = "Creature " + id;
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                Transform parent = r.transform.parent;
                if (r.enabled && r.gameObject.name == name && parent != null && parent.gameObject.name == actor) return r;
            }
            return null;
        }

        /// <summary>The enabled emotion icon renderer ("Emo", one per creature, under the board root) nearest creature
        /// <paramref name="id"/>'s picture centre (P-30: the icon is 4 ap right of it).</summary>
        private static SpriteRenderer EmoOf(FxRig rig, int id)
        {
            float x = rig.Board.SpriteCenter(id).x;
            SpriteRenderer best = null;
            float bestD = 0.75f;
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!r.enabled || r.gameObject.name != "Emo") continue;
                float d = Mathf.Abs(r.transform.localPosition.x - x);
                if (d < bestD)
                {
                    best = r;
                    bestD = d;
                }
            }
            Assert.IsNotNull(best, "premise: an emotion icon over creature " + id);
            return best;
        }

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
            // 081 (review 077 W-H): the mechanism itself — the same sorting order as the tint and a nearer depth (the camera looks along
            // +z; ComposeRegion's hierarchy tie-break does not exist in Unity, so the pixel check alone would not pin it).
            SpriteRenderer iceR = Part(rig, id, "IceOverlay"), tintR = Part(rig, id, "StatusTint");
            Assert.IsNotNull(iceR, "premise: the ice overlay renderer");
            Assert.IsNotNull(tintR, "premise: the tint renderer");
            Assert.AreEqual(tintR.sortingOrder, iceR.sortingOrder, "the ice overlay sorts with the tint");
            Assert.Less(iceR.transform.localPosition.z, tintR.transform.localPosition.z, "the ice overlay's local z is nearer than the tint's");
            Assert.Less(iceR.transform.position.z, tintR.transform.position.z, "the ice overlay is nearer than the tint");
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

        // ------------------------------------------------------------------ 081 (review 077 W-A / W-I): overlay depth, boss ice

        /// <summary>
        /// 081 (review 077 W-A, P-49 "같은 줄이면 id가 큰 쪽이 앞"): a wild with every overlay on — the icebound tint and 065 ice overlay,
        /// the empowered glow, the lift outline (P-16 / P-17) and the recruit outline (P-33). Each sorts with the body and sits strictly
        /// between ActorZ(id) and ActorZ(id + 1) (one step = 0.0001 nearer): nearer than the body by less than one step. The ice overlay is
        /// nearer than the tint and the glow. Checked on the frame they are made and after a board tick.
        /// </summary>
        [Test]
        public void WA_EveryOverlaySitsInsideItsCreaturesActorZStep()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                b.Put("clodpup", 3, Side.Wild, 5, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100)
                    .Status("icebound", 5).Status("empowered", 5);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            Assert.IsTrue(rig.App.Services.Sprites.Has(SpriteKeys.FxStatusIcebound), "premise: the shipped 065 ice overlay");
            int id = WildId(rig);
            rig.Frame(0.02f);
            rig.Board.SetCastLift(id, true);
            rig.Board.RecruitPulse(id);
            Assert.IsTrue(rig.Board.IceOverlayShown(id), "premise: the ice overlay");
            Assert.Greater(rig.Board.StatusTintStrength(id), 0f, "premise: the icebound tint");
            Assert.IsNotNull(rig.Board.StatusGlowColour(id), "premise: the empowered glow");
            Assert.IsTrue(rig.Board.CastOutlineShown(id), "premise: the lift outline");
            Assert.Greater(rig.Board.RecruitOutlineAlpha(id), 0f, "premise: the recruit outline");
            AssertOverlaysInsideTheStep(rig, id, "when made");
            rig.Frame(0.02f);
            AssertOverlaysInsideTheStep(rig, id, "after a tick");
        }

        private static void AssertOverlaysInsideTheStep(FxRig rig, int id, string when)
        {
            SpriteRenderer body = Body(rig, id);
            float bodyZ = body.transform.position.z;
            string[] names = { "StatusTint", "StatusGlow", "IceOverlay", "Outline", "RecruitOutline" };
            foreach (string name in names)
            {
                SpriteRenderer r = Part(rig, id, name);
                Assert.IsNotNull(r, "premise: " + name + " is drawn (" + when + ")");
                Assert.AreEqual(body.sortingOrder, r.sortingOrder, name + " sorts with its body (" + when + ")");
                float dz = r.transform.position.z - bodyZ;
                Assert.Less(dz, 0f, name + " is nearer than its body, ActorZ(id) (" + when + ")");
                Assert.Greater(dz, -0.0001f, name + " is farther than ActorZ(id + 1), one 0.0001 step nearer (" + when + ")");
            }
            float ice = Part(rig, id, "IceOverlay").transform.position.z;
            Assert.Less(ice, Part(rig, id, "StatusTint").transform.position.z, "the ice overlay is nearer than the tint (" + when + ")");
            Assert.Less(ice, Part(rig, id, "StatusGlow").transform.position.z, "the ice overlay is nearer than the glow (" + when + ")");
            // 068 (review 081 W-1): the lift outline, the glow and the recruit outline all draw OutlineOf(body) pixels — no exact depth tie
            // between them; the outline is farther than both (body < lift outline < tint / glow / recruit < ice).
            float outline = Part(rig, id, "Outline").transform.position.z;
            Assert.Greater(outline, Part(rig, id, "StatusGlow").transform.position.z, "the lift outline is farther than the glow (" + when + ")");
            Assert.Greater(outline, Part(rig, id, "RecruitOutline").transform.position.z, "the lift outline is farther than the recruit outline (" + when + ")");
        }

        /// <summary>
        /// The shipped art with the 065 effect set (the ice overlay) but without the DS-33 creature clip set (so a lunge is the code one,
        /// +5 ap, P-08), and cairnhound's picture replaced by a one-colour 16×16 square (creatures.json palette 'r'; the test only
        /// compares compositions, so the colour does not matter as long as it differs from what it covers — checked as a premise).
        /// </summary>
        private static PixelArtLibrary SolidAttacker(ContentDb db)
        {
            var drop = new HashSet<string>(StringComparer.Ordinal);
            foreach (MediaSet set in MediaValidator.Sets(db))
            {
                if (set.Name != MediaValidator.CreatureClipsSet) continue;
                foreach (string clipId in set.Ids) drop.Add(clipId);
            }
            string attacker = SpriteKeys.Creature("cairnhound");
            var names = new List<string>(SpriteBank.ArtFiles);
            names.AddRange(SpriteBank.OptionalArtFiles);
            var files = new List<KeyValuePair<string, string>>();
            foreach (string name in names)
            {
                var asset = Resources.Load<TextAsset>(SpriteBank.ResourcesFolder + name);
                if (asset == null) continue;
                JsonValue root = JsonReader.Parse(asset.text);
                var members = new List<KeyValuePair<string, JsonValue>>();
                foreach (KeyValuePair<string, JsonValue> m in root.Members)
                {
                    if (m.Key != "sprites")
                    {
                        members.Add(m);
                        continue;
                    }
                    var kept = new List<JsonValue>();
                    foreach (JsonValue sprite in m.Value.Items)
                    {
                        string spriteId = sprite["id"].AsString;
                        if (drop.Contains(spriteId)) continue;
                        kept.Add(spriteId == attacker ? Solid(attacker, 16, 16, 'r', 2) : sprite);   // 2 idle frames (DS-31: 2–4)
                    }
                    members.Add(new KeyValuePair<string, JsonValue>(m.Key, JsonValue.MakeArray(kept)));
                }
                files.Add(new KeyValuePair<string, string>(name + ".json", JsonWriter.Write(JsonValue.MakeObject(members))));
            }
            return PixelArtLibrary.ParseNamed(files);
        }

        /// <summary>
        /// 081 (review 077 W-A, P-49 / P-08): a same-row wild whose id is 1–19 higher lunges (+5 ap, the code lunge at its impact, t = 0.5
        /// of the clip) into an icebound, 60 %-tinted wild with 065's ice overlay. Where the attacker's picture is drawn, the composition
        /// through their row's order is exactly the attacker alone over the board — neither the smaller id's tint nor its ice overlay
        /// is drawn over it (premise: some of those pixels lie over the ice overlay and over the tint). ComposeRegion (AD-78).
        /// </summary>
        [Test]
        public void WA_ALargerIdLungingIntoAnIceboundTintedCreatureStaysInFront()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                b.Put("clodpup", 3, Side.Wild, 5, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100).Status("icebound", 5);
                b.Put("cairnhound", 3, Side.Wild, 6, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, art: SolidAttacker);
            SpriteBank bank = rig.App.Services.Sprites;
            Assert.IsTrue(bank.Has(SpriteKeys.FxStatusIcebound), "premise: the shipped 065 ice overlay");
            Assert.IsFalse(bank.Has(SpriteKeys.CreatureClip(SpriteKeys.Creature("cairnhound"), "attack")), "premise: no attack picture (the code lunge)");
            int target = IdOf(rig, "clodpup"), attacker = IdOf(rig, "cairnhound");
            Assert.That(attacker - target, Is.InRange(1, 19), "premise: the attacker's id is 1–19 higher");
            rig.Frame(0.02f);
            Assert.IsTrue(rig.Board.IceOverlayShown(target), "premise: the ice overlay");
            Assert.AreEqual(0.6f, rig.Board.StatusTintStrength(target), 0.01f, "premise: the tint at 60 %");
            SpriteRenderer attackerR = Body(rig, attacker), targetR = Body(rig, target);
            int order = targetR.sortingOrder;
            Assert.AreEqual(order, attackerR.sortingOrder, "premise: one row, one sorting order");
            Assert.AreEqual(5f, BoardView.LungeAp(0.5f, false), 1e-4f, "premise: the code lunge is 5 ap at t = 0.5");
            float x0 = attackerR.transform.localPosition.x;
            rig.Board.Lunge(attacker, new Pos(5, 3), 0.5f);
            Assert.AreEqual(-5f / 16f, attackerR.transform.localPosition.x - x0, 1e-4f, "premise: 5 ap towards the target");
            rig.Board.Particles.Clear();
            SpriteRenderer ice = Part(rig, target, "IceOverlay"), tint = Part(rig, target, "StatusTint");
            Assert.IsNotNull(ice, "premise: the ice overlay renderer");
            Assert.IsNotNull(tint, "premise: the tint renderer");
            var targetParts = new List<SpriteRenderer>();
            foreach (SpriteRenderer r in targetR.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.enabled && r.sortingOrder == order) targetParts.Add(r);
            }
            // cells (5, 3) and (6, 3): ap x 80 … 112; the pictures (lifted 3 ap) and below: ap y −64 … −44
            var rect = new RectInt(80, -64, 32, 20);
            Color32[] all = rig.Board.ComposeRegion(rect, order);
            attackerR.enabled = false;
            Color32[] noAttacker = rig.Board.ComposeRegion(rect, order);
            ice.enabled = false;
            Color32[] noIce = rig.Board.ComposeRegion(rect, order);
            ice.enabled = true;
            tint.enabled = false;
            Color32[] noTint = rig.Board.ComposeRegion(rect, order);
            tint.enabled = true;
            foreach (SpriteRenderer r in targetParts) r.enabled = false;
            Color32[] board = rig.Board.ComposeRegion(rect, order);
            attackerR.enabled = true;
            Color32[] attackerOnly = rig.Board.ComposeRegion(rect, order);
            foreach (SpriteRenderer r in targetParts) r.enabled = true;
            int attackerPx = 0, overIce = 0, overTint = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (attackerOnly[i].Equals(board[i])) continue;   // not an attacker pixel
                attackerPx++;
                if (!noAttacker[i].Equals(noIce[i]) && !noAttacker[i].Equals(attackerOnly[i])) overIce++;
                if (!noAttacker[i].Equals(noTint[i]) && !noAttacker[i].Equals(attackerOnly[i])) overTint++;
            }
            Assert.Greater(attackerPx, 0, "premise: the attacker's picture is in the region");
            Assert.Greater(overIce, 0, "premise: attacker pixels over the ice overlay (a wrong order would show)");
            Assert.Greater(overTint, 0, "premise: attacker pixels over the tinted body (a wrong order would show)");
            for (int i = 0; i < all.Length; i++)
            {
                if (attackerOnly[i].Equals(board[i])) continue;
                Assert.AreEqual(attackerOnly[i], all[i], "the larger id stays in front at ap (" + (rect.x + i % rect.width) + ", " + (rect.y + i / rect.width) + ")");
            }
        }

        /// <summary>
        /// 081 (review 077 W-I, P-29 "보스는 32×32 덮개"): an icebound boss and an icebound wild on one board — the boss's ice overlay is
        /// the bank's 32×32 <c>fx_status_icebound_boss</c> and the wild's the 16×16 <c>fx_status_icebound</c> (one cache slot each).
        /// </summary>
        [Test]
        public void WI_AnIceboundBossUsesTheBossIceArtNextToAnIceboundWild()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 7);
                b.Hero("sparknut", 5, 2, 4);
                b.Put("clodpup", 3, Side.Wild, 8, 4).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100).Status("icebound", 5);
                b.Put("moundmother", 1, Side.Wild, 5, 4).Hp(91).Ai(WildAiState.Sleeping).Next(100).Status("icebound", 5);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            SpriteBank bank = rig.App.Services.Sprites;
            Assert.IsTrue(bank.Has(SpriteKeys.FxStatusIcebound), "premise: the shipped 065 ice overlay");
            Assert.IsTrue(bank.Has(SpriteKeys.FxStatusIceboundBoss), "premise: the shipped 065 boss ice overlay");
            rig.Frame(0.02f);
            int boss = -1, wild = IdOf(rig, "clodpup");
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.IsBoss) boss = c.Id;
            }
            Assert.IsTrue(rig.Board.IsCreatureShown(boss), "premise: the boss is drawn");
            Assert.IsTrue(rig.Board.IceOverlayShown(boss), "premise: the boss's ice overlay");
            Assert.IsTrue(rig.Board.IceOverlayShown(wild), "premise: the wild's ice overlay");
            SpriteRenderer bossIceR = Part(rig, boss, "IceOverlay"), wildIceR = Part(rig, wild, "IceOverlay");
            Assert.IsNotNull(bossIceR, "premise: the boss's IceOverlay renderer");
            Assert.IsNotNull(wildIceR, "premise: the wild's IceOverlay renderer");
            Sprite bossIce = bossIceR.sprite, wildIce = wildIceR.sprite;
            Assert.IsTrue(bossIce == bank.Get(SpriteKeys.FxStatusIceboundBoss), "the boss draws fx_status_icebound_boss");
            Assert.AreEqual(32f, bossIce.rect.width, "the boss overlay is 32 ap wide");
            Assert.AreEqual(32f, bossIce.rect.height, "the boss overlay is 32 ap tall");
            Assert.IsTrue(wildIce == bank.Get(SpriteKeys.FxStatusIcebound), "the wild draws fx_status_icebound");
            Assert.AreEqual(16f, wildIce.rect.width, "the wild overlay is 16 ap wide");
            Assert.AreEqual(16f, wildIce.rect.height, "the wild overlay is 16 ap tall");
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
            AssertEmoPicture(rig, id, SpriteKeys.EmoAlert, art);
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
            AssertEmoPicture(rig, id, SpriteKeys.EmoLost, art);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// 081 (review 077 W-B): the icon drawn over <paramref name="id"/> — with the art, the bank's <paramref name="key"/> picture itself;
        /// without it, an 8×8 ap code glyph (P-30) that is no bank picture.
        /// </summary>
        private static void AssertEmoPicture(FxRig rig, int id, string key, bool art)
        {
            Sprite drawn = EmoOf(rig, id).sprite;
            Assert.IsFalse(drawn == null, "an icon picture");
            if (art)
            {
                Assert.IsTrue(drawn == rig.App.Services.Sprites.Get(key), "the " + key + " picture is drawn");
                return;
            }
            Assert.AreEqual(8f, drawn.rect.width, "the 8×8 ap code glyph");
            Assert.AreEqual(8f, drawn.rect.height, "the 8×8 ap code glyph");
        }

        /// <summary>
        /// 081 (review 077 W-B, P-30 "한 생물에 아이콘은 하나(새 것이 이전 것을 바꿈)"): on one board "!" over one wild and then "?" over
        /// another each draw their own picture — with 065's art the bank's <c>emo_alert</c> / <c>emo_lost</c> (so a shared cache slot or
        /// swapped keys fail), without it two different 8×8 code glyphs — and a "?" shown over the wild with the "!" replaces it with the
        /// "?" picture. The icons are shown through the board's playback API (no step is played).
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void WB_AlertThenLostOnOneBoardDrawTheirOwnPictures(bool art)
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                b.Put("clodpup", 3, Side.Wild, 5, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                b.Put("cairnhound", 3, Side.Wild, 7, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: !art);
            SpriteBank bank = rig.App.Services.Sprites;
            Assert.AreEqual(art, bank.Has(SpriteKeys.EmoAlert), "premise: " + (art ? "the shipped emo_alert" : "no emo_alert"));
            Assert.AreEqual(art, bank.Has(SpriteKeys.EmoLost), "premise: " + (art ? "the shipped emo_lost" : "no emo_lost"));
            int first = IdOf(rig, "clodpup"), second = IdOf(rig, "cairnhound");
            rig.Frame(0.02f);
            Assert.IsTrue(rig.Board.IsCreatureShown(first) && rig.Board.IsCreatureShown(second), "premise: both wilds are drawn");
            rig.Board.ShowEmo(first, EmoKind.Alert);
            rig.Frame(0.02f);
            Assert.AreEqual(EmoKind.Alert, rig.Board.EmoShown(first), "premise: \"!\"");
            AssertEmoPicture(rig, first, SpriteKeys.EmoAlert, art);
            Sprite alert = EmoOf(rig, first).sprite;
            rig.Board.ShowEmo(second, EmoKind.Lost);
            rig.Frame(0.02f);
            Assert.AreEqual(EmoKind.Lost, rig.Board.EmoShown(second), "premise: \"?\"");
            AssertEmoPicture(rig, second, SpriteKeys.EmoLost, art);
            Sprite lost = EmoOf(rig, second).sprite;
            Assert.IsFalse(SamePixels(alert, lost), "\"!\" and \"?\" are different pictures");
            Assert.IsTrue(EmoOf(rig, first).sprite == alert, "the \"!\" keeps its picture while the \"?\" is shown");
            rig.Board.ShowEmo(first, EmoKind.Lost);
            rig.Frame(0.02f);
            Assert.AreEqual(EmoKind.Lost, rig.Board.EmoShown(first), "premise: \"?\" replaced \"!\"");
            AssertEmoPicture(rig, first, SpriteKeys.EmoLost, art);
            Assert.IsTrue(EmoOf(rig, first).sprite == lost, "the \"?\" over the first wild is the same \"?\" picture");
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
        /// frame 2 (dot) until 0.48 s (× 0.8), then it is gone; the renderer colour is the use colour, and the particle view's size is
        /// the drawn one (3, 3, 1 — review 077 W-G).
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
                    // 081 (review 077 W-G): the view reports the size drawn — 3 for the crosses (frames 0 / 1), 1 for the dot (frame 2)
                    Assert.AreEqual(frames[k] == 2 ? 1 : 3, pool.Particles.Live[0].SizeAp, "the view's size of frame " + frames[k] + " at " + ages[k] + " s");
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
                Assert.AreEqual(3, pool.Particles.Live[0].SizeAp, "the code cross is 3 ap");
                pool.Particles.Tick(0.01f);
                pool.Particles.Tick(0.33f);
                AssertPixels(Pattern("#"), pool.Only().sprite, "the code dot");
                Assert.AreEqual(1, pool.Particles.Live[0].SizeAp, "the code dot is 1 ap");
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
                Assert.AreEqual(3, pool.Particles.Live[0].SizeAp, "frame 1 is drawn 3×3 (review 077 W-G)");
                pool.Particles.Tick(0.09f);
                Assert.IsTrue(pool.Only().sprite == pool.Bank.Get(SpriteKeys.FxSparkle, 2), "fx_sparkle frame 2 at 0.42 s");
                Assert.AreEqual(1, pool.Particles.Live[0].SizeAp, "frame 2 is the 1 ap dot");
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

        /// <summary>
        /// Review 077 W-F (DECISIONS 065 ruling "fx_spike 1번 장은 꼭대기", P-35 rise 0.05 s / back 0.10 s): at 30 fps (dt = 1/30 s) no
        /// frame lands on the 5 ap peak — 1/30 s is still rising (frame 0) and 2/30 s is already on the way back (4 ap). With the
        /// shipped <c>fx_spike</c> (premise: 2 frames) the spikes show frame 1 on exactly one frame, the first with age ≥ 0.05 s
        /// (2/30 s), and frame 0 on the frames after it (3/30 and 4/30 s; the next frame, 5/30 s, is past their 0.15 s).
        /// </summary>
        [Test]
        public void WF_AtThirtyFpsTheSpikeShowsFrameOneOnTheFirstFrameAfterTheRise()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Trap("trap_spike", 3, 3, true);
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            SpriteBank bank = rig.App.Services.Sprites;
            Assert.AreEqual(2, bank.FrameCount(SpriteKeys.FxSpike), "premise: the shipped 2-frame fx_spike");
            Sprite low = bank.Get(SpriteKeys.FxSpike, 0), peak = bank.Get(SpriteKeys.FxSpike, 1);
            rig.Press(GameKey.D);
            Assert.IsNotNull(FxRig.First<TrapTriggeredEvent>(rig.Session.LastResult), "premise: triggered");
            for (int i = 0; i < 3000 && CountSpikes(rig) == 0; i++) rig.Frame(0.001f);
            Assert.AreEqual(3, CountSpikes(rig), "premise: three spikes (age 0)");
            const float dt = 1f / 30f;
            int peakFrames = 0, peakStep = -1, framesAfter = 0;
            for (int step = 1; step <= 4; step++)   // ages 1/30 … 4/30 s; the 5th frame (5/30 s ≥ 0.15 s) ends them
            {
                rig.Frame(dt);
                float age = step * dt;
                List<SpriteRenderer> shown = Named(rig, "Fx spike");
                Assert.AreEqual(3, shown.Count, "three spikes drawn at " + age + " s");
                bool top = shown[0].sprite == peak;
                foreach (SpriteRenderer r in shown)
                {
                    Assert.IsTrue(r.sprite == low || r.sprite == peak, "an fx_spike frame at " + age + " s");
                    Assert.AreEqual(top, r.sprite == peak, "the three spikes show the same frame at " + age + " s");
                }
                if (top)
                {
                    peakFrames++;
                    peakStep = step;
                }
                else if (peakStep > 0) framesAfter++;
            }
            Assert.AreEqual(1, peakFrames, "frame 1 on exactly one frame");
            Assert.AreEqual(2, peakStep, "the first frame with age ≥ 0.05 s (2/30 s)");
            Assert.AreEqual(2, framesAfter, "frame 0 on the frames after it (3/30 and 4/30 s)");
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

        /// <summary>Clip-less art with a one-colour (tiles.json root palette key 'z') moss <c>grass_front_0</c> / <c>_1</c> in place of two
        /// pictures no grass map draws, so a leaf pixel is known by its colour. The colour is read back from the parsed palette
        /// (<see cref="LeafColour"/>) — the test does not depend on what 'z' is (081, review 069 R-2).</summary>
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

        /// <summary>The one colour of the injected <see cref="RedLeaves"/> leaves, read from the parsed palette (every pixel checked).</summary>
        private static Color32 LeafColour(FxRig rig)
        {
            uint[] px = rig.App.Services.Sprites.RenderPixels(SpriteKeys.Tile("moss", "grass_front_0"), 0, out int w, out int h);
            Assert.IsNotNull(px, "premise: the injected leaves");
            Assert.AreEqual(16 * 8, w * h, "premise: 16×8 leaves");
            for (int i = 1; i < px.Length; i++) Assert.AreEqual(px[0], px[i], "premise: one-colour leaves");
            Color32 c = SpriteBank.Unpack(px[0]);
            Assert.AreEqual(255, (int)c.a, "premise: opaque leaves");
            return c;
        }

        /// <summary>The 9×5 room with visible tall grass at (4, 2) and the hero (sparknut) at (4, 3) below it; <paramref name="status"/>
        /// (null = none) on the hero.</summary>
        private static Func<ContentDb, ScenarioBuilder> GrassAbove(string status) => db =>
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 5);
            b.Grass((4, 2));
            PutSpec hero = b.Hero("sparknut", 5, 4, 3);
            if (status != null) hero.Status(status, 5);
            return b;
        };

        /// <summary>Presses W (north into the grass) and returns the hero's move clip once it plays.</summary>
        private static Clip WalkNorth(FxRig rig, int hero)
        {
            rig.Press(GameKey.W);
            Assert.IsNotNull(FxRig.First<CreatureMovedEvent>(rig.Session.LastResult, e => e.Id == hero && e.To == new Pos(4, 2)), "premise: north into the grass");
            Clip move = null;
            for (int i = 0; i < 3000 && move == null; i++)
            {
                if (rig.Player.Current != null && rig.Player.Current.Kind == "move") move = rig.Player.Current;
                else rig.Frame(0.001f);
            }
            Assert.IsNotNull(move, "premise: a move clip");
            return move;
        }

        /// <summary>
        /// Review 066 W2-1 (P-37 "앞 잎", P-49 rows, ruling E-3) and review 077 W-D: the hero walks north from (4, 3) into the visible
        /// tall grass at (4, 2). Half way through the move clip its feet are still in row 3, so it is drawn over (4, 2)'s leaves (they
        /// are under every body pixel). The cover switches at once: on the frame the hero's order becomes row 2's (its feet cross
        /// row 2's bottom line, at about t = 0.81 of the move with the 3 ap lift) the leaves cover every body pixel in their rows, and
        /// on the frame before they cover none — the order is per row, not a row-by-row reveal. In the clip's last frames (t ≥ 0.9,
        /// before the step-end sync) the cover holds: each body pixel there composes as the leaf colour at the leaves' alpha over the
        /// body (the leaves are the cell's bottom 8 ap, fading out as the grass is trampled). ComposeRegion through
        /// <see cref="BoardLayers.Effect"/>.
        /// </summary>
        [Test]
        public void W2_1_WalkingNorthIntoTallGrassTheLeavesCoverTheFeetAtOnceNearTheClipEnd()
        {
            FxRig rig = FxRig.Start(GrassAbove(null), art: RedLeaves);
            Assert.IsTrue(rig.App.Services.Sprites.Has(SpriteKeys.Tile("moss", "grass_front_0")), "premise: the injected leaves");
            int hero = rig.Session.World.Hero.Id;
            Assert.AreEqual(3f, rig.Board.LiftOf(hero), 1e-4f, "premise: P-49 3 ap lift");
            rig.Settle();
            Clip move = WalkNorth(rig, hero);
            float length = move.Seconds;
            // half way: the feet in row 3 — the body is in front of row 2's leaves
            while (rig.Player.Current == move && rig.Player.ClipTime < 0.5f * length) rig.Frame(0.002f);
            Assert.IsTrue(rig.Player.Current == move, "premise: still in the clip at half way");
            Cover(rig, hero, out int body, out int covered, out _);
            Assert.Greater(body, 0, "premise: body pixels over the leaves' area half way");
            Assert.AreEqual(0, covered, "half way (feet in row 3): no leaf over the body");
            // the switch frame (review 077 W-D): the order changes from row 3's to row 2's in one frame, and the cover with it
            SpriteRenderer heroR = Body(rig, hero);
            int rowThree = BoardLayers.Creature + 1 + 3, rowTwo = BoardLayers.Creature + 1 + 2;
            Assert.AreEqual(rowThree, heroR.sortingOrder, "premise: half way the feet's row is 3");
            int coveredBefore = -1, bodyBefore = 0;
            for (int i = 0; i < 1000 && rig.Player.Current == move && heroR.sortingOrder == rowThree; i++)
            {
                Cover(rig, hero, out bodyBefore, out coveredBefore, out _);
                rig.Frame(0.002f);
            }
            Assert.IsTrue(rig.Player.Current == move, "premise: the order switches inside the clip (before the sync)");
            Assert.AreEqual(rowTwo, heroR.sortingOrder, "the feet's row becomes 2");
            Assert.Less(rig.Player.ClipTime, 0.9f * length, "the switch comes before t = 0.9 of the clip (about t = 0.81)");
            Assert.Greater(bodyBefore, 0, "premise: body pixels in the leaves' rows on the frame before the switch");
            Assert.AreEqual(0, coveredBefore, "the frame before the switch: no leaf over the body");
            Cover(rig, hero, out body, out covered, out int wrong);
            Assert.Greater(body, 0, "premise: body pixels in the leaves' rows on the switch frame");
            Assert.AreEqual(body, covered, "the switch frame: every body pixel in the leaves' rows is under the leaves at once");
            Assert.AreEqual(0, wrong, "leaf colour at the leaves' alpha over the body (switch frame)");
            // the last frames before the sync
            while (rig.Player.Current == move && rig.Player.ClipTime < 0.9f * length) rig.Frame(0.002f);
            Assert.IsTrue(rig.Player.Current == move, "premise: still in the clip (before the sync) at t ≥ 0.9");
            Cover(rig, hero, out body, out covered, out wrong);
            Assert.Greater(body, 0, "premise: body pixels in the leaves' rows (the bottom rows of the picture)");
            Assert.AreEqual(body, covered, "every body pixel in the leaves' rows is under the leaf colour");
            Assert.AreEqual(0, wrong, "leaf colour at the leaves' alpha over the body");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Review 077 W-C (P-49, 077 "the order is copied to its overlays"): the W2-1 walk with a soaked hero (P-29 tint) whose lift
        /// outline (P-16 / P-17 cast fallback) and recruit outline (P-33) are switched on half way through the move clip, while the feet
        /// are still in row 3. The order switch copies the body's order to them at once (checked straight after
        /// <see cref="BoardView.SetMoveProgress"/>, before a board tick redraws them), and at t ≥ 0.9 of the move (before the step-end
        /// sync) the body has row 2's order (the feet's row, <c>Creature + 1 + 2</c>) and the tint, the lift outline and the recruit
        /// outline have the same order.
        /// </summary>
        [Test]
        public void WC_DuringAMoveTheTintAndTheOutlinesTakeTheFeetRowOrder()
        {
            FxRig rig = FxRig.Start(GrassAbove("soaked"), art: RedLeaves);
            int hero = rig.Session.World.Hero.Id;
            rig.Settle();
            Assert.Greater(rig.Board.StatusTintStrength(hero), 0f, "premise: the soaked tint");
            Clip move = WalkNorth(rig, hero);
            float length = move.Seconds;
            while (rig.Player.Current == move && rig.Player.ClipTime < 0.5f * length) rig.Frame(0.002f);
            Assert.IsTrue(rig.Player.Current == move, "premise: still in the clip at half way");
            int rowThree = BoardLayers.Creature + 1 + 3, rowTwo = BoardLayers.Creature + 1 + 2;
            rig.Board.SetCastLift(hero, true);
            rig.Board.RecruitPulse(hero);
            Assert.IsTrue(rig.Board.CastOutlineShown(hero), "premise: the lift outline");
            Assert.Greater(rig.Board.RecruitOutlineAlpha(hero), 0f, "premise: the recruit outline");
            Assert.AreEqual(rowThree, Body(rig, hero).sortingOrder, "premise: half way the feet's row is 3");
            string[] overlays = { "StatusTint", "Outline", "RecruitOutline" };
            foreach (string name in overlays)
            {
                SpriteRenderer r = Part(rig, hero, name);
                Assert.IsNotNull(r, "premise: " + name + " is drawn half way");
                Assert.AreEqual(rowThree, r.sortingOrder, "premise: " + name + " sorts with the body half way");
            }
            // the copy in the order switch itself: straight after the board's move progress, before a Board.Tick redraws the overlays
            // (the player sets its own progress again on the next frame)
            rig.Board.SetMoveProgress(0.95f);
            Assert.AreEqual(rowTwo, Body(rig, hero).sortingOrder, "premise: at t = 0.95 the feet's row is 2");
            foreach (string name in overlays)
            {
                SpriteRenderer r = Part(rig, hero, name);
                Assert.IsNotNull(r, "premise: " + name + " is drawn at t = 0.95");
                Assert.AreEqual(rowTwo, r.sortingOrder, name + " switches with the body (no Tick between)");
            }
            while (rig.Player.Current == move && rig.Player.ClipTime < 0.9f * length) rig.Frame(0.002f);
            Assert.IsTrue(rig.Player.Current == move, "premise: still in the clip (before the sync) at t ≥ 0.9");
            Assert.IsTrue(rig.Board.CastOutlineShown(hero), "premise: the lift outline is still on");
            Assert.Greater(rig.Board.RecruitOutlineAlpha(hero), 0f, "premise: the recruit pulse is still on (0.40 s)");
            Assert.AreEqual(rowTwo, Body(rig, hero).sortingOrder, "the body: the feet's row 2");
            foreach (string name in overlays)
            {
                SpriteRenderer r = Part(rig, hero, name);
                Assert.IsNotNull(r, name + " is drawn at t ≥ 0.9");
                Assert.AreEqual(rowTwo, r.sortingOrder, name + " has the body's feet-row order at t ≥ 0.9");
            }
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
            Color32 leaf = LeafColour(rig);
            body = covered = wrong = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (noLeaves[i].Equals(neither[i])) continue;
                body++;
                if (all[i].Equals(noLeaves[i])) continue;
                covered++;
                Color32 b = noLeaves[i];
                bool near = Math.Abs(all[i].r - (leaf.r * alpha + b.r * (1f - alpha))) <= 2f && Math.Abs(all[i].g - (leaf.g * alpha + b.g * (1f - alpha))) <= 2f &&
                            Math.Abs(all[i].b - (leaf.b * alpha + b.b * (1f - alpha))) <= 2f;
                if (!near) wrong++;
            }
        }
    }
}
