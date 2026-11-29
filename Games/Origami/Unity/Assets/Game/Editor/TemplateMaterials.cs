using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEditor;
using UnityEngine;

namespace Origami.EditorTools
{
    /// <summary>
    /// Build-time Standard <b>template materials</b> (ORIGAMI-023, critique A1; ARCHITECTURE §14.5, C-190).
    /// <para>
    /// Why: Standard declares <c>_NORMALMAP</c>, <c>_METALLICGLOSSMAP</c> and <c>_ALPHABLEND_ON</c> as <c>shader_feature</c>, so a player only
    /// contains the variants used by materials that are <i>in the build</i>. Code-built surfaces (walls, floor, door, paper …) have no
    /// material asset, so without templates their normal-mapped / faded variants are stripped and the player silently differs from
    /// the editor. These generated assets sit in a Resources folder, so the build keeps exactly their variants; runtime code clones
    /// them (<c>new Material(Resources.Load&lt;Material&gt;("MatTemplates/&lt;Name&gt;"))</c>) and never calls <c>Shader.Find("Standard")</c>.
    /// </para>
    /// <para>
    /// Where: <see cref="Folder"/> (under the git-ignored <c>Scenes/Generated/</c>; never committed, no .meta in git).
    /// Who generates: <c>StudioBuild.Build</c> (player build, before <c>BuildPipeline.BuildPlayer</c>) and the assembly-level
    /// <c>[PrebuildSetup]</c> of the Editor-only test assembly <c>Origami.Tests.EditMode.ArtImport</c>, which the Unity Test Framework runs
    /// before <b>every</b> EditMode and PlayMode run (before entering play mode), so PlayMode tests load the same assets the player does.
    /// <see cref="EnsureGenerated()"/> is idempotent: existing assets keep their GUID and are overwritten with the current settings.
    /// </para>
    /// Logs one <c>[TemplateMaterials]</c> line per run (CI evidence).
    /// </summary>
    public static class TemplateMaterials
    {
        /// <summary>Asset folder of the generated templates.</summary>
        public const string Folder = "Assets/Game/Scenes/Generated/Resources/MatTemplates";

        /// <summary>Resources key prefix (<c>Resources.Load&lt;Material&gt;(ResourcesPrefix + name)</c>).</summary>
        public const string ResourcesPrefix = "MatTemplates/";

        /// <summary>Template names (= file names = the part of the Resources key after <see cref="ResourcesPrefix"/>).</summary>
        public const string Plain = "Plain", Normal = "Normal", MetalGloss = "MetalGloss", Fade = "Fade", Paper = "Paper";

        public const string LogPrefix = "[TemplateMaterials]";

        private const string StandardShader = "Standard";

        /// <summary>One template.</summary>
        public sealed class Spec
        {
            public Spec(string name, string[] keywords, bool fade, float smoothness, float metallic, Color color)
            {
                Name = name;
                Keywords = new ReadOnlyCollection<string>(keywords);
                IsFade = fade;
                Smoothness = smoothness;
                Metallic = metallic;
                Color = color;
            }

            public string Name { get; }
            /// <summary>Standard keywords enabled on the template (all others off).</summary>
            public IReadOnlyList<string> Keywords { get; }
            /// <summary>Standard "Fade" blend mode (<c>_Mode</c> 2, SrcAlpha/OneMinusSrcAlpha, no z-write, queue 3000).</summary>
            public bool IsFade { get; }
            /// <summary><c>_Glossiness</c> and <c>_GlossMapScale</c> default (callers override per surface).</summary>
            public float Smoothness { get; }
            /// <summary><c>_Metallic</c> default.</summary>
            public float Metallic { get; }
            /// <summary><c>_Color</c> default.</summary>
            public Color Color { get; }
        }

