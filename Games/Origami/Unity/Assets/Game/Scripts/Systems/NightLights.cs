using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Rendering;

namespace Origami.Runtime.Systems
{
    /// <summary>
    /// Night lighting of the workshop as data + the global render settings it needs (ARCHITECTURE §7 "조명 한도",
    /// CONTENT_SPECS §6.4; desk corner ORIGAMI-025, whole room ORIGAMI-028). <see cref="Lights"/> is the light table;
    /// <c>WorkshopView</c> creates one <see cref="Light"/> per row with <see cref="Create"/>, calls <see cref="ApplyGlobalSettings"/>
    /// once and renders the room's one <see cref="CreateReflectionProbe"/> once.
    /// <para>
    /// <b>Whole room (ORIGAMI-028), 6 real-time lights = <see cref="PixelLightCount"/>, 2 shadowed = <see cref="MaxShadowedLights"/>,
    /// both local and both at the desk:</b> the desk-lamp spot on the paper and the "lamp glow" point at the oil-lamp flame keep the
    /// approved desk-corner look of ORIGAMI-025 unchanged (the glow's shadow keeps the floor under the desk dark — unshadowed, it
    /// would light through the desk top). The <b>fireplace</b> point (the room's main light on the west side) is therefore
    /// <b>unshadowed</b>: it stands in front of the firebox, the only furniture in its range is the bed and the door, and a third
    /// shadowed point light would cost 6 more shadow passes. It flickers (±15 %, 0.5–2 Hz) like the bedside candle (±8 %, 1–3 Hz),
    /// both from <see cref="Flicker"/> with fixed seeds. The counter lantern and the teal accent stay as in CONTENT §6.4.
    /// The <b>moon has no Light</b> any more: at intensity 0.2 in this RP (see the intensity note) it added about the ambient
    /// level (≈ 0.3 % linear) for a full directional slot; the window shows the moon (unlit disc + sky) and a faint unlit light
    /// shaft instead (CONTENT §6.4 "빛줄기 판"). Decision table: <c>Scripts/Systems/README.md</c>.
    /// </para>
    /// <para>
    /// <b>Intensity note:</b> the built-in RP keeps <c>GraphicsSettings.lightsUseLinearIntensity = false</c> (no ProjectSettings
    /// change), so in the Linear player the light value is (colour × intensity) in gamma, converted to linear: intensity 2 is
    /// ≈ 4.6× intensity 1. Small intensity steps therefore change the image a lot (see the tuning notes on the constants), and
    /// a ±15 % flicker of the value is ≈ ±35 % of the light.
    /// </para>
    /// Global settings (written only when they differ — several views share them in tests, review ORIGAMI-019 W-4):
    /// <c>QualitySettings.pixelLightCount</c> 6, shadows All, resolution High, distance 12, 1 cascade, real-time reflection probes
    /// on; flat ambient <see cref="Ambient"/> (#0A0806 ≈ 0.04); environment reflection <see cref="ReflectionIntensity"/> (the
    /// default sky reflection would light a night room — the room probe replaces it inside the room); fog off.
    /// <para>
    /// <b>v3 boss lamps (C-399 "NightLights 보완", ORIGAMI-054 = T12):</b> the three lamps that are the boss night's lives are the
    /// fireplace (lamp 0), the counter lantern (lamp 1) and the bedside candle (lamp 2) — the order they go out (CONTENT §6.10;
    /// the desk lamp never goes out). An <b>instance</b> of this class wraps the room's six <see cref="Light"/>s (created by
    /// <c>WorkshopView</c>) and keeps one level 0..1 per lamp: <see cref="SetLampLevel"/> multiplies the lamp's light intensity
    /// (base or flicker, <see cref="Apply"/>) and its glow cards (<see cref="AddLampCard"/>; the flickering flame cards read
    /// <see cref="LampLevel"/> in <c>WorkshopView</c>). It never adds or removes a light: 6 lights / 2 shadowed stay (A2-30).
    /// The 1 s fade is driven by <c>BossView.Tick</c>.
    /// </para>
    /// </summary>
    public sealed class NightLights
    {
        /// <summary>Boss lamps (lives): 0 fireplace, 1 counter lantern, 2 bedside candle (C-399).</summary>
        public const int LampCount = 3;
        public const int PixelLightCount = 6;
        public const int MaxShadowedLights = 2;
        public const float ShadowDistance = 12f;
        public const float ShadowStrength = 0.9f;
        public const float ReflectionIntensity = 0.1f;

