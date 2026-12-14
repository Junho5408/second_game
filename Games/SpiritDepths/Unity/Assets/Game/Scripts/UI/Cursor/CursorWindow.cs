using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>What the cursor is choosing.</summary>
    public enum CursorMode
    {
        /// <summary>Not choosing: the window only listens for the move keys 1~3 (see <see cref="CursorWindow"/>).</summary>
        None,
        /// <summary>A move's target (F-022).</summary>
        Aim,
        /// <summary>Where to throw a bag item (F-026 던지기 커서).</summary>
        Throw,
        /// <summary>Which neighbour gets the ribbon (F-026 AC-08, two or more).</summary>
        Ribbon,
        /// <summary>A cell to inspect (F-020 X + Enter).</summary>
        Info,
        /// <summary>The wild to focus (party window "집중", F-024 F4).</summary>
        Focus,
    }

    /// <summary>
    /// The board cursor (F-022 자동 조준, F-026 던지기 커서·리본 대상, F-020 X 커서, <see cref="WindowId.Cursor"/>; hint line
    /// <c>cursor-hint</c> — P15 addition). Order 350.
    /// <para><b>Move keys</b>: P12's <c>InputMapper</c> maps 1~3 straight to <c>UseMove(slot)</c> without a target, but F-022 wants
    /// "1 → aim, 1 again → use". So while a run waits for a command on the game screen this window counts as open (not modal,
    /// not visible) and takes a 1~3 key whose move needs a target (melee, bolt, beam, ally, burst): it starts aiming instead. A
    /// self / summon move, an empty slot and a move on cooldown are left to the mapper (self → used at once; the others →
    /// rejected with the reason, F-022 "재사용 대기 중 키(거부 + 남은 턴 표시)"). Reported as a contract addition.</para>
    /// <para><b>Choosing</b> (modal; keys through <c>Services.Keys</c>, IC-21a R-7): the NextTarget key (default Tab) = next
    /// candidate (wrapping), the eight move actions' keys and keypad 1–9 move the cursor one cell, Enter / keypad Enter / the same
    /// skill key / a left click on a cell confirm, Esc or a right click cancels (nothing sent, time unchanged), the Focus key
    /// (default F4) focuses the wild under the cursor (time 0). Idle, the skill keys start aiming only at the input-ready moment
    /// (<see cref="TrySkill"/> is the router's path for buffered keys and the HUD skill buttons — 058). Start cell and candidates from Core <c>Targeting</c> (only what the party knows — DECISIONS
    /// 2026-12-06): <c>ForMove</c> (default target, else the red fallback), <c>ForThrow</c> (else the hero's cell),
    /// <c>ForRibbon</c>. A cell that is not valid is drawn red (<see cref="Valid"/>).</para>
    /// <list type="bullet">
    /// <item>Aim → <c>UseMove(slot, cell)</c> (burst: <c>UseMove(slot)</c>); an invalid cell is still sent — Core rejects it (NoTarget)
    /// with the log reason, the cursor stays.</item>
    /// <item>Throw → preview = <c>Targeting.ThrowPath</c> (flight and landing cell) + the 3×3 outline around the landing cell for
    /// every dew (same outline for every kind — no leak). Confirm sends <c>Throw(slot, cell)</c>; out of range / unseen cells are
    /// red and Core rejects them (InvalidItemTarget, time unchanged, the reason in the hint line).</item>
    /// <item>Ribbon → <c>UseItem(slot, the wild under the cursor)</c>; Info → the info panel on the cell; Focus → <c>Focus(wild)</c>.</item>
    /// </list>
    /// An accepted command ends the cursor; a rejected one keeps it with the reason.
    /// <para><b>Ending a choice</b> (review 046 W2-1, SPIRITDEPTHS-047): every choice — X (<see cref="WindowHost.Open"/>), a move
    /// key, the HUD move button or a <c>Begin…</c> call — marks the window <c>Opened</c>, and <see cref="Cancel"/> clears it. So
    /// <c>WindowHost.Close(WindowId.Cursor)</c> ends the current choice however it started and whatever came before (idle → no
    /// effect); <see cref="Cancel"/> and <c>WindowContext.CloseAll()</c> do the same. None of them changes <see cref="IsOpen"/>
    /// (the idle listener stays).</para>
    /// </summary>
    public sealed class CursorWindow : WindowBase
    {
        public const string HintName = "cursor-hint";

        private readonly CursorMarks _marks;
        private List<Pos> _candidates = new List<Pos>();
        private int _index;
        private IReadOnlyList<Pos> _path = new List<Pos>().AsReadOnly();
        private List<Pos> _area = new List<Pos>();
        private string _message;
        private int _marksVersion = -1, _version;

        public CursorWindow(WindowContext ctx) : base(ctx)
        {
            _marks = new CursorMarks(ctx.S);
        }

        public override WindowId Id => WindowId.Cursor;

        public override int Order => 350;

        public CursorMode Mode { get; private set; }

        /// <summary>
        /// Listening for 1~3 (idle) or choosing — only while the run waits for a plain command on the game screen (a learn /
        /// item choice, Travel/Rest or the end of the run takes the cursor out of the input order and hides it).
        /// </summary>
        public override bool IsOpen => Ctx.AwaitingCommand;

        public override bool IsModal => Mode != CursorMode.None;

        /// <summary>067: the aiming cursor takes board clicks — no outside-click Esc, no scrim (P-51 is for windows).</summary>
        protected override bool OutsideClickIsEsc => false;

        protected override bool DimsBehind => false;

        public override bool Visible => Mode != CursorMode.None && Ctx.AwaitingCommand;

        /// <summary>Aim: move slot 1..3; Throw / Ribbon: bag slot; otherwise −1.</summary>
        public int Slot { get; private set; } = -1;

        public Pos Cell { get; private set; }

        /// <summary>The cursor cell is a valid target (else drawn red).</summary>
        public bool Valid { get; private set; }

        /// <summary>Candidate cells in Tab order (the default first).</summary>
        public IReadOnlyList<Pos> Candidates => _candidates;

        /// <summary>Throw preview: cells flown over; bolt / beam aim: Core <c>Targeting.KnownLine</c> (AD-63); empty otherwise.</summary>
        public IReadOnlyList<Pos> Path => _path;

        /// <summary>Throw preview: the landing cell.</summary>
        public Pos Landing { get; private set; }

        /// <summary>Throw preview of a dew: the 3×3 outline cells around the landing cell (empty otherwise).</summary>
        public IReadOnlyList<Pos> Area => _area;

        /// <summary>The red line (a rejection or "nothing to hit"), or null.</summary>
        public string Message => _message;

        /// <summary>Board marks shown now (tests).</summary>
        public int MarksShown => _marks.Shown;

        /// <summary>X key (InputMapper → Open): the info cursor on the hero.</summary>
        protected override bool CanOpen(object arg) => Ctx.AwaitingCommand && Ctx.World.Hero != null;

        protected override void OnOpen(object arg) => Begin(CursorMode.Info, -1);

        protected override void OnClose() => Cancel();

        // ------------------------------------------------------------------ starting

        /// <summary>Aims move slot 1..3 (F-022). False (nothing changes) when the move needs no aim or cannot be used now.
        /// <paramref name="preferredId"/> (059, F-028 "조준·집중과 같은 대상"): when that creature is one of the move's candidates
        /// (<c>Targeting.ForMove</c>) it is the first target, else the F-022 default (<c>Ordered[0]</c>).</summary>
        public bool BeginAim(int slot, int? preferredId = null)
        {
            World w = Ctx.World;
            if (!Ctx.AwaitingCommand || w?.Hero == null || !NeedsAim(w, slot)) return false;
            Begin(CursorMode.Aim, slot, preferredId);
            return true;
        }

        public void BeginThrow(int bagSlot)
        {
            if (HasItem(bagSlot)) Begin(CursorMode.Throw, bagSlot);
        }

        public void BeginRibbon(int bagSlot)
        {
            if (HasItem(bagSlot)) Begin(CursorMode.Ribbon, bagSlot);
        }

        private bool HasItem(int bagSlot) =>
            Ctx.AwaitingCommand && Ctx.World?.Hero != null && bagSlot >= 0 && bagSlot < Bag.Slots && Ctx.World.Bag[bagSlot] != null;

        /// <summary>
        /// The focus cursor (party window 집중, F-009). <paramref name="preferredId"/> (059, F-028): a visible wild with that id is the
        /// first candidate; otherwise (null, not visible) the hero's last target as before.
        /// </summary>
        public void BeginFocus(int? preferredId = null)
        {
            if (Ctx.AwaitingCommand && Ctx.World?.Hero != null) Begin(CursorMode.Focus, -1, preferredId);
        }

        /// <summary>The move in <paramref name="slot"/> is targeted (melee, bolt, beam, ally, burst) and ready now.</summary>
        public static bool NeedsAim(World w, int slot)
        {
            Creature hero = w.Hero;
            if (hero == null || slot < 1 || slot > hero.MoveSlots.Count) return false;
            string id = hero.MoveSlots[slot - 1];
            if (id == null || !w.Content.TryGetMove(id, out MoveDef m)) return false;
            if (w.Now < hero.CooldownReadyAt(id)) return false;
            return m.Shape != MoveShape.Self && m.Shape != MoveShape.Summon;
        }

        private void Begin(CursorMode mode, int slot, int? preferredId = null)
        {
            World w = Ctx.World;
            Mode = mode;
            Opened = true;   // W2-1: Close(WindowId.Cursor) ends any choice (class remarks)
            Slot = slot;
            _message = null;
            _candidates = new List<Pos>();
            _index = 0;
            Pos start = w.Hero.Pos;
            TargetList list = null;
            switch (mode)
            {
                case CursorMode.Aim: list = Targeting.ForMove(w, slot); break;
                case CursorMode.Throw: list = Targeting.ForThrow(w); break;
                case CursorMode.Ribbon: list = Targeting.ForRibbon(w); break;
                case CursorMode.Focus:
                {
                    List<Creature> wilds = VisibleWilds(w);
                    int? first = preferredId.HasValue && wilds.Exists(c => c.Id == preferredId.Value) ? preferredId : w.LastHeroTargetId;
                    for (int i = 0; i < wilds.Count; i++)
                    {
                        if (first.HasValue && wilds[i].Id == first.Value) _candidates.Insert(0, wilds[i].Pos);
                        else _candidates.Add(wilds[i].Pos);
                    }
                    break;
                }
            }
            if (list != null)
            {
                for (int i = 0; i < list.Ordered.Count; i++)
                {
                    // 059: the preferred target (the attack target) first when it is a candidate of this list.
                    if (preferredId.HasValue && list.Ordered[i].CreatureId == preferredId.Value) _candidates.Insert(0, list.Ordered[i].Cell);
                    else _candidates.Add(list.Ordered[i].Cell);
                }
                if (list.Ordered.Count == 0 && list.Fallback.HasValue) start = list.Fallback.Value;
            }
            if (_candidates.Count > 0) start = _candidates[0];
            if (mode == CursorMode.Aim && _candidates.Count == 0 && !(list != null && list.AreaOnly)) _message = WindowTexts.CursorNoCandidate;
            Ctx.Info?.Close();
            MoveTo(start);
        }

        /// <summary>Ends choosing without a command (and clears <c>Opened</c> — review 046 W2-1, class remarks).</summary>
        public void Cancel()
        {
            if (Mode == CursorMode.None) return;
            Mode = CursorMode.None;
            Opened = false;
            Slot = -1;
            _message = null;
            _candidates = new List<Pos>();
            _path = new List<Pos>().AsReadOnly();
            _area = new List<Pos>();
            _marks.Hide();
            Changed();
            _version++;
        }

        // ------------------------------------------------------------------ input

        protected override bool HandleWindowInput(InputFrame f)
        {
            KeyMap keys = Keys;
            if (Mode == CursorMode.None)
            {
                // Idle: only a skill key, only at the input-ready moment (IC-21a, review 057 R-13 — during playback the key goes on to
                // the router's buffer), and never under another modal window (bag, party: their own number keys).
                if (Ctx.S.Windows != null && Ctx.S.Windows.AnyModalOpen) return false;
                if (Ctx.S.Player != null && !Ctx.S.Player.InputReady) return false;
                for (int slot = 1; slot <= 3; slot++)
                {
                    if (keys.Pressed(f, SkillAction(slot))) return BeginAim(slot, PreferredTarget());   // not targeted → false: the router sends it
                }
                return false;
            }
            if (f.Pressed.Has(GameKey.Escape))
            {
                Cancel();
                return true;
            }
            if (Mode == CursorMode.Aim)
            {
                for (int slot = 1; slot <= 3; slot++)
                {
                    if (!keys.Pressed(f, SkillAction(slot))) continue;
                    if (slot == Slot) Confirm();
                    else
                    {
                        Cancel();
                        if (!BeginAim(slot, PreferredTarget())) return false;   // a self move: the router sends it
                    }
                    return true;
                }
            }
            if (f.RightClick)
            {
                Cancel();
                return true;
            }
            if (f.ClickCell.HasValue)
            {
                MoveTo(f.ClickCell.Value);
                Confirm();
                return true;
            }
            if (keys.Pressed(f, KeyAction.NextTarget))
            {
                NextCandidate();
                return true;
            }
            if (keys.Pressed(f, KeyAction.Focus))
            {
                FocusUnderCursor(false);
                return true;
            }
            if (ConfirmKey(f))
            {
                Confirm();
                return true;
            }
            Dir? d = InputMapper.DirectionOf(f, keys);
            if (d.HasValue) MoveTo(Cell.Step(d.Value));
            return true;   // modal while choosing
        }

        /// <summary>The router's attack target now (F-028 "조준·집중과 같은 대상", 059); no router → null.</summary>
        private int? PreferredTarget()
        {
            InputRouter router = Ctx.S.Router;
            if (router == null) return null;
            router.Target.Refresh(Ctx.World);
            return router.Target.Id;
        }

        /// <summary>The key action of move slot 1..3.</summary>
        public static KeyAction SkillAction(int slot) => slot == 1 ? KeyAction.Skill1 : slot == 2 ? KeyAction.Skill2 : KeyAction.Skill3;

        /// <summary>
        /// A skill key or skill button at the input-ready moment (IC-21d <c>Execute</c>, AD-60 ①): a targeted move starts aiming (true);
        /// a self / summon move is sent at once through <see cref="WindowContext.Submit"/> (true when accepted; a rejection shows its
        /// reason line, false). Not awaiting a command → false. <paramref name="preferredId"/> is the attack target (059, see
        /// <see cref="BeginAim"/>).
        /// </summary>
        public bool TrySkill(int slot, int? preferredId = null)
        {
            World w = Ctx.World;
            if (!Ctx.AwaitingCommand || w?.Hero == null) return false;
            if (NeedsAim(w, slot))
            {
                Begin(CursorMode.Aim, slot, preferredId);
                return true;
            }
            StepResult r = Ctx.Submit(Command.UseMove(slot));
            return r != null && r.Accepted;
        }

        /// <summary>Tab: the next candidate (wraps).</summary>
        public void NextCandidate()
        {
            if (_candidates.Count == 0) return;
            _index = (_index + 1) % _candidates.Count;
            MoveTo(_candidates[_index]);
        }

        /// <summary>Puts the cursor on <paramref name="cell"/> (clamped to the map) and recomputes validity and preview.</summary>
        public void MoveTo(Pos cell)
        {
            World w = Ctx.World;
            if (w?.Floor == null || Mode == CursorMode.None) return;
            int x = Mathf.Clamp(cell.X, 0, w.Floor.Grid.Width - 1), y = Mathf.Clamp(cell.Y, 0, w.Floor.Grid.Height - 1);
            Cell = new Pos(x, y);
            int at = _candidates.IndexOf(Cell);
            if (at >= 0) _index = at;
            Evaluate(w);
            Changed();
            _version++;
        }

        private void Evaluate(World w)
        {
            Creature hero = w.Hero;
            _path = new List<Pos>().AsReadOnly();
            _area = new List<Pos>();
            Landing = Cell;
            switch (Mode)
            {
                case CursorMode.Aim:
                {
                    MoveDef m = w.Content.Move(hero.MoveSlots[Slot - 1]);
                    Valid = m.Shape == MoveShape.Burst || _candidates.Contains(Cell);
                    if (m.Shape == MoveShape.Burst) _area = BurstArea(w, hero, m);
                    else if (m.Shape == MoveShape.Bolt || m.Shape == MoveShape.Beam) _path = Targeting.KnownLine(w, m, Cell);
                    break;
                }
                case CursorMode.Throw:
                {
                    int d = Pos.Chebyshev(hero.Pos, Cell);
                    Valid = d >= 1 && d <= w.Content.Balance.Get("throwRange") && w.IsPartyVisible(Cell);
                    _path = Targeting.ThrowPath(w, Cell, out Pos landing);
                    Landing = landing;
                    ItemStack s = w.Bag[Slot];
                    if (s != null && w.Content.TryGetItem(s.ItemId, out ItemDef def) && def.Category == ItemCategory.Dew)
                    {
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                var p = new Pos(landing.X + dx, landing.Y + dy);
                                if (w.Floor.Grid.InBounds(p)) _area.Add(p);
                            }
                        }
                    }
                    break;
                }
                case CursorMode.Ribbon:
                    Valid = _candidates.Contains(Cell);
                    break;
                case CursorMode.Focus:
                    Valid = WildAt(w, Cell) != null;
                    break;
                default:
                    Valid = true;
                    break;
            }
        }

        /// <summary>
        /// Burst preview (F-022 "범위 미리보기") = Core <c>MoveShapes.Area</c> for the burst (review 017 W2-1): the cells within
        /// the radius (Chebyshev), inside the map, without the hero's cell, that the hero sees (<c>World.SeesFromMember</c> — the
        /// hero's own sight is party knowledge, so the real area leaks nothing).
        /// </summary>
        public static List<Pos> BurstArea(World w, Creature hero, MoveDef burst) =>
            new List<Pos>(MoveShapes.Area(w, hero, burst, null));

        /// <summary>Enter / the same key / a click (see class remarks).</summary>
        public void Confirm()
        {
            World w = Ctx.World;
            if (Mode == CursorMode.None || w?.Hero == null) return;
            switch (Mode)
            {
                case CursorMode.Aim:
                {
                    MoveDef m = w.Content.Move(w.Hero.MoveSlots[Slot - 1]);
                    Send(m.Shape == MoveShape.Burst ? Command.UseMove(Slot) : Command.UseMove(Slot, Cell));
                    return;
                }
                case CursorMode.Throw:
                    Send(Command.Throw(Slot, Cell));
                    return;
                case CursorMode.Ribbon:
                {
                    Creature c = WildAt(w, Cell);
                    if (c == null) Reject(WindowTexts.CursorNoWild);
                    else Send(Command.UseItem(Slot, TargetRef.Creature(c.Id)));
                    return;
                }
                case CursorMode.Focus:
                    FocusUnderCursor(true);
                    return;
                case CursorMode.Info:
                {
                    Pos cell = Cell;
                    Cancel();
                    Ctx.Info?.Open(cell);
                    return;
                }
            }
        }

        private void FocusUnderCursor(bool end)
        {
            World w = Ctx.World;
            Creature c = w != null ? WildAt(w, Cell) : null;
            if (c == null)
            {
                Reject(WindowTexts.CursorNoWild);
                return;
            }
            StepResult r = Ctx.Submit(Command.Focus(c.Id));
            if (r != null && !r.Accepted) Reject(Texts.Reject(r.Reject));
            else if (end) Cancel();
        }

        private void Send(Command c)
        {
            StepResult r = Ctx.Submit(c);
            if (r == null || r.Accepted)
            {
                Cancel();
                return;
            }
            Reject(Texts.Reject(r.Reject));
        }

        private void Reject(string why)
        {
            _message = why;
            Changed();
            _version++;
        }

        /// <summary>A wild the party sees standing on <paramref name="p"/>, or null.</summary>
        private static Creature WildAt(World w, Pos p)
        {
            if (w.Floor == null || !w.Floor.Grid.InBounds(p) || !w.IsPartyVisible(p)) return null;
            Creature c = w.CreatureAt(p);
            return c != null && c.Side == Side.Wild && c.Hp > 0 ? c : null;
        }

        private static List<Creature> VisibleWilds(World w)
        {
            var list = new List<Creature>();
            IReadOnlyList<Creature> all = w.Creatures;
            Creature hero = w.Hero;
            for (int i = 0; i < all.Count; i++)
            {
                Creature c = all[i];
                if (c.Side == Side.Wild && c.Hp > 0 && w.IsPartyVisible(c.Pos)) list.Add(c);
            }
            list.Sort((a, b) =>
            {
                int k = Pos.Chebyshev(hero.Pos, a.Pos).CompareTo(Pos.Chebyshev(hero.Pos, b.Pos));
                return k != 0 ? k : a.Id.CompareTo(b.Id);
            });
            return list;
        }

        // ------------------------------------------------------------------ drawing

        protected override void Make(List<UiItem> items, int w, int h, bool enabled)
        {
            World world = Ctx.World;
            if (_marksVersion != _version)
            {
                _marksVersion = _version;
                _marks.Show(Cell, Valid, _path, _area);
            }
            Rect r = WindowLayout.CursorHint(w, h);
            UiItem hint = UiItems.Panel(HintName, r, HintText(world), UiStyles.Modal);
            hint.ClickThrough = true;   // P-60: the hint column passes clicks to the board (review 057 R-22r)
            items.Add(hint);
        }

        /// <summary>"<what>: <target> — <keys>" and the red line when there is one.</summary>
        public string HintText(World w)
        {
            string what;
            switch (Mode)
            {
                case CursorMode.Aim:
                {
                    string id = w.Hero != null && Slot >= 1 && Slot <= w.Hero.MoveSlots.Count ? w.Hero.MoveSlots[Slot - 1] : null;
                    what = (id != null && w.Content.TryGetMove(id, out MoveDef m) ? m.Name : "기술") + "  ·  " + WindowTexts.CursorAimHint;
                    break;
                }
                case CursorMode.Throw:
                {
                    ItemStack s = Slot >= 0 ? w.Bag[Slot] : null;
                    what = (s != null ? WindowTexts.ItemName(w, s.ItemId) : "") + " 던지기  ·  " + WindowTexts.CursorThrowHint;
                    break;
                }
                case CursorMode.Ribbon: what = "인연 리본  ·  " + WindowTexts.CursorRibbonHint; break;
                case CursorMode.Focus: what = "집중  ·  " + WindowTexts.CursorFocusHint; break;
                default: what = "살펴보기  ·  " + WindowTexts.CursorInfoHint; break;
            }
            what = Keys.Format(what);   // 059: {키:…} from the key table in use (F-027 5)
            string target = TargetLine(w);
            string red = _message ?? (!Valid ? (Mode == CursorMode.Throw ? WindowTexts.CursorOutOfRange : Mode == CursorMode.Focus || Mode == CursorMode.Ribbon ? WindowTexts.CursorNoWild : WindowTexts.CursorNoCandidate) : null);
            return what + "\n" + target + (red != null ? "  —  " + red : string.Empty);
        }

        private string TargetLine(World w)
        {
            if (w.Floor == null) return string.Empty;
            Creature c = w.IsPartyVisible(Cell) ? w.CreatureAt(Cell) : null;
            string where = "(" + WindowTexts.Num(Cell.X) + ", " + WindowTexts.Num(Cell.Y) + ")";
            return c != null ? "대상: " + WindowTexts.CreatureName(c) + " " + where : "칸 " + where;
        }
    }
}
