using System.Collections.Generic;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>A source of <see cref="UiItem"/>s (screens, HUD, windows; IC-18).</summary>
    public interface IUiLayer
    {
        /// <summary>Draw order: screens 100, HUD 200, windows 300, modals 400, toasts 500, error 900. Higher = on top.</summary>
        int Order { get; }

        bool Visible { get; }

        /// <summary>Called by <see cref="UiRoot.Refresh"/> (outside OnGUI): append this layer's items. Rebuild strings only when
        /// the state they show changed.</summary>
        void Build(int screenWidth, int screenHeight, IList<UiItem> into);
    }
}
