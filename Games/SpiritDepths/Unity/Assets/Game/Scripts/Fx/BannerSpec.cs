using System.Collections.Generic;
using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// One P-22 banner (IC-21b, 062): the big line (<see cref="Title"/>, a top → bottom colour pair), the small lines (one colour), the
    /// tint the colours start from, the in / hold / out times, whether it is a stage banner (blocks input — the bellcrab defeat) and
    /// whether it is a small notify banner (one line, lower on the screen, queued). Values = P-22 table, texts = CONTENT §16.4.
    /// </summary>
    public sealed class BannerSpec
    {
        /// <summary>P-22: the small lines appear this much after the big line.</summary>
        public const float SmallLineDelay = 0.10f;

        public string Kind;
        public string Title;
        public IReadOnlyList<string> Lines;
        public Color32 TitleTop, TitleBottom, LineColor, Tint;
        public float In, Hold, Out;
        public bool Stage;
        public bool Small;

        /// <summary>In + Hold + Out.</summary>
        public float Total => In + Hold + Out;

        /// <summary>P-22 small notify banner (new ally #FF9EC8, evolve #FFE08A): one line, 0.20 / 1.50 / 0.30 (064 calls
        /// <c>Banner.Notify</c> with it).</summary>
        public static BannerSpec Notify(string kind, string text, Color32 color) => new BannerSpec
        {
            Kind = kind,
            Lines = new[] { text },
            LineColor = color,
            TitleTop = color,
            TitleBottom = color,
            Tint = color,
            In = 0.20f,
            Hold = 1.50f,
            Out = 0.30f,
            Small = true,
        };

        public override string ToString() => Kind + " \"" + Title + "\" " + Total + "s" + (Stage ? " stage" : "") + (Small ? " small" : "");
    }

    /// <summary>One visible banner line (tests, IC-21b <c>Banner.Lines</c>): text, alpha, colour now (tint → own colour while
    /// appearing), whether it is the big line, and its banner's kind.</summary>
    public readonly struct BannerLine
    {
        public BannerLine(string text, float alpha, Color32 color, bool big, string kind)
        {
            Text = text;
            Alpha = alpha;
            Color = color;
            Big = big;
            Kind = kind;
        }

        public string Text { get; }
        public float Alpha { get; }
        public Color32 Color { get; }
        public bool Big { get; }
        public string Kind { get; }

        public override string ToString() => (Big ? "[big] " : "") + Text + " a=" + Alpha.ToString("0.00");
    }
}
