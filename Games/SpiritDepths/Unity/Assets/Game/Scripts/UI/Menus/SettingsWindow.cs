using System;
using System.Collections.Generic;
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
        public const string HintName = "settings-hint";
        public const int VolumeStep = 10;
        public const int RowCount = 7;

        private int _selected;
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

        /// <summary>The selected row 0..6.</summary>
        public int Selected => _selected;

        private SessionSettings Current => Ctx.Host?.Profile?.Settings ?? SessionSettings.Default;

        /// <summary>No run needed (title); only a host (content loaded).</summary>
        protected override bool CanOpen(object arg) => Ctx.Host != null && Ctx.S.ContentErrors.Count == 0;

        protected override void OnOpen(object arg)
        {
            _selected = 0;
            _message = null;
        }

        public override bool HandleInput(InputFrame f)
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

        /// <summary>←/→ on a row: volumes ∓/± 10, toggles flip.</summary>
        public void Adjust(int row, int dir)
        {
            SessionSettings s = Current;
            switch (row)
            {
                case 0: Apply(s.WithBasics(Step(s.BgmVolume, dir), s.SfxVolume, s.FastMoves, s.Fullscreen)); break;
                case 1: Apply(s.WithBasics(s.BgmVolume, Step(s.SfxVolume, dir), s.FastMoves, s.Fullscreen)); break;
                case 2:
                case 3:
                case 4: Press(row); break;   // toggles; ←/→ never reset the guides or close the window (review 017 W-1)
            }
        }

        /// <summary>Enter / click on a row.</summary>
        public void Press(int row)
        {
            SessionSettings s = Current;
            GameHost host = Ctx.Host;
            switch (row)
            {
                case 2: Apply(s.WithBasics(s.BgmVolume, s.SfxVolume, !s.FastMoves, s.Fullscreen)); break;
                case 3: Apply(s.WithBasics(s.BgmVolume, s.SfxVolume, s.FastMoves, !s.Fullscreen)); break;
                case 4:
                    if (host != null) host.SetGuidesEnabled(!host.Profile.GuidesEnabled);
                    _message = null;
                    Changed();
                    break;
                case 5:
                    if (host != null) host.ResetGuides();
                    _message = WindowTexts.GuidesWereReset;
                    Changed();
                    break;
                case 6: Close(); break;
            }
        }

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
            items.Add(UiItems.Panel(PanelName, r.Panel, null, UiStyles.Modal));
            items.Add(UiItems.Label(null, r.Title, WindowTexts.SettingsTitle, UiStyles.SubHeading));
            int gap = WindowLayout.Px(6, w, h), small = WindowLayout.Px(56, w, h);
            Volume(items, r.Rows[0], 0, WindowTexts.SettingsBgm, s.BgmVolume, BtnBgmDown, BtnBgmUp, gap, small, enabled);
            Volume(items, r.Rows[1], 1, WindowTexts.SettingsSfx, s.SfxVolume, BtnSfxDown, BtnSfxUp, gap, small, enabled);
            Toggle(items, r.Rows[2], 2, WindowTexts.SettingsSpeed, s.FastMoves ? WindowTexts.SpeedFast : WindowTexts.SpeedNormal, BtnSpeed, enabled);
            Toggle(items, r.Rows[3], 3, WindowTexts.SettingsFullscreen, s.Fullscreen ? WindowTexts.On : WindowTexts.Off, BtnFullscreen, enabled);
            Toggle(items, r.Rows[4], 4, WindowTexts.SettingsGuides, guides ? WindowTexts.On : WindowTexts.Off, BtnGuides, enabled);
            items.Add(UiItems.Button(BtnGuidesReset, r.Rows[5], WindowTexts.SettingsGuidesReset, _selected == 5 ? UiStyles.Primary : UiStyles.Default,
                () => Press(5), enabled).WithSound(UiSounds.Soft));
            items.Add(UiItems.Button(BtnClose, r.Rows[6], WindowTexts.SettingsClose, _selected == 6 ? UiStyles.Primary : UiStyles.Default,
                () => Press(6), enabled).WithSound(UiSounds.Soft));
            items.Add(UiItems.Label(HintName, r.Hint, _message ?? WindowTexts.SettingsHint, UiStyles.Subtle));
        }

        private void Volume(List<UiItem> items, Rect row, int index, string label, int value, string down, string up, int gap, int small, bool enabled)
        {
            float labelW = row.width - 2 * small - 2 * gap - small * 1.5f;
            items.Add(UiItems.Label(null, new Rect(row.x, row.y, labelW, row.height), label, index == _selected ? UiStyles.Warning : UiStyles.Body));
            float x = row.x + labelW + gap;
            items.Add(UiItems.Button(down, new Rect(x, row.y, small, row.height), "−", UiStyles.Default, () => Adjust(index, -1), enabled && value > 0).WithSound(UiSounds.Soft));
            x += small + gap;
            items.Add(UiItems.Label(null, new Rect(x, row.y, small * 1.5f, row.height), WindowTexts.Num(value), UiStyles.Centered));
            x += small * 1.5f;
            items.Add(UiItems.Button(up, new Rect(x, row.y, small, row.height), "+", UiStyles.Default, () => Adjust(index, +1),
                enabled && value < SessionSettings.MaxVolume).WithSound(UiSounds.Soft));
        }

        private void Toggle(List<UiItem> items, Rect row, int index, string label, string value, string name, bool enabled)
        {
            float labelW = row.width * 0.55f;
            items.Add(UiItems.Label(null, new Rect(row.x, row.y, labelW, row.height), label, index == _selected ? UiStyles.Warning : UiStyles.Body));
            items.Add(UiItems.Button(name, new Rect(row.x + labelW, row.y, row.width - labelW, row.height), value, UiStyles.Default,
                () => Press(index), enabled).WithSound(UiSounds.Soft));
        }
    }
}
