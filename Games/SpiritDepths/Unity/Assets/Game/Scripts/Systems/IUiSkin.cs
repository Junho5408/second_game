using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// IMGUI skin seam (AD-32, review 002 N-02). P12 defines it and <see cref="UiRoot"/> calls it; the implementation
    /// (UiSkin, P14 UI/Kit/) is put into <see cref="UiRoot.Skin"/> by the screens install.
    /// </summary>
    public interface IUiSkin
    {
        /// <summary>
        /// Called only inside OnGUI (GUI.skin and GUIStyle copies are not usable outside it). Create GUIStyles/textures on first use
        /// and cache them in instance fields (key = kind, style, fontSize). <paramref name="font"/> = <see cref="UiRoot.Font"/>
        /// (null = default font); <paramref name="fontSize"/> = <see cref="UiRoot.FontSize"/> (067, P-52: the body size 8 up × U —
        /// the skin derives U from it and gives each style its fixed up size). Return null to let UiRoot use its built-in style.
        /// </summary>
        GUIStyle Get(UiItemKind kind, int style, Font font, int fontSize);

        /// <summary>Destroy the created textures (UnityEngine.Object.Destroy) and clear the style cache. UiRoot calls it on
        /// OnDestroy and when the skin is replaced.</summary>
        void Release();
    }
}
