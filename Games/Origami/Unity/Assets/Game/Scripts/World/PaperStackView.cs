using System.Collections.Generic;
using System.Globalization;
using Origami.Core.Economy;
using Origami.Runtime.Systems;
using UnityEngine;
using UnityEngine.Rendering;

namespace Origami.Runtime.World
{
    /// <summary>
    /// Today's paper stack on the desk, right of the sheet (C-395, CONTENT §6.7, F-013 AC-03): <see cref="SheetCount"/> =
    /// <c>Snapshot.SheetsLeft</c> (0..6, v3; the boss night's 0..11 boss sheets use the same stack, <see cref="MaxSheets"/>) sheets of 0.20 × 0.20 (each drawn 4 mm thick, exaggerated), and in front of it (towards
    /// the chair, z = 1.47) a folded tag card 0.05 × 0.035 with the number N ("0" when empty). Home centre (2.72, 0.76, 1.6); the
    /// avoidance offset (<see cref="WorldProps"/>) moves it along +x and <see cref="PropPlacement.Hidden"/> turns every renderer
    /// (tag included) off. Sheets use the hero paper material (lit, <c>Materials.PaperSheet</c>), the tag an unlit number card.
    /// </summary>
    public sealed class PaperStackView : MonoBehaviour
    {
        public static readonly Vector3 HomeCentre = new Vector3(2.72f, 0.76f, 1.6f);
        public const float Size = 0.20f, SheetThickness = 0.004f, DeskTop = 0.75f;
        public const float TagZ = 1.47f, TagWidth = 0.05f, TagHeight = 0.035f, TagLeanDegrees = 60f;

        internal const int TagTexWidth = 80, TagTexHeight = 56;

        /// <summary>
        /// Most sheets the stack can show: the boss night's 9 boss sheets + 2 from the lamp oil (R-025/R-026, C-395 "보스 종이 0~11");
        /// a work day shows at most <c>RuleConstants.DailySheets</c> (6).
        /// </summary>
        public const int MaxSheets = RuleConstants.BossSheets + RuleConstants.LampOilBossSheets;

        /// <summary>Fixed small yaw of each sheet (degrees) so the stack does not look like one block — one per sheet (ORIGAMI-046 BUG: v2 had 5).</summary>
        internal static readonly float[] SheetYaw = { 0f, 1.6f, -1.2f, 2.3f, -0.7f, 1.1f, -1.9f, 0.6f, -0.3f, 1.8f, -1.4f };

        private static readonly Color StackPaper = new Color(0.90f, 0.89f, 0.86f);   // a little under the hero sheet's white

        private RoomKit _kit;
        private readonly GameObject[] _sheets = new GameObject[MaxSheets];
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private Transform _tag;
        private MeshRenderer _tagRenderer;
        private readonly Texture2D[] _tagTex = new Texture2D[MaxSheets + 1];
        private bool _built;
        private bool _hidden;
        private float _offset;

        /// <summary>Sheets shown (= SheetsLeft, 0..6; boss night 0..11).</summary>
        public int SheetCount { get; private set; }

        /// <summary>Number on the tag ("0".."6", boss night up to "11"); "" before the first Show.</summary>
        public string TagText { get; private set; } = "";

        /// <summary>World centre of the tag card.</summary>
        public Vector3 TagCenter
        {
            get
            {
                Build();
                return _tag.position;
            }
        }

        /// <summary>Target placement of the last avoidance step.</summary>
        public PropPlacement Placement { get; private set; }

        /// <summary>Current x offset from home (m, ≥ 0).</summary>
        public float Offset => _offset;

        /// <summary>World box of the stack with its tag at the current offset (top = the full 6-sheet height of a work day).</summary>
        public Bounds Bounds
        {
            get
            {
                Build();
                var r = FootprintAt(0f);
                float top = DeskTop + RuleConstants.DailySheets * SheetThickness;
                var centre = transform.TransformPoint(new Vector3(r.center.x, (DeskTop + top) * 0.5f, r.center.y));
                return new Bounds(centre, new Vector3(r.width, top - DeskTop, r.height));
            }
        }

        /// <summary>Top-view rectangle (x, z) of stack + tag at home.</summary>
        public static Rect HomeFootprint => FootprintAt(0f);

