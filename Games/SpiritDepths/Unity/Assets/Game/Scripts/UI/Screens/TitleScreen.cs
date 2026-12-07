using System.Collections.Generic;
using SpiritDepths.Core.Session;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Title (GAME_DESIGN "타이틀(새 런·이어하기·기록·설정)", F-019 title part), order 100. Opaque backdrop <c>screen-title</c>, logo,
    /// the button column — first slot <c>btn-continue</c> (resumable save) or <c>btn-delete-save</c> + notice (incompatible save
    /// or failed continue, F-019 AC-07), then <c>btn-new-run</c>, <c>btn-records</c> (toggles the <c>title-records</c> panel),
    /// <c>btn-settings</c> (enabled once a settings window is registered, P15). "새 런" always opens the starter screen; the
    /// new-run confirm for a resumable save is on <see cref="StarterScreen"/> (review 016 R-1).
    /// Rectangles: <see cref="UiLayout.Title"/>. Items are rebuilt only when the flow, the save state, the size or the modal state
    /// changed.
    /// <para>While a modal window is open over the title (<see cref="WindowHost.AnyModalOpen"/>, e.g. the settings) every button
    /// here is disabled (AD-65, AD-45 ⑤): IMGUI gives a click to the first button drawn under the mouse, and this layer (100)
    /// draws before the windows.</para>
    /// </summary>
    public sealed class TitleScreen : IUiLayer
    {
        public const string NewRunText = "새 런";
        public const string ContinueText = "이어하기";
        public const string DeleteSaveText = "저장 삭제";
        public const string RecordsText = "기록";
        public const string RecordsCloseText = "기록 닫기";
        public const string SettingsText = "설정";
        public const string FooterText = "이동 방향키·WASD·숫자패드 · 기다리기 Space · 기술 1~3 · 가방 I · 파티 P · 로그 L · 메뉴 Esc";

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;
        private readonly List<UiItem> _items = new List<UiItem>();
        private int _kVersion = -1, _kW, _kH;
        private SaveSlotStatus _kStatus;
        private bool _kHasRun, _kSettings, _kModal;
        private object _kProfile, _kHost;

        public TitleScreen(AppServices services, ScreenFlow flow)
        {
            _s = services;
            _flow = flow;
        }

        public int Order => 100;

        public bool Visible => _flow.Current == ScreenId.Title && _s.ContentErrors.Count == 0;

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            GameHost host = _s.Host;
            SaveSlotStatus status = host != null ? host.SaveStatus : SaveSlotStatus.None;
            bool hasRun = host != null && host.Store.HasRun;
            bool settings = _s.Windows != null && _s.Windows.IsRegistered(WindowId.Settings);
            object profile = host?.Profile;
            bool modal = _s.Windows != null && _s.Windows.AnyModalOpen;
            if (_kVersion == _flow.Version && _kW == screenWidth && _kH == screenHeight && _kStatus == status && _kHasRun == hasRun &&
                _kSettings == settings && _kModal == modal && ReferenceEquals(_kProfile, profile) && ReferenceEquals(_kHost, host))
            {
                UiItems.AddAll(into, _items);
                return;
            }
            _kVersion = _flow.Version;
            _kW = screenWidth;
            _kH = screenHeight;
            _kStatus = status;
            _kHasRun = hasRun;
            _kSettings = settings;
            _kModal = modal;
            _kProfile = profile;
            _kHost = host;
            _items.Clear();
            Make(screenWidth, screenHeight, settings, !modal);
            UiItems.AddAll(into, _items);
        }

        /// <param name="free">No modal window is open (AD-65): false disables every button.</param>
        private void Make(int w, int h, bool settings, bool free)
        {
            IReadOnlyDictionary<string, Rect> r = UiLayout.Title(w, h);
            _items.Add(UiItems.Panel(UiNames.ScreenTitle, r[UiNames.ScreenTitle], null, UiStyles.Backdrop));
            _items.Add(UiItems.Label(UiNames.TitleLogo, r[UiNames.TitleLogo], ScreenTexts.GameTitle, UiStyles.Heading));
            _items.Add(UiItems.Label(UiNames.TitleSub, r[UiNames.TitleSub], ScreenTexts.GameSubtitle, UiStyles.SubHeading));

            string notice = _flow.Notice;
            if (notice != null) _items.Add(UiItems.Label(UiNames.TitleMessage, r[UiNames.TitleMessage], notice, UiStyles.Warning));
            if (_flow.CanContinue)
                _items.Add(UiItems.Button(UiNames.BtnContinue, r[UiNames.BtnContinue], ContinueText, UiStyles.Primary, () => _flow.ContinueRun(), free));
            else if (_flow.CanDeleteSave)
                _items.Add(UiItems.Button(UiNames.BtnDeleteSave, r[UiNames.BtnDeleteSave], DeleteSaveText, UiStyles.Default, _flow.DeleteSave, free));
            _items.Add(UiItems.Button(UiNames.BtnNewRun, r[UiNames.BtnNewRun], NewRunText, UiStyles.Primary, _flow.RequestNewRun, free));
            _items.Add(UiItems.Button(UiNames.BtnRecords, r[UiNames.BtnRecords], _flow.RecordsOpen ? RecordsCloseText : RecordsText,
                UiStyles.Default, _flow.ToggleRecords, free));
            _items.Add(UiItems.Button(UiNames.BtnSettings, r[UiNames.BtnSettings], SettingsText, UiStyles.Default, _flow.OpenSettings, settings && free));
            if (_flow.RecordsOpen)
                _items.Add(UiItems.Panel(UiNames.TitleRecords, r[UiNames.TitleRecords], ScreenTexts.Records(_s.Host?.Profile, _s.Content), UiStyles.Sheet));
            _items.Add(UiItems.Label(UiNames.TitleFooter, r[UiNames.TitleFooter], FooterText, UiStyles.Subtle));
        }
    }
}
