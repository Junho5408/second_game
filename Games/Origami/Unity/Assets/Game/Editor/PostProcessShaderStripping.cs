using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Origami.EditorTools
{
    /// <summary>
    /// Player-build shader stripping for Post Processing Stack v2 (ORIGAMI-022). PPv2 declares its keywords with
    /// <c>multi_compile</c>, so every combination of the uber shader is compiled for the player. The project has no XR module
    /// (manifest), so the stereo variants (<see cref="StereoKeywords"/>) can never be used and are removed — about two thirds of the
    /// uber shader's variants. Nothing else is stripped: effects that 026+ may enable (bloom, vignette, grading, AO, SMAA) keep all
    /// of their variants. Only shaders whose name starts with <see cref="ShaderPrefix"/> are touched.
    /// Logs one <c>[PPv2Strip]</c> line per processed snippet that had stereo variants, so the CI build log shows the effect.
    /// </summary>
    public sealed class PostProcessShaderStripping : IPreprocessShaders
    {
        public const string ShaderPrefix = "Hidden/PostProcessing/";

        public static readonly string[] StereoKeywords = { "STEREO_INSTANCING_ENABLED", "STEREO_DOUBLEWIDE_TARGET" };

        public int callbackOrder => 0;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (shader == null || !shader.name.StartsWith(ShaderPrefix, System.StringComparison.Ordinal)) return;
            // A keyword the shader does not declare is simply never enabled in a variant's set.
            var keywords = new List<ShaderKeyword>(StereoKeywords.Length);
            foreach (var name in StereoKeywords) keywords.Add(new ShaderKeyword(shader, name));

            int before = data.Count;
            for (int i = data.Count - 1; i >= 0; i--)
            {
                var set = data[i].shaderKeywordSet;
                foreach (var kw in keywords)
                {
                    if (set.IsEnabled(kw))
                    {
                        data.RemoveAt(i);
                        break;
                    }
                }
            }
            if (before != data.Count)
                Debug.Log($"[PPv2Strip] {shader.name} pass '{snippet.passName}' {snippet.shaderType}: {before} -> {data.Count} variants");
        }
    }
}