        /// <summary>Flat ambient #0A0806 (≈ 0.04, CONTENT §6.4).</summary>
        public static readonly Color Ambient = Hex(0x0A, 0x08, 0x06);

        public const string DeskLampName = "DeskLamp", LampGlowName = "LampGlow", FireplaceName = "Fireplace";
        public const string LanternName = "CounterLantern", CandleName = "BedCandle", AccentName = "TealAccent";

        /// <summary>Paper centre on the desk (FoldTable root, CONTENT §6.4 target of the desk lamp).</summary>
        public static readonly Vector3 PaperCentre = new Vector3(2.5f, 0.75f, 1.6f);

        /// <summary>
        /// Desk lamp spot: 2 cm above the chimney top (1.20) so the lamp model cannot shadow its own light (review ORIGAMI-024 N-3;
        /// the lamp renderers also cast no shadows). Too dark/bright paper → change <see cref="DeskLampIntensity"/> in 0.2 steps.
        /// </summary>
        public static readonly Vector3 DeskLampPosition = new Vector3(1.95f, 1.22f, 1.95f);
        public const float DeskLampIntensity = 1.3f, DeskLampRange = 3.0f, DeskLampAngle = 70f;

        /// <summary>
        /// Lamp glow at the flame (burner y ≈ 1.03–1.05, ASSETS.md OilLamp), soft shadows: the main fill of the desk corner (wall, desk, props).
        /// Range 3.5 m keeps a pool of light around the desk with the far walls dark (review ORIGAMI-025 F-3; 3.0 m would drop the desk
        /// shot under mean 0.08). Desk shot too dark → raise <see cref="LampGlowIntensity"/> (2.0 → 2.2 ≈ +23 % light) or the range.
        /// </summary>
        /// <para>Fix pass 2 (review 028): <see cref="PostVolume.PostExposure"/> +0.25 EV (×1.19) for the door shot, compensated at the desk:
        /// glow 2.0 → 1.85 and desk lamp 1.4 → 1.3 (each ×0.84 light), so desk and seated keep the approved light.</para>
        public static readonly Vector3 LampGlowPosition = new Vector3(1.95f, 1.05f, 1.95f);
        public const float LampGlowIntensity = 1.85f, LampGlowRange = 3.5f;

        /// <summary>
        /// Fireplace point (CONTENT §6.4/§6.6): in front of the firebox opening, west wall z −1.4. The main light of the west half
        /// (door, walk start, bed shots). Too dark → <see cref="FireIntensity"/> +0.2 (≈ +25 %) or <see cref="FireRange"/>; too orange →
        /// lower the intensity rather than the colour (the fire colour is the palette's).
        /// </summary>
        /// <para>Range 7.5 (fix pass 2): the door shot's floor gets ×1.4 light; the paper centre is 7.03 m away and the desk's front edge
        /// 6.85 m (attenuation ≈ 0 there).</para>
        public static readonly Vector3 FirePosition = new Vector3(-3.85f, 0.45f, -1.4f);
        public const float FireIntensity = 3.0f, FireRange = 7.5f, FireFlicker = 0.15f, FireMinHz = 0.5f, FireMaxHz = 2.0f;
        public const int FireSeed = 6;

        /// <summary>Counter lantern (inside the hanging <c>Props/Lantern</c> glass, CONTENT §6.4). Counter shot too dark → +0.2.</summary>
        public static readonly Vector3 LanternPosition = new Vector3(3.3f, 2.0f, -2.3f);
        public const float LanternIntensity = 2.3f, LanternRange = 3.5f;

        /// <summary>
        /// Bedside candle on the west-wall shelf: CONTENT (−3.85, 0.95, 2.7) moved up 0.30 m (the §6.1 tolerance) to 1.25 so the
        /// day bed's backrest (top 1.13, ORIGAMI-026 yaw 90°) does not hide the candle from the room. Bed shot too dark → +0.2.
        /// </summary>
        public static readonly Vector3 CandlePosition = new Vector3(-3.85f, 1.25f, 2.7f);
        public const float CandleIntensity = 2.0f, CandleRange = 3.5f, CandleFlicker = 0.08f, CandleMinHz = 1f, CandleMaxHz = 3f;
        public const int CandleSeed = 4;

