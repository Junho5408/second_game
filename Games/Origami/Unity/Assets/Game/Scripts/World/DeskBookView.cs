using System.Collections.Generic;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>
    /// The closed book on the desk, left of the sheet (C-195, CONTENT §6.7, F-007 AC-06): 0.15 × 0.21 × 0.03 at
    /// (2.28, 0.765, 1.6) — dark red cloth cover (book-cloth maps, tinted towards #661710), cream page block on the fore-edge side
    /// and two brass corner caps. Always there (decoration while walking, not an E target). Clicking it while seated toggles the
    /// book screen (<see cref="WorldProps"/>); <see cref="HitTest"/> is a ray–box test against <see cref="Bounds"/> (no physics)
    /// and is false while <see cref="PropPlacement.Hidden"/>. The avoidance offset moves it along −x.
    /// </summary>
    public sealed class DeskBookView : MonoBehaviour
    {
        public static readonly Vector3 HomeCentre = new Vector3(2.28f, 0.765f, 1.6f);
        public static readonly Vector3 Size = new Vector3(0.15f, 0.03f, 0.21f);

        private static readonly Color ClothTint = new Color(0.78f, 0.62f, 0.60f);   // red book cloth towards #661710
        private static readonly Color BrassTint = new Color(0.94f, 0.87f, 0.63f);   // #EFDDA1-ish, plain metal
        private static readonly Color PageTint = new Color(0.88f, 0.85f, 0.78f);

        private RoomKit _kit;
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private bool _built;
        private bool _hidden;
        private float _offset;

        /// <summary>World centre at the current offset.</summary>
        public Vector3 Center
        {
            get
            {
                Build();
                return transform.TransformPoint(HomeCentre);
            }
        }

        /// <summary>World box at the current offset.</summary>
        public Bounds Bounds => new Bounds(Center, Size);

        /// <summary>Target placement of the last avoidance step.</summary>
        public PropPlacement Placement { get; private set; }

        /// <summary>Current x offset from home (m, ≤ 0).</summary>
        public float Offset => _offset;

        /// <summary>Top-view rectangle (x, z) at home.</summary>
        public static Rect HomeFootprint =>
            Rect.MinMaxRect(HomeCentre.x - Size.x * 0.5f, HomeCentre.z - Size.z * 0.5f, HomeCentre.x + Size.x * 0.5f, HomeCentre.z + Size.z * 0.5f);

        /// <summary>All renderers are off (Hidden).</summary>
        internal bool RenderersHidden => _hidden;

        /// <summary>The ray meets the book box (or starts in it); always false while hidden.</summary>
        public bool HitTest(Ray ray)
        {
            if (_hidden) return false;
            var b = Bounds;
            return b.Contains(ray.origin) || b.IntersectRay(ray);
        }

        /// <summary>Applies the avoidance target and moves the offset towards it (<see cref="WorldProps.SlideSpeed"/>).</summary>
        internal void Place(PropPlacement placement, float targetOffset, float dt)
        {
            Build();
            Placement = placement;
            _offset = PropSlide.Step(_offset, targetOffset, WorldProps.SlideSpeed, dt);
            transform.localPosition = new Vector3(_offset, 0f, 0f);
            if (_hidden == (placement == PropPlacement.Hidden)) return;
            _hidden = placement == PropPlacement.Hidden;
            foreach (var r in _renderers)
                if (r != null) r.enabled = !_hidden;
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            _kit = new RoomKit(transform);
            var cloth = _kit.Surface(MaterialTemplate.Normal, ClothTint, ArtKeys.BookClothRedAlbedo, ArtKeys.BookClothNormal, 0.05f);
            var pages = _kit.Surface(MaterialTemplate.Plain, PageTint, ArtKeys.BookPagesAlbedo, null, 0.05f);
            // Plain brass without maps (review 029 W-4: the jug's brass map smeared on the 2 cm caps).
            var brass = _kit.Track(Materials.FromTemplate(MaterialTemplate.Plain, BrassTint));
            if (brass.HasProperty("_Metallic")) brass.SetFloat("_Metallic", 0.8f);
            if (brass.HasProperty(Materials.GlossinessProperty)) brass.SetFloat(Materials.GlossinessProperty, 0.55f);

            var c = HomeCentre;
            float board = 0.004f, spine = 0.008f;
            float bottom = c.y - Size.y * 0.5f, top = c.y + Size.y * 0.5f;
            float minX = c.x - Size.x * 0.5f, maxX = c.x + Size.x * 0.5f;
            Add(_kit.Box("DeskBookCoverBottom", new Vector3(Size.x, board, Size.z), new Vector3(c.x, bottom + board * 0.5f, c.z), cloth, 0.3f, transform));
            Add(_kit.Box("DeskBookCoverTop", new Vector3(Size.x, board, Size.z), new Vector3(c.x, top - board * 0.5f, c.z), cloth, 0.3f, transform));
            Add(_kit.Box("DeskBookSpine", new Vector3(spine, Size.y, Size.z), new Vector3(minX + spine * 0.5f, c.y, c.z), cloth, 0.3f, transform));
            float pagesW = Size.x - spine - 0.004f;
            Add(_kit.Box("DeskBookPages", new Vector3(pagesW, Size.y - 2f * board, Size.z - 0.008f),
                new Vector3(minX + spine + pagesW * 0.5f, c.y, c.z), pages, 0.2f, transform));
            const float cap = 0.022f;
            foreach (float z in new[] { c.z - Size.z * 0.5f + cap * 0.5f - 0.001f, c.z + Size.z * 0.5f - cap * 0.5f + 0.001f })
                Add(_kit.Box("DeskBookCorner", new Vector3(cap, Size.y + 0.002f, cap), new Vector3(maxX - cap * 0.5f + 0.001f, c.y, z), brass, 0.3f, transform));
        }

        private void Add(GameObject go) => _renderers.Add(go.GetComponent<MeshRenderer>());

        private void OnDestroy() => _kit?.Dispose();
    }
}
