using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Origami.Runtime.Systems
{
    /// <summary>
    /// Owner of the code-built room parts of one view (ORIGAMI-028; C-190 rules): every <see cref="Mesh"/>, <see cref="Material"/>
    /// and <see cref="Texture2D"/> it creates (or is given with <c>Track</c>) is destroyed by <see cref="Dispose"/> — call it from the
    /// owning component's <c>OnDestroy</c>. Parts are plain GameObjects with a MeshFilter + MeshRenderer under <see cref="Root"/>
    /// (or a given parent), positions in the parent's local space. No primitives, colliders or physics.
    /// </summary>
    public sealed class RoomKit : IDisposable
    {
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Texture2D> _textures = new List<Texture2D>();

        public RoomKit(Transform root)
        {
            Root = root;
        }

        /// <summary>Default parent of the parts.</summary>
        public Transform Root { get; }

        /// <summary>Owned objects (tests).</summary>
        public int MeshCount => _meshes.Count;

        public int MaterialCount => _materials.Count;

        public Mesh Track(Mesh m)
        {
            if (m != null) _meshes.Add(m);
            return m;
        }

        public Material Track(Material m)
        {
            if (m != null) _materials.Add(m);
            return m;
        }

        public Texture2D Track(Texture2D t)
        {
            if (t != null) _textures.Add(t);
            return t;
        }

        public Material Lit(Color c) => Track(Materials.Lit(c));

        public Material Unlit(Color c) => Track(Materials.Unlit(c));

        /// <summary>Owned <see cref="Materials.Textured"/> clone.</summary>
        public Material Surface(MaterialTemplate template, Color tint, string albedoKey, string normalKey, float smoothness,
            string metalGlossKey = null) =>
            Track(Materials.Textured(template, tint, albedoKey, normalKey, smoothness, metalGlossKey));

        /// <summary>A renderer part: <paramref name="mesh"/> with <paramref name="mat"/> at the local pose; casts and receives shadows unless told not to.</summary>
        public GameObject Part(string name, Mesh mesh, Material mat, Vector3 localPosition, Quaternion localRotation,
            Transform parent = null, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : Root, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = shadows;
            return go;
        }

        /// <summary>A world-UV box (<see cref="MeshFactory.Box(Vector3, float)"/>) centred at <paramref name="centre"/>.</summary>
        public GameObject Box(string name, Vector3 size, Vector3 centre, Material mat, float metresPerTile, Transform parent = null) =>
            Part(name, Track(MeshFactory.Box(size, metresPerTile)), mat, centre, Quaternion.identity, parent);

        /// <summary>
        /// A world-UV box whose texture v runs along the <b>x</b> axis (horizontal strips: lintels, sills, horizontal frame bars;
        /// grain along the long side): a box of (y, x, z) rotated 90° about z. <paramref name="size"/> is the final world size.
        /// </summary>
        public GameObject BoxAlongX(string name, Vector3 size, Vector3 centre, Material mat, float metresPerTile, Transform parent = null) =>
            Part(name, Track(MeshFactory.Box(new Vector3(size.y, size.x, size.z), metresPerTile)), mat, centre,
                Quaternion.Euler(0f, 0f, 90f), parent);

        /// <summary>A world-UV box whose texture v runs along the <b>z</b> axis (beams N–S): a box of (x, z, y) rotated 90° about x.</summary>
        public GameObject BoxAlongZ(string name, Vector3 size, Vector3 centre, Material mat, float metresPerTile, Transform parent = null) =>
            Part(name, Track(MeshFactory.Box(new Vector3(size.x, size.z, size.y), metresPerTile)), mat, centre,
                Quaternion.Euler(90f, 0f, 0f), parent);

        /// <summary>An upright world-UV cylinder, bottom centre at <paramref name="bottom"/> (rotation optional).</summary>
        public GameObject Cylinder(string name, float radius, float height, Vector3 bottom, Material mat, float metresPerTile,
            Quaternion? rotation = null, Transform parent = null, int segments = 24) =>
            Part(name, Track(MeshFactory.Cylinder(radius, height, metresPerTile, segments)), mat, bottom,
                rotation ?? Quaternion.identity, parent);

        /// <summary>
        /// An unlit card (C-190: glow, sky, light shaft): a <see cref="MeshFactory.Quad"/> of <paramref name="size"/>, unlit
        /// <paramref name="color"/> (HDR allowed) × <paramref name="texture"/>; no shadows. The card's front faces +z before the rotation
        /// (the unlit shader draws both sides).
        /// </summary>
        public GameObject Card(string name, Vector2 size, Vector3 centre, Quaternion rotation, Color color, Texture texture,
            Transform parent = null)
        {
            var mat = Unlit(color);
            if (texture != null) mat.mainTexture = texture;
            return Part(name, Track(MeshFactory.Quad(size)), mat, centre, rotation, parent, false);
        }

        /// <summary>
        /// Combines boxes (local size + centre + yaw, world UVs) into <b>one</b> mesh drawn with <paramref name="mat"/> — e.g. a shelf
        /// row of books in one draw call. Empty list → null (nothing created).
        /// </summary>
        public GameObject CombinedBoxes(string name, IReadOnlyList<(Vector3 size, Vector3 centre, float yaw)> boxes, Material mat,
            float metresPerTile, Transform parent = null)
        {
            if (boxes == null || boxes.Count == 0) return null;
            var parts = new CombineInstance[boxes.Count];
            var temp = new List<Mesh>(boxes.Count);
            for (int i = 0; i < boxes.Count; i++)
            {
                var m = MeshFactory.Box(boxes[i].size, metresPerTile);
                temp.Add(m);
                parts[i] = new CombineInstance
                {
                    mesh = m,
                    transform = Matrix4x4.TRS(boxes[i].centre, Quaternion.Euler(0f, boxes[i].yaw, 0f), Vector3.one),
                };
            }
            var combined = new Mesh { name = name };
            if (boxes.Count * 24 > 65000) combined.indexFormat = IndexFormat.UInt32;
            combined.CombineMeshes(parts, true, true);
            combined.RecalculateBounds();
            foreach (var m in temp) DestroyNow(m);
            return Part(name, Track(combined), mat, Vector3.zero, Quaternion.identity, parent);
        }

        /// <summary>Destroys everything created or tracked (idempotent).</summary>
        public void Dispose()
        {
            foreach (var m in _meshes) DestroyNow(m);
            foreach (var m in _materials) DestroyNow(m);
            foreach (var t in _textures) DestroyNow(t);
            _meshes.Clear();
            _materials.Clear();
            _textures.Clear();
        }

        private static void DestroyNow(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }
    }
}
