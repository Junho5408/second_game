using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Room;
using Origami.Runtime.Gameplay;
using Origami.Runtime.Systems;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Origami.Tests.PlayMode.Workshop
{
    /// <summary>
    /// ORIGAMI-028, the whole night workshop at configuration level (the look is judged from the CI player screenshots):
    /// the closed room (CONTENT §6.2: four full walls, ceiling, beams, window hole), the fireplace recessed into the west wall
    /// (§6.6), the night sky cards, the reflection probe rendered once (ARCHITECTURE §7), the fixed-seed flicker of fire and candle,
    /// the warm highlight of the interaction target (C-193) and that no legacy (Kenney / Crafter) art is loaded.
    /// Synchronous <see cref="OrigamiApp.ProcessFrame"/> / <see cref="WorkshopView.Tick"/> calls with fixed dt only.
    /// </summary>
    [PrebuildSetup("Origami.Tests.ArtImport.TemplateMaterialsPrebuild")]
    public class WorkshopRoomTests
    {
        private const float Eps = 1e-3f;

        private WorkshopRig _rig;

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
        }

        private static float MinX => (float)RoomLayout.MinX;
        private static float MaxX => (float)RoomLayout.MaxX;
        private static float MinZ => (float)RoomLayout.MinZ;
        private static float MaxZ => (float)RoomLayout.MaxZ;
        private static float H => (float)RoomLayout.WallHeight;

        private Bounds B(string name)
        {
            var t = _rig.App.Workshop.transform.Find(name);
            Assert.IsNotNull(t, name);
            Assert.IsTrue(ModelFit.TryWorldBounds(t.gameObject, out var b), name + " bounds");
            return b;
        }

        // ------------------------------------------------------------------ closed room

        [Test]
        public void ClosedRoom_CeilingBeamsAndFullHeightWalls_CastShadows()
        {
            _rig = new WorkshopRig();
            var ceiling = B("Ceiling");
            Assert.AreEqual(H, ceiling.min.y, Eps, "ceiling at 2.5");
            Assert.That(ceiling.min.x, Is.LessThanOrEqualTo(MinX - 0.05f));
            Assert.That(ceiling.max.x, Is.GreaterThanOrEqualTo(MaxX + 0.05f));
            Assert.That(ceiling.min.z, Is.LessThanOrEqualTo(MinZ - 0.05f));
            Assert.That(ceiling.max.z, Is.GreaterThanOrEqualTo(MaxZ + 0.05f), "covers the wall tops (no gap)");

            for (int i = 0; i < WorkshopView.BeamX.Length; i++)
            {
                var beam = B("Beam" + (i + 1));
                Assert.AreEqual(WorkshopView.BeamX[i], beam.center.x, Eps);
                Assert.AreEqual(WorkshopView.BeamBottom, beam.min.y, Eps, "beam bottom 2.3");
                Assert.AreEqual(H, beam.max.y, Eps);
                Assert.AreEqual(WorkshopView.BeamWidth, beam.size.x, Eps);
                Assert.AreEqual(MaxZ - MinZ, beam.size.z, Eps, "spans north to south");
            }

            // South wall: full height now (CONTENT §6.2; the third-person 0.5 m band is gone).
            var southBrick = B("WallSouthBrick");
            var southPlaster = B("WallSouthPlaster");
            Assert.AreEqual(0f, southBrick.min.y, Eps);
            Assert.AreEqual(H, southPlaster.max.y, Eps, "south wall 2.5 m");
            Assert.That(southPlaster.max.z, Is.LessThanOrEqualTo(MinZ + Eps));
            Assert.That(southPlaster.size.x, Is.GreaterThanOrEqualTo(MaxX - MinX), "full width");
            foreach (var name in new[] { "WallEastPlaster", "WallWestPlaster", "WallNorthPlaster" })
                Assert.AreEqual(H, B(name).max.y, Eps, name);
            Assert.That(B("WallNorthPlaster").size.z, Is.GreaterThanOrEqualTo(WorkshopView.WallThickness - Eps), "≥ 0.1 thick");

            foreach (var r in _rig.App.Workshop.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!(r.name.StartsWith("Wall") || r.name.StartsWith("Beam") || r.name == "Ceiling" || r.name == "Floor" ||
                      r.name.StartsWith("Firebox") || r.name.StartsWith("FireSurround"))) continue;
                Assert.AreEqual(ShadowCastingMode.On, r.shadowCastingMode, r.name + " casts shadows (no light leaks)");
            }
        }

        [Test]
        public void Window_IsARealHole_WithTheNightSkyBehind()
        {
            _rig = new WorkshopRig();
            // No wall box may cover the hole's inside (x ∈ [−2.4, −1.2], y ∈ [1.0, 2.0]) at the north wall.
            var hole = new Bounds(new Vector3((WorkshopView.WindowMinX + WorkshopView.WindowMaxX) * 0.5f, WorkshopView.WindowBottom + 0.5f,
                MaxZ + WorkshopView.WallThickness * 0.5f), new Vector3(WorkshopView.WindowMaxX - WorkshopView.WindowMinX - 0.2f, 0.8f, 0.05f));
            foreach (var r in _rig.App.Workshop.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.StartsWith("WallNorth")) continue;
                Assert.IsTrue(ModelFit.TryWorldBounds(r.gameObject, out var b));
                Assert.IsFalse(b.Intersects(hole), r.name + " covers the window hole");
            }
            var sky = B("NightSky");
            Assert.AreEqual(MaxZ + WorkshopView.WallThickness + WorkshopView.SkyDistance, sky.center.z, 0.01f, "0.6 m outside the wall");
            Assert.That(sky.size.x, Is.GreaterThanOrEqualTo(2.0f), "at least the §6.6 2.0 × 1.6");
            Assert.That(sky.size.y, Is.GreaterThanOrEqualTo(1.6f));
            var skyMat = _rig.App.Workshop.transform.Find("NightSky").GetComponent<MeshRenderer>().sharedMaterial;
            Assert.IsNotNull(skyMat.mainTexture, "generated sky texture (gradient, stars, moon)");
            Assert.IsNotNull(_rig.App.Workshop.transform.Find("MoonGlow"), "HDR moon card for the bloom");
            var shaft = _rig.App.Workshop.transform.Find("MoonShaft").GetComponent<MeshRenderer>();
            Assert.LessOrEqual(shaft.sharedMaterial.color.a, 0.08f, "light shaft opacity ≤ 0.08 (CONTENT §6.4)");
            Assert.AreEqual(ShadowCastingMode.Off, shaft.shadowCastingMode);
        }

        [Test]
        public void NightSky_Texture_GradientStarsAndMoon()
        {
            var tex = NightSky.CreateSky(new Vector2(0.6f, 0.6f));
            var band = NightSky.CreateDuskBand();
            try
            {
                Assert.AreEqual(NightSky.Width, tex.width);
                var top = tex.GetPixel(5, NightSky.Height - 1);
                var bottom = tex.GetPixel(5, 0);
                Assert.Less(top.grayscale, bottom.grayscale, "darker at the top (#070B16) than at the horizon (#1C2A4A)");
                var moon = tex.GetPixel((int)(0.6f * NightSky.Width), (int)(0.6f * NightSky.Height));
                Assert.Greater(moon.grayscale, 0.7f, "moon disc #DDE6F5 at the given uv");
                int stars = 0;
                foreach (var p in tex.GetPixels32())
                    if (p.r > 120 && p.b > 140) stars++;
                Assert.Greater(stars, NightSky.StarCount / 2, "stars (and the moon) are bright texels");
                Assert.AreEqual(1f, band.GetPixel(0, 0).a, 0.05f, "evening band opaque at the horizon");
                Assert.AreEqual(0f, band.GetPixel(0, band.height - 1).a, 0.05f, "and gone towards the top");
            }
            finally
            {
                Object.Destroy(tex);
                Object.Destroy(band);
            }
        }

        // ------------------------------------------------------------------ fireplace

        [Test]
        public void Fireplace_RecessedIntoTheWestWall_HearthAndMantelAtMost15cmIntoTheRoom()
        {
            _rig = new WorkshopRig();
            float face = MinX;
            var back = B("FireboxBack");
            Assert.AreEqual(face - WorkshopView.FireboxDepth, back.max.x, Eps, "firebox 0.4 m behind the wall face");
            Assert.AreEqual(WorkshopView.FireZ, back.center.z, 0.01f, "centred on z −1.4");
            foreach (var name in new[] { "FireSurroundSouth", "FireSurroundNorth", "FireSurroundLintel" })
            {
                var s = B(name);
                Assert.That(s.max.x, Is.LessThanOrEqualTo(face + 0.15f), name + " ≤ 0.15 into the room");
                Assert.That(s.min.z, Is.GreaterThanOrEqualTo(WorkshopView.FireZ - WorkshopView.SurroundWidth * 0.5f - Eps), name);
                Assert.That(s.max.z, Is.LessThanOrEqualTo(WorkshopView.FireZ + WorkshopView.SurroundWidth * 0.5f + Eps), name);
                Assert.That(s.max.y, Is.LessThanOrEqualTo(WorkshopView.SurroundHeight + Eps), name);
            }
            var hearth = B("Hearth");
            var mantel = B("Mantel");
            Assert.AreEqual(face + WorkshopView.HearthDepth, hearth.max.x, Eps, "hearth 0.15 into the room (x ≥ −3.85)");
            Assert.AreEqual(face + WorkshopView.HearthDepth, mantel.max.x, Eps, "mantel 0.15 into the room");
            Assert.AreEqual(WorkshopView.MantelHeight, mantel.min.y, Eps, "mantel at 1.2");
            for (int i = 1; i <= 3; i++)
            {
                var log = B("Log" + i);
                Assert.That(log.max.x, Is.LessThan(face), "log " + i + " inside the firebox");
                Assert.That(log.min.y, Is.GreaterThanOrEqualTo(WorkshopView.HearthTop - Eps));
            }
            Assert.AreEqual(3, _rig.App.Workshop.FireCardCount, "three flame cards");
            for (int i = 0; i < 3; i++)
                Assert.That(_rig.App.Workshop.FireCard(i).position.x, Is.LessThan(face), "flames inside the firebox");
            // Fix pass 2 (review 028 N-3/W-4/N-4): darker logs, pointed tall flame cards, a browner door, a darker matte knob.
            var root = _rig.App.Workshop.transform;
            Assert.AreEqual(WorkshopView.LogTint, root.Find("Log1").GetComponent<MeshRenderer>().sharedMaterial.color);
            Assert.AreEqual(WorkshopView.DoorTint, root.Find("DoorLeaf").GetComponent<MeshRenderer>().sharedMaterial.color);
            var knob = root.Find("DoorKnob").GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual(WorkshopView.KnobTint, knob.color);
            Assert.AreEqual(WorkshopView.KnobSmoothness, knob.GetFloat("_Glossiness"), 1e-4f);
            for (int i = 0; i < 3; i++)
            {
                var card = _rig.App.Workshop.FireCard(i);
                Assert.Greater(card.localScale.y, 1.3f * card.localScale.x, "flame " + i + " is tall and narrow");
            }
            var flame = WorkshopView.FlameTexture(keepReadable: true);
            Assert.IsTrue(flame.isReadable, "test copy keeps its pixels on the CPU");
            try
            {
                Assert.Greater(flame.GetPixel(16, 16).a, 0.8f, "solid body near the base");
                Assert.Less(flame.GetPixel(4, 60).a, 0.05f, "pointed: nothing at the sides near the tip");
                Assert.Greater(flame.GetPixel(16, 50).a, flame.GetPixel(9, 50).a, "brightest along the centre line");
            }
            finally
            {
                Object.Destroy(flame);
            }
            // Nothing of the fireplace stands on the floor inside the walkable area (Core collision unchanged).
            Assert.That(RoomLayout.Furniture.Any(f => f.Id == "fireplace"), Is.False, "not a Core obstacle");
        }

        // ------------------------------------------------------------------ reflection probe

        [Test]
        public void ReflectionProbe_CoversTheRoom_RenderedOnceOnly()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            var p = w.Probe;
            Assert.IsNotNull(p, "room reflection probe");
            Assert.AreEqual(1, w.GetComponentsInChildren<ReflectionProbe>(true).Length, "one probe");
            Assert.AreEqual(ReflectionProbeMode.Realtime, p.mode);
            Assert.AreEqual(ReflectionProbeRefreshMode.ViaScripting, p.refreshMode, "never re-rendered by Unity on its own");
            Assert.AreEqual(ReflectionProbeTimeSlicingMode.NoTimeSlicing, p.timeSlicingMode);
            Assert.IsTrue(p.boxProjection);
            Assert.IsTrue(p.hdr);
            var bounds = p.bounds;
            Assert.That(bounds.min.x, Is.LessThanOrEqualTo(MinX + Eps));
            Assert.That(bounds.max.x, Is.GreaterThanOrEqualTo(MaxX - Eps));
            Assert.That(bounds.min.z, Is.LessThanOrEqualTo(MinZ + Eps));
            Assert.That(bounds.max.z, Is.GreaterThanOrEqualTo(MaxZ - Eps));
            Assert.AreEqual(1, w.ReflectionRenderCount, "rendered once after the build");

            _rig.Sit();
            Assert.IsTrue(_rig.Flow.TakeSheet().Accepted);
            _rig.Idle(0.5f);
            w.Tick(0.5f);
            w.Refresh(_rig.Snap);
            Assert.AreEqual(1, w.ReflectionRenderCount, "frames, refreshes and ticks never render it again");
        }

        // ------------------------------------------------------------------ flicker

        [Test]
        public void Flicker_FireAndCandleWithinTheirBands_Deterministic_SteadyLightsUnchanged()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            var fire = NightLights.Find(NightLights.FireplaceName);
            var candle = NightLights.Find(NightLights.CandleName);
            Assert.AreEqual(0.15f, fire.Flicker, 1e-5f, "fire ±15 %");
            Assert.AreEqual(0.08f, candle.Flicker, 1e-5f, "candle ±8 %");
            Light candleLight = w.Lights.First(l => l.name == NightLights.CandleName);
            Light lamp = w.DeskLamp;
            float lampBase = lamp.intensity;

            float t0 = w.FlickerTime;
            float fireMin = float.MaxValue, fireMax = float.MinValue;
            var seen = new List<float>();
            for (int i = 0; i < 300; i++)
            {
                w.Tick(0.02f);
                float f = w.FireLight.intensity;
                seen.Add(f);
                fireMin = Mathf.Min(fireMin, f);
                fireMax = Mathf.Max(fireMax, f);
                Assert.That(f, Is.InRange(fire.Intensity * 0.85f - 1e-4f, fire.Intensity * 1.15f + 1e-4f), "fire within ±15 %");
                Assert.That(candleLight.intensity, Is.InRange(candle.Intensity * 0.92f - 1e-4f, candle.Intensity * 1.08f + 1e-4f), "candle within ±8 %");
                Assert.AreEqual(lampBase, lamp.intensity, 1e-6f, "the desk lamp is steady");
            }
            TestContext.WriteLine($"fire {fireMin:F3} … {fireMax:F3} over 6 s (base {fire.Intensity})");
            Assert.Greater(fireMax - fireMin, fire.Intensity * 0.08f, "the fire visibly flickers");
            Assert.AreEqual(6f, w.FlickerTime - t0, 1e-3f, "300 × 0.02 s");

            // Same seed, same time → same value (a fresh workshop replays the same flicker; R-001).
            Assert.AreEqual(fire.IntensityAt(0.02f * 37), Flicker.Scale(fire.Intensity, 0.15f, NightLights.FireSeed, 0.02f * 37, 0.5f, 2f), 1e-6f);
            Assert.AreEqual(Flicker.Sample(6, 1.234f, 0.5f, 2f), Flicker.Sample(6, 1.234f, 0.5f, 2f));
            Assert.AreNotEqual(Flicker.Sample(6, 1.234f, 0.5f, 2f), Flicker.Sample(7, 1.234f, 0.5f, 2f), "seeded");
            for (int i = 0; i < 1000; i++)
                Assert.That(Flicker.Sample(i, i * 0.37f, 0.5f, 2f), Is.InRange(-1f, 1f));
            Assert.That(Flicker.Sample(1, float.NaN, 0.5f, 2f), Is.InRange(-1f, 1f), "NaN time is safe");

            float before = w.FlickerTime;
            w.Tick(float.NaN);
            w.Tick(-1f);
            Assert.AreEqual(before, w.FlickerTime, 1e-6f, "negative/NaN dt counts as 0");
        }

        [Test]
        public void ProcessFrame_DrivesTheFlicker_WithItsDt()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            float t0 = w.FlickerTime;
            var fire = NightLights.Find(NightLights.FireplaceName);
            var seen = new HashSet<float>();
            for (int i = 0; i < 50; i++)
            {
                _rig.Frame(new InputFrame());
                seen.Add(w.FireLight.intensity);
            }
            Assert.AreEqual(50 * WorkshopRig.Dt, w.FlickerTime - t0, 1e-3f, "OrigamiApp.ProcessFrame step 7 calls Workshop.Tick(dt)");
            Assert.AreEqual(fire.IntensityAt(w.FlickerTime), w.FireLight.intensity, 1e-5f, "fire follows the accumulated time");
            Assert.Greater(seen.Count, 10, "the fire changes from frame to frame");
            _rig.Frame(new InputFrame(), float.NaN);
            Assert.AreEqual(50 * WorkshopRig.Dt, w.FlickerTime - t0, 1e-3f, "NaN dt counts as 0");
        }

        [Test]
        public void FrozenFlicker_SameLightForDifferentDtHistories_AtTheBaseValues()
        {
            // Review 028 F-2: the shot tour freezes the flicker, so two captures after different frame timings see the same light.
            _rig = new WorkshopRig();
            var other = new WorkshopRig();
            try
            {
                var a = _rig.App.Workshop;
                var b = other.App.Workshop;
                for (int i = 0; i < 37; i++) _rig.Frame(new InputFrame(), 0.013f);
                for (int i = 0; i < 5; i++) other.Frame(new InputFrame(), 0.61f);   // WARP-like frame times
                a.FlickerFrozen = true;
                b.FlickerFrozen = true;
                float ta = a.FlickerTime;
                _rig.Frame(new InputFrame(), 0.5f);
                Assert.AreEqual(ta, a.FlickerTime, 1e-6f, "the clock stands still while frozen");
                for (int i = 0; i < a.Lights.Count; i++)
                {
                    var spec = NightLights.Lights[i];
                    Assert.AreEqual(spec.Intensity, a.Lights[i].intensity, 1e-6f, spec.Name + " at its base intensity");
                    Assert.AreEqual(a.Lights[i].intensity, b.Lights[i].intensity, 1e-6f, spec.Name + " same in both captures");
                }
                for (int i = 0; i < a.FireCardCount; i++)
                    Assert.AreEqual(a.FireCard(i).localScale, b.FireCard(i).localScale, "flame card " + i);
                a.FlickerFrozen = false;
                _rig.Frame(new InputFrame(), 0.5f);
                Assert.AreEqual(ta + 0.5f, a.FlickerTime, 1e-4f, "runs again after the tour");
            }
            finally
            {
                other.Destroy();
            }
            // The tour has poses for the fireplace and the door from inside (review 028 W-1).
            CollectionAssert.IsSubsetOf(new[] { "fireplace", "door_inside" }, ShotPoses.All.Select(p => p.Name).ToArray());
        }

        [Test]
        public void Plaster_EachWallHasItsOwnTextureOffset()
        {
            _rig = new WorkshopRig();
            var offsets = new HashSet<Vector2>();
            foreach (var name in new[] { "WallNorthPlaster", "WallEastPlaster", "WallSouthPlaster", "WallWestPlaster" })
                offsets.Add(_rig.App.Workshop.transform.Find(name).GetComponent<MeshRenderer>().sharedMaterial.mainTextureOffset);
            Assert.AreEqual(4, offsets.Count, "no two walls repeat the same 2 m blotch pattern (review 028 N-1)");
        }

        // ------------------------------------------------------------------ highlight

        [Test]
        public void Highlight_BrightensTheTargetByPropertyBlock_AndRestoresItsTint()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            Assert.AreEqual(WorkshopView.DeskTint, w.TintOf(InteractTargets.Table), "base desk tint");
            var stoolBase = w.BaseTintOf(WorkshopView.ChairId);
            var deskRenderer = w.transform.Find("Table").GetComponentInChildren<Renderer>(true);
            var deskShared = deskRenderer.sharedMaterial.color;

            w.SetHighlight(InteractTargets.Table);
            var lit = w.TintOf(InteractTargets.Table);
            Assert.AreEqual(WorkshopView.Highlight(WorkshopView.DeskTint), lit, "desk × gain");
            Assert.AreEqual(1.25f * WorkshopView.DeskTint.r, lit.r, 1e-4f, "+25 % (CONTENT §6.3)");
            Assert.Greater(lit.r / lit.b, WorkshopView.DeskTint.r / WorkshopView.DeskTint.b, "towards the warm #FFC27A");
            Assert.AreEqual(WorkshopView.Highlight(stoolBase), w.TintOf(WorkshopView.ChairId), "table highlight = table + chair");
            Assert.AreEqual(WorkshopView.BedTint, w.TintOf(InteractTargets.Bed), "other furniture untouched");

            w.SetHighlight(InteractTargets.Bed);
            Assert.AreEqual(WorkshopView.DeskTint, w.TintOf(InteractTargets.Table), "previous target restored");
            Assert.AreEqual(stoolBase, w.TintOf(WorkshopView.ChairId));
            Assert.AreEqual(WorkshopView.Highlight(WorkshopView.BedTint), w.TintOf(InteractTargets.Bed));

            w.SetHighlight(null);
            Assert.AreEqual(WorkshopView.BedTint, w.TintOf(InteractTargets.Bed), "none → all restored");
            Assert.IsNull(w.Highlighted);

            // Through the real frame path: walking next to the bookshelf highlights it (R-004 candidate), leaving restores it.
            _rig.App.SetCharacterPosition(new Vector2(0f, 1.9f), 0f);
            _rig.Idle(0.02f);
            Assert.AreEqual(InteractTargets.Bookshelf, w.Highlighted);
            Assert.AreEqual(WorkshopView.Highlight(WorkshopView.BookshelfTint), w.TintOf(InteractTargets.Bookshelf));
            _rig.App.SetCharacterPosition(new Vector2(-1.6f, 0f), 90f);
            _rig.Idle(0.02f);
            Assert.IsNull(w.Highlighted);
            Assert.AreEqual(WorkshopView.BookshelfTint, w.TintOf(InteractTargets.Bookshelf));
            Assert.AreEqual(deskShared, deskRenderer.sharedMaterial.color, "the shared desk material is never changed (C-193)");
        }

        // ------------------------------------------------------------------ legacy art

        [Test]
        public void NoLegacyArt_OnlyNightSetKeysAreLoaded()
        {
            _rig = new WorkshopRig();
            var w = _rig.App.Workshop;
            TestContext.WriteLine("loaded: " + string.Join(", ", w.LoadedModelKeys));
            Assert.That(w.LoadedModelKeys.Count, Is.GreaterThanOrEqualTo(12));
            foreach (var key in w.LoadedModelKeys)
            {
                CollectionAssert.Contains(ArtKeys.Models, key, key + " is an ArtKeys model");
                foreach (var prefix in ArtKeys.RemovedSetPrefixes)
                    Assert.IsFalse(key.StartsWith(prefix), key + " is legacy art (" + prefix + ")");
            }
            foreach (var key in ArtKeys.Models.Concat(ArtKeys.Textures))
                foreach (var prefix in ArtKeys.RemovedSetPrefixes)
                    Assert.IsFalse(key.StartsWith(prefix), "ArtKeys still names " + key);
#if UNITY_EDITOR
            // Every mesh, material and texture under the workshop comes from the night sets or is generated (no asset path).
            var assets = new List<Object>();
            foreach (var r in w.GetComponentsInChildren<Renderer>(true))
            {
                assets.AddRange(r.sharedMaterials.Where(m => m != null));
                foreach (var m in r.sharedMaterials.Where(m => m != null && m.HasProperty("_MainTex") && m.mainTexture != null)) assets.Add(m.mainTexture);
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) assets.Add(mf.sharedMesh);
            }
            foreach (var a in assets)
            {
                var path = UnityEditor.AssetDatabase.GetAssetPath(a);
                Assert.IsFalse(path.Contains("/Art/Workshop/") || path.Contains("/Art/Characters/") || path.Contains("WoodFloor") ||
                    path.Contains("PlasterWall"), a.name + " comes from legacy art: " + path);
            }
#endif
        }
    }
}
