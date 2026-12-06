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
    /// <c>btn-settings</c> (enabled once a settings window is registered, P15) — and the new-run confirm modal
    /// (<c>modal-new-run</c>; while it is open the buttons under it are disabled so a click cannot fall through).
    /// Rectangles: <see cref="UiLayout.Title"/>. Items are rebuilt only when the flow, the save state or the size changed.
    /// </summary>
    public sealed class TitleScreen : IUiLayer
    {
        public const string NewRunText = "새 런";
        public const string ContinueText = "이어하기";
        public const string DeleteSaveText = "저장 삭제";
        public const string RecordsText = "기록";
        public const string RecordsCloseText = "기록 닫기";
        public const string SettingsText = "설정";
        public const string ConfirmText = "이어할 수 있는 런이 있어요.\n새로 시작하면 그 런은 '포기'로 기록되고 저장은 지워져요.\n(스타터를 고를 때 적용돼요)";
        public const string ConfirmOkText = "새로 시작";
        public const string ConfirmCancelText = "취소";
        public const string FooterText = "이동 방향키·WASD·숫자패드 · 기다리기 Space · 기술 1~3 · 가방 I · 파티 P · 로그 L · 메뉴 Esc";

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;
        private readonly List<UiItem> _items = new List<UiItem>();
        private int _kVersion = -1, _kW, _kH;
        private SaveSlotStatus _kStatus;
        private bool _kHasRun, _kSettings;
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
            if (_kVersion == _flow.Version && _kW == screenWidth && _kH == screenHeight && _kStatus == status && _kHasRun == hasRun &&
                _kSettings == settings && ReferenceEquals(_kProfile, profile) && ReferenceEquals(_kHost, host))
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
            _kProfile = profile;
            _kHost = host;
            _items.Clear();
            Make(screenWidth, screenHeight, settings);
            UiItems.AddAll(into, _items);
        }

        private void Make(int w, int h, bool settings)
        {
            IReadOnlyDictionary<string, Rect> r = UiLayout.Title(w, h);
            bool modal = _flow.ConfirmingNewRun;
            bool free = !modal;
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
            _items.Add(UiItems.Button(UiNames.BtnSettings, r[UiNames.BtnSettings], SettingsText, UiStyles.Default, _flow.OpenSettings, free && settings));
            if (_flow.RecordsOpen)
                _items.Add(UiItems.Panel(UiNames.TitleRecords, r[UiNames.TitleRecords], ScreenTexts.Records(_s.Host?.Profile, _s.Content), UiStyles.Sheet));
            _items.Add(UiItems.Label(UiNames.TitleFooter, r[UiNames.TitleFooter], FooterText, UiStyles.Subtle));

            if (!modal) return;
            _items.Add(UiItems.Panel(UiNames.ModalNewRun, r[UiNames.ModalNewRun], ConfirmText, UiStyles.Modal));
            _items.Add(UiItems.Button(UiNames.BtnNewRunOk, r[UiNames.BtnNewRunOk], ConfirmOkText, UiStyles.Primary, () => _flow.ConfirmNewRun(true)));
            _items.Add(UiItems.Button(UiNames.BtnNewRunCancel, r[UiNames.BtnNewRunCancel], ConfirmCancelText, UiStyles.Default, () => _flow.ConfirmNewRun(false)));
        }
    }
}
