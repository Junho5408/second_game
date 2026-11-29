using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Rendering;

namespace Origami.Runtime.Systems
{
    /// <summary>
    /// Night lighting of the workshop as data + the global render settings it needs (ARCHITECTURE §7 "조명 한도",
    /// CONTENT_SPECS §6.4, ORIGAMI-025 desk-corner slice). <see cref="Lights"/> is the light table; <c>WorkshopView</c> creates
    /// one <see cref="Light"/> per row with <see cref="Create"/> and calls <see cref="ApplyGlobalSettings"/> once.
    /// <para>
    /// Slice subset (6 real-time lights = <see cref="PixelLightCount"/>, 2 shadowed = <see cref="MaxShadowedLights"/>, both local):
    /// the shadowed desk-lamp spot on the paper (shape of the light pool, the sheet's shadow), a shadowed warm "lamp glow" point at
    /// the flame (the oil lamp is an open flame: it lights the wall behind the desk and the props, which the downward spot cannot;
    /// its shadow keeps the floor under the desk dark — without it the unshadowed light would pass through the desk top), a weak
    /// unshadowed moon, and the cheap unshadowed practicals of the rest of the room (counter lantern, bedside candle, teal accent
    /// over the counter). The fireplace (planned as shadowed light 2, ARCHITECTURE §7) needs its hearth geometry and comes with
    /// the whole room (026b): that task decides which of lamp glow / fireplace keeps the second shadow and which light gives way
    /// so the count stays at 6.
    /// </para>
    /// <para>
    /// <b>Intensity note:</b> the built-in RP keeps <c>GraphicsSettings.lightsUseLinearIntensity = false</c> (no ProjectSettings
    /// change), so in the Linear player the light value is (colour × intensity) in gamma, converted to linear: intensity 2 is
    /// ≈ 4.6× intensity 1. Small intensity steps therefore change the image a lot (see the tuning notes on the constants).
    /// </para>
    /// Global settings (written only when they differ — several views share them in tests, review ORIGAMI-019 W-4):
    /// <c>QualitySettings.pixelLightCount</c> 6, shadows All, resolution High, distance 12, 1 cascade; flat ambient
    /// <see cref="Ambient"/> (#0A0806 ≈ 0.04); environment reflection <see cref="ReflectionIntensity"/> (the default sky
    /// reflection would light a night room); fog off.
    /// </summary>
    public static class NightLights
    {
        public const int PixelLightCount = 6;
        public const int MaxShadowedLights = 2;
        public const float ShadowDistance = 12f;
        public const float ShadowStrength = 0.9f;
        public const float ReflectionIntensity = 0.1f;

        /// <summary>Flat ambient #0A0806 (≈ 0.04, CONTENT §6.4).</summary>
        public static readonly Color Ambient = Hex(0x0A, 0x08, 0x06);

        public const string DeskLampName = "DeskLamp", LampGlowName = "LampGlow", MoonName = "Moon";
        public const string LanternName = "CounterLantern", CandleName = "BedCandle", AccentName = "TealAccent";

        /// <summary>Paper centre on the desk (FoldTable root, CONTENT §6.4 target of the desk lamp).</summary>
        public static readonly Vector3 PaperCentre = new Vector3(2.5f, 0.75f, 1.6f);

        /// <summary>
        /// Desk lamp spot: 2 cm above the chimney top (1.20) so the lamp model cannot shadow its own light (review ORIGAMI-024 N-3;
        /// the lamp renderers also cast no shadows). Too dark/bright paper → change <see cref="DeskLampIntensity"/> in 0.2 steps.
        /// </summary>
        public static readonly Vector3 DeskLampPosition = new Vector3(1.95f, 1.22f, 1.95f);
        public const float DeskLampIntensity = 1.4f, DeskLampRange = 3.0f, DeskLampAngle = 70f;

        /// <summary>
        /// Lamp glow at the flame (burner y ≈ 1.03–1.05, ASSETS.md OilLamp), soft shadows: the main fill of the desk corner (wall, desk, props).
        /// Range 3.5 m keeps a pool of light around the desk with the far walls dark (review ORIGAMI-025 F-3; 3.0 m would drop the desk
    /// shot under mean 0.08). Desk shot too dark → raise <see cref="LampGlowIntensity"/> (2.0 → 2.2 ≈ +23 % light) or the range.
        /// </summary>
        public static readonly Vector3 LampGlowPosition = new Vector3(1.95f, 1.05f, 1.95f);
        public const float LampGlowIntensity = 2.0f, LampGlowRange = 3.5f;

        /// <summary>Moon from the north window, 35° elevation, travelling south (forward = (0, −sin35, −cos35)).</summary>
        public static readonly Quaternion MoonRotation = Quaternion.Euler(35f, 180f, 0f);
        public const float MoonIntensity = 0.2f;

        /// <summary>Colours of CONTENT §6.4.</summary>
        public static readonly Color DeskLampColor = Hex(0xFF, 0xB3, 0x6B), FireColor = Hex(0xFF, 0xA5, 0x52),
            LanternColor = Hex(0xFF, 0xC2, 0x7A), MoonColor = Hex(0x8F, 0xA8, 0xD8), AccentColor = Hex(0x6F, 0xB7, 0xC8);

