using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using Origami.Core.Catalog;
using Origami.Runtime.Book;
using Origami.Runtime.Systems;
using UnityEngine;
using UnityEngine.Rendering;

namespace Origami.Runtime.World
{
    /// <summary>
    /// The six book spines on the bookshelf (C-395 "책장 책등 6", CONTENT §3.3): B1 … B6 from the left on the eye-level shelf
    /// (shelf top <see cref="ShelfTop"/>, the row centred on the bookshelf x = 0), spines toward the room (−z). Each spine is a box in
    /// the book's colour (<c>BookDefinition.ColorHex</c>) — bright when owned, darkened (<see cref="BookColors.Locked"/>) when not — with
    /// a small paper label carrying the shelf number 1–6 (digits only, CONTENT §6.7). Shows <c>Snapshot.OwnedBookIds</c>; the
    /// colours change only when the owned set changes (a purchase). <c>WorkshopView</c> leaves this stretch of the shelf free of its
    /// decorative books (<see cref="RowMinX"/>..<see cref="RowMaxX"/>).
    /// </summary>
    public sealed class ShelfView : MonoBehaviour
    {
        /// <summary>Top of the eye-level shelf board (the 5th of <c>WorkshopView.ShelfTops</c>, ASSETS.md) and its index.</summary>
        public const float ShelfTop = 1.240f;

        public const int ShelfIndex = 4;

        /// <summary>The bookshelf's front plane (Core box z ∈ [2.55, 2.95]); the spines stand 1.5 cm behind it.</summary>
        public const float FrontZ = 2.55f, SpineInset = 0.015f;

        /// <summary>Spine box size (thickness × height × depth) and the spacing between spine centres.</summary>
        public static readonly Vector3 SpineSize = new Vector3(0.04f, 0.25f, 0.17f);

        public const float SpineSpacing = 0.055f;

        /// <summary>Number label (paper card) on each spine, and its height above the shelf.</summary>
        public static readonly Vector2 LabelSize = new Vector2(0.03f, 0.03f);

        public const float LabelHeight = 0.17f;

        /// <summary>x range of the spine row (with 1 cm margin) — kept free of decorative books.</summary>
        public static float RowMinX => SpineX(0) - SpineSize.x * 0.5f - 0.01f;

        public static float RowMaxX => SpineX(BookIds.Shelf.Count - 1) + SpineSize.x * 0.5f + 0.01f;

        internal const int LabelTexSize = 48;

        /// <summary>Unlit brightness of the number labels (like the paper-stack tag).</summary>
        internal const float LabelBrightness = 0.6f;

        private RoomKit _kit;
        private readonly Material[] _materials = new Material[6];
        private readonly Transform[] _spines = new Transform[6];
        private readonly bool[] _owned = new bool[6];
        private bool _built, _shownOnce;

        /// <summary>B1..B6 (left to right).</summary>
        public IReadOnlyList<string> SpineBookIds => BookIds.Shelf;

        /// <summary>Owned state of each spine (B1..B6) after the last <see cref="Show"/>.</summary>
        public IReadOnlyList<bool> SpineOwned => new ReadOnlyCollection<bool>((bool[])_owned.Clone());

        /// <summary>Times the colours were applied (tests: only when the owned set changes).</summary>
        internal int ApplyCount { get; private set; }

        /// <summary>Centre x of spine <paramref name="i"/> (0 = B1).</summary>
        public static float SpineX(int i) => -SpineSpacing * (BookIds.Shelf.Count - 1) * 0.5f + SpineSpacing * i;

        /// <summary>World centre of spine <paramref name="i"/> (zero when out of range).</summary>
        public Vector3 SpineCentre(int i)
        {
            Build();
            return i >= 0 && i < _spines.Length && _spines[i] != null ? _spines[i].position : Vector3.zero;
        }

        /// <summary>Cover colour of spine <paramref name="i"/> now applied (clear when out of range).</summary>
        public Color SpineColor(int i)
        {
            Build();
            return i >= 0 && i < _materials.Length && _materials[i] != null ? _materials[i].color : Color.clear;
        }

        /// <summary>Shows the owned books (null → only B1, the run's first book). Applies the colours only when the owned set changed.</summary>
        public void Show(IReadOnlyList<string> ownedBookIds)
        {
            Build();
            var shelf = BookIds.Shelf;
            bool changed = !_shownOnce;
            var owned = new bool[shelf.Count];
            for (int i = 0; i < shelf.Count; i++)
            {
                owned[i] = ownedBookIds == null ? shelf[i] == BookIds.B1 : Contains(ownedBookIds, shelf[i]);
                if (owned[i] != _owned[i]) changed = true;
            }
            if (!changed) return;
            _shownOnce = true;
            for (int i = 0; i < shelf.Count; i++)
            {
                _owned[i] = owned[i];
                if (_materials[i] != null) _materials[i].color = BookColors.Shown(shelf[i], owned[i]);
            }
            ApplyCount++;
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++)
                if (string.Equals(ids[i], id, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>The number label of shelf number <paramref name="n"/>: ink digit on paper (caller owns it).</summary>
        internal static Texture2D RenderLabel(int n)
        {
            var c = new WorldCanvas(LabelTexSize, LabelTexSize, WorldPalette.Paper);
            c.Frame(0, 0, LabelTexSize, LabelTexSize, 2, WorldPalette.InkFaint);
            WorldGlyphs.DrawCentred(c, n.ToString(CultureInfo.InvariantCulture), LabelTexSize * 0.5, LabelTexSize * 0.5, 5, WorldPalette.Ink);
            return c.ToTexture("ShelfLabel" + n);
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            _kit = new RoomKit(transform);
            var shelf = BookIds.Shelf;
            float z = FrontZ + SpineInset + SpineSize.z * 0.5f;
            for (int i = 0; i < shelf.Count; i++)
            {
                var mat = _kit.Track(Materials.FromTemplate(MaterialTemplate.Plain, BookColors.Shown(shelf[i], shelf[i] == BookIds.B1)));
                if (mat.HasProperty(Materials.GlossinessProperty)) mat.SetFloat(Materials.GlossinessProperty, 0.15f);
                _materials[i] = mat;
                _owned[i] = shelf[i] == BookIds.B1;
                var centre = new Vector3(SpineX(i), ShelfTop + SpineSize.y * 0.5f, z);
                var spine = _kit.Box("ShelfSpine" + (i + 1), SpineSize, centre, mat, 0.3f, transform);
                _spines[i] = spine.transform;
                var labelTex = _kit.Track(RenderLabel(i + 1));
                var label = _kit.Card("ShelfSpineLabel" + (i + 1), LabelSize,
                    new Vector3(SpineX(i), ShelfTop + LabelHeight, FrontZ + SpineInset - 0.001f), Quaternion.LookRotation(Vector3.back, Vector3.up),
                    WorldPalette.Grey(LabelBrightness), labelTex, transform);
                label.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private void OnDestroy() => _kit?.Dispose();
    }
}
