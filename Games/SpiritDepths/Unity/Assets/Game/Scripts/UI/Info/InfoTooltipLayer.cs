using System;
using System.Collections.Generic;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The hover tooltip (F-020 AC-05 "마우스를 생물 위에 0.5초 두면 이름·HP 작은 툴팁", IC-18 name <c>tooltip-info</c> — P15
    /// addition). Order 320, on the game screen while no modal window is open. When the hovered board cell holds a creature the
    /// party sees and the mouse stayed on that cell for <see cref="Delay"/> seconds (<see cref="WindowContext.Clock"/>), a small
    /// label "name  HP n/m" appears next to the cell — drawn as Labels (text + shadow), so it blocks no board input.
    /// <para>The hovered cell comes from <see cref="HoverSource"/>: GameApp passes hover-only frames to nobody (they are not
    /// input), so by default the layer asks <c>InputReader.Read(app).HoverCell</c> itself — still the only Input reader — when
    /// the app updates by itself (<c>AppOptions.AutoUpdate</c>); with tests' manual frames the default is "no hover" and tests set
    /// the source. Reported as a contract addition.</para>
    /// </summary>
    public sealed class InfoTooltipLayer : IUiLayer
    {
        public const string Name = "tooltip-info";
        public const float Delay = 0.5f;

        private readonly WindowContext _ctx;
        private readonly List<UiItem> _items = new List<UiItem>();
        private Pos? _hover;
        private float _since;
        private string _text;
        private Rect _rect;

        public InfoTooltipLayer(WindowContext ctx)
        {
            _ctx = ctx;
            HoverSource = DefaultHover;
        }

        public int Order => 320;

        public bool Visible => _ctx.OnGameScreen && (_ctx.S.Windows == null || !_ctx.S.Windows.AnyModalOpen);

        /// <summary>The board cell under the mouse this frame, or null (see class remarks). Never null itself.</summary>
        public Func<Pos?> HoverSource { get; set; }

        /// <summary>The hovered board cell now (<see cref="HoverSource"/>), or null. GameApp reads it for the P-14 hover bar
        /// (review 060 M-2), so the bar and the tooltip follow one source.</summary>
        public Pos? HoverCell => HoverSource != null ? HoverSource() : null;

        /// <summary>The tooltip text shown now, or null.</summary>
        public string Shown => _items.Count > 0 ? _text : null;

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            World w = _ctx.World;
            Pos? cell = HoverSource != null ? HoverSource() : null;
            float now = _ctx.Now;
            if (cell != _hover)
            {
                _hover = cell;
                _since = now;
            }
            Creature c = null;
            if (cell.HasValue && w?.Floor != null && w.Floor.Grid.InBounds(cell.Value) && w.IsPartyVisible(cell.Value)) c = w.CreatureAt(cell.Value);
            if (c == null || now - _since < Delay)
            {
                _items.Clear();
                return;
            }
            string text = WindowTexts.CreatureName(c) + "  HP " + WindowTexts.Num(c.Hp) + "/" + WindowTexts.Num(c.MaxHp);
            Rect r = Place(cell.Value, screenWidth, screenHeight);
            if (_items.Count == 0 || text != _text || r != _rect)
            {
                _text = text;
                _rect = r;
                _items.Clear();
                // 067 (P-53): the toast chrome and the tooltip fade. Click-through (review 017 R-8): the tooltip never takes the board's
                // hover or clicks even when it is clamped over the mouse.
                UiItem back = UiItems.Panel(null, r, null, UiStyles.Toast);
                back.ClickThrough = true;
                _items.Add(back);
                int u = UiZoom.U(screenWidth, screenHeight);
                UiItem label = UiItems.Label(Name, new Rect(r.x + 3 * u, r.y, r.width - 6 * u, r.height), text, UiStyles.Small);
                label.ClickThrough = true;
                _items.Add(label);
            }
            // P-53 fade 0 → 1 over 0.10 s from the delay; the items exist from the delay's frame on (alpha 0 there, F-020 AC-05).
            float alpha = Mathf.Clamp01((now - _since - Delay) / TooltipLayer.Fade);
            if (alpha >= 1f)
            {
                UiItems.AddAll(into, _items);
                return;
            }
            foreach (UiItem i in _items)
            {
                UiItem copy = i.Copy();
                copy.Alpha *= alpha;
                into.Add(copy);
            }
        }

        /// <summary>Right of and above the cell on screen (clamped); no camera → top-left of the board area.</summary>
        private Rect Place(Pos cell, int w, int h)
        {
            int u = UiZoom.U(w, h);
            int tw = 120 * u, th = 15 * u, off = 6 * u;
            Camera cam = _ctx.S.Board != null ? _ctx.S.Board.ViewCamera : null;
            Vector2 p;
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(BoardView.CellCenter(cell));
                p = new Vector2(sp.x + off, h - sp.y - th - off);
            }
            else
            {
                Rect safe = UiLayout.BoardSafeArea(w, h);
                p = new Vector2(safe.x, safe.y);
            }
            float x = Mathf.Clamp(p.x, 0f, Mathf.Max(0f, w - tw)), y = Mathf.Clamp(p.y, 0f, Mathf.Max(0f, h - th));
            return new Rect(Mathf.Round(x / u) * u, Mathf.Round(y / u) * u, tw, th);
        }

        private Pos? DefaultHover()
        {
            AppServices s = _ctx.S;
            if (!s.Options.AutoUpdate || s.Ui == null) return null;
            GameApp app = s.Ui.GetComponent<GameApp>();
            return app != null ? InputReader.Read(app).HoverCell : null;
        }
    }
}
