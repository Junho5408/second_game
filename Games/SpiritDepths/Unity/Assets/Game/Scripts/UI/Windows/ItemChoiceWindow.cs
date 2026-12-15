using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The item target choice (F-026 아이템 대상 선택 창, R-022, AC-04, <see cref="WindowId.ItemChoice"/>, IC-18
    /// <c>modal-item-choice</c>; rows <c>choice-1..n</c>). It is open exactly while the run waits for it
    /// (<c>SessionState.AwaitingItemChoice</c> with <c>World.Pending.Item</c>) on the game screen — so it opens by itself after
    /// a charm is read and again right after loading a save that waits for it; <see cref="Open"/>/<see cref="Close"/> change
    /// nothing. Title "&lt;부적 이름&gt;: 누구에게?" (members) or "무엇을 감정할까요?" (item kinds); candidates "name Lv n" /
    /// "shown kind name ×count". A number key, arrows + Enter or a click → <c>ChooseItemTarget</c>. Esc does not close it: it
    /// shows "골라야 해요" (no cancel). Modal, order 450.
    /// </summary>
    public sealed class ItemChoiceWindow : WindowBase
    {
        public const string PanelName = "modal-item-choice";
        public const string HintName = "choice-hint";

        private int _selected;
        private bool _warned;
        private object _pending;

        public ItemChoiceWindow(WindowContext ctx) : base(ctx)
        {
        }

        public static string RowName(int number) => "choice-" + WindowTexts.Num(number);

        public override WindowId Id => WindowId.ItemChoice;

        public override int Order => 450;

        public override bool IsOpen => Pending != null && Ctx.ChoiceAllowed;   // opens after its step's playback (IC-21a, P-22)

        /// <summary>The pending choice shown, or null.</summary>
        public ItemChoice Pending
        {
            get
            {
                GameSession s = Ctx.Session;
                if (s == null || !Ctx.OnGameScreen || s.State != SessionState.AwaitingItemChoice) return null;
                return s.World.Pending.Item;
            }
        }

        /// <summary>"골라야 해요" is shown (Esc was pressed).</summary>
        public bool MustChooseShown => _warned;

        protected override bool AlwaysRebuild => !ReferenceEquals(_pending, Pending);

        /// <summary>The run's state opens it; Open is ignored.</summary>
        protected override bool CanOpen(object arg) => false;

        protected override bool HandleWindowInput(InputFrame f)
        {
            ItemChoice p = Pending;
            if (p == null) return false;
            Sync(p);
            if (f.Pressed.Has(GameKey.Escape))
            {
                _warned = true;
                Changed();
                return true;
            }
            int n = NumberKey(f);
            if (n > 0)
            {
                if (n <= p.Candidates.Count) Choose(n);
                return true;
            }
            if (ConfirmKey(f))
            {
                Choose(_selected + 1);
                return true;
            }
            int next = MoveSelection(f, _selected, p.Candidates.Count);
            if (next != _selected)
            {
                _selected = next;
                Changed();
            }
            return true;
        }

        /// <summary>Candidate <paramref name="number"/> (1-based) → <c>ChooseItemTarget</c>.</summary>
        public void Choose(int number)
        {
            ItemChoice p = Pending;
            if (p == null || number < 1 || number > p.Candidates.Count) return;
            Ctx.Submit(Command.ChooseItemTarget(p.Candidates[number - 1]));
            Changed();
        }

        /// <summary>A new pending choice resets the selection and the "골라야 해요" line.</summary>
        private void Sync(ItemChoice p)
        {
            if (ReferenceEquals(_pending, p)) return;
            _pending = p;
            _selected = 0;
            _warned = false;
            Changed();
        }

        /// <summary>One candidate's line: a member "name Lv n", an item kind "shown name ×count in the bag".</summary>
        public static string CandidateText(World w, ChoiceRef c)
        {
            if (c.Kind == ChoiceKind.Creature)
            {
                Creature m = w.Get(c.CreatureId);
                return m != null ? WindowTexts.CreatureName(m) + " Lv " + WindowTexts.Num(m.Level) : "?";
            }
            return WindowTexts.ItemName(w, c.ItemId) + " ×" + WindowTexts.Num(w.Bag.Count(c.ItemId));
        }

        /// <summary>The title of a pending choice (F-026 wording).</summary>
        public static string TitleOf(World w, ItemChoice p)
        {
            bool members = p.Candidates.Count == 0 || p.Candidates[0].Kind == ChoiceKind.Creature;
            return members ? WindowTexts.ItemName(w, p.ItemId) + WindowTexts.ChoiceWho : WindowTexts.ChoiceIdentify;
        }

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            ItemChoice p = Pending;
            if (p == null) return;
            Sync(p);
            World world = Ctx.World;
            WindowLayout.ListRects r = WindowLayout.List(w, h, p.Candidates.Count, 0, 520);
            items.Add(UiItems.Panel(PanelName, r.Panel, null, UiStyles.Modal));
            items.Add(UiItems.Label(null, r.Title, TitleOf(world, p), UiStyles.SubHeading));
            for (int i = 0; i < p.Candidates.Count; i++)
            {
                int number = i + 1;
                items.Add(UiItems.Button(RowName(number), r.Rows[i], WindowTexts.Num(number) + "  " + CandidateText(world, p.Candidates[i]),
                    i == _selected ? UiStyles.Primary : UiStyles.Default, () => Choose(number), enabled).WithSound(UiSounds.Soft));
            }
            items.Add(UiItems.Label(HintName, r.Hint, _warned ? WindowTexts.MustChoose : WindowTexts.ChoiceHint,
                _warned ? UiStyles.Warning : UiStyles.Subtle));
        }
    }
}
