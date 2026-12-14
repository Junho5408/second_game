using System;
using System.Collections.Generic;
using NUnit.Framework;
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
    /// SPIRITDEPTHS-066 (WP5): P-47 ambient particles, P-48 light halo and light band, P-49 creature shadows, lift and front-back order.
    /// </summary>
    public class AmbienceTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static void Run(FxRig rig, float seconds, Action each = null)
        {
            int frames = Mathf.RoundToInt(seconds * 60f);
            for (int i = 0; i < frames; i++)
            {
                rig.Frame(1f / 60f);
                each?.Invoke();
            }
        }

        // ------------------------------------------------------------------ P-47

        /// <summary>P-47 AC-01: 10 visible tall grass cells (moss) for 8 s → 20 ± 8 spores made.</summary>
        [Test]
        public void P47_AC01_SporesFromVisibleGrass()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 5);
                b.Grass((1, 1), (2, 1), (3, 1), (4, 1), (5, 1), (6, 1), (7, 1), (8, 1), (9, 1), (10, 1));
                b.Hero("sparknut", 5, 6, 4);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int visible = 0;
            for (int x = 1; x <= 10; x++)
            {
                if (rig.Board.ShadeAt(new Pos(x, 1)) == CellShade.Visible) visible++;
            }
            Assert.AreEqual(10, visible, "premise: 10 visible tall grass cells");
            int spores0 = rig.Board.Particles.SpawnedOf("spore");
            Run(rig, 8f);
            int made = rig.Board.Particles.SpawnedOf("spore") - spores0;
            Assert.That(made, Is.InRange(12, 28), "spores in 8 s (20 ± 8)");
            foreach (ParticleView v in rig.Board.Particles.Live)
            {
                if (v.Kind != "spore") continue;
                Assert.IsTrue(v.Ambient, "ambient");
                Assert.IsTrue(v.SourceCell.HasValue && v.SourceCell.Value.Y == 1, "from a grass cell");
            }
        }

        /// <summary>
        /// P-47 AC-02: more than 100 visible spore sources → at most 48 ambient particles at any time (the cap is reached). Tall grass
        /// blocks sight (sight² 72), so 100 tall grass cells cannot all be in view — the sources are tall grass and water (the same moss
        /// spore source).
        /// </summary>
        [Test]
        public void P47_AC02_AtMost48()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(13, 13);
                var water = new List<(int x, int y)>();
                for (int y = 1; y <= 13; y++)
                {
                    for (int x = 1; x <= 13; x++)
                    {
                        if (Math.Abs(x - 7) <= 1 && Math.Abs(y - 7) <= 1) continue;
                        water.Add((x, y));
                    }
                }
                b.Water(water.ToArray());
                b.Grass((1, 1), (13, 1), (1, 13), (13, 13));   // the corners (in sight: 6² + 6² = 72)
                b.Hero("sparknut", 5, 7, 7);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            Assert.GreaterOrEqual(rig.Board.AmbientSourceCount, 100, "premise: 100+ visible spore sources");
            int peak = 0;
            Run(rig, 10f, () =>
            {
                Assert.LessOrEqual(rig.Board.Particles.AmbientCount, ParticlePool.AmbientCap, "at most 48");
                peak = Math.Max(peak, rig.Board.Particles.AmbientCount);
            });
            Assert.AreEqual(ParticlePool.AmbientCap, peak, "premise: the sources would make more (the cap is reached)");
        }

        /// <summary>
        /// P-47 AC-03: remembered cells out of sight make no ambient particles; a cell leaving the sight stops and its particles fade
        /// within 0.20 s.
        /// </summary>
        [Test]
        public void P47_AC03_NothingFromRememberedCells()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(20, 3);
                b.Grass((10, 2), (14, 2), (15, 1), (16, 3));
                b.Hero("sparknut", 5, 2, 2);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            Pos near = new Pos(10, 2);
            Assert.AreEqual(CellShade.Visible, rig.Board.ShadeAt(near), "premise: (10,2) in sight");
            foreach (Pos p in new[] { new Pos(14, 2), new Pos(15, 1), new Pos(16, 3) })
                Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(p), "premise: remembered " + p);
            Run(rig, 8f, () =>
            {
                foreach (ParticleView v in rig.Board.Particles.Live)
                {
                    if (v.Kind == "spore") Assert.AreEqual(near, v.SourceCell, "spores only from the visible cell");
                }
            });
            Assert.Greater(rig.Board.Particles.SpawnedOf("spore"), 0, "premise: the visible cell makes spores");
            for (int i = 0; i < 600 && rig.Board.Particles.CountOf("spore") == 0; i++) rig.Frame(1f / 60f);
            Assert.Greater(rig.Board.Particles.CountOf("spore"), 0, "premise: a spore in the air");
            int sources = rig.Board.AmbientSourceCount;
            rig.Press(GameKey.A);
            for (int i = 0; i < 400 && rig.Board.ShadeAt(near) == CellShade.Visible; i++) rig.Frame(0.005f);
            Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(near), "premise: out of sight from (1,2)");
            Assert.AreEqual(sources - 1, rig.Board.AmbientSourceCount, "the grass is no source any more");
            rig.Frame(BoardView.AmbientFadeSeconds + 0.02f);
            Assert.AreEqual(0, rig.Board.Particles.CountOf("spore"), "its spores faded within 0.20 s");
            int made = rig.Board.Particles.SpawnedOf("spore");
            Run(rig, 4f);
            Assert.AreEqual(made, rig.Board.Particles.SpawnedOf("spore"), "none made while remembered");
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ P-48

        /// <summary>
        /// P-48 AC-01: light Normal → Dim (the light event) → 0.50 s later the halo radius is 3.0 cells (±0.05) and the corner darkness
        /// 0.125 (±0.01); 1.0 s later 2.5 and 0.25.
        /// </summary>
        [Test]
        public void P48_AC01_NormalToDim()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Light(db.Balance.Get("lightDim") + 1);
                b.Hero("sparknut", 5, 4, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Frame(0.02f);
            Assert.AreEqual(LightBand.Normal, rig.Board.LightBandShown, "premise: normal light");
            Assert.AreEqual(3.5f, rig.Board.HaloRadiusCells, 1e-4f);
            Assert.AreEqual(0f, rig.Board.EdgeDarkAlpha, 1e-4f);
            for (int i = 0; i < 20 && rig.Board.LightBandShown == LightBand.Normal; i++)
            {
                rig.Press(GameKey.Space);
                for (int j = 0; j < 400 && rig.Board.LightBandShown == LightBand.Normal && rig.Player.Current != null; j++) rig.Frame(0.001f);
                if (rig.Board.LightBandShown == LightBand.Normal) rig.Settle();
            }
            Assert.AreEqual(LightBand.Dim, rig.Board.LightBandShown, "premise: the light crossed into Dim");
            Assert.IsNotNull(FxRig.First<LightChangedEvent>(rig.Session.LastResult, e => e.Band == LightBand.Dim && e.Crossed), "premise: the event");
            Assert.AreEqual(3.5f, rig.Board.HaloRadiusCells, 1e-4f, "the change starts from the normal halo (fresh frame)");
            rig.Frame(0.5f);
            Assert.AreEqual(3.0f, rig.Board.HaloRadiusCells, 0.05f, "0.50 s: radius 3.0");
            Assert.AreEqual(0.125f, rig.Board.EdgeDarkAlpha, 0.01f, "0.50 s: corner darkness 0.125");
            rig.Frame(0.5f);
            Assert.AreEqual(2.5f, rig.Board.HaloRadiusCells, 0.05f, "1.0 s: radius 2.5");
            Assert.AreEqual(0.25f, rig.Board.EdgeDarkAlpha, 0.01f, "1.0 s: corner darkness 0.25");
            Color32 dim = rig.Board.HaloColour;
            Assert.AreEqual(new Color32(0xE8, 0xC0, 0x80, 255), dim, "the dim colour");
            Assert.That(rig.Board.HaloAlpha, Is.InRange(0.12f - 0.03f - 1e-4f, 0.12f + 0.03f + 1e-4f), "a 0.12 ± 0.03 flicker");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-48 AC-02: light out → the corner darkness is 0.45 and the screen centre 0 (the drawn edge texture too).</summary>
        [Test]
        public void P48_AC02_OutDarkensTheEdges()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Light(0);
                b.Hero("sparknut", 5, 4, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Frame(0.02f);
            Assert.AreEqual(LightBand.Out, rig.Board.LightBandShown, "premise: light out");
            Assert.AreEqual(0.45f, rig.Board.EdgeDarkAlpha, 1e-4f);
            var size = new Vector2(1920f, 1080f);
            Assert.AreEqual(0.45f, rig.Board.EdgeDarkAt(Vector2.zero, size), 1e-3f, "corner 0.45");
            Assert.AreEqual(0.45f, rig.Board.EdgeDarkAt(size, size), 1e-3f, "the other corner");
            Assert.AreEqual(0f, rig.Board.EdgeDarkAt(size / 2f, size), 1e-4f, "centre 0");
            Assert.AreEqual(0f, rig.Board.EdgeDarkAt(new Vector2(960f + 0.45f * 1080f - 1f, 540f), size), 1e-4f, "0 inside 45 % of the short side");
            Assert.AreEqual(1.5f, rig.Board.HaloRadiusCells, 1e-4f, "radius 1.5");
            SpriteRenderer edge = null;
            if (rig.Board.ViewCamera != null)
            {
                foreach (SpriteRenderer r in rig.Board.ViewCamera.GetComponentsInChildren<SpriteRenderer>(false))
                {
                    if (r.gameObject.name == "EdgeDarkness") edge = r;
                }
            }
            Assert.IsNotNull(edge, "the edge darkness is drawn under the board camera");
            Assert.IsTrue(edge.enabled);
            Assert.AreEqual(0.45f, edge.color.a, 1e-4f);
            uint[] px = SpriteBank.PixelsOf(edge.sprite, out int w, out int h);
            Assert.IsNotNull(px, "premise: readable");
            Assert.GreaterOrEqual((int)SpriteBank.Unpack(px[0]).a, 240, "the corner texel is (nearly) full (× 0.45)");
            Assert.AreEqual(0, SpriteBank.Unpack(px[(h / 2) * w + w / 2]).a, "the centre texel is clear");
        }

        /// <summary>P-48 AC-03: a foxfire out of sight has no halo; one in sight has its small halo.</summary>
        [Test]
        public void P48_AC03_NoHaloOutOfSight()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Wall((5, 1), (5, 2), (5, 3), (5, 4), (5, 5));
                b.Hero("sparknut", 5, 2, 3);
                b.Put("foxfire", 3, Side.Wild, 8, 3).Ai(WildAiState.Sleeping).Next(100);
                b.Put("foxfire", 3, Side.Wild, 3, 1).Ai(WildAiState.Sleeping).Next(100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Frame(0.02f);
            int hidden = -1, seen = -1;
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.SpeciesId != "foxfire") continue;
                if (c.Pos == new Pos(8, 3)) hidden = c.Id;
                else seen = c.Id;
            }
            Assert.IsFalse(rig.Board.IsCreatureShown(hidden), "premise: behind the wall");
            Assert.IsFalse(rig.Board.HaloShownFor(hidden), "no halo out of sight");
            Assert.IsTrue(rig.Board.IsCreatureShown(seen), "premise: in sight");
            Assert.IsTrue(rig.Board.HaloShownFor(seen), "the small halo in sight");
        }

        // ------------------------------------------------------------------ P-49

        /// <summary>P-49 AC-01: one shadow per shown creature; a creature's shadow moves with it (staying on the ground of its cell).</summary>
        [Test]
        public void P49_AC01_ShadowsFollow()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 3, 3);
                b.Put("sparknut", 5, Side.Ally, 2, 2);
                b.Put("stormjelly", 4, Side.Wild, 7, 2).Ai(WildAiState.Sleeping).Next(100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Frame(0.02f);
            Assert.AreEqual(rig.Board.ShownCreatureCount, rig.Board.CreatureShadowCount, "one shadow per shown creature");
            Assert.AreEqual(3, rig.Board.CreatureShadowCount);
            int hero = rig.Session.World.Hero.Id;
            Vector2 Ground(Pos p) => (Vector2)BoardView.CellCenter(p) + new Vector2(0f, -0.5f + BoardView.ShadowCentreAp / 16f);
            Vector2 s0 = rig.Board.ShadowCentre(hero).Value;
            Assert.AreEqual(Ground(new Pos(3, 3)).x, s0.x, 1e-4f);
            Assert.AreEqual(Ground(new Pos(3, 3)).y, s0.y, 1e-4f, "3 ap above the cell's bottom");
            rig.Press(GameKey.D);
            rig.Frame(0.05f);
            Vector2 mid = rig.Board.ShadowCentre(hero).Value;
            Assert.Greater(mid.x, s0.x + 0.2f, "it moves with the creature");
            Assert.AreEqual(rig.Board.SpriteCenter(hero).x, mid.x, 1e-4f, "under the picture");
            Assert.AreEqual(s0.y, mid.y, 1e-4f, "on the ground (no hop)");
            rig.Settle();
            Vector2 s1 = rig.Board.ShadowCentre(hero).Value;
            Assert.AreEqual(Ground(new Pos(4, 3)).x, s1.x, 1e-4f, "under the new cell");
            Assert.AreEqual(Ground(new Pos(4, 3)).y, s1.y, 1e-4f);
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-49 AC-02: a 16 ap creature's picture bottom is its cell's bottom + 3 ap (floating species + 2, ± the 1 ap bob); shadow sizes
        /// 10×3 (alpha 0.45) and 8×2 (0.30).
        /// </summary>
        [Test]
        public void P49_AC02_TheLift()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 3, 3);
                b.Put("stormjelly", 4, Side.Wild, 6, 3).Ai(WildAiState.Sleeping).Next(100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Frame(0.02f);
            int hero = rig.Session.World.Hero.Id, jelly = -1;
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.SpeciesId == "stormjelly") jelly = c.Id;
            }
            Assert.AreEqual(BoardView.LiftAp, rig.Board.LiftOf(hero), 1e-4f, "3 ap");
            Sprite picture = rig.Board.CreatureSprite(hero);
            Assert.AreEqual(16f, picture.rect.height, "premise: a 16 ap picture");
            float bottom = rig.Board.CreaturePosition(hero).Value.y - (picture.pivot.y / picture.pixelsPerUnit);
            float cellBottom = BoardView.CellCenter(new Pos(3, 3)).y - 0.5f;
            Assert.AreEqual(cellBottom + 3f / 16f, bottom, 1e-4f, "the picture's bottom = the cell's bottom + 3 ap");
            float lowest = float.MaxValue, highest = float.MinValue;
            for (int i = 0; i < 80; i++)
            {
                rig.Frame(1f / 40f);
                float lift = rig.Board.LiftOf(jelly);
                lowest = Math.Min(lowest, lift);
                highest = Math.Max(highest, lift);
                Assert.AreEqual(Mathf.Round(lift), lift, 1e-4f, "whole ap");
            }
            Assert.AreEqual(BoardView.LiftAp + BoardView.FloatLiftAp, lowest, 1e-4f, "a floating species: 2 ap more");
            Assert.AreEqual(BoardView.LiftAp + BoardView.FloatLiftAp + BoardView.FloatBobAp, highest, 1e-4f, "with a 1 ap bob");
            SpriteRenderer heroShadow = null, jellyShadow = null;
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.gameObject.name != "CreatureShadow" || !r.enabled) continue;
                Vector2 at = r.transform.localPosition;
                if (Vector2.Distance(at, rig.Board.ShadowCentre(hero).Value) < 1e-4f) heroShadow = r;
                if (Vector2.Distance(at, rig.Board.ShadowCentre(jelly).Value) < 1e-4f) jellyShadow = r;
            }
            Assert.IsNotNull(heroShadow);
            Assert.IsNotNull(jellyShadow);
            Assert.AreEqual(10f, heroShadow.sprite.rect.width);
            Assert.AreEqual(3f, heroShadow.sprite.rect.height);
            Assert.AreEqual(BoardView.CreatureShadowAlpha, heroShadow.color.a, 1e-4f);
            Assert.AreEqual(8f, jellyShadow.sprite.rect.width);
            Assert.AreEqual(2f, jellyShadow.sprite.rect.height);
            Assert.AreEqual(BoardView.FloatShadowAlpha, jellyShadow.color.a, 1e-4f);
        }

        /// <summary>
        /// P-49 AC-03: a boss at (5,5) with creatures at (5,4) and (5,6) and an item at (6,5) — on the composed board each of them is drawn
        /// over the boss where their pictures overlap (the boss is the rearmost of creatures and items).
        /// </summary>
        [Test]
        public void P49_AC03_TheBossIsBehind()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 7);
                b.Hero("sparknut", 5, 5, 4);
                b.Put("sparknut", 5, Side.Ally, 5, 6);
                b.Put("moundmother", 1, Side.Wild, 5, 5).Hp(91).Ai(WildAiState.Sleeping).Next(100);
                b.Item(6, 5, "dew_heal");
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Frame(0.02f);
            World w = rig.Session.World;
            int boss = -1, ally = -1;
            foreach (Creature c in w.Creatures)
            {
                if (c.IsBoss) boss = c.Id;
                else if (c.Side == Side.Ally) ally = c.Id;
            }
            Assert.IsTrue(rig.Board.IsCreatureShown(boss), "premise: the boss is drawn");
            SpriteRenderer bossR = RendererOf(rig, rig.Board.CreatureSprite(boss));
            SpriteRenderer heroR = RendererOf(rig, rig.Board.CreatureSprite(w.Hero.Id), rig.Board.CreaturePosition(w.Hero.Id).Value);
            SpriteRenderer allyR = RendererOf(rig, rig.Board.CreatureSprite(ally), rig.Board.CreaturePosition(ally).Value);
            SpriteRenderer itemR = null;
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.gameObject.name == "Item" && r.enabled && Mathf.Abs(r.transform.localPosition.x - 6.5f) < 0.01f) itemR = r;
            }
            Assert.IsNotNull(itemR, "premise: the item is drawn");
            InFront(rig, bossR, heroR, new Pos(5, 4), "the creature at (5,4)");
            InFront(rig, bossR, allyR, new Pos(5, 6), "the creature at (5,6)");
            InFront(rig, bossR, itemR, new Pos(6, 5), "the item at (6,5)");
        }

        private static SpriteRenderer RendererOf(FxRig rig, Sprite sprite, Vector3? at = null)
        {
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.sprite != sprite || !r.enabled) continue;
                if (at.HasValue && Vector3.Distance(r.transform.localPosition, at.Value) > 1e-3f) continue;
                return r;
            }
            Assert.Fail("no renderer of " + (sprite != null ? sprite.name : "null"));
            return null;
        }

        /// <summary>Where both the boss and <paramref name="front"/> are opaque in the cell, the composition is what it is without the boss.</summary>
        private static void InFront(FxRig rig, SpriteRenderer boss, SpriteRenderer front, Pos cell, string what)
        {
            var rect = new RectInt(cell.X * 16, -(cell.Y + 1) * 16, 16, 16);
            Color32[] Compose() => rig.Board.ComposeRegion(rect, BoardLayers.Front - 1);   // the creature rows (Creature + 1 + y), no cover
            Color32[] all = Compose();
            front.enabled = false;
            Color32[] noFront = Compose();
            boss.enabled = false;
            Color32[] neither = Compose();
            front.enabled = true;
            Color32[] noBoss = Compose();
            boss.enabled = true;
            int overlap = 0;
            for (int i = 0; i < all.Length; i++)
            {
                bool frontShows = !noBoss[i].Equals(neither[i]), bossShows = !noFront[i].Equals(neither[i]);
                if (!frontShows || !bossShows) continue;
                overlap++;
                Assert.AreEqual(noBoss[i], all[i], what + ": drawn over the boss at pixel " + i);
            }
            Assert.Greater(overlap, 0, "premise: " + what + " overlaps the boss picture");
        }

        /// <summary>P-49 AC-04: during a place drop the shadow's y does not change (it stays on the ground) while the picture drops.</summary>
        [Test]
        public void P49_AC04_TheShadowStaysDuringThePlaceDrop()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 3, 3);
                b.Put("sparknut", 5, Side.Ally, 5, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Frame(0.02f);
            int ally = -1;
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Ally) ally = c.Id;
            }
            float shadowY = rig.Board.ShadowCentre(ally).Value.y, restY = rig.Board.CreaturePosition(ally).Value.y;
            rig.Board.BeginMorph(ally, MorphKind.Place, BoardView.PlaceSeconds);
            bool dropped = false;
            for (int i = 0; i < 12; i++)
            {
                rig.Frame(BoardView.PlaceSeconds / 10f);
                Assert.AreEqual(shadowY, rig.Board.ShadowCentre(ally).Value.y, 1e-4f, "the shadow stays at " + i);
                if (rig.Board.CreaturePosition(ally).Value.y > restY + 1e-3f) dropped = true;
            }
            Assert.IsTrue(dropped, "premise: the picture dropped from above");
            Assert.AreEqual(restY, rig.Board.CreaturePosition(ally).Value.y, 1e-4f, "landed");
        }
    }
}