        /// <summary>Colours of CONTENT §6.4 (the moon colour stays for the window cards).</summary>
        public static readonly Color DeskLampColor = Hex(0xFF, 0xB3, 0x6B), FireColor = Hex(0xFF, 0x8A, 0x3D),
            CandleColor = Hex(0xFF, 0xA5, 0x52), LanternColor = Hex(0xFF, 0xC2, 0x7A), MoonColor = Hex(0x8F, 0xA8, 0xD8),
            AccentColor = Hex(0x6F, 0xB7, 0xC8);

        /// <summary>The room's reflection probe box (inside the walls, floor to ceiling) and its resolution.</summary>
        public static readonly Vector3 ProbeCentre = new Vector3(0f, 1.25f, 0f), ProbeSize = new Vector3(8f, 2.5f, 6f);
        public const int ProbeResolution = 128;

        /// <summary>Probe intensity 0.8 (review ORIGAMI-028 W-3: 1.0 lifted seated 0.201 → 0.231 via the glossy desk). Lower further if seated stays high.</summary>
        public const float ProbeIntensity = 0.8f;
        public const string ProbeName = "RoomReflectionProbe";

        /// <summary>One light of the table.</summary>
        public sealed class Spec
        {
            public Spec(string name, LightType type, Vector3 position, Quaternion rotation, Color color, float intensity,
                float range, float spotAngle, bool shadows, float flicker = 0f, float flickerMinHz = 0f, float flickerMaxHz = 0f,
                int flickerSeed = 0)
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
                Flicker = flicker;
                FlickerMinHz = flickerMinHz;
                FlickerMaxHz = flickerMaxHz;
                FlickerSeed = flickerSeed;
            }

            public string Name { get; }
            public LightType Type { get; }
            /// <summary>World position (metres).</summary>
            public Vector3 Position { get; }
            public Quaternion Rotation { get; }
            public Color Color { get; }
            /// <summary>Base intensity (the flicker multiplies it).</summary>
            public float Intensity { get; }
            public float Range { get; }
            public float SpotAngle { get; }
            /// <summary>Soft shadows with strength <see cref="ShadowStrength"/>.</summary>
            public bool Shadows { get; }
            /// <summary>Flicker amplitude (fraction of <see cref="Intensity"/>, 0 = steady), frequency band and seed (<see cref="Systems.Flicker"/>).</summary>
            public float Flicker { get; }
            public float FlickerMinHz { get; }
            public float FlickerMaxHz { get; }
            public int FlickerSeed { get; }

            /// <summary>Intensity at <paramref name="time"/> seconds (= <see cref="Intensity"/> when steady).</summary>
            public float IntensityAt(float time) =>
                Flicker > 0f ? Systems.Flicker.Scale(Intensity, Flicker, FlickerSeed, time, FlickerMinHz, FlickerMaxHz) : Intensity;
        }

        private static Quaternion Aim(Vector3 from, Vector3 to) => Quaternion.LookRotation(to - from, Vector3.up);

        private static readonly Vector3 AccentPosition = new Vector3(2.5f, 2.45f, -1.9f);

        private static readonly IReadOnlyList<Spec> AllLights = new ReadOnlyCollection<Spec>(new[]
        {
            new Spec(DeskLampName, LightType.Spot, DeskLampPosition, Aim(DeskLampPosition, PaperCentre), DeskLampColor,
                DeskLampIntensity, DeskLampRange, DeskLampAngle, true),
            new Spec(LampGlowName, LightType.Point, LampGlowPosition, Quaternion.identity, DeskLampColor,
                LampGlowIntensity, LampGlowRange, 0f, true),
            new Spec(FireplaceName, LightType.Point, FirePosition, Quaternion.identity, FireColor, FireIntensity, FireRange, 0f, false,
                FireFlicker, FireMinHz, FireMaxHz, FireSeed),
            new Spec(LanternName, LightType.Point, LanternPosition, Quaternion.identity, LanternColor, LanternIntensity, LanternRange, 0f, false),
            new Spec(CandleName, LightType.Point, CandlePosition, Quaternion.identity, CandleColor, CandleIntensity, CandleRange, 0f, false,
                CandleFlicker, CandleMinHz, CandleMaxHz, CandleSeed),
            new Spec(AccentName, LightType.Spot, AccentPosition, Aim(AccentPosition, new Vector3(2.5f, 1.0f, -2.3f)),
                AccentColor, 0.8f, 3.0f, 30f, false),
        });

