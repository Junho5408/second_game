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
    /// <item>저장하고 타이틀로: <c>IScreenFlow.ShowTitle()</c> only — it saves the run in progress and closes it (AD-45 ②, IC-18;
    /// P15 never calls SaveNow).</item>
    /// <item>저장하고 끄기: the same ShowTitle (the save), then <see cref="QuitAction"/> (<c>Application.Quit</c>; tests replace it).</item>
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

        public override bool HandleInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (f.Pressed(GameKey.Escape))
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
            if (f.Pressed(GameKey.Enter))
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
                    SaveAndTitle();
                    QuitAction?.Invoke();
                    break;
            }
        }

        private void SaveAndTitle()
        {
            Ctx.CloseAll();
            IScreenFlow flow = Ctx.S.Screens;
            if (flow != null) flow.ShowTitle();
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
                    () => Choose(number), enabled));
            }
            items.Add(UiItems.Label(null, r.Hint, "숫자 키·방향키+Enter·클릭 · Esc 닫기", UiStyles.Subtle));
        }
    }
}
