using System.Collections.Generic;
using System.Text;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The info panel (F-020, <see cref="WindowId.Info"/>, IC-18 <c>panel-info</c>). Opened by a right click on a cell
    /// (InputMapper → <c>Info</c> with the cell, so it appears in the same frame — AC-05 "0.2초 안에"), by the X cursor + Enter, or
    /// from the party window. Shows <c>InfoQuery.Inspect</c> (time and state unchanged, F-020 AC-01) — only what the party knows:
    /// a creature only when visible, items as the party remembers them, unidentified kinds by their shown name (never an id).
    /// <para>Not modal (order 300): Esc or a click elsewhere closes it and is used up; a right click elsewhere shows that cell;
    /// any other key closes it and goes on to the game (the world changes, the panel would be stale).</para>
    /// </summary>
    public sealed class InfoPanel : WindowBase
    {
        public const string PanelName = "panel-info";

        public InfoPanel(WindowContext ctx) : base(ctx)
        {
        }

        public override WindowId Id => WindowId.Info;

        public override int Order => 300;

        public override bool IsModal => false;

        public override bool Visible => base.Visible && Ctx.World != null;

        /// <summary>The inspected cell.</summary>
        public Pos Cell { get; private set; }

        /// <summary>The last inspection (null when closed).</summary>
        public CellInfo Shown { get; private set; }

        /// <summary>The panel text (tests).</summary>
        public string Text { get; private set; }

        protected override bool CanOpen(object arg) => base.CanOpen(arg) && arg is Pos;

        /// <summary>P-58: the action of the "클릭하면" line, fixed when the panel opens on a cell (it does not change while open); null = no line.</summary>
        public string ClickAction { get; private set; }

        /// <summary>P-58 item names: the line's mouse icon, "클릭하면:" (#A9A3B8), the action (#FFE9A8) and the 1 up rule (#2F2940).</summary>
        public const string ClickIconName = "info-click-icon", ClickPrefixName = "info-click-prefix", ClickActionName = "info-click-action",
                            ClickRuleName = "info-click-rule";

        protected override void OnOpen(object arg)
        {
            Cell = (Pos)arg;
            ClickAction = Ctx.World != null ? ClickLine.ActionOf(Ctx.World, Cell) : null;
            Refresh();
        }

        protected override void OnClose()
        {
            Shown = null;
            Text = null;
            ClickAction = null;
        }

        private void Refresh()
        {
            World w = Ctx.World;
            Shown = w != null ? InfoQuery.Inspect(w, Cell) : null;
            Text = Shown != null ? Describe(w, Shown) : null;
        }

        protected override bool HandleWindowInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (f.Pressed.Has(GameKey.Escape))
            {
                Close();
                return true;
            }
            if (f.RightClick && f.RightClickCell.HasValue)
            {
                if (f.RightClickCell.Value != Cell)
                {
                    Cell = f.RightClickCell.Value;
                    ClickAction = Ctx.World != null ? ClickLine.ActionOf(Ctx.World, Cell) : null;   // P-58: a new cell = opened anew
                    Refresh();
                    Changed();
                    return true;
                }
                Close();
                return true;
            }
            if (f.ClickCell.HasValue)
            {
                Close();   // "다른 곳 클릭으로 닫힘": the click only closes the panel
                return true;
            }
            if (f.LeftDown) return true;   // the click is reported when the button goes up (IC-21d): wait for it
            Close();
            return false;   // other keys: close and let the game handle the key
        }

        /// <summary>A remembered pile's count 0 means "not known", not "none" (IC-18).</summary>
        public const string CountUnknown = "개수 모름";

        /// <summary>
        /// The F-020 lines of one inspection (pure). Only the Inspect result is drawn: an Unknown cell shows its
        /// <c>TerrainName</c> alone (the query's "never visited" text — its Tile is a placeholder); a remembered cell's note comes
        /// from the query's <c>TerrainEffect</c>.
        /// </summary>
        public static string Describe(World w, CellInfo info)
        {
            var sb = new StringBuilder();
            if (info.Visibility == CellVisibility.Unknown) return info.TerrainName ?? string.Empty;
            sb.Append(info.TerrainName);
            if (!string.IsNullOrEmpty(info.TerrainEffect)) sb.Append(" — ").Append(info.TerrainEffect);
            CreatureInfo c = info.Creature;
            if (c != null)
            {
                sb.Append("\n\n").Append(c.Name);
                string element = c.ElementId != null && w.Content.TryGetElement(c.ElementId, out ElementDef e) ? e.Name : c.ElementId;
                sb.Append("  ").Append(element).Append("  Lv ").Append(WindowTexts.Num(c.DisplayLevel));
                sb.Append("\nHP ").Append(WindowTexts.Num(c.Hp)).Append('/').Append(WindowTexts.Num(c.MaxHp));
                if (c.Ai.HasValue) sb.Append("  · ").Append(AiName(c.Ai.Value));
                for (int i = 0; i < c.Statuses.Count; i++)
                {
                    StatusInfo s = c.Statuses[i];
                    sb.Append(i == 0 ? "\n상태: " : ", ").Append(s.Name).Append(' ').Append(WindowTexts.Num(s.Remaining))
                      .Append(s.CountsActions ? "행동" : "턴");
                }
                for (int i = 0; i < c.Moves.Count; i++)
                {
                    MoveInfo m = c.Moves[i];
                    string me = m.ElementId != null && w.Content.TryGetElement(m.ElementId, out ElementDef el) ? el.Name : m.ElementId;
                    sb.Append(i == 0 ? "\n기술: " : ", ").Append(m.Name).Append('(').Append(me).Append(m.Ready ? ")" : " · " + WindowTexts.Num(m.CooldownTurnsLeft) + "턴)");
                }
                if (c.KnotId != null) sb.Append("\n매듭: ").Append(WindowTexts.ItemName(w, c.KnotId));
                for (int i = 0; i < c.HeroMoveMatchups.Count; i++)
                    sb.Append(i == 0 ? "\n상성: " : ", ").Append(MatchupName(c.HeroMoveMatchups[i]));
                if (c.CanRecruit && c.RecruitChance.HasValue) sb.Append("\n영입 확률 ").Append(WindowTexts.Num(c.RecruitChance.Value)).Append('%');
                else if (c.Ai.HasValue) sb.Append("\n영입 불가");
                if (c.EvolveLevel.HasValue) sb.Append("\n진화: Lv ").Append(WindowTexts.Num(c.EvolveLevel.Value));
            }
            if (info.Trap != null) sb.Append("\n\n함정: ").Append(info.Trap.Name).Append(" — ").Append(info.Trap.Description);
            IReadOnlyList<ItemInfo> items = info.Items;
            if (items.Count > 0)
            {
                ItemInfo top = items[0];
                // DisplayName only — never ItemInfo.ItemId (IC-18); a remembered cell's count 0 means "unknown", not none.
                sb.Append("\n\n").Append(top.DisplayName).Append(top.Count > 0 ? " ×" + WindowTexts.Num(top.Count) : " (" + CountUnknown + ")");
                if (items.Count > 1) sb.Append(" 외 ").Append(WindowTexts.Num(items.Count - 1)).Append("개");
                if (!string.IsNullOrEmpty(top.Description)) sb.Append("\n").Append(top.Description);
            }
            return sb.ToString();
        }

        public static string AiName(WildAiState s)
        {
            switch (s)
            {
                case WildAiState.Sleeping: return "자는 중";
                case WildAiState.Wandering: return "돌아다님";
                case WildAiState.Hunting: return "쫓음";
                case WildAiState.Investigating: return "살핌";
                default: return "도망";
            }
        }

        /// <summary>A measured width in pixels rounded up to whole up (P-50): ceil(px / u) × u; u &lt; 1 counts as 1.</summary>
        public static int OnGrid(int px, int u)
        {
            if (u < 1) u = 1;
            return (px + u - 1) / u * u;
        }

        public static string MatchupName(Matchup m) => m == Matchup.Strong ? "유리" : m == Matchup.Weak ? "불리" : "보통";

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            Refresh();   // review 017 W-2: Make runs again after every step (WindowBase cache key), so HP and AI stay current
            Rect r = WindowLayout.Info(w, h);
            int u = UiZoom.U(w, h);
            items.Add(UiItems.Panel(PanelName, r, null, UiStyles.Toast));
            float top = r.y + 3 * u;
            if (ClickAction != null)
            {
                // P-58: 12 up line — mouse icon 8×8 at 3 up (fallback: pixel "L"), 3 up, "클릭하면:" dim + the action in the title colour (7 up),
                // then a 1 up rule #2F2940 over the inner width.
                float lx = r.x + 3 * u, ly = r.y + 3 * u;
                UiItem icon = UiItems.Icon(ClickIconName, new Rect(lx, ly + 2 * u, 8 * u, 8 * u), null);
                if (Ctx.S.Sprites != null && Ctx.S.Sprites.Has("ui_mouse_left")) icon.SpriteKey = "ui_mouse_left";
                else
                {
                    icon.Sprite = Ctx.S.PixelText.Get("L", UiPalette.BodyText);
                    icon.Rect = new Rect(lx + 2 * u, ly + 3 * u, 4 * u, 6 * u);
                }
                items.Add(icon);
                int px = UiZoom.FontPx(UiFont.Small, u);
                float tx = lx + 11 * u;
                // P-50 (review 067 F-16 d): the measured prefix width is rounded up to whole up, so the action starts on the U grid
                int pw = OnGrid(TextMeasure.Width(ClickLine.Prefix, px, Ctx.S.Ui != null ? Ctx.S.Ui.Font : null), u);
                UiItem pre = UiItems.Label(ClickPrefixName, new Rect(tx, ly, pw + 2 * u, 12 * u), ClickLine.Prefix, UiStyles.Small);
                pre.TextColor = UiPalette.DimText;
                items.Add(pre);
                UiItem act = UiItems.Label(ClickActionName, new Rect(tx + pw + 3 * u, ly, r.xMax - 3 * u - (tx + pw + 3 * u), 12 * u), ClickAction, UiStyles.Small);
                act.TextColor = UiPalette.TitleText;
                items.Add(act);
                UiItem rule = UiItems.Icon(ClickRuleName, new Rect(r.x + 3 * u, ly + 12 * u, r.width - 6 * u, u), null);
                rule.Sprite = Ctx.S.Swatches.Solid(UiPalette.InnerLine);
                items.Add(rule);
                top = ly + 14 * u;
            }
            items.Add(UiItems.Label(null, new Rect(r.x + 3 * u, top, r.width - 6 * u, r.yMax - 3 * u - top), Text ?? string.Empty, UiStyles.Body));
        }
    }
}