        private static readonly IReadOnlyList<Spec> AllSpecs = new ReadOnlyCollection<Spec>(new[]
        {
            // Albedo-only code-built surfaces (base variant; also the brass trim: _Metallic 0.8 / smoothness 0.55 set by the caller).
            new Spec(Plain, new string[0], false, 0.15f, 0f, Color.white),
            // Albedo + OpenGL normal map: walls, floor, beams, door, fireplace, rug.
            new Spec(Normal, new[] { "_NORMALMAP" }, false, 0.2f, 0f, Color.white),
            // Albedo + normal + metal-gloss map (R metallic, A smoothness × _GlossMapScale): the few metal props with real maps.
            new Spec(MetalGloss, new[] { "_NORMALMAP", "_METALLICGLOSSMAP" }, false, 0.55f, 0f, Color.white),
            // Glass (lantern, window pane): Standard Fade.
            new Spec(Fade, new[] { "_ALPHABLEND_ON" }, true, 0.9f, 0f, new Color(1f, 1f, 1f, 0.3f)),
            // The hero paper: fibre albedo + normal, low smoothness (CONTENT_SPECS §6.5: 0.1). Front/back colours = _Color per submesh.
            new Spec(Paper, new[] { "_NORMALMAP" }, false, 0.1f, 0f, Color.white),
        });

        /// <summary>Every template, in generation order.</summary>
        public static IReadOnlyList<Spec> All => AllSpecs;

        /// <summary>Resources key of a template name.</summary>
        public static string ResourcesKey(string name) => ResourcesPrefix + name;

        /// <summary>Asset path of a template in <paramref name="folder"/>.</summary>
        public static string AssetPath(string folder, string name) => folder.TrimEnd('/') + "/" + name + ".mat";

        /// <summary>Creates an unsaved template material (Standard). The caller owns it. Null if Standard is missing.</summary>
        public static Material Create(Spec spec)
        {
            var shader = Shader.Find(StandardShader);
            if (shader == null)
            {
                Debug.LogError(LogPrefix + " Standard shader not found");
                return null;
            }
            var m = new Material(shader) { name = spec.Name };
            Configure(m, spec);
            return m;
        }

        private static void Configure(Material m, Spec spec)
        {
            foreach (var k in m.shaderKeywords) m.DisableKeyword(k);
            m.color = spec.Color;
            m.SetFloat("_Metallic", spec.Metallic);
            m.SetFloat("_Glossiness", spec.Smoothness);
            m.SetFloat("_GlossMapScale", spec.Smoothness);
            if (spec.IsFade) ApplyFade(m);
            else ApplyOpaque(m);
            foreach (var k in spec.Keywords) m.EnableKeyword(k);
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }

        /// <summary>Standard "Fade" mode, the same settings as Unity's StandardShaderGUI (also used by ArtImportRules for glass).</summary>
        public static void ApplyFade(Material m)
        {
            if (m == null) return;
            m.SetFloat("_Mode", 2f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        private static void ApplyOpaque(Material m)
        {
            m.SetFloat("_Mode", 0f);
            m.SetOverrideTag("RenderType", "");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = -1;
        }

        /// <summary>Generates every template into <see cref="Folder"/>. Returns the number of templates written.</summary>
        public static int EnsureGenerated() => EnsureGenerated(Folder);

        /// <summary>Generates every template into <paramref name="folder"/> (an <c>Assets/…</c> path; created if missing).
        /// Idempotent: an existing asset keeps its GUID and gets the current settings.</summary>
        public static int EnsureGenerated(string folder)
        {
            EnsureFolder(folder);
            int written = 0;
            var names = new List<string>();
            foreach (var spec in AllSpecs)
            {
                var fresh = Create(spec);
                if (fresh == null) continue;
                var path = AssetPath(folder, spec.Name);
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing == null)
                {
                    AssetDatabase.CreateAsset(fresh, path);
                }
                else
                {
                    existing.shader = fresh.shader;
                    Configure(existing, spec);
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(fresh);
                }
                written++;
                names.Add(spec.Name + "[" + string.Join(",", spec.Keywords) + "]");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix} {written} templates in {folder}: {string.Join(" ", names)}");
            return written;
        }

        private static void EnsureFolder(string folder)
        {
            var parts = folder.TrimEnd('/').Split('/');
            var current = parts[0]; // "Assets"
            for (int i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    // A folder made on disk but not imported yet (e.g. Directory.CreateDirectory) would make CreateFolder add "… 1".
                    if (System.IO.Directory.Exists(next)) AssetDatabase.ImportAsset(next, ImportAssetOptions.ForceSynchronousImport);
                    else AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
