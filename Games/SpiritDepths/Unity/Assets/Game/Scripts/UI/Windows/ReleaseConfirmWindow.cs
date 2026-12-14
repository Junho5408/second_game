using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// "보내기" confirm (F-026 보내기 확인 창, AC-06, <see cref="WindowId.ReleaseConfirm"/>, IC-18 <c>modal-release</c>):
    /// "&lt;이름&gt;을(를) 보낼까요? 되돌릴 수 없어요." with [보내기] <c>btn-release-ok</c> and [취소] <c>btn-release-cancel</c>.
    /// <see cref="Open"/>'s argument is the ally id. The first focus is [취소]; ←/→ move the focus, Enter presses the focused
    /// button (so Enter alone changes nothing). Y = 보내기 → <c>Release</c> (then the party page closes too), N and Esc = 취소
    /// (no command). Modal, order 450.
    /// </summary>
    public sealed class ReleaseConfirmWindow : WindowBase
    {
        public const string PanelName = "modal-release";
        public const string BtnOk = "btn-release-ok";
        public const string BtnCancel = "btn-release-cancel";

        public ReleaseConfirmWindow(WindowContext ctx) : base(ctx)
        {
        }

        public override WindowId Id => WindowId.ReleaseConfirm;

        public override int Order => 450;

        public override bool Visible => base.Visible && Ctx.World != null;

        public int AllyId { get; private set; }

        /// <summary>True when [보내기] has the focus (first focus: [취소]).</summary>
        public bool FocusOnOk { get; private set; }

        protected override bool CanOpen(object arg)
        {
            if (!base.CanOpen(arg) || !(arg is int id)) return false;
            Creature c = Ctx.World.Get(id);
            return c != null && c.Side == Side.Ally;
        }

        protected override void OnOpen(object arg)
        {
            AllyId = (int)arg;
            FocusOnOk = false;
        }

        protected override bool HandleWindowInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (f.Pressed.Has(GameKey.Y)) Confirm();
            else if (f.Pressed.Has(GameKey.N) || f.Pressed.Has(GameKey.Escape)) Cancel();
            else if (ConfirmKey(f))
            {
                if (FocusOnOk) Confirm();
                else Cancel();
            }
            else if (Left(f) || Right(f) || f.Pressed.Has(GameKey.Tab))
            {
                FocusOnOk = !FocusOnOk;
                Changed();
            }
            return true;
        }

        /// <summary>보내기: <c>Release(ally)</c>, closes this and the party window.</summary>
        public void Confirm()
        {
            int id = AllyId;
            Close();
            Ctx.Party?.Close();
            Ctx.Submit(Command.Release(id));
        }

        /// <summary>취소: no command; the party page stays.</summary>
        public void Cancel() => Close();

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            Creature c = Ctx.World.Get(AllyId);
            string name = c != null ? WindowTexts.CreatureName(c) : "?";
            WindowLayout.ListRects r = WindowLayout.List(w, h, 1, 0, 560);
            items.Add(UiItems.Panel(PanelName, r.Panel, null, UiStyles.Modal));
            items.Add(UiItems.Label(null, r.Title, WindowTexts.ReleaseQuestion(name), UiStyles.SubHeading));
            WindowLayout.SplitTwo(r.Rows[0], WindowLayout.Px(16, w, h), out Rect ok, out Rect cancel);
            items.Add(UiItems.Button(BtnOk, ok, WindowTexts.ReleaseOk, FocusOnOk ? UiStyles.Primary : UiStyles.Default, Confirm, enabled));
            items.Add(UiItems.Button(BtnCancel, cancel, WindowTexts.ReleaseCancel, FocusOnOk ? UiStyles.Default : UiStyles.Primary, Cancel, enabled));
            items.Add(UiItems.Label(null, r.Hint, "Y 보내기 · N·Esc 취소 · Enter: 초점 버튼", UiStyles.Subtle));
        }
    }
}
