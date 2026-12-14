using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Starter selection (F-001 "스타터 3종 중 선택(이름·속성·능력치·첫 기술 표시)"), order 100: one card per starter in
    /// <c>ContentDb.Starters</c> order (불씨톨 fire, 퐁당이 water, 서리토 ice) with its portrait (SpriteBank picture or placeholder),
    /// name, element, Lv 1 stats and first move, and a choose button <c>btn-starter-i</c> → <see cref="ScreenFlow.StartRun"/>.
    /// <c>btn-starter-back</c> → title. Rectangles: <see cref="UiLayout.Starter"/>.
    /// <para>With a resumable save, picking a starter opens the new-run confirm <c>modal-new-run</c> (R-028, F-019 AC-06):
    /// <c>btn-new-run-ok</c> starts the run (the old one is recorded as 포기 and its save deleted), <c>btn-new-run-cancel</c> keeps
    /// everything. While the modal is open the buttons under it are disabled, so a click cannot fall through.</para>
    /// <para>The same holds for a P15 modal window over this screen (<see cref="WindowHost.AnyModalOpen"/>, AD-65): every button
    /// here, the confirm's included, is disabled while one is open.</para>
    /// </summary>
    public sealed class StarterScreen : IUiLayer
    {
        public const string HeadingText = "함께 내려갈 정령을 고르세요";
        public const string ChooseText = "이 정령과 함께";
        public const string BackText = "뒤로";
        public const string ConfirmText = "이어할 수 있는 런이 저장되어 있어요.\n새로 시작하면 그 런은 '포기'로 기록되고 저장은 지워져요.";
        public const string ConfirmOkText = "새로 시작";
        public const string ConfirmCancelText = "취소";

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;
        private readonly List<UiItem> _items = new List<UiItem>();
        private int _kVersion = -1, _kW, _kH;
        private object _kDb;
        private bool _kModal;

        public StarterScreen(AppServices services, ScreenFlow flow)
        {
            _s = services;
            _flow = flow;
        }

        public int Order => 100;

        public bool Visible => _flow.Current == ScreenId.Starter && _s.ContentErrors.Count == 0;

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            ContentDb db = _s.Content;
            bool modal = _s.Windows != null && _s.Windows.AnyModalOpen;
            if (_kVersion != _flow.Version || _kW != screenWidth || _kH != screenHeight || !ReferenceEquals(_kDb, db) || _kModal != modal)
            {
                _kVersion = _flow.Version;
                _kW = screenWidth;
                _kH = screenHeight;
                _kDb = db;
                _kModal = modal;
                _items.Clear();
                Make(db, screenWidth, screenHeight, modal);
            }
            UiItems.AddAll(into, _items);
        }

        /// <param name="modal">A P15 modal window is open (AD-65): every button is disabled.</param>
        private void Make(ContentDb db, int w, int h, bool modal)
        {
            IReadOnlyDictionary<string, Rect> r = UiLayout.Starter(w, h);
            _items.Add(UiItems.Panel(UiNames.ScreenStarter, r[UiNames.ScreenStarter], null, UiStyles.Backdrop));
            _items.Add(UiItems.Label(UiNames.StarterHeading, r[UiNames.StarterHeading], HeadingText, UiStyles.SubHeading));
            int count = db != null ? Mathf.Min(3, db.Starters.Count) : 0;
            bool confirming = _flow.ConfirmingNewRun;
            bool free = !confirming && !modal;
            int portrait = UiLayout.Px(96, w, h), top = UiLayout.Px(18, w, h), nameH = UiLayout.Px(36, w, h), gap = UiLayout.Px(8, w, h);
            for (int i = 0; i < count; i++)
            {
                SpeciesDef s = db.Starters[i];
                Rect card = r[UiNames.StarterCard(i)];
                Rect button = r[UiNames.BtnStarter(i)];
                _items.Add(UiItems.Panel(UiNames.StarterCard(i), card, null, UiStyles.Sheet));
                var pic = new Rect(card.x + (card.width - portrait) / 2f, card.y + top, portrait, portrait);
                _items.Add(UiItems.Panel(null, pic, null, UiStyles.CardEmpty));
                _items.Add(UiItems.Icon(null, pic, SpriteKeys.Creature(s.Id)));
                var name = new Rect(card.x, pic.yMax + gap, card.width, nameH);
                _items.Add(UiItems.Label(UiNames.StarterName(i), name, s.Name, UiStyles.SubHeading));
                var info = new Rect(card.x + gap, name.yMax, card.width - 2 * gap, Mathf.Max(1f, button.y - gap - name.yMax));
                _items.Add(UiItems.Label(UiNames.StarterInfo(i), info, ScreenTexts.StarterInfo(db, s), UiStyles.Centered));
                string id = s.Id;
                _items.Add(UiItems.Button(UiNames.BtnStarter(i), button, ChooseText, UiStyles.Primary, () => _flow.StartRun(id), free).WithSound(UiSounds.Select));
            }
            _items.Add(UiItems.Button(UiNames.BtnStarterBack, r[UiNames.BtnStarterBack], BackText, UiStyles.Default, _flow.ShowTitle, free));
            if (!confirming) return;
            string pending = db != null && _flow.PendingStarterId != null ? ScreenTexts.SpeciesName(db, _flow.PendingStarterId) : null;
            string text = pending != null ? ConfirmText + "\n(" + pending + "와(과) 새로 시작)" : ConfirmText;
            _items.Add(UiItems.Panel(UiNames.ModalNewRun, r[UiNames.ModalNewRun], text, UiStyles.Modal));
            _items.Add(UiItems.Button(UiNames.BtnNewRunOk, r[UiNames.BtnNewRunOk], ConfirmOkText, UiStyles.Primary, () => _flow.ConfirmNewRun(true), !modal).WithSound(UiSounds.Confirm));
            _items.Add(UiItems.Button(UiNames.BtnNewRunCancel, r[UiNames.BtnNewRunCancel], ConfirmCancelText, UiStyles.Default, () => _flow.ConfirmNewRun(false), !modal).WithSound(UiSounds.Close));
        }
    }
}
