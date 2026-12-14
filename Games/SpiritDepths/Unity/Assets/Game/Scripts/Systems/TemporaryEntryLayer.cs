using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// Minimal game screen for the temporary entry (ARCHITECTURE §14.3 P12): visible only while no screens are installed
    /// (<see cref="AppServices.Screens"/> null) and a run exists. A status line named <c>screen-game</c> (floor, region, time,
    /// HP, light), the last four log lines and a key hint. P14's screens replace it without touching this file.
    /// </summary>
    internal sealed class TemporaryEntryLayer : IUiLayer
    {
        public const string ScreenName = "screen-game";
        public const int LogLines = 4;

        private readonly AppServices _s;
        private string _statusKey, _status, _log;
        private int _logCount = -1;
        private World _logWorld;
        private LogLine _logLast;

        internal TemporaryEntryLayer(AppServices services)
        {
            _s = services;
        }

        public int Order => 100;

        public bool Visible => _s.Screens == null && _s.Host?.Session != null && _s.ContentErrors.Count == 0;

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            World w = _s.Host.Session.World;
            int size = UiZoom.FontPx(UiFont.Body, UiZoom.U(screenWidth, screenHeight));
            float line = size * 1.6f;
            into.Add(new UiItem
            {
                Name = ScreenName,
                Kind = UiItemKind.Label,
                Rect = new Rect(12f, 8f, Mathf.Max(100f, screenWidth - 24f), line),
                Text = Status(w),
            });
            into.Add(new UiItem
            {
                Kind = UiItemKind.Label,
                Rect = new Rect(12f, screenHeight - line * (LogLines + 1.5f), Mathf.Max(100f, screenWidth - 24f), line * LogLines),
                Text = Log(w),
            });
            into.Add(new UiItem
            {
                Kind = UiItemKind.Label,
                Rect = new Rect(12f, screenHeight - line * 1.3f, Mathf.Max(100f, screenWidth - 24f), line),
                Text = "임시 화면 — 이동: 방향키·WASD·숫자패드 / 기다리기: Space / 클릭: 이동",
            });
        }

        private string Status(World w)
        {
            Creature hero = w.Hero;
            FloorState f = w.Floor;
            int hp = hero != null ? hero.Hp : 0;
            int max = hero != null ? hero.MaxHp : 0;
            int floor = f != null ? f.Number : 0;
            string key = floor + "|" + (f != null ? f.RegionId : "") + "|" + w.Now.Quarters + "|" + hp + "|" + max + "|" + w.Light + "|" + w.Run.Ended;
            if (key == _statusKey) return _status;
            _statusKey = key;
            string region = f != null && f.RegionId != null && w.Content.TryGetRegion(f.RegionId, out RegionDef r) ? r.Name : "";
            var sb = new StringBuilder();
            sb.Append(floor.ToString(CultureInfo.InvariantCulture)).Append("층 ").Append(region)
              .Append(" · 시각 ").Append(w.Now.ToString())
              .Append(" · HP ").Append(hp.ToString(CultureInfo.InvariantCulture)).Append('/').Append(max.ToString(CultureInfo.InvariantCulture))
              .Append(" · 빛 ").Append(w.Light.ToString(CultureInfo.InvariantCulture));
            if (w.Run.Ended) sb.Append(" · 런 종료");
            _status = sb.ToString();
            return _status;
        }

        private string Log(World w)
        {
            IReadOnlyList<LogLine> lines = w.Log.Lines;
            LogLine last = lines.Count > 0 ? lines[lines.Count - 1] : null;
            if (ReferenceEquals(w, _logWorld) && lines.Count == _logCount && ReferenceEquals(last, _logLast) && _log != null) return _log;
            _logWorld = w;
            _logCount = lines.Count;
            _logLast = last;
            var sb = new StringBuilder();
            for (int i = System.Math.Max(0, lines.Count - LogLines); i < lines.Count; i++)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(lines[i].Text);
            }
            _log = sb.ToString();
            return _log;
        }
    }
}