        /// <summary>One light of the table.</summary>
        public sealed class Spec
        {
            public Spec(string name, LightType type, Vector3 position, Quaternion rotation, Color color, float intensity,
                float range, float spotAngle, bool shadows)
            {
                Name = name;
                Type = type;
                Position = position;
                Rotation = rotation;
                Color = color;
                Intensity = intensity;
                Range = range;
                SpotAngle = spotAngle;
                Shadows = shadows;
            }

            public string Name { get; }
            public LightType Type { get; }
            /// <summary>World position (metres; also used for directional lights, where only the rotation matters).</summary>
            public Vector3 Position { get; }
            public Quaternion Rotation { get; }
            public Color Color { get; }
            public float Intensity { get; }
            public float Range { get; }
            public float SpotAngle { get; }
            /// <summary>Soft shadows with strength <see cref="ShadowStrength"/>.</summary>
            public bool Shadows { get; }
        }

        private static Quaternion Aim(Vector3 from, Vector3 to) => Quaternion.LookRotation(to - from, Vector3.up);

        private static readonly IReadOnlyList<Spec> AllLights = new ReadOnlyCollection<Spec>(new[]
        {
            new Spec(DeskLampName, LightType.Spot, DeskLampPosition, Aim(DeskLampPosition, PaperCentre), DeskLampColor,
                DeskLampIntensity, DeskLampRange, DeskLampAngle, true),
            new Spec(LampGlowName, LightType.Point, LampGlowPosition, Quaternion.identity, DeskLampColor,
                LampGlowIntensity, LampGlowRange, 0f, true),
            new Spec(MoonName, LightType.Directional, new Vector3(-1.8f, 2.4f, 3.5f), MoonRotation, MoonColor, MoonIntensity, 0f, 0f, false),
            new Spec(LanternName, LightType.Point, new Vector3(3.3f, 2.0f, -2.3f), Quaternion.identity, LanternColor, 1.4f, 3.5f, 0f, false),
            new Spec(CandleName, LightType.Point, new Vector3(-2.2f, 0.95f, 2.6f), Quaternion.identity, FireColor, 0.8f, 2.5f, 0f, false),
            new Spec(AccentName, LightType.Spot, new Vector3(2.5f, 2.45f, -1.9f), Aim(new Vector3(2.5f, 2.45f, -1.9f), new Vector3(2.5f, 1.0f, -2.3f)),
                AccentColor, 0.8f, 3.0f, 30f, false),
        });

        /// <summary>The light table (read-only, creation order).</summary>
        public static IReadOnlyList<Spec> Lights => AllLights;

        /// <summary>Creates the light of <paramref name="spec"/> as a child of <paramref name="parent"/> (world pose kept).</summary>
        public static Light Create(Spec spec, Transform parent)
        {
            var go = new GameObject(spec.Name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(spec.Position, spec.Rotation);
            var l = go.AddComponent<Light>();
            l.type = spec.Type;
            l.color = spec.Color;
            l.intensity = spec.Intensity;
            if (spec.Type != LightType.Directional) l.range = spec.Range;
            if (spec.Type == LightType.Spot) l.spotAngle = spec.SpotAngle;
            l.shadows = spec.Shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = ShadowStrength;
            if (spec.Shadows)
            {
                l.shadowBias = 0.02f;
                l.shadowNormalBias = 0.2f;
                l.shadowNearPlane = 0.05f;
            }
            // The desk corner (the shadowed lights) must never fall back to a vertex light.
            l.renderMode = spec.Shadows ? LightRenderMode.ForcePixel : LightRenderMode.Auto;
            return l;
        }

        /// <summary>Quality, ambient, reflection and fog settings of the night room (see the class remarks).</summary>
        public static void ApplyGlobalSettings()
        {
            if (QualitySettings.pixelLightCount != PixelLightCount) QualitySettings.pixelLightCount = PixelLightCount;
            if (QualitySettings.shadows != ShadowQuality.All) QualitySettings.shadows = ShadowQuality.All;
            if (QualitySettings.shadowResolution != ShadowResolution.High) QualitySettings.shadowResolution = ShadowResolution.High;
            if (!Mathf.Approximately(QualitySettings.shadowDistance, ShadowDistance)) QualitySettings.shadowDistance = ShadowDistance;
            if (QualitySettings.shadowCascades != 1) QualitySettings.shadowCascades = 1;
            if (RenderSettings.ambientMode != AmbientMode.Flat) RenderSettings.ambientMode = AmbientMode.Flat;
            if (RenderSettings.ambientLight != Ambient) RenderSettings.ambientLight = Ambient;
            if (!Mathf.Approximately(RenderSettings.reflectionIntensity, ReflectionIntensity)) RenderSettings.reflectionIntensity = ReflectionIntensity;
            if (RenderSettings.fog) RenderSettings.fog = false;
        }

        private static Color Hex(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
