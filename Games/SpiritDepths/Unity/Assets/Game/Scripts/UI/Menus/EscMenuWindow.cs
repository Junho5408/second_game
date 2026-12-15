using System;
using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The Esc menu (F-026 Esc 메뉴, AC-07, <see cref="WindowId.EscMenu"/>, IC-18 <c>menu-esc</c>): 계속하기
    /// <c>btn-esc-continue</c> / 설정 <c>btn-esc-settings</c> / 저장하고 타이틀로 <c>btn-esc-title</c> / 저장하고 끄기
    /// <c>btn-esc-quit</c>, in that order. Opened by Esc or the HUD "메뉴" button — never while a choice window waits (the run's
    /// pending learn / item choice: those modals take Esc themselves). 1~4, arrows + Enter or a click pick; Esc closes.
    /// <list type="bullet">
    /// <item>저장하고 타이틀로 (P-27, 062): the save on the pressed frame (<c>GameHost.SaveNow</c>), the "저장했어요" toast above the fader
    /// (<c>TransitionDirector.ShowSaveToast</c>), the music fades out over 0.30 s, then <c>IScreenFlow.ShowTitle()</c> (fade 0.30 / 0.10 /
    /// 0.80; it also closes the run; the title's fade-in brings <c>bgm_title</c> and takes the toast away).</item>
    /// <item>저장하고 끄기 (P-27): the same save and toast, the music fades out over 0.40 s, the fader goes black over 0.40 s and then
    /// <see cref="QuitAction"/> runs once (<c>Application.Quit</c>; tests replace it). No fader → at once.</item>
    /// </list>
    /// Modal, order 400.
    /// </summary>
    public sealed class EscMenuWindow : WindowBase
    {
        public const string PanelName = "menu-esc";
        public const string BtnContinue = "btn-esc-continue";
        public const string BtnSettings = "btn-esc-settings";
        public const string BtnTitle = "btn-esc-title";
        public const string BtnQuit = "btn-esc-quit";

        private static readonly IReadOnlyList<string> Names = Array.AsReadOnly(new[] { BtnContinue, BtnSettings, BtnTitle, BtnQuit });

        private int _selected;

        public EscMenuWindow(WindowContext ctx) : base(ctx)
        {
            QuitAction = Application.Quit;
        }

        public override WindowId Id => WindowId.EscMenu;

        public override int Order => 400;

        /// <summary>Called by "저장하고 끄기" after the save (default <c>Application.Quit</c>). Never null.</summary>
        public Action QuitAction { get; set; }

        /// <summary>The four labels in order (F-026 AC-07).</summary>
        public static IReadOnlyList<string> Labels { get; } = Array.AsReadOnly(new[]
        {
            WindowTexts.EscContinue, WindowTexts.EscSettings, WindowTexts.EscSaveTitle, WindowTexts.EscSaveQuit,
        });

        /// <summary>Not while the run waits for a choice (F-026 "선택 창이 열려 있으면 Esc 메뉴는 열리지 않는다").</summary>
        protected override bool CanOpen(object arg) =>
            base.CanOpen(arg) && !Ctx.World.Pending.Any && (Ctx.ItemChoice == null || !Ctx.ItemChoice.IsOpen) &&
            (Ctx.LearnChoice == null || !Ctx.LearnChoice.IsOpen);

        protected override void OnOpen(object arg) => _selected = 0;

        protected override bool HandleWindowInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (f.Pressed.Has(GameKey.Escape))
            {
                Close();
                return true;
            }
            int n = NumberKey(f);
            if (n >= 1 && n <= Names.Count)
            {
                Choose(n);
                return true;
            }
            if (ConfirmKey(f))
            {
                Choose(_selected + 1);
                return true;
            }
            int next = MoveSelection(f, _selected, Names.Count);
            if (next != _selected)
            {
                _selected = next;
                Changed();
            }
            return true;
        }

        /// <summary>Item 1..4 (see class remarks).</summary>
        public void Choose(int number)
        {
            switch (number)
            {
                case 1:
                    Close();
                    break;
                case 2:
                    Ctx.Settings?.Open(null);
                    break;
                case 3:
                    SaveAndTitle();
                    break;
                case 4:
                    SaveAndQuit();
                    break;
            }
        }

        /// <summary>P-27: the music fade-out when going to the title / quitting (s).</summary>
        public const float TitleMusicOut = 0.30f, QuitSeconds = 0.40f;

        private void SaveAndTitle()
        {
            if (Ctx.S.Fader != null && Ctx.S.Fader.Busy) return;
            Ctx.CloseAll();
            Save();
            Ctx.S.Sound?.Music.Stop(TitleMusicOut);
            IScreenFlow flow = Ctx.S.Screens;
            if (flow != null) flow.ShowTitle();
        }

        private void SaveAndQuit()
        {
            if (Ctx.S.Fader != null && Ctx.S.Fader.Busy) return;
            Ctx.CloseAll();
            Save();
            Ctx.S.Router?.OnScreenChange();
            Ctx.S.Sound?.Music.Stop(QuitSeconds);
            Action quit = QuitAction;
            if (Ctx.S.Fader == null || !Ctx.S.Fader.FadeOut(QuitSeconds, () => quit?.Invoke())) quit?.Invoke();
        }

        private void Save()
        {
            Ctx.S.Host?.SaveNow();
            Ctx.S.Transitions?.ShowSaveToast();
        }

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            WindowLayout.ListRects r = WindowLayout.List(w, h, Names.Count, 0, 420);
            items.Add(UiItems.Panel(PanelName, r.Panel, null, UiStyles.Modal));
            items.Add(UiItems.Label(null, r.Title, WindowTexts.EscTitle, UiStyles.SubHeading));
            for (int i = 0; i < Names.Count; i++)
            {
                int number = i + 1;
                items.Add(UiItems.Button(Names[i], r.Rows[i], WindowTexts.Num(number) + "  " + Labels[i], i == _selected ? UiStyles.Primary : UiStyles.Default,
                    () => Choose(number), enabled).WithSound(UiSounds.Soft));
            }
            items.Add(UiItems.Label(null, r.Hint, "숫자 키·방향키+Enter·클릭 · Esc 닫기", UiStyles.Subtle));
        }
    }
}
