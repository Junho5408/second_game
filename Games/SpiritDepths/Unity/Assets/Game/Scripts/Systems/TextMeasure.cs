using System;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// IC-21h (060): text width in screen pixels, usable outside OnGUI (FloatingWordLayer.Build, 067's log). With a font: the
    /// advance sum of <c>Font.GetCharacterInfo</c> after <c>Font.RequestCharactersInTexture</c>. No font or no glyph info → a
    /// deterministic estimate: Hangul / CJK = fontPx, a space = ceil(fontPx × 0.3), anything else = ceil(fontPx × 0.55).
    /// </summary>
    public static class TextMeasure
    {
        public static int Width(string text, int fontPx, Font font)
        {
            if (string.IsNullOrEmpty(text) || fontPx <= 0) return 0;
            if (font != null)
            {
                try
                {
                    font.RequestCharactersInTexture(text, fontPx, FontStyle.Normal);
                    int sum = 0;
                    bool all = true;
                    foreach (char c in text)
                    {
                        if (font.GetCharacterInfo(c, out CharacterInfo info, fontPx, FontStyle.Normal)) sum += info.advance;
                        else
                        {
                            all = false;
                            break;
                        }
                    }
                    if (all) return sum;
                }
                catch (Exception)
                {
                    // fall through to the estimate
                }
            }
            return Estimate(text, fontPx);
        }

        /// <summary>The no-font estimate (see class remarks).</summary>
        public static int Estimate(string text, int fontPx)
        {
            if (string.IsNullOrEmpty(text) || fontPx <= 0) return 0;
            int w = 0;
            foreach (char c in text)
            {
                if (c == ' ') w += (int)Math.Ceiling(fontPx * 0.3);
                else if (IsWide(c)) w += fontPx;
                else w += (int)Math.Ceiling(fontPx * 0.55);
            }
            return w;
        }

        private static bool IsWide(char c) =>
            (c >= 0xAC00 && c <= 0xD7A3) || (c >= 0x1100 && c <= 0x11FF) || (c >= 0x3130 && c <= 0x318F) ||
            (c >= 0x4E00 && c <= 0x9FFF) || (c >= 0x3000 && c <= 0x30FF);
    }
}
