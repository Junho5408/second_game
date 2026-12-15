using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The party window (F-026 파티 창, F-009 AC-15, <see cref="WindowId.Party"/>, IC-18 <c>win-party</c>). Opened by P or a
    /// portrait click. Rows: the members (<c>party-member-0..2</c>, hero first), the mode buttons <c>btn-party-follow</c> /
    /// <c>-fight</c> / <c>-hold</c> (= F1~F3, <c>SetPartyMode</c>, time 0 — the window stays open), <c>btn-party-focus</c>
    /// (= F4: the cursor picks a wild → <c>Focus</c>). Picking a member (1~3 or click) opens its page: 정보 보기 (info panel on
    /// its cell), 매듭 풀기 (<c>Unequip</c>), 보내기 (allies only → <see cref="ReleaseConfirmWindow"/>). Esc: member page → list,
    /// list → close; P closes. Modal, order 300.
    /// </summary>
    public sealed class PartyWindow : WindowBase
    {
        public const string PanelName = "win-party";
        public const string BtnFollow = "btn-party-follow";
        public const string BtnFight = "btn-party-fight";
        public const string BtnHold = "btn-party-hold";
        public const string BtnFocus = "btn-party-focus";
        public const string BtnInfo = "btn-party-info";
        public const string BtnUnequip = "btn-party-unequip";
        public const string BtnRelease = "btn-party-release";
        public const string HintName = "party-hint";

        private string _message;

        public PartyWindow(WindowContext ctx) : base(ctx)
        {
        }

        public static string MemberName(int i) => "party-member-" + WindowTexts.Num(i);

        public override WindowId Id => WindowId.Party;

        public override int Order => 300;

        public override bool Visible => base.Visible && Ctx.World != null;

        /// <summary>The member whose page is shown; 0 = the list.</summary>
        public int MemberId { get; private set; }

        protected override void OnOpen(object arg)
        {
            MemberId = 0;
            _message = null;
        }

        protected override bool HandleWindowInput(InputFrame f)
        {
            if (!IsOpen) return false;
            if (Keys.Pressed(f, KeyAction.Party))
            {
                Close();
                return true;
            }
            if (f.Pressed.Has(GameKey.Escape))
            {
                if (MemberId != 0) ShowList();
                else Close();
                return true;
            }
            if (Keys.Pressed(f, KeyAction.ModeFollow)) SetMode(PartyMode.Follow);
            else if (Keys.Pressed(f, KeyAction.ModeFight)) SetMode(PartyMode.Fight);
            else if (Keys.Pressed(f, KeyAction.ModeHold)) SetMode(PartyMode.Hold);
            else if (Keys.Pressed(f, KeyAction.Focus)) StartFocus();
            else
            {
                int n = NumberKey(f);
                if (n > 0)
                {
                    if (MemberId == 0) SelectMember(n - 1);
                    else if (n == 1) InfoOfMember();
                    else if (n == 2) Unequip();
                    else if (n == 3) AskRelease();
                }
            }
            return true;
        }

        public void SetMode(PartyMode mode)
        {
            Report(Ctx.Submit(Command.SetPartyMode(mode)));
        }

        /// <summary>"집중": closes the window and lets the cursor pick the wild (F-024 "파티 창 '집중' → 야생 클릭").</summary>
        public void StartFocus()
        {
            Close();
            Ctx.Cursor?.BeginFocus();
        }

        /// <summary>Opens the page of party member <paramref name="index"/> (party order).</summary>
        public void SelectMember(int index)
        {
            IReadOnlyList<Creature> party = Ctx.World.PartyOrder;
            if (index < 0 || index >= party.Count) return;
            MemberId = party[index].Id;
            _message = null;
            Changed();
        }

        public void ShowList()
        {
            MemberId = 0;
            _message = null;
            Changed();
        }

        private Creature Member => MemberId != 0 ? Ctx.World?.Get(MemberId) : null;

        public void InfoOfMember()
        {
            Creature m = Member;
            if (m == null) return;
            Close();
            Ctx.Info?.Open(m.Pos);
        }

        public void Unequip()
        {
            Creature m = Member;
            if (m == null) return;
            if (m.KnotId == null)
            {
                _message = WindowTexts.NoKnot;
                Changed();
                return;
            }
            Report(Ctx.Submit(Command.Unequip(m.Id)));
        }

        public void AskRelease()
        {
            Creature m = Member;
            if (m == null) return;
            if (m.Side != Side.Ally)
            {
                _message = WindowTexts.HeroCannotLeave;
                Changed();
                return;
            }
            Ctx.Release?.Open(m.Id);
        }

        /// <summary>A rejected command keeps the window open with its reason (Core also logs it).</summary>
        private void Report(StepResult r)
        {
            _message = r != null && !r.Accepted ? Texts.Reject(r.Reject) : null;
            Changed();
        }

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            World world = Ctx.World;
            IReadOnlyList<Creature> party = world.PartyOrder;
            Creature member = Member;
            if (MemberId != 0 && member == null) MemberId = 0;   // the member left (released / fainted)
            bool page = member != null;
            int rows = page ? 3 : party.Count + 2;
            WindowLayout.ListRects r = WindowLayout.List(w, h, rows, page ? 2 : 1, 560);
            items.Add(UiItems.Panel(PanelName, r.Panel, null, UiStyles.Modal));
            if (page)
            {
                items.Add(UiItems.Label(null, r.Title, WindowTexts.MemberSummary(member), UiStyles.SubHeading));
                string knot = member.KnotId != null ? "매듭: " + WindowTexts.ItemName(world, member.KnotId) : WindowTexts.NoKnot;
                items.Add(UiItems.Label(null, r.Desc, knot, UiStyles.Body));
                items.Add(UiItems.Button(BtnInfo, r.Rows[0], "1  " + WindowTexts.MemberInfo, UiStyles.Default, InfoOfMember, enabled).WithSound(UiSounds.Soft));
                items.Add(UiItems.Button(BtnUnequip, r.Rows[1], "2  " + WindowTexts.MemberUnequip, UiStyles.Default, Unequip,
                    enabled && member.KnotId != null).WithSound(UiSounds.Soft));
                items.Add(UiItems.Button(BtnRelease, r.Rows[2], "3  " + WindowTexts.MemberRelease, UiStyles.Default, AskRelease,
                    enabled && member.Side == Side.Ally).WithSound(UiSounds.Soft));
            }
            else
            {
                items.Add(UiItems.Label(null, r.Title, WindowTexts.PartyTitle, UiStyles.SubHeading));
                items.Add(UiItems.Label(null, r.Desc, "지금 명령: " + ModeName(world.Party.Mode) + FocusLine(world), UiStyles.Body));
                for (int i = 0; i < party.Count; i++)
                {
                    Creature c = party[i];
                    string text = WindowTexts.Num(i + 1) + "  " + WindowTexts.MemberSummary(c) + (c.Side == Side.Hero ? "  · 주인공" : string.Empty);
                    int index = i;
                    items.Add(UiItems.Button(MemberName(i), r.Rows[i], text, UiStyles.Default, () => SelectMember(index), enabled).WithSound(UiSounds.Soft));
                }
                Rect modes = r.Rows[party.Count];
                int gap = WindowLayout.Px(6, w, h);
                float bw = (modes.width - 2 * gap) / 3f;
                PartyMode mode = world.Party.Mode;
                items.Add(UiItems.Button(BtnFollow, new Rect(modes.x, modes.y, bw, modes.height), WindowTexts.ModeFollow,
                    mode == PartyMode.Follow ? UiStyles.Primary : UiStyles.Default, () => SetMode(PartyMode.Follow), enabled).WithSound(UiSounds.Soft));
                items.Add(UiItems.Button(BtnFight, new Rect(modes.x + bw + gap, modes.y, bw, modes.height), WindowTexts.ModeFight,
                    mode == PartyMode.Fight ? UiStyles.Primary : UiStyles.Default, () => SetMode(PartyMode.Fight), enabled).WithSound(UiSounds.Soft));
                items.Add(UiItems.Button(BtnHold, new Rect(modes.x + 2 * (bw + gap), modes.y, bw, modes.height), WindowTexts.ModeHold,
                    mode == PartyMode.Hold ? UiStyles.Primary : UiStyles.Default, () => SetMode(PartyMode.Hold), enabled).WithSound(UiSounds.Soft));
                items.Add(UiItems.Button(BtnFocus, r.Rows[party.Count + 1], WindowTexts.FocusText, UiStyles.Default, StartFocus, enabled).WithSound(UiSounds.Soft));
            }
            items.Add(UiItems.Label(HintName, r.Hint, _message ?? WindowTexts.PartyHint, _message != null ? UiStyles.Warning : UiStyles.Subtle));
        }

        private static string ModeName(PartyMode m) =>
            m == PartyMode.Fight ? "싸워" : m == PartyMode.Hold ? "기다려" : "따라와";

        private static string FocusLine(World w)
        {
            int? id = w.Party.FocusId;
            Creature c = id.HasValue ? w.Get(id.Value) : null;
            return c != null ? " · 집중: " + WindowTexts.CreatureName(c) : string.Empty;
        }
    }
}