        /// <summary>The light table (read-only, creation order).</summary>
        public static IReadOnlyList<Spec> Lights => AllLights;

        /// <summary>The row named <paramref name="name"/>, null if none.</summary>
        public static Spec Find(string name)
        {
            foreach (var s in AllLights)
                if (s.Name == name) return s;
            return null;
        }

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

        /// <summary>
        /// The room's real-time reflection probe (ARCHITECTURE §7 "반사"; brass and glass were black without it, review ORIGAMI-025
        /// W-1): box <see cref="ProbeSize"/> at <see cref="ProbeCentre"/> (local to <paramref name="parent"/>), box projection,
        /// HDR, <see cref="ProbeResolution"/> px, refreshed <b>only by script</b> without time slicing, black background (the room
        /// is closed). The caller renders it once after the room is built (<c>RenderProbe()</c>).
        /// </summary>
        public static ReflectionProbe CreateReflectionProbe(Transform parent)
        {
            var go = new GameObject(ProbeName);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = ProbeCentre;
            var p = go.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Realtime;
            p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            p.size = ProbeSize;
            p.center = Vector3.zero;
            p.boxProjection = true;
            p.resolution = ProbeResolution;
            p.hdr = true;
            p.clearFlags = ReflectionProbeClearFlags.SolidColor;
            p.backgroundColor = Color.black;
            p.nearClipPlane = 0.05f;
            p.farClipPlane = 12f;
            p.shadowDistance = ShadowDistance;
            p.intensity = ProbeIntensity;
            p.importance = 1;
            p.blendDistance = 0.5f;
            return p;
        }

        private static readonly string[] LampNames = { FireplaceName, LanternName, CandleName };

        /// <summary>Light-table name of boss lamp <paramref name="lampIndex"/> (0 Fireplace, 1 CounterLantern, 2 BedCandle).</summary>
        /// <exception cref="ArgumentOutOfRangeException">lampIndex ∉ 0..2.</exception>
        public static string LampLightName(int lampIndex)
        {
            CheckLamp(lampIndex);
            return LampNames[lampIndex];
        }

        /// <summary>World position of boss lamp <paramref name="lampIndex"/> (its light; the <c>lamp_out</c> sound plays there, C-397).</summary>
        /// <exception cref="ArgumentOutOfRangeException">lampIndex ∉ 0..2.</exception>
        public static Vector3 LampPosition(int lampIndex) => Find(LampLightName(lampIndex)).Position;

        private static void CheckLamp(int lampIndex)
        {
            if (lampIndex < 0 || lampIndex >= LampCount)
                throw new ArgumentOutOfRangeException(nameof(lampIndex), lampIndex, "boss lamp 0..2");
        }

        // ------------------------------------------------------------------ instance: the room's lights + lamp levels

        private readonly Light[] _lights;
        private readonly int[] _lampLight = new int[LampCount];
        private readonly float[] _levels = { 1f, 1f, 1f };
        private readonly List<(int lamp, Transform card, Vector3 scale)> _cards = new List<(int, Transform, Vector3)>();
        private float _time;
        private bool _frozen;

        /// <summary>
        /// Wraps the room's lights, in <see cref="Lights"/> table order (entry i = row i; missing or null entries are skipped). Every
        /// lamp level starts at 1.
        /// </summary>
        /// <exception cref="ArgumentNullException">lights is null.</exception>
        public NightLights(IReadOnlyList<Light> lights)
        {
            if (lights == null) throw new ArgumentNullException(nameof(lights));
            _lights = new Light[AllLights.Count];
            for (int i = 0; i < _lights.Length && i < lights.Count; i++) _lights[i] = lights[i];
            for (int lamp = 0; lamp < LampCount; lamp++)
            {
                _lampLight[lamp] = -1;
                for (int i = 0; i < AllLights.Count; i++)
                    if (AllLights[i].Name == LampNames[lamp]) _lampLight[lamp] = i;
            }
        }

        /// <summary>Level 0..1 of boss lamp <paramref name="lampIndex"/> (1 = burning as in the table, 0 = out).</summary>
        /// <exception cref="ArgumentOutOfRangeException">lampIndex ∉ 0..2.</exception>
        public float LampLevel(int lampIndex)
        {
            CheckLamp(lampIndex);
            return _levels[lampIndex];
        }

