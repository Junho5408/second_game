using System.Collections.Generic;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Result screen (F-001 AC-11), order 100: a veil over the board and a card with the seven items <c>result-outcome</c>,
    /// <c>result-floor</c>, <c>result-hero</c>, <c>result-time</c>, <c>result-ally</c>, <c>result-cause</c>, <c>result-seed</c>
    /// (<see cref="ScreenTexts.ResultLines"/>), then <c>btn-retry</c> ("다시 하기" → starter selection) and <c>btn-title</c>.
    /// Game keys do not reach the ended run (InputMapper.AcceptsGameInput). Rectangles: <see cref="UiLayout.Result"/>.
    /// </summary>
    public sealed class ResultScreen : IUiLayer
    {
        public const string RetryText = "다시 하기";
        public const string TitleText = "타이틀로";

        private static readonly string[] LineNames =
        {
            UiNames.ResultOutcome, UiNames.ResultFloor, UiNames.ResultHero, UiNames.ResultTime, UiNames.ResultAlly, UiNames.ResultCause, UiNames.ResultSeed,
        };

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;
        private readonly List<UiItem> _items = new List<UiItem>();
        private int _kVersion = -1, _kW, _kH;
        private object _kWorld;

        public ResultScreen(AppServices services, ScreenFlow flow)
        {
            _s = services;
            _flow = flow;
        }

        public int Order => 100;

        public bool Visible => _flow.Current == ScreenId.Result && _s.Host?.Session != null && _s.ContentErrors.Count == 0;

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            World w = _s.Host.Session.World;
            if (_kVersion != _flow.Version || _kW != screenWidth || _kH != screenHeight || !ReferenceEquals(_kWorld, w))
            {
                _kVersion = _flow.Version;
                _kW = screenWidth;
                _kH = screenHeight;
                _kWorld = w;
                _items.Clear();
                Make(w, screenWidth, screenHeight);
            }
            UiItems.AddAll(into, _items);
        }

        private void Make(World w, int width, int height)
        {
            IReadOnlyDictionary<string, Rect> r = UiLayout.Result(width, height);
            string[] lines = ScreenTexts.ResultLines(w);
            _items.Add(UiItems.Panel(UiNames.ScreenResult, r[UiNames.ScreenResult], null, UiStyles.Veil));
            _items.Add(UiItems.Panel(UiNames.ResultPanel, r[UiNames.ResultPanel], null, UiStyles.Modal));
            for (int i = 0; i < LineNames.Length; i++)
            {
                string name = LineNames[i];
                _items.Add(UiItems.Label(name, r[name], lines[i], i == 0 ? UiStyles.Heading : UiStyles.Default));
            }
            _items.Add(UiItems.Button(UiNames.BtnRetry, r[UiNames.BtnRetry], RetryText, UiStyles.Primary, _flow.ShowStarter));
            _items.Add(UiItems.Button(UiNames.BtnTitle, r[UiNames.BtnTitle], TitleText, UiStyles.Default, _flow.ShowTitle));
        }
    }
}
