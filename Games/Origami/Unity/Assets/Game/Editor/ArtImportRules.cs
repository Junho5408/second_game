using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Origami.EditorTools
{
    /// <summary>Role of a texture file, from its name suffix (ARCHITECTURE §14.4, <see cref="ArtImportRules.ParseTextureName"/>).</summary>
    public enum MapKind
    {
        /// <summary>No known suffix: a plain colour texture (e.g. <c>WoodFloor.jpg</c>, <c>PaperSwatch.png</c>).</summary>
        None = 0,
        /// <summary><c>_Albedo</c>, <c>_BaseColor</c>, <c>_Diffuse</c>, <c>_diff</c>, <c>_Color</c> (sRGB).</summary>
        Albedo,
        /// <summary><c>_NormalGL</c>, <c>_nor_gl</c>, <c>_Normal</c>, <c>_nrm</c> (OpenGL / +Y normal map, linear).</summary>
        Normal,
        /// <summary><c>_MetalGloss</c>: R = metallic, A = smoothness, baked offline (PNG, linear).</summary>
        MetalGloss,
        /// <summary>Known but never bound (<c>_nor_dx</c>, roughness, AO, displacement, …). Should not be committed.</summary>
        Unused,
    }

    /// <summary>Texture size class (ARCHITECTURE §14.4 texel-density rule), from the art set folder.</summary>
    public enum TextureSizeClass
    {
        /// <summary>Any other folder (legacy sets, code tests): 1024.</summary>
        Default = 0,
        /// <summary>Set <c>Surfaces*</c> — tiling walls/floor/ceiling: 1024 cap (commit 512 for 256 px/m on a 2 m tile).</summary>
        Surface,
        /// <summary>Set <c>Paper</c> — the hero paper fibre texture: 512.</summary>
        Hero,
        /// <summary>Set <c>Props*</c> (not <c>PropsSmall*</c>) — props of 30 cm or more: 512.</summary>
        Prop,
        /// <summary>Set <c>PropsSmall*</c> — props under 30 cm: 256.</summary>
        SmallProp,
    }

    /// <summary>Material type of an imported model material, from its name (ARCHITECTURE §14.4 per-material table).</summary>
    public enum MaterialKind
    {
        Default = 0,
        Wood,
        Stone,
        Fabric,
        Paper,
        Metal,
        Glass,
    }

    /// <summary>
    /// Fixes the import settings of external art in code (ORIGAMI-017, revised ORIGAMI-023; ARCHITECTURE §14.4, C-196,
    /// CODING_CONVENTION "아트 에셋"). Nobody opens the Unity Editor, so .meta files only carry a GUID (gen_meta.py) and every
    /// setting that matters is forced here on each import of a model or texture under <see cref="Root"/>.
    /// <list type="bullet">
    /// <item>Models: file units → metres; no cameras/lights/colliders; materials embedded in the model (never extracted);
    /// Legacy animation; clip names lose the "Armature|" prefix.</item>
    /// <item>Model materials, <b>one rule per material</b> (multi-material FBX): Standard shader; the material kind comes from
    /// its name (<see cref="ClassifyMaterial"/>) and sets smoothness/metallic (<see cref="SmoothnessOf"/>, <see cref="MetallicOf"/>);
    /// glass becomes Standard <b>Fade</b> (same settings as the <c>Fade</c> template, <see cref="TemplateMaterials.ApplyFade"/>);
    /// textures are bound <b>by file name</b> from the model's folder (<c>&lt;Material&gt;_Albedo</c>, <c>&lt;Material&gt;_NormalGL</c>, …,
    /// falling back to <c>&lt;ModelFile&gt;_…</c> for non-glass materials, <see cref="FindMap"/>) — Poly Haven FBX texture paths are
    /// broken; the keywords follow the bound maps (<c>_NORMALMAP</c>, <c>_METALLICGLOSSMAP</c> via <c>EnableKeyword</c>: setting
    /// <c>_BumpMap</c> alone does nothing). Emission is switched off (glow = unlit HDR cards).
    /// <b>Legacy sets</b> (<see cref="LegacySets"/>: the Kenney/Quaternius kits and the pipeline sample, removed in ORIGAMI-028) keep the
    /// ORIGAMI-017 look: every material is <see cref="MaterialKind.Default"/> (metallic 0, smoothness <see cref="Smoothness"/>),
    /// no Fade, emission untouched — the existing AssetPipeline tests pin those values.</item>
    /// <item>Textures: Default type (NormalMap for normal suffixes), Texture2D, no sprite; sRGB except normal and metal-gloss
    /// maps; mipmaps; <c>maxTextureSize</c> from the size class (<see cref="MaxTextureSizeFor"/>); compressed, Bilinear, Repeat,
    /// aniso <see cref="AnisoLevel"/>.</item>
    /// </list>
    /// Material rules run in <c>OnPreprocessMaterialDescription</c> (order <see cref="Order"/>, after Unity's built-in description
    /// preprocessors) and again on the embedded materials in <c>OnPostprocessModel</c>; both passes are idempotent.
    /// A bound texture is declared as an import dependency (<c>context.DependsOnArtifact</c>), so it is imported first and a change
    /// to it re-imports the model. A texture added <i>after</i> its model needs a re-import (commit model and maps together).
    /// Bump <see cref="Version"/> whenever a rule changes so Unity re-imports affected assets.
    /// </summary>
    public sealed class ArtImportRules : AssetPostprocessor
    {
        /// <summary>Asset path prefix the rules apply to.</summary>
        public const string Root = "Assets/Game/";

        /// <summary>Postprocessor version (see class remarks). 2 = ORIGAMI-017, 3 = ORIGAMI-023.</summary>
        public const uint Version = 3;

        /// <summary>Runs after Unity's built-in material description preprocessors (negative/small orders).</summary>
        public const int Order = 100;

        /// <summary>Largest texture size kept (size classes Default, Surface).</summary>
        public const int MaxTextureSize = 1024;

        /// <summary><c>maxTextureSize</c> of the Hero (paper) and Prop classes.</summary>
        public const int PropTextureSize = 512;

        /// <summary><c>maxTextureSize</c> of the SmallProp class (props under 30 cm).</summary>
        public const int SmallPropTextureSize = 256;

        /// <summary>Smoothness of <see cref="MaterialKind.Default"/> and of every legacy-set material (ORIGAMI-017 value, a fixed
        /// value — not a clamp — so tests can tell that the rule ran).</summary>
        public const float Smoothness = 0.15f;

        /// <summary>Colour alpha given to glass whose source colour is opaque.</summary>
        public const float GlassAlpha = 0.3f;

        /// <summary>Anisotropic filtering level of imported textures (Unity default is 1; tests use it as a marker).</summary>
        public const int AnisoLevel = 2;

        /// <summary>Art sets (first folder under <c>Art/</c>) that keep the ORIGAMI-017 material rule.</summary>
        public static readonly IReadOnlyList<string> LegacySets = new[] { "_PipelineSample", "Workshop", "Characters" };

        /// <summary>Normal-map suffixes, OpenGL convention (+Y up), checked case-insensitively.</summary>
        public static readonly IReadOnlyList<string> NormalSuffixes = new[] { "_NormalGL", "_nor_gl", "_Normal", "_nrm" };

        /// <summary>Albedo suffixes.</summary>
        public static readonly IReadOnlyList<string> AlbedoSuffixes = new[] { "_Albedo", "_BaseColor", "_Diffuse", "_diff", "_Color" };

        /// <summary>Metal-gloss suffixes (R metallic, A smoothness).</summary>
        public static readonly IReadOnlyList<string> MetalGlossSuffixes = new[] { "_MetalGloss" };

        /// <summary>Maps that are recognised but never bound (DirectX normals have an inverted green channel; Standard has no
        /// roughness/AO-by-name/height slots we use). They should not be committed (budget, ARCHITECTURE §14.8).</summary>
        public static readonly IReadOnlyList<string> UnusedSuffixes = new[]
        {
            "_nor_dx", "_NormalDX", "_Rough", "_Roughness", "_arm", "_AO", "_disp", "_Displacement", "_Height", "_spec", "_Metallic",
        };

        /// <summary>Texture file extensions searched by <see cref="FindMap"/> (lower case).</summary>
        public static readonly IReadOnlyList<string> TextureExtensions = new[] { ".png", ".jpg", ".jpeg", ".tga" };

        private const string StandardShader = "Standard";
        private const string FallbackShader = "Legacy Shaders/Diffuse";
        private const string ArtSegment = "/Art/";

        public override uint GetVersion() => Version;

        public override int GetPostprocessOrder() => Order;

        private bool Applies => assetPath.StartsWith(Root, StringComparison.Ordinal);

        // ------------------------------------------------------------------ models

        private void OnPreprocessModel()
        {
            if (!Applies) return;
            var mi = assetImporter as ModelImporter;
            if (mi == null) return;

            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.addCollider = false; // targeting/collision are Core/Bounds maths, no Physics API (ARCHITECTURE §7)
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Off;

            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;

            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.importAnimation = true;
        }

        private void OnPreprocessAnimation()
        {
            if (!Applies) return;
            var mi = assetImporter as ModelImporter;
            if (mi == null) return;
            if (mi.clipAnimations != null && mi.clipAnimations.Length > 0) return; // explicit clips win

            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;

            var seen = new HashSet<string>();
            var changed = false;
            foreach (var clip in clips)
            {
                var shortName = ShortClipName(clip.name);
                if (!seen.Add(shortName)) return; // two takes would collide: keep the original names
                if (shortName != clip.name) changed = true;
            }
            if (!changed) return;
            foreach (var clip in clips) clip.name = ShortClipName(clip.name);
            mi.clipAnimations = clips;
        }

        private void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] materialAnimation)
        {
            if (!Applies || material == null) return;
            var name = description != null && !string.IsNullOrEmpty(description.materialName) ? description.materialName : material.name;
            ApplyModelMaterial(material, name);
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!Applies || root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m != null) ApplyModelMaterial(m, m.name);
                }
            }
        }

        /// <summary>Per-material rule of a model import: bind maps by name, then shader/kind/keyword rules.</summary>
        private void ApplyModelMaterial(Material material, string materialName)
        {
            bool legacy = IsLegacySet(assetPath);
            var kind = legacy ? MaterialKind.Default : ClassifyMaterial(materialName);
            var dir = (Path.GetDirectoryName(assetPath) ?? string.Empty).Replace('\\', '/');
            var model = Path.GetFileNameWithoutExtension(assetPath);
            bool fallback = kind != MaterialKind.Glass;
            EnsureStandard(material);
            BindMap(material, "_MainTex", FindMap(dir, materialName, model, MapKind.Albedo, fallback));
            BindMap(material, "_BumpMap", FindMap(dir, materialName, model, MapKind.Normal, fallback));
            BindMap(material, "_MetallicGlossMap", FindMap(dir, materialName, model, MapKind.MetalGloss, fallback));
            ApplyMaterialRules(material, kind, legacy);
        }

        private void BindMap(Material material, string property, string texturePath)
        {
            if (texturePath == null) return;
            context?.DependsOnArtifact(texturePath);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null)
            {
                Debug.LogWarning($"[ArtImportRules] {assetPath}: {texturePath} is not imported yet; {property} left unbound (re-import the model)");
                return;
            }
            if (material.HasProperty(property)) material.SetTexture(property, tex);
        }

        /// <summary>
        /// ORIGAMI-017 rule kept for callers without a kind: <see cref="MaterialKind.Default"/>, legacy behaviour
        /// (Standard, colour/main texture kept, metallic 0, smoothness <see cref="Smoothness"/>, keywords follow the maps).
        /// </summary>
        public static void ApplyMaterialRules(Material material) => ApplyMaterialRules(material, MaterialKind.Default, legacy: true);

        /// <summary>
        /// Standard shader (colour and textures kept), metallic/smoothness of <paramref name="kind"/>, Fade for glass, keywords
        /// following the bound maps (<c>_NORMALMAP</c> ⇔ <c>_BumpMap</c>, <c>_METALLICGLOSSMAP</c> ⇔ <c>_MetallicGlossMap</c>).
        /// Non-legacy materials also get emission off. <paramref name="legacy"/> forces the Default kind and skips Fade/emission
        /// changes. Idempotent.
        /// </summary>
        public static void ApplyMaterialRules(Material material, MaterialKind kind, bool legacy)
        {
            if (material == null) return;
            if (legacy) kind = MaterialKind.Default;
            EnsureStandard(material);

            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", MetallicOf(kind));
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", SmoothnessOf(kind));
            if (material.HasProperty("_GlossMapScale")) material.SetFloat("_GlossMapScale", SmoothnessOf(kind));

            SetKeyword(material, "_NORMALMAP", material.HasProperty("_BumpMap") && material.GetTexture("_BumpMap") != null);
            SetKeyword(material, "_METALLICGLOSSMAP", material.HasProperty("_MetallicGlossMap") && material.GetTexture("_MetallicGlossMap") != null);

            if (legacy) return;
            if (kind == MaterialKind.Glass)
            {
                var c = material.HasProperty("_Color") ? material.color : Color.white;
                if (c.a > 0.99f) c.a = GlassAlpha;
                TemplateMaterials.ApplyFade(material);
                if (material.HasProperty("_Color")) material.color = c;
            }
            // Glow comes from unlit HDR cards (ARCHITECTURE §14.5): Standard _EMISSION stays off on imported materials.
            material.DisableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }

        private static void EnsureStandard(Material material)
        {
            var shader = Shader.Find(StandardShader);
            if (shader == null) shader = Shader.Find(FallbackShader);
            if (shader == null || material.shader == shader) return;
            // Keep the colour and maps chosen by the model file (or bound by name) when switching shaders.
            var hasShader = material.shader != null;
            var color = hasShader && material.HasProperty("_Color") ? material.color : Color.white;
            var main = hasShader && material.HasProperty("_MainTex") ? material.mainTexture : null;
            var bump = hasShader && material.HasProperty("_BumpMap") ? material.GetTexture("_BumpMap") : null;
            var mg = hasShader && material.HasProperty("_MetallicGlossMap") ? material.GetTexture("_MetallicGlossMap") : null;
            material.shader = shader;
            if (material.HasProperty("_Color")) material.color = color;
            if (main != null) material.mainTexture = main;
            if (bump != null && material.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", bump);
            if (mg != null && material.HasProperty("_MetallicGlossMap")) material.SetTexture("_MetallicGlossMap", mg);
        }

        private static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on) material.EnableKeyword(keyword);
            else material.DisableKeyword(keyword);
        }

        // ------------------------------------------------------------------ textures

        private void OnPreprocessTexture()
        {
            if (!Applies) return;
            var ti = assetImporter as TextureImporter;
            if (ti == null) return;

            var map = ParseTextureName(assetPath, out _);
            var normal = map == MapKind.Normal;
            var linear = normal || map == MapKind.MetalGloss;
            // Explicit type/shape/sprite mode: never depend on the project's default behaviour mode (2D → Sprite).
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.textureShape = TextureImporterShape.Texture2D;
            ti.spriteImportMode = SpriteImportMode.None;
            ti.npotScale = TextureImporterNPOTScale.ToNearest;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = false;
            ti.sRGBTexture = !linear;
            ti.mipmapEnabled = true;
            ti.isReadable = false;
            ti.maxTextureSize = MaxTextureSizeFor(assetPath);
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.anisoLevel = AnisoLevel;
        }

        // ------------------------------------------------------------------ pure rules (tested in Tests/EditMode/ArtImport)

        /// <summary>"CharacterArmature|Walk" → "Walk" (text after the last '|'); other names unchanged.</summary>
        public static string ShortClipName(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            var i = name.LastIndexOf('|');
            return i >= 0 && i < name.Length - 1 ? name.Substring(i + 1) : name;
        }

        /// <summary>True for texture files named like a normal map (<see cref="NormalSuffixes"/>).</summary>
        public static bool IsNormalMapPath(string path) => ParseTextureName(path, out _) == MapKind.Normal;

        /// <summary>
        /// Map kind of a texture path from its file-name suffix (case-insensitive) and the name without the suffix
        /// (<paramref name="baseName"/>; the whole file name for <see cref="MapKind.None"/>). Unused suffixes are checked first
        /// (so <c>_nor_dx</c> is never a normal map), then normal, metal-gloss, albedo.
        /// </summary>
        public static MapKind ParseTextureName(string path, out string baseName)
        {
            var file = Path.GetFileNameWithoutExtension(path ?? string.Empty) ?? string.Empty;
            baseName = file;
            if (EndsWithAny(file, UnusedSuffixes, ref baseName)) return MapKind.Unused;
            if (EndsWithAny(file, NormalSuffixes, ref baseName)) return MapKind.Normal;
            if (EndsWithAny(file, MetalGlossSuffixes, ref baseName)) return MapKind.MetalGloss;
            if (EndsWithAny(file, AlbedoSuffixes, ref baseName)) return MapKind.Albedo;
            baseName = file;
            return MapKind.None;
        }

        private static bool EndsWithAny(string file, IReadOnlyList<string> suffixes, ref string baseName)
        {
            foreach (var s in suffixes)
            {
                if (file.Length > s.Length && file.EndsWith(s, StringComparison.OrdinalIgnoreCase))
                {
                    baseName = file.Substring(0, file.Length - s.Length);
                    return true;
                }
            }
            return false;
        }

        /// <summary>The art set of a path: the folder right after the first <c>/Art/</c> (e.g. <c>Props</c>), or null.</summary>
        public static string ArtSetOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var p = path.Replace('\\', '/');
            var i = p.IndexOf(ArtSegment, StringComparison.Ordinal);
            if (i < 0) return null;
            var start = i + ArtSegment.Length;
            var end = p.IndexOf('/', start);
            return end > start ? p.Substring(start, end - start) : null;
        }

        /// <summary>True when the path belongs to one of <see cref="LegacySets"/>.</summary>
        public static bool IsLegacySet(string path)
        {
            var set = ArtSetOf(path);
            if (set == null) return false;
            foreach (var s in LegacySets)
            {
                if (string.Equals(s, set, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>Size class from the art set: <c>PropsSmall*</c> → SmallProp, <c>Props*</c> → Prop, <c>Surfaces*</c> → Surface,
        /// <c>Paper</c> → Hero, anything else → Default.</summary>
        public static TextureSizeClass SizeClassOf(string path)
        {
            var set = ArtSetOf(path);
            if (set == null) return TextureSizeClass.Default;
            if (set.StartsWith("PropsSmall", StringComparison.Ordinal)) return TextureSizeClass.SmallProp;
            if (set.StartsWith("Props", StringComparison.Ordinal)) return TextureSizeClass.Prop;
            if (set.StartsWith("Surfaces", StringComparison.Ordinal)) return TextureSizeClass.Surface;
            if (set == "Paper") return TextureSizeClass.Hero;
            return TextureSizeClass.Default;
        }

        /// <summary><c>maxTextureSize</c> of a size class.</summary>
        public static int MaxTextureSizeOf(TextureSizeClass sizeClass)
        {
            switch (sizeClass)
            {
                case TextureSizeClass.SmallProp: return SmallPropTextureSize;
                case TextureSizeClass.Prop:
                case TextureSizeClass.Hero: return PropTextureSize;
                default: return MaxTextureSize;
            }
        }

        /// <summary><c>maxTextureSize</c> for a texture path.</summary>
        public static int MaxTextureSizeFor(string path) => MaxTextureSizeOf(SizeClassOf(path));

        private static readonly string[] GlassWords = { "glass", "lens" };
        private static readonly string[] MetalWords = { "brass", "metal", "iron", "steel", "gold", "copper", "bronze", "chrome" };
        private static readonly string[] FabricWords = { "fabric", "cloth", "carpet", "rug", "cushion", "linen", "felt", "wool", "leather", "blanket", "pillow", "curtain" };
        private static readonly string[] PaperWords = { "paper", "card", "notepad", "postcard", "page" };
        private static readonly string[] StoneWords = { "stone", "brick", "plaster", "concrete", "rock", "marble", "clay", "soot" };
        private static readonly string[] WoodWords = { "wood", "oak", "pine", "walnut", "plank", "timber", "birch", "maple" };

        /// <summary>
        /// Material kind from a material name. The name is split into lower-case words at non-letters and camelCase humps
        /// (<c>WoodenTable_01</c> → wooden, table; <c>metalDark</c> → metal, dark); a word that <b>starts with</b> a key word matches.
        /// Precedence: Glass, Metal, Fabric, Paper, Stone, Wood, else Default.
        /// </summary>
        public static MaterialKind ClassifyMaterial(string materialName)
        {
            var words = Words(materialName);
            if (Any(words, GlassWords)) return MaterialKind.Glass;
            if (Any(words, MetalWords)) return MaterialKind.Metal;
            if (Any(words, FabricWords)) return MaterialKind.Fabric;
            if (Any(words, PaperWords)) return MaterialKind.Paper;
            if (Any(words, StoneWords)) return MaterialKind.Stone;
            if (Any(words, WoodWords)) return MaterialKind.Wood;
            return MaterialKind.Default;
        }

        /// <summary>Standard smoothness (<c>_Glossiness</c>, also <c>_GlossMapScale</c>) of a kind (CONTENT_SPECS §6.5).</summary>
        public static float SmoothnessOf(MaterialKind kind)
        {
            switch (kind)
            {
                case MaterialKind.Wood: return 0.2f;
                case MaterialKind.Stone: return 0.05f;
                case MaterialKind.Fabric: return 0.05f;
                case MaterialKind.Paper: return 0.1f;
                case MaterialKind.Metal: return 0.55f;
                case MaterialKind.Glass: return 0.9f;
                default: return Smoothness;
            }
        }

        /// <summary>Standard <c>_Metallic</c> of a kind (brass 0.8, everything else 0).</summary>
        public static float MetallicOf(MaterialKind kind) => kind == MaterialKind.Metal ? 0.8f : 0f;

        /// <summary>
        /// Name-based map lookup in <paramref name="directory"/> (an <c>Assets/…</c> folder): the first file named
        /// <c>&lt;base&gt;&lt;suffix&gt;.&lt;ext&gt;</c> for the suffixes of <paramref name="kind"/>, compared case-insensitively, where base is
        /// the sanitised material name, then — when <paramref name="modelFallback"/> — the model file name. Returns the asset path
        /// (forward slashes) or null.
        /// </summary>
        public static string FindMap(string directory, string materialName, string modelName, MapKind kind, bool modelFallback)
        {
            var suffixes = SuffixesOf(kind);
            if (suffixes == null || string.IsNullOrEmpty(directory) || !Directory.Exists(directory)) return null;
            var files = Directory.GetFiles(directory);
            var found = FindIn(files, SanitizeName(materialName), suffixes);
            if (found == null && modelFallback) found = FindIn(files, SanitizeName(modelName), suffixes);
            return found?.Replace('\\', '/');
        }

        /// <summary>Material/model name → file-name base: every character outside [A-Za-z0-9_-] becomes '_'.</summary>
        public static string SanitizeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            var chars = name.Trim().ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                var c = chars[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok) chars[i] = '_';
            }
            return new string(chars);
        }

        private static IReadOnlyList<string> SuffixesOf(MapKind kind)
        {
            switch (kind)
            {
                case MapKind.Albedo: return AlbedoSuffixes;
                case MapKind.Normal: return NormalSuffixes;
                case MapKind.MetalGloss: return MetalGlossSuffixes;
                default: return null;
            }
        }

        private static string FindIn(string[] files, string baseName, IReadOnlyList<string> suffixes)
        {
            if (string.IsNullOrEmpty(baseName)) return null;
            foreach (var suffix in suffixes)
            {
                var wanted = baseName + suffix;
                foreach (var f in files)
                {
                    var ext = Path.GetExtension(f).ToLowerInvariant();
                    if (!Contains(TextureExtensions, ext)) continue;
                    if (string.Equals(Path.GetFileNameWithoutExtension(f), wanted, StringComparison.OrdinalIgnoreCase)) return f;
                }
            }
            return null;
        }

        private static bool Contains(IReadOnlyList<string> list, string value)
        {
            foreach (var s in list)
            {
                if (s == value) return true;
            }
            return false;
        }

        private static List<string> Words(string name)
        {
            var words = new List<string>();
            if (string.IsNullOrEmpty(name)) return words;
            var current = new System.Text.StringBuilder();
            char prev = '\0';
            foreach (var c in name)
            {
                bool letter = char.IsLetter(c);
                bool hump = letter && char.IsUpper(c) && char.IsLower(prev);
                if (!letter || hump)
                {
                    if (current.Length > 0) words.Add(current.ToString());
                    current.Clear();
                }
                if (letter) current.Append(char.ToLowerInvariant(c));
                prev = c;
            }
            if (current.Length > 0) words.Add(current.ToString());
            return words;
        }

        private static bool Any(List<string> words, string[] keys)
        {
            foreach (var w in words)
            {
                foreach (var k in keys)
                {
                    if (w.StartsWith(k, StringComparison.Ordinal)) return true;
                }
            }
            return false;
        }
    }
}
