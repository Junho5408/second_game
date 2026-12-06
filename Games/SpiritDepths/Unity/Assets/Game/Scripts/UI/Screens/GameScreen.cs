using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The game screen marker (IC-18 <c>screen-game</c>), order 100: one empty full-screen Label while the game screen shows a
    /// run — a Label so board clicks pass through it (InputReader ignores Labels). The board is the world camera; the HUD is
    /// <c>HudLayer</c> (order 200).
    /// </summary>
    public sealed class GameScreen : IUiLayer
    {
        private readonly AppServices _s;
        private readonly ScreenFlow _flow;
        private UiItem _marker;

        public GameScreen(AppServices services, ScreenFlow flow)
        {
            _s = services;
            _flow = flow;
        }

        public int Order => 100;

        public bool Visible => _flow.Current == ScreenId.Game && _s.Host?.Session != null && _s.ContentErrors.Count == 0;

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            var r = new Rect(0, 0, screenWidth, screenHeight);
            if (_marker == null || _marker.Rect != r) _marker = UiItems.Label(UiNames.ScreenGame, r, null, UiStyles.Default);
            into.Add(_marker);
        }
    }
}
