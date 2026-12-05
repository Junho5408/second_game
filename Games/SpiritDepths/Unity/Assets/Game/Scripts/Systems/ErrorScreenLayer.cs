using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SpiritDepths.Core.Content;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// The content error screen (IC-18 item <c>screen-error</c>, order 900): shown when the content failed to load. Lists the
    /// first errors in the DS-0 message form.
    /// </summary>
    internal sealed class ErrorScreenLayer : IUiLayer
    {
        public const string ScreenName = "screen-error";
        public const int MaxListed = 12;

        private readonly AppServices _s;
        private string _text;

        internal ErrorScreenLayer(AppServices services)
        {
            _s = services;
        }

        public int Order => 900;

        public bool Visible => _s.ContentErrors != null && _s.ContentErrors.Count > 0;

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            if (_text == null) _text = Describe(_s.ContentErrors);
            into.Add(new UiItem
            {
                Name = ScreenName,
                Kind = UiItemKind.Panel,
                Rect = new Rect(0, 0, screenWidth, screenHeight),
                Text = _text,
            });
        }

        private static string Describe(IReadOnlyList<ContentError> errors)
        {
            var sb = new StringBuilder();
            sb.Append("게임 자료를 읽지 못했습니다 (오류 ").Append(errors.Count.ToString(CultureInfo.InvariantCulture)).Append("개)\n\n");
            for (int i = 0; i < errors.Count && i < MaxListed; i++) sb.Append(errors[i]).Append('\n');
            if (errors.Count > MaxListed) sb.Append("…");
            return sb.ToString();
        }
    }
}
