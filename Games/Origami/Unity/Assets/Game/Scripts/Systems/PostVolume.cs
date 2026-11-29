using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace Origami.Runtime.Systems
{
    /// <summary>
    /// The runtime post-processing volume of the night workshop (ARCHITECTURE §7 "후처리 볼륨", plan D2, ORIGAMI-025).
    /// A global <see cref="PostProcessVolume"/> on GameObject layer <see cref="Layer"/> (= <c>StudioBuild.PostVolumeLayer</c>, the
    /// volume layer of the build scene camera's <c>PostProcessLayer</c>) with a profile built in code:
    /// <list type="bullet">
    /// <item>Color grading: HDR grading, <b>ACES</b> tonemapper, post exposure <see cref="PostExposure"/> EV, temperature
    /// <see cref="Temperature"/>, saturation <see cref="Saturation"/>.</item>
    /// <item>Bloom <see cref="BloomIntensity"/> / threshold <see cref="BloomThreshold"/> / knee <see cref="BloomSoftKnee"/>: the HDR
    /// glow cards (lamp flame, lantern, candle; linear ≈ 5–11) bloom; the lamp-lit paper (raw ≈ 1.5–2) only a little.</item>
    /// <item>Vignette <see cref="VignetteIntensity"/> / smoothness <see cref="VignetteSmoothness"/>, colour <see cref="VignetteColor"/> (#090604).</item>
    /// <item>Ambient occlusion: Scalable, intensity <see cref="AmbientOcclusionIntensity"/> (≤ 0.5: in Forward it also darkens
    /// directly lit pixels, critique A6).</item>
    /// </list>
    /// No fog anywhere (§14.5). The camera layer is not created here: the build scene's Main Camera owns it
    /// (<c>StudioBuild.CreateMainCamera</c>); in editor PlayMode runs only <c>ShotTour</c> adds one. Without a layer the volume
    /// does nothing. Owner: <c>WorkshopView</c> (child object); the profile and its settings are destroyed in <see cref="OnDestroy"/>.
    /// Tuning: too dark → raise <see cref="PostExposure"/> (+0.25 EV ≈ ×1.19); bloom too strong → raise <see cref="BloomThreshold"/>.
    /// </summary>
    public sealed class PostVolume : MonoBehaviour
    {
        public const string ObjectName = "PostVolume";

        /// <summary>GameObject layer of the volume (built-in layer 0 "Default" = <c>StudioBuild.PostVolumeLayer</c>).</summary>
        public const int Layer = 0;

        public const float Priority = 10f;

        public const float PostExposure = 0.5f, Temperature = 10f, Saturation = -10f;
        public const float BloomIntensity = 1.5f, BloomThreshold = 1.5f, BloomSoftKnee = 0.5f;
        public const float VignetteIntensity = 0.4f, VignetteSmoothness = 0.4f;
        public const float AmbientOcclusionIntensity = 0.3f, AmbientOcclusionRadius = 0.25f;

        /// <summary>Palette black #090604.</summary>
        public static readonly Color VignetteColor = new Color(0x09 / 255f, 0x06 / 255f, 0x04 / 255f);

        private bool _built;

        /// <summary>The global volume (built on first access / Awake).</summary>
        public PostProcessVolume Volume { get; private set; }

        /// <summary>The code-built profile (shared profile of <see cref="Volume"/>, owned by this component).</summary>
        public PostProcessProfile Profile { get; private set; }

        public ColorGrading Grading { get; private set; }
        public Bloom Bloom { get; private set; }
        public Vignette Vignette { get; private set; }
        public AmbientOcclusion AmbientOcclusion { get; private set; }

        /// <summary>Creates the volume as a child of <paramref name="parent"/> (null = scene root).</summary>
        public static PostVolume Create(Transform parent)
        {
            var go = new GameObject(ObjectName) { layer = Layer };
            if (parent != null) go.transform.SetParent(parent, false);
            var v = go.AddComponent<PostVolume>();
            v.Build();
            return v;
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            gameObject.layer = Layer;

            var profile = ScriptableObject.CreateInstance<PostProcessProfile>();
            profile.name = "NightWorkshop (runtime)";
            profile.hideFlags = HideFlags.DontSave;

            var grading = profile.AddSettings<ColorGrading>();
            grading.enabled.Override(true);
            grading.gradingMode.Override(GradingMode.HighDefinitionRange);
            grading.tonemapper.Override(Tonemapper.ACES);
            grading.postExposure.Override(PostExposure);
            grading.temperature.Override(Temperature);
            grading.saturation.Override(Saturation);

            var bloom = profile.AddSettings<Bloom>();
            bloom.enabled.Override(true);
            bloom.intensity.Override(BloomIntensity);
            bloom.threshold.Override(BloomThreshold);
            bloom.softKnee.Override(BloomSoftKnee);

            var vignette = profile.AddSettings<Vignette>();
            vignette.enabled.Override(true);
            vignette.mode.Override(VignetteMode.Classic);
            vignette.intensity.Override(VignetteIntensity);
            vignette.smoothness.Override(VignetteSmoothness);
            vignette.color.Override(VignetteColor);

            var ao = profile.AddSettings<AmbientOcclusion>();
            ao.enabled.Override(true);
            ao.mode.Override(AmbientOcclusionMode.ScalableAmbientObscurance);
            ao.intensity.Override(AmbientOcclusionIntensity);
            ao.radius.Override(AmbientOcclusionRadius);
            ao.quality.Override(AmbientOcclusionQuality.Medium);

            foreach (var s in profile.settings) s.hideFlags = HideFlags.DontSave;

            var volume = gameObject.AddComponent<PostProcessVolume>();
            volume.isGlobal = true;
            volume.priority = Priority;
            volume.weight = 1f;
            volume.sharedProfile = profile;

            Profile = profile;
            Volume = volume;
            Grading = grading;
            Bloom = bloom;
            Vignette = vignette;
            AmbientOcclusion = ao;
        }

        private void OnDestroy()
        {
            if (Volume != null) Volume.sharedProfile = null;
            if (Profile == null) return;
            foreach (var s in Profile.settings)
                if (s != null) Destroy(s);
            Destroy(Profile);
            Profile = null;
        }
    }
}
