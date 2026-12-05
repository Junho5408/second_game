using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// Korean-capable OS font for IMGUI (AD-11, same candidates and behaviour as Origami's KoreanFont, which CI player captures
    /// showed drawing Hangul — review ORIGAMI-022). No static cache (CODING_CONVENTION §3): <see cref="UiRoot"/> creates it once
    /// and destroys it in OnDestroy. Only fonts actually installed are requested; none installed (batch-mode CI) or any failure
    /// → null (default font). Never logs — an error log would fail PlayMode tests.
    /// </summary>
    internal static class KoreanFont
    {
        /// <summary>Candidate OS fonts in preference order.</summary>
        internal static readonly IReadOnlyList<string> Candidates = Array.AsReadOnly(new[]
        {
            "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "NanumGothic", "Arial",
        });

        /// <summary>A new dynamic font (HideAndDontSave) or null. The caller owns it (UnityEngine.Object.Destroy).</summary>
        public static Font TryCreate(int size)
        {
            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                if (installed == null || installed.Length == 0) return null;
                var available = new HashSet<string>(installed, StringComparer.OrdinalIgnoreCase);
                var names = new List<string>();
                foreach (string c in Candidates)
                {
                    if (available.Contains(c)) names.Add(c);
                }
                if (names.Count == 0) return null;
                Font f = Font.CreateDynamicFontFromOSFont(names.ToArray(), Math.Max(1, size));
                if (f == null) return null;
                f.hideFlags = HideFlags.HideAndDontSave;
                return f;
            }
            catch (Exception)
            {
                // Deliberately silent (see remarks): the default font is used.
                return null;
            }
        }
    }
}