        private static Rect FootprintAt(float offset)
        {
            float zMin = Mathf.Min(HomeCentre.z - Size * 0.5f, TagZ - TagHeight * 0.5f);
            return Rect.MinMaxRect(HomeCentre.x - Size * 0.5f + offset, zMin, HomeCentre.x + Size * 0.5f + offset, HomeCentre.z + Size * 0.5f);
        }

        /// <summary>All renderers are off (Hidden).</summary>
        internal bool RenderersHidden => _hidden;

        /// <summary>The tag texture currently shown (tests).</summary>
        internal Texture2D TagTexture => _tagRenderer != null ? _tagRenderer.sharedMaterial.mainTexture as Texture2D : null;

        /// <summary>Shows <paramref name="sheetsLeft"/> (clamped to 0..<see cref="MaxSheets"/>).</summary>
        public void Show(int sheetsLeft)
        {
            Build();
            int n = Mathf.Clamp(sheetsLeft, 0, MaxSheets);
            for (int i = 0; i < _sheets.Length; i++) _sheets[i].SetActive(i < n);
            if (_tagTex[n] == null) _tagTex[n] = RenderTag(n);
            _tagRenderer.sharedMaterial.mainTexture = _tagTex[n];
            SheetCount = n;
            TagText = n.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Applies the avoidance target and moves the offset towards it (<see cref="WorldProps.SlideSpeed"/>).</summary>
        internal void Place(PropPlacement placement, float targetOffset, float dt)
        {
            Build();
            Placement = placement;
            _offset = PropSlide.Step(_offset, targetOffset, WorldProps.SlideSpeed, dt);
            transform.localPosition = new Vector3(_offset, 0f, 0f);
            SetHidden(placement == PropPlacement.Hidden);
        }

        private void SetHidden(bool hidden)
        {
            if (hidden == _hidden) return;
            _hidden = hidden;
            foreach (var r in _renderers)
                if (r != null) r.enabled = !hidden;
        }

        /// <summary>The tag of number <paramref name="n"/>: ink digit on paper with a fold line at the top (caller owns it).</summary>
        internal static Texture2D RenderTag(int n)
        {
            var c = new WorldCanvas(TagTexWidth, TagTexHeight, WorldPalette.Paper);
            c.Rect(0, TagTexHeight - 5, TagTexWidth, TagTexHeight, WorldPalette.InkFaint);   // fold edge
            c.Frame(0, 0, TagTexWidth, TagTexHeight, 2, WorldPalette.InkFaint);
            WorldGlyphs.DrawCentred(c, n.ToString(CultureInfo.InvariantCulture), TagTexWidth * 0.5, (TagTexHeight - 5) * 0.5, 6, WorldPalette.Ink);
            return c.ToTexture("StackTag" + n);
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            _kit = new RoomKit(transform);
            var paper = _kit.Track(Materials.PaperSheet(StackPaper));
            for (int i = 0; i < _sheets.Length; i++)
            {
                var go = _kit.Part("StackSheet" + (i + 1), _kit.Track(MeshFactory.Box(new Vector3(Size, SheetThickness * 0.9f, Size), 0.2f)), paper,
                    new Vector3(HomeCentre.x, DeskTop + SheetThickness * (i + 0.5f), HomeCentre.z), Quaternion.Euler(0f, SheetYaw[i], 0f), transform);
                _renderers.Add(go.GetComponent<MeshRenderer>());
                go.SetActive(false);
                _sheets[i] = go;
            }

            // Tag: a card leaning back 60° from the desk, facing the chair (−z) and up.
            float lean = TagLeanDegrees * Mathf.Deg2Rad;
            var normal = new Vector3(0f, Mathf.Cos(lean), -Mathf.Sin(lean));
            var up = new Vector3(0f, Mathf.Sin(lean), Mathf.Cos(lean));
            var centre = new Vector3(HomeCentre.x, DeskTop + TagHeight * 0.5f * Mathf.Sin(lean) + 0.001f, TagZ);
            var tag = _kit.Card("StackTag", new Vector2(TagWidth, TagHeight), centre, Quaternion.LookRotation(normal, up),
                WorldPalette.Grey(WorldPalette.StackTagBrightness), null, transform);
            _tag = tag.transform;
            _tagRenderer = tag.GetComponent<MeshRenderer>();
            _tagRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderers.Add(_tagRenderer);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _tagTex.Length; i++)
            {
                if (_tagTex[i] != null) Destroy(_tagTex[i]);
                _tagTex[i] = null;
            }
            _kit?.Dispose();
        }
    }
}
