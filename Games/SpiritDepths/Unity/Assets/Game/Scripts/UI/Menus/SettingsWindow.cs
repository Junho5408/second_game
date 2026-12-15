using System;
using System.Collections.Generic;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Runtime.Systems;
using UnityEngine;
using SessionSettings = SpiritDepths.Core.Session.Settings;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Settings (ARCHITECTURE §9 설정, F-021 끄기/초기화, <see cref="WindowId.Settings"/>, IC-18 <c>win-settings</c>). Opens from
    /// the title (<c>btn-settings</c>, no run needed) and from the Esc menu. Rows: 배경음 / 효과음 (0..100 in steps of 10,
    /// <c>btn-set-bgm-down/-up</c>, <c>btn-set-sfx-down/-up</c>), 이동 연출 보통/빠르게 <c>btn-set-speed</c>, 전체 화면
    /// <c>btn-set-fullscreen</c>, 상황 가이드 켜짐/꺼짐 <c>btn-set-guides</c>, 가이드 초기화 <c>btn-set-guides-reset</c>, 닫기
    /// <c>btn-set-close</c>. ↑↓ pick a row, ←→ change a value, Enter toggles / presses, Esc closes.
    /// <para><b>Applying</b> (IC-21k, SPIRITDEPTHS-058): this window saves with <c>GameHost.UpdateSettings</c> (profile written) and
    /// applies at once through <see cref="AppSettings.Apply"/> (the same path as Boot/AttachHost: volumes, <c>Fx.Fast</c>, screen
    /// effects, keys, hold-to-walk, zoom offset), then the full screen through <see cref="FullscreenApplier"/> (<c>Screen.fullScreen</c>;
    /// tests replace it) — the full screen only when that value changed. New settings are built with <c>Settings.WithBasics</c> from
    /// the current ones, so the values this window does not show (067 adds their rows) are kept. Guides: <c>GameHost.SetGuidesEnabled</c> / <c>ResetGuides</c>.</para>
    /// Modal, order 450 (over the Esc menu).
    /// </summary>
    public sealed class SettingsWindow : WindowBase
    {
        public const string PanelName = "win-settings";
        public const string BtnBgmDown = "btn-set-bgm-down", BtnBgmUp = "btn-set-bgm-up";
        public const string BtnSfxDown = "btn-set-sfx-down", BtnSfxUp = "btn-set-sfx-up";
        public const string BtnSpeed = "btn-set-speed";
        public const string BtnFullscreen = "btn-set-fullscreen";
        public const string BtnGuides = "btn-set-guides";
        public const string BtnGuidesReset = "btn-set-guides-reset";
        public const string BtnClose = "btn-set-close";
        /// <summary>067: hold-to-walk (F-027 3), screen effects (보통 / 약하게 / 끄기), grid, and the P-67 key settings.</summary>
        public const string BtnHoldWalk = "btn-set-hold-walk", BtnScreenFx = "btn-set-screen-fx", BtnGrid = "btn-set-grid", BtnKeys = "btn-set-keys";
        public const string HintName = "settings-hint";
        public const int VolumeStep = 10;
        /// <summary>067 row order: bgm, sfx, speed, hold-to-walk, screen effects, grid, fullscreen, guides, guides reset, key settings, close.</summary>
        public const int RowBgm = 0, RowSfx = 1, RowSpeed = 2, RowHoldWalk = 3, RowScreenFx = 4, RowGrid = 5, RowFullscreen = 6, RowGuides = 7,
                         RowGuidesReset = 8, RowKeys = 9, RowClose = 10;
        public const int RowCount = 11;

        private int _selected;
        private int _u = 1;
        private string _message;

        public SettingsWindow(WindowContext ctx) : base(ctx)
        {
            FullscreenApplier = full => Screen.fullScreen = full;
        }

        public override WindowId Id => WindowId.Settings;

        public override int Order => 450;

        public override bool Visible => IsOpen && Ctx.S.ContentErrors.Count == 0 && Ctx.Host != null;

        /// <summary>Applies the full-screen setting (default <c>Screen.fullScreen = value</c>). Never null.</summary>
        public Action<bool> FullscreenApplier { get; set; }

        /// <summary>The selected row 0..10 (Row* constants).</summary>
        public int Selected => _selected;

        private SessionSettings Current => Ctx.Host?.Profile?.Settings ?? SessionSettings.Default;

        /// <summary>No run needed (title); only a host (content loaded).</summary>
        protected override bool CanOpen(object arg) => Ctx.Host != null && Ctx.S.ContentErrors.Count == 0;

        protected override void OnOpen(object arg)
        {
            _selected = 0;
            _message = null;
        }

        protected override bool HandleWindowInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (f.Pressed.Has(GameKey.Escape))
            {
                Close();
                return true;
            }
            if (Left(f)) Adjust(_selected, -1);
            else if (Right(f)) Adjust(_selected, +1);
            else if (ConfirmKey(f)) Press(_selected);
            else
            {
                int next = MoveSelection(f, _selected, RowCount);
                if (next != _selected)
                {
                    _selected = next;
                    Changed();
                }
            }
            return true;
        }

        /// <summary>←/→ on a row: volumes ∓/± 10, screen effects step, toggles flip.</summary>
        public void Adjust(int row, int dir)
        {
            SessionSettings s = Current;
            switch (row)
            {
                case RowBgm: Apply(s.WithBasics(Step(s.BgmVolume, dir), s.SfxVolume, s.FastMoves, s.Fullscreen)); break;
                case RowSfx:
                    Apply(s.WithBasics(s.BgmVolume, Step(s.SfxVolume, dir), s.FastMoves, s.Fullscreen));
                    Ctx.S.Sound?.Play(new SfxCue(UiSounds.Soft, SfxGrade.Ui), 0);   // P-62: a preview at the new volume
                    break;
                case RowScreenFx: Apply(s.WithScreenFx(StepFx(s.ScreenFx, dir))); break;
                case RowSpeed:
                case RowHoldWalk:
                case RowGrid:
                case RowFullscreen:
                case RowGuides: Press(row); break;   // toggles; ←/→ never reset the guides or close the window (review 017 W-1)
            }
        }

        /// <summary>Enter / click on a row.</summary>
        public void Press(int row)
        {
            SessionSettings s = Current;
            GameHost host = Ctx.Host;
            switch (row)
            {
                case RowSpeed: Apply(s.WithBasics(s.BgmVolume, s.SfxVolume, !s.FastMoves, s.Fullscreen)); break;
                case RowHoldWalk: Apply(s.WithHoldToWalk(!s.HoldToWalk)); break;
                case RowScreenFx: Apply(s.WithScreenFx(StepFx(s.ScreenFx, +1))); break;
                case RowGrid: Apply(s.WithGrid(!s.Grid)); break;
                case RowFullscreen: Apply(s.WithBasics(s.BgmVolume, s.SfxVolume, s.FastMoves, !s.Fullscreen)); break;
                case RowGuides:
                    if (host != null) host.SetGuidesEnabled(!host.Profile.GuidesEnabled);
                    _message = null;
                    Changed();
                    break;
                case RowGuidesReset:
                    if (host != null) host.ResetGuides();
                    _message = WindowTexts.GuidesWereReset;
                    Changed();
                    break;
                case RowKeys: Ctx.S.Windows?.Open(WindowId.KeyBind); break;   // P-67: the key settings (over this window)
                case RowClose: Close(); break;
            }
        }

        private static ScreenFxLevel StepFx(ScreenFxLevel v, int dir)
        {
            int n = ((int)v + (dir >= 0 ? 1 : 2)) % 3;
            return (ScreenFxLevel)n;
        }

        private static string FxText(ScreenFxLevel v) => v == ScreenFxLevel.Weak ? WindowTexts.FxWeak : v == ScreenFxLevel.Off ? WindowTexts.FxOff : WindowTexts.FxNormal;

        /// <summary>
        /// Applies the saved fullscreen choice once (review 017 W-4: <c>GameApp.ApplySettings</c> applies volumes and move speed
        /// only). Called by the install when the app runs by itself. Nothing happens when the store holds no profile yet (first
        /// boot: Unity's own value stays, the profile default is not forced). Returns whether it applied.
        /// </summary>
        public bool ApplySavedFullscreen()
        {
            GameHost host = Ctx.Host;
            SessionSettings saved = host?.Profile?.Settings;
            if (saved == null || string.IsNullOrEmpty(host.Store?.ReadProfile())) return false;
            FullscreenApplier?.Invoke(saved.Fullscreen);
            return true;
        }

        /// <summary>Saves the settings in the profile and applies them now (see class remarks).</summary>
        public void Apply(SessionSettings next)
        {
            GameHost host = Ctx.Host;
            if (host == null || next == null) return;
            bool fullscreenChanged = host.Profile.Settings == null || host.Profile.Settings.Fullscreen != next.Fullscreen;
            host.UpdateSettings(next);
            AppSettings.Apply(Ctx.S, next);   // IC-21k: the one apply path (volumes, Fx.Fast, ScreenFx, Keys, hold-to-walk, zoom offset)
            if (fullscreenChanged) FullscreenApplier?.Invoke(next.Fullscreen);
            _message = null;
            Changed();
        }

        private static int Step(int v, int dir) => Mathf.Clamp(v + dir * VolumeStep, 0, SessionSettings.MaxVolume);

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            SessionSettings s = Current;
            bool guides = Ctx.Host != null && Ctx.Host.Profile.GuidesEnabled;
            WindowLayout.ListRects r = WindowLayout.List(w, h, RowCount, 0, 600);
            int u = UiZoom.U(w, h);
            _u = u;
            items.Add(UiItems.Panel(PanelName, r.Panel, null, UiStyles.Modal));
            items.Add(UiItems.Label(null, r.Title, WindowTexts.SettingsTitle, UiStyles.Title));
            int gap = 3 * u, small = 20 * u;
            Volume(items, r.Rows[RowBgm], RowBgm, WindowTexts.SettingsBgm, s.BgmVolume, BtnBgmDown, BtnBgmUp, gap, small, enabled);
            Volume(items, r.Rows[RowSfx], RowSfx, WindowTexts.SettingsSfx, s.SfxVolume, BtnSfxDown, BtnSfxUp, gap, small, enabled);
            Toggle(items, r.Rows[RowSpeed], RowSpeed, WindowTexts.SettingsSpeed, s.FastMoves ? WindowTexts.SpeedFast : WindowTexts.SpeedNormal, BtnSpeed, enabled);
            Toggle(items, r.Rows[RowHoldWalk], RowHoldWalk, WindowTexts.SettingsHoldWalk, s.HoldToWalk ? WindowTexts.On : WindowTexts.Off, BtnHoldWalk, enabled);
            Toggle(items, r.Rows[RowScreenFx], RowScreenFx, WindowTexts.SettingsScreenFx, FxText(s.ScreenFx), BtnScreenFx, enabled);
            Toggle(items, r.Rows[RowGrid], RowGrid, WindowTexts.SettingsGrid, s.Grid ? WindowTexts.On : WindowTexts.Off, BtnGrid, enabled);
            Toggle(items, r.Rows[RowFullscreen], RowFullscreen, WindowTexts.SettingsFullscreen, s.Fullscreen ? WindowTexts.On : WindowTexts.Off, BtnFullscreen, enabled);
            Toggle(items, r.Rows[RowGuides], RowGuides, WindowTexts.SettingsGuides, guides ? WindowTexts.On : WindowTexts.Off, BtnGuides, enabled);
            items.Add(UiItems.Button(BtnGuidesReset, r.Rows[RowGuidesReset], WindowTexts.SettingsGuidesReset, Sel(RowGuidesReset),
                () => Press(RowGuidesReset), enabled).WithSound(UiSounds.Soft));
            items.Add(UiItems.Button(BtnKeys, r.Rows[RowKeys], WindowTexts.SettingsKeys, Sel(RowKeys), () => Press(RowKeys), enabled && Ctx.S.Windows != null &&
                Ctx.S.Windows.IsRegistered(WindowId.KeyBind)).WithSound(UiSounds.Soft));
            items.Add(UiItems.Button(BtnClose, r.Rows[RowClose], WindowTexts.SettingsClose, Sel(RowClose), () => Press(RowClose), enabled).WithSound(UiSounds.Soft));
            items.Add(UiItems.Label(HintName, r.Hint, _message ?? WindowTexts.SettingsHint, UiStyles.Dim));
        }

        /// <summary>The selected row's button looks pressed (P-51 button-down piece) — the keyboard selection.</summary>
        private int Sel(int row) => _selected == row ? UiStyles.ButtonDown : UiStyles.Default;

        private void Volume(List<UiItem> items, Rect row, int index, string label, int value, string down, string up, int gap, int small, bool enabled)
        {
            float labelW = row.width - 2 * small - 2 * gap - small * 1.5f;
            items.Add(UiItems.Label(null, new Rect(row.x, row.y, labelW, row.height), label, index == _selected ? UiStyles.Title : UiStyles.Body));
            float x = row.x + labelW + gap;
            // P-62: the sfx row's own preview (Adjust) is its press sound — the button adds none ("" = silent), so one sfx_ui_soft per press
            string press = index == RowSfx ? string.Empty : UiSounds.Soft;
            items.Add(UiItems.Button(down, new Rect(x, row.y, small, row.height), "−", UiStyles.Default, () => Adjust(index, -1), enabled && value > 0).WithSound(press));
            x += small + gap;
            items.Add(UiItems.Label(null, new Rect(x, row.y, small * 1.5f, row.height), WindowTexts.Num(value), UiStyles.Centered));
            x += small * 1.5f;
            items.Add(UiItems.Button(up, new Rect(x, row.y, small, row.height), "+", UiStyles.Default, () => Adjust(index, +1),
                enabled && value < SessionSettings.MaxVolume).WithSound(press));
        }

        private void Toggle(List<UiItem> items, Rect row, int index, string label, string value, string name, bool enabled)
        {
            float labelW = Mathf.Round(row.width * 0.55f / _u) * _u;
            items.Add(UiItems.Label(null, new Rect(row.x, row.y, labelW, row.height), label, index == _selected ? UiStyles.Title : UiStyles.Body));
            items.Add(UiItems.Button(name, new Rect(row.x + labelW, row.y, row.width - labelW, row.height), value, UiStyles.Default,
                () => Press(index), enabled).WithSound(UiSounds.Soft));
        }
    }
}
