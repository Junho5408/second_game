namespace SpiritDepths.Core.Media
{
    /// <summary>IC-20a size classes (by id prefix, <see cref="PixelArtLibrary.ClassOf"/>): the parser's size limit per class.</summary>
    public enum SizeClass
    {
        /// <summary>w, h ≤ 64.</summary>
        Default,

        /// <summary>"illust_*": w ≤ 192, h ≤ 108.</summary>
        Illustration,

        /// <summary>"title_layer_*": w = 480, 60 ≤ h ≤ 360, 360 % h == 0 (stacked vertically).</summary>
        TitleLayer,

        /// <summary>"title_logo": w ≤ 240, h ≤ 64.</summary>
        TitleLogo,
    }
}