        /// <summary>
        /// Sets boss lamp <paramref name="lampIndex"/> (0 fireplace, 1 counter lantern, 2 bedside candle) to <paramref name="level"/>
        /// (clamped to 0..1, NaN → 0) and applies it at once: the light's intensity = its base (or flicker) value × level, its glow
        /// cards scaled by the level and hidden at 0. No light is created, removed or re-shadowed (C-399).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">lampIndex ∉ 0..2.</exception>
        public void SetLampLevel(int lampIndex, float level)
        {
            CheckLamp(lampIndex);
            level = float.IsNaN(level) ? 0f : Mathf.Clamp01(level);
            _levels[lampIndex] = level;
            int li = _lampLight[lampIndex];
            if (li >= 0) ApplyLight(li);
            foreach (var (lamp, card, scale) in _cards)
                if (lamp == lampIndex) ApplyCard(card, scale, level);
        }

        /// <summary>Level multiplier of light-table row <paramref name="lightIndex"/>: the lamp level for the 3 boss lamps, else 1.</summary>
        public float LevelOfLight(int lightIndex)
        {
            for (int lamp = 0; lamp < LampCount; lamp++)
                if (_lampLight[lamp] == lightIndex) return _levels[lamp];
            return 1f;
        }

        /// <summary>
        /// A glow card of boss lamp <paramref name="lampIndex"/> (its current local scale is the level-1 scale): scaled by the level and
        /// inactive at level 0. Null card → nothing.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">lampIndex ∉ 0..2.</exception>
        public void AddLampCard(int lampIndex, Transform card)
        {
            CheckLamp(lampIndex);
            if (card == null) return;
            _cards.Add((lampIndex, card, card.localScale));
            ApplyCard(card, card.localScale, _levels[lampIndex]);
        }

        /// <summary>
        /// Writes every light's intensity for flicker time <paramref name="time"/> s: steady rows (or <paramref name="frozen"/>) at the
        /// table intensity, flickering rows at <see cref="Spec.IntensityAt"/>, each × <see cref="LevelOfLight"/>. Called by the room
        /// every frame (<c>WorkshopView.Tick</c>).
        /// </summary>
        public void Apply(float time, bool frozen)
        {
            _time = time;
            _frozen = frozen;
            for (int i = 0; i < _lights.Length; i++) ApplyLight(i);
        }

        private void ApplyLight(int i)
        {
            var l = _lights[i];
            if (l == null) return;
            var spec = AllLights[i];
            float baseValue = _frozen || spec.Flicker <= 0f ? spec.Intensity : spec.IntensityAt(_time);
            l.intensity = baseValue * LevelOfLight(i);
        }

        private static void ApplyCard(Transform card, Vector3 scale, float level)
        {
            if (card == null) return;
            card.localScale = scale * level;
            bool on = level > 0f;
            if (card.gameObject.activeSelf != on) card.gameObject.SetActive(on);
        }

        /// <summary>Quality, ambient, reflection and fog settings of the night room (see the class remarks).</summary>
        public static void ApplyGlobalSettings()
        {
            if (QualitySettings.pixelLightCount != PixelLightCount) QualitySettings.pixelLightCount = PixelLightCount;
            if (QualitySettings.shadows != ShadowQuality.All) QualitySettings.shadows = ShadowQuality.All;
            if (QualitySettings.shadowResolution != ShadowResolution.High) QualitySettings.shadowResolution = ShadowResolution.High;
            if (!Mathf.Approximately(QualitySettings.shadowDistance, ShadowDistance)) QualitySettings.shadowDistance = ShadowDistance;
            if (QualitySettings.shadowCascades != 1) QualitySettings.shadowCascades = 1;
            if (!QualitySettings.realtimeReflectionProbes) QualitySettings.realtimeReflectionProbes = true;
            if (RenderSettings.ambientMode != AmbientMode.Flat) RenderSettings.ambientMode = AmbientMode.Flat;
            if (RenderSettings.ambientLight != Ambient) RenderSettings.ambientLight = Ambient;
            if (!Mathf.Approximately(RenderSettings.reflectionIntensity, ReflectionIntensity)) RenderSettings.reflectionIntensity = ReflectionIntensity;
            if (RenderSettings.fog) RenderSettings.fog = false;
        }

        private static Color Hex(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
