using System.Collections.Generic;
using System.Text;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The learn choice (F-026 기술 배우기 창, R-013, AC-05, <see cref="WindowId.LearnChoice"/>, IC-18 <c>modal-learn</c>; rows
    /// <c>learn-1..3</c>, <c>learn-skip</c>). Open exactly while the run waits for it (<c>SessionState.AwaitingLearnChoice</c>,
    /// <c>Pending.CurrentLearn</c>) on the game screen — it opens by itself. Shows the new move and the three current moves
    /// (name · element · power · range · cooldown · effects). 1·2·3 = forget that slot and learn → <c>LearnChoice(member, slot)</c>;
    /// 4 or N = "배우지 않기" → <c>LearnChoice(member, LearnSkip)</c>; clicks do the same. Esc does not close it (one line
    /// of guidance). Modal, order 450.
    /// </summary>
    public sealed class LearnChoiceWindow : WindowBase
    {
        public const string PanelName = "modal-learn";
        public const string BtnSkip = "learn-skip";
        public const string HintName = "learn-hint";

        private bool _warned;
        private object _pending;

        public LearnChoiceWindow(WindowContext ctx) : base(ctx)
        {
        }

        public static string RowName(int slot) => "learn-" + WindowTexts.Num(slot);

        public override WindowId Id => WindowId.LearnChoice;

        public override int Order => 450;

        public override bool IsOpen => Pending != null && Ctx.ChoiceAllowed;   // opens after its step's playback (IC-21a, P-22)

        /// <summary>The learn request shown, or null.</summary>
        public LearnRequest Pending
        {
            get
            {
                GameSession s = Ctx.Session;
                if (s == null || !Ctx.OnGameScreen || s.State != SessionState.AwaitingLearnChoice) return null;
                return s.World.Pending.CurrentLearn;
            }
        }

        public bool MustChooseShown => _warned;

        protected override bool AlwaysRebuild => !ReferenceEquals(_pending, Pending);

        protected override bool CanOpen(object arg) => false;

        protected override bool HandleWindowInput(InputFrame f)
        {
            LearnRequest p = Pending;
            if (p == null) return false;
            Sync(p);
            if (f.Pressed.Has(GameKey.Escape))
            {
                _warned = true;
                Changed();
                return true;
            }
            if (f.Pressed.Has(GameKey.Alpha4) || f.Pressed.Has(GameKey.N)) Choose(Command.LearnSkip);
            else if (f.Pressed.Has(GameKey.Alpha1)) Choose(1);
            else if (f.Pressed.Has(GameKey.Alpha2)) Choose(2);
            else if (f.Pressed.Has(GameKey.Alpha3)) Choose(3);
            return true;
        }

        /// <summary>Slot 1..3 = forget it and learn; <see cref="Command.LearnSkip"/> (0) = do not learn.</summary>
        public void Choose(int slotOrSkip)
        {
            LearnRequest p = Pending;
            if (p == null) return;
            Ctx.Submit(Command.LearnChoice(p.MemberId, slotOrSkip));
            Changed();
        }

        private void Sync(LearnRequest p)
        {
            if (ReferenceEquals(_pending, p)) return;
            _pending = p;
            _warned = false;
            Changed();
        }

        /// <summary>"이름 · 속성 · 위력 n · 거리 n · 재사용 n턴 · 효과" of a move (F-026 기술 배우기 창 columns).</summary>
        public static string MoveLine(ContentDb db, string moveId)
        {
            IReadOnlyList<string> cols = MoveColumns(db, moveId);
            return cols.Count == 0 ? "—" : string.Join(" · ", cols);
        }

        /// <summary>
        /// The F-026 columns of a move, in order: name, element name (when known), "위력 n", "거리 n", "재사용 n턴", then one text per
        /// effect ("그을음 30%", "자신 강화", "회복 30%", …). Unknown move → empty. Shared by <see cref="MoveLine"/> and the HUD skill info
        /// panel (F-027 6 "기술 배우기 창과 같은 항목", review 067 F-2).
        /// </summary>
        public static IReadOnlyList<string> MoveColumns(ContentDb db, string moveId)
        {
            var cols = new List<string>();
            if (moveId == null || db == null || !db.TryGetMove(moveId, out MoveDef m)) return cols;
            cols.Add(m.Name);
            if (db.TryGetElement(m.ElementId, out ElementDef e)) cols.Add(e.Name);
            cols.Add("위력 " + WindowTexts.Num(m.Power));
            cols.Add("거리 " + WindowTexts.Num(m.Range));
            cols.Add("재사용 " + WindowTexts.Num(m.Cooldown) + "턴");
            for (int i = 0; i < m.Effects.Count; i++) cols.Add(EffectText(db, m.Effects[i]));
            return cols;
        }

        private static string EffectText(ContentDb db, MoveEffectDef fx)
        {
            string status = fx.StatusId != null && db.TryGetStatus(fx.StatusId, out StatusDef sd) ? sd.Name : fx.StatusId;
            string chance = fx.ChancePct.HasValue ? " " + WindowTexts.Num(fx.ChancePct.Value) + "%" : string.Empty;
            switch (fx.Type)
            {
                case "status": return status + chance;
                case "selfStatus": return "자신 " + status + chance;
                case "healPct": return "회복 " + WindowTexts.Num(fx.Pct) + "%";
                case "drain": return "흡수 " + WindowTexts.Num(fx.Pct) + "%";
                case "summon": return "부르기";
                default: return fx.Type;
            }
        }

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            LearnRequest p = Pending;
            if (p == null) return;
            Sync(p);
            World world = Ctx.World;
            Creature member = world.Get(p.MemberId);
            string name = member != null ? WindowTexts.CreatureName(member) : "?";
            WindowLayout.ListRects r = WindowLayout.List(w, h, 4, 2, 760);
            items.Add(UiItems.Panel(PanelName, r.Panel, null, UiStyles.Modal));
            items.Add(UiItems.Label(null, r.Title, WindowTexts.IGa(name) + " 새 기술을 배우려 해요", UiStyles.SubHeading));
            items.Add(UiItems.Label(null, r.Desc, "새 기술: " + MoveLine(world.Content, p.MoveId), UiStyles.Body));
            for (int slot = 1; slot <= 3; slot++)
            {
                string current = member != null && slot <= member.MoveSlots.Count ? member.MoveSlots[slot - 1] : null;
                int s = slot;
                items.Add(UiItems.Button(RowName(slot), r.Rows[slot - 1], WindowTexts.Num(slot) + "  잊기: " + MoveLine(world.Content, current),
                    UiStyles.Default, () => Choose(s), enabled).WithSound(UiSounds.Soft));
            }
            items.Add(UiItems.Button(BtnSkip, r.Rows[3], "4  " + WindowTexts.LearnSkip + " (N)", UiStyles.Default, () => Choose(Command.LearnSkip), enabled).WithSound(UiSounds.Soft));
            items.Add(UiItems.Label(HintName, r.Hint, _warned ? WindowTexts.LearnMustChoose : WindowTexts.LearnHint,
                _warned ? UiStyles.Warning : UiStyles.Subtle));
        }
    }
}
