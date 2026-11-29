using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.Systems
{
    /// <summary>
    /// Build-time Standard template materials (ARCHITECTURE §14.5, A2-20, C-190). The value names are the Editor
    /// <c>TemplateMaterials</c> names ("Plain", "Normal", …) and the Resources keys after <see cref="Materials.TemplatePrefix"/>
    /// (a PlayMode test keeps both lists equal).
    /// </summary>
    public enum MaterialTemplate
    {
        /// <summary>No keyword: albedo-only code surfaces, brass trim (caller sets <c>_Metallic</c> 0.8, <c>_Glossiness</c> 0.55).</summary>
        Plain = 0,
        /// <summary><c>_NORMALMAP</c>: brick, plaster, floor planks, moulding, beams.</summary>
        Normal,
        /// <summary><c>_NORMALMAP</c> + <c>_METALLICGLOSSMAP</c>: code props with a metal-gloss map (rare).</summary>
        MetalGloss,
        /// <summary><c>_ALPHABLEND_ON</c> (Standard Fade): code glass. The caller passes the alpha in the colour (review ORIGAMI-023 W-4).</summary>
        Fade,
        /// <summary><c>_NORMALMAP</c>, smoothness 0.1: the hero paper (front/back submesh colours).</summary>
        Paper,
    }

    /// <summary>
    /// Code materials (C-190, ported from Fold3DSpike <c>SpikeMaterials</c>). Lit surfaces of the room, props and paper are clones
    /// of the generated Standard templates (<see cref="FromTemplate"/>, ORIGAMI-025); <see cref="Lit"/> stays for overlays and fallbacks.
    /// Lit: "Legacy Shaders/Diffuse" → "Standard" → the unlit shader. Unlit (alpha blended, vertex colour × colour):
    /// "Sprites/Default" → "UI/Default" → "Legacy Shaders/Diffuse".
    /// The spike's <c>CreatePrimitive</c> fallback is removed (no 3D physics module, ARCHITECTURE §7).
    /// <see cref="Lit"/>/<see cref="Unlit"/> never log. If no shader of a chain is usable (e.g. a batch-mode run without graphics reports shaders as
    /// unsupported), the first shader of the chain that exists is used, then "Hidden/InternalErrorShader" (review
    /// ORIGAMI-008 N-4) — so <see cref="Lit"/>/<see cref="Unlit"/> always return a material and never throw.
    /// The caller owns the returned material and destroys it in its <c>OnDestroy</c>.
    /// </summary>
    public static class Materials
    {
        /// <summary>Resources key prefix of the templates (= Editor <c>TemplateMaterials.ResourcesPrefix</c>).</summary>
        public const string TemplatePrefix = "MatTemplates/";

        private static readonly Dictionary<MaterialTemplate, Material> s_templates = new Dictionary<MaterialTemplate, Material>();
        private static readonly HashSet<MaterialTemplate> s_warned = new HashSet<MaterialTemplate>();

        private static readonly string[] LitChain = { "Legacy Shaders/Diffuse", "Standard" };
        private static readonly string[] UnlitChain = { "Sprites/Default", "UI/Default", "Legacy Shaders/Diffuse" };
        private const string ErrorShaderName = "Hidden/InternalErrorShader";

        private static Shader s_lit;
        private static Shader s_unlit;

        /// <summary>Opaque lit material (matte paper / furniture look) with <paramref name="color"/>.</summary>
        public static Material Lit(Color color) => Create(LitShader(), color);

        /// <summary>Unlit alpha-blended material; multiplies mesh vertex colours by <paramref name="color"/>.</summary>
        public static Material Unlit(Color color) => Create(UnlitShader(), color);

        /// <summary>Resources key of <paramref name="template"/> (<c>"MatTemplates/&lt;Name&gt;"</c>).</summary>
        public static string TemplateKey(MaterialTemplate template) => TemplatePrefix + template;

        /// <summary>True when the generated template asset of <paramref name="template"/> is in Resources.</summary>
        public static bool HasTemplate(MaterialTemplate template) => LoadTemplate(template) != null;

        /// <summary>
        /// A clone of the generated Standard template (C-190): <c>new Material(template)</c>, <c>hideFlags = DontSave</c>,
        /// <c>_Color</c> = <paramref name="color"/> <b>including its alpha</b> (Fade glass: pass the translucent colour, e.g. alpha 0.3 —
        /// the template's own alpha is not kept, review ORIGAMI-023 W-4). Keywords stay those of the template; callers only set
        /// textures (<c>mainTexture</c>, <c>_BumpMap</c>, <c>_MetallicGlossMap</c>), <c>_Glossiness</c>, <c>_Metallic</c> and
        /// <c>mainTextureScale</c> and never enable keywords (the player only has the template variants).
        /// No <c>Shader.Find("Standard")</c>. If the template is missing (generation did not run) → <see cref="Lit"/>(color) and one
        /// warning per template. The caller owns the returned material.
        /// </summary>
        public static Material FromTemplate(MaterialTemplate template, Color color)
        {
            var source = LoadTemplate(template);
            if (source == null)
            {
                if (s_warned.Add(template))
                    Debug.LogWarning($"[Materials] template '{TemplateKey(template)}' not found in Resources — using Lit (ARCHITECTURE §14.5)");
                return Lit(color);
            }
            var m = new Material(source) { name = source.name + " (clone)", hideFlags = HideFlags.DontSave };
            m.color = color;
            return m;
        }

        /// <summary>Texture property names of the Standard templates.</summary>
        public const string BumpMapProperty = "_BumpMap", MetallicGlossMapProperty = "_MetallicGlossMap", GlossinessProperty = "_Glossiness",
            GlossMapScaleProperty = "_GlossMapScale";

        /// <summary>Smoothness of the hero paper (CONTENT §6.5).</summary>
        public const float PaperSmoothness = 0.1f;

        /// <summary>
        /// A <see cref="FromTemplate"/> clone with maps from Resources (ORIGAMI-028): <paramref name="albedoKey"/> → <c>mainTexture</c>,
        /// <paramref name="normalKey"/> → <c>_BumpMap</c>, <paramref name="metalGlossKey"/> → <c>_MetallicGlossMap</c> (null/missing
        /// keys are skipped — the material stays usable, only flatter), <c>_Glossiness</c> = <paramref name="smoothness"/>.
        /// No keyword is enabled (the template has them). The caller owns the material.
        /// </summary>
        public static Material Textured(MaterialTemplate template, Color color, string albedoKey, string normalKey, float smoothness,
            string metalGlossKey = null)
        {
            var m = FromTemplate(template, color);
            var albedo = LoadTexture(albedoKey);
            if (albedo != null) m.mainTexture = albedo;
            var normal = LoadTexture(normalKey);
            if (normal != null && m.HasProperty(BumpMapProperty)) m.SetTexture(BumpMapProperty, normal);
            var metal = LoadTexture(metalGlossKey);
            if (metal != null && m.HasProperty(MetallicGlossMapProperty)) m.SetTexture(MetallicGlossMapProperty, metal);
            if (m.HasProperty(GlossinessProperty)) m.SetFloat(GlossinessProperty, smoothness);
            return m;
        }

        /// <summary>
        /// The hero paper material (C-190/C-191, critique C2): a <see cref="MaterialTemplate.Paper"/> clone with the fibre detail
        /// albedo (mean 0.97) × <paramref name="color"/>, the fibre normal map and smoothness 0.1. Used by <c>FoldTable</c> (front /
        /// back submesh of the sheet) and by the workshop display slots. The caller owns the material.
        /// </summary>
        public static Material PaperSheet(Color color)
        {
            var m = Textured(MaterialTemplate.Paper, color, ArtKeys.PaperFibreAlbedo, ArtKeys.PaperFibreNormal, PaperSmoothness);
            m.name = "Paper " + ColorUtility.ToHtmlStringRGB(color);
            return m;
        }

        private static Texture2D LoadTexture(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            var t = Resources.Load<Texture2D>(key);
            return t != null ? t : null;
        }

        /// <summary>The cached template asset (never modified or destroyed); null when missing.</summary>
        private static Material LoadTemplate(MaterialTemplate template)
        {
            if (s_templates.TryGetValue(template, out var m) && m != null) return m;
            m = Resources.Load<Material>(TemplateKey(template));
            if (m != null) s_templates[template] = m;
            return m;
        }

        private static Material Create(Shader shader, Color color)
        {
            // The error shader is part of every player, so shader is not null in practice.
            var m = new Material(shader != null ? shader : Shader.Find(ErrorShaderName));
            m.color = color;
            m.hideFlags = HideFlags.DontSave;
            return m;
        }

        private static bool Usable(Shader s) => s != null && s.isSupported && s.name != ErrorShaderName;

        private static Shader LitShader()
        {
            if (s_lit != null) return s_lit;
            Shader found = null;
            foreach (var name in LitChain)
            {
                var s = Shader.Find(name);
                if (Usable(s))
                {
                    found = s;
                    break;
                }
            }
            if (found == null)
            {
                var unlit = UnlitShader();
                if (Usable(unlit)) found = unlit;
            }
            if (found == null) found = FirstExisting(LitChain);
            if (found == null) found = UnlitShader();
            s_lit = found;
            return s_lit;
        }

        private static Shader UnlitShader()
        {
            if (s_unlit != null) return s_unlit;
            Shader found = null;
            foreach (var name in UnlitChain)
            {
                var s = Shader.Find(name);
                if (Usable(s))
                {
                    found = s;
                    break;
                }
            }
            if (found == null) found = FirstExisting(UnlitChain);
            if (found == null) found = Shader.Find(ErrorShaderName);
            s_unlit = found;
            return s_unlit;
        }

        private static Shader FirstExisting(string[] chain)
        {
            foreach (var name in chain)
            {
                var s = Shader.Find(name);
                if (s != null) return s;
            }
            return null;
        }
    }
}
