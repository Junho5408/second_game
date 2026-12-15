using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Util;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The P-57 tag column (SPIRITDEPTHS-067; F-028 "태그"): five 26×22 up tags on the right edge, the visible ones stacked bottom-up
    /// without gaps in the fixed order resume, stairs, loot, attack, danger (<see cref="UiLayout.HudTagOrder"/>, slot k at
    /// <see cref="UiLayout.TagSlotUp"/>).
    /// <list type="bullet">
    /// <item>danger: the party sees ≥ 1 wild (<c>StepAlerts.VisibleWilds</c>) — eye icon + the count (2 up pixel number); click = the
    /// NextTarget action (Tab).</item>
    /// <item>attack: an attack target exists (<c>Router.Target.Id</c>) — that wild's picture; click = Approach (Q).</item>
    /// <item>loot: an item pile on the hero's cell — the top stack's icon; click = PickUp (G).</item>
    /// <item>stairs: the hero stands on the down stairs — <c>ui_stairs_hint</c>; click = Descend (Enter).</item>
    /// <item>resume: a resume command is pending (<c>Router.Resume.Pending</c>) — footprints; click = Resume (R).</item>
    /// </list>
    /// Clicks go through <c>InputRouter.SubmitRaw</c> as the bound key's action (<c>sfx_ui_click</c>); tooltips are the CONTENT §16.7 tag
    /// lines. Motion: in from the right 0.15 s OutQuad (brightness 1.5 → 1 over 0.30 s), out 0.15 s InQuad, other tags slide to their
    /// new slot 0.15 s OutQuad; the count flashes white 0.10 s when it changes, the attack tag 0.10 s when the target changes.
    /// </summary>
    public sealed class HudTags
    {
        /// <summary>P-57 motion times (s).</summary>
        public const float SlideSeconds = 0.15f, BrightSeconds = 0.30f, FlashSeconds = 0.10f;

        private const int Count = 5;
        private const int Resume = 0, Stairs = 1, Loot = 2, Attack = 3, Danger = 4;

        private readonly HudLayer _hud;
        private readonly State[] _st = new State[Count];
        private int _lastCount = -1;
        private int? _lastTarget;
        private float _countFlashAt = -9f, _targetFlashAt = -9f;
        // The last content of the attack and loot tags: a hiding tag keeps showing what it showed while it slides out.
        private Creature _shownTarget;
        // The loot tag remembers the top item's id, not the pile: picking up the last stack empties the same pile object (review 067 W-5).
        private string _shownLoot;

        private struct State
        {
            public bool Shown;
            public float ShownAt, HiddenAt;
            public bool Hiding;
            public float Y, FromY, MoveAt;
            public bool Placed;
        }

        internal HudTags(HudLayer hud)
        {
            _hud = hud;
            for (int i = 0; i < Count; i++)
            {
                KeyAction action = ActionOf(i);
                _clicks[i] = () => _hud.SubmitAction(action);   // one delegate per tag for the HUD's life (review 067 W-8)
                _iconNames[i] = UiNames.HudTagIcon(UiLayout.HudTagOrder[i]);
            }
            Reset();
        }

        // Made once or only when what they show changes, so an idle frame allocates nothing (review 067 W-8).
        private readonly bool[] _want = new bool[Count];
        private readonly System.Action[] _clicks = new System.Action[Count];
        private readonly string[] _iconNames = new string[Count];
        private readonly string[] _tips = new string[Count];
        private readonly KeyMap[] _tipKeys = new KeyMap[Count];
        private readonly int[] _tipCount = new int[Count];
        private readonly string[] _tipArg = new string[Count];
        private readonly object[] _tipWorld = new object[Count], _tipStep = new object[Count];
        private string _lootKeyItem, _lootIconKey;
        private Sprite _lootSprite;
        private object _lootWorld, _lootStep;
        private int _attackTextId = int.MinValue;
        private string _attackText;

        private readonly List<string> _shownScratch = new List<string>();

        private static bool SameNames(IReadOnlyList<string> a, List<string> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (!string.Equals(a[i], b[i], System.StringComparison.Ordinal)) return false;
            }
            return true;
        }

        /// <summary>Which tags show now (by <see cref="UiLayout.HudTagOrder"/> name) — tests.</summary>
        public IReadOnlyList<string> Shown { get; private set; } = new List<string>();

        internal void Reset()
        {
            for (int i = 0; i < Count; i++) _st[i] = new State { HiddenAt = -9f, ShownAt = -9f };
            _lastCount = -1;
            _lastTarget = null;
            _shownTarget = null;
            _shownLoot = null;
        }

        internal void Build(List<UiItem> into, World world, int w, int h, int u, float now)
        {
            AppServices s = _hud.Services;
            InputRouter router = s.Router;
            Creature hero = world.Hero;
            int danger = VisibleWildCount(world);
            int? target = router != null ? router.Target.Id : null;
            Creature targetC = target.HasValue ? world.Get(target.Value) : null;
            ItemPile pile = hero != null && world.Floor != null ? world.Floor.PileAt(hero.Pos) : null;
            bool[] want = _want;
            want[Danger] = danger >= 1;
            want[Attack] = targetC != null;
            want[Loot] = pile != null && pile.Top != null;
            want[Stairs] = hero != null && InputMapper.OnStairs(world, hero.Pos);
            want[Resume] = router != null && router.Resume.Pending != null;

            if (_lastCount >= 0 && danger != _lastCount && want[Danger]) _countFlashAt = now;
            _lastCount = danger;
            if (_lastTarget.HasValue && target.HasValue && _lastTarget != target) _targetFlashAt = now;
            _lastTarget = target;
            if (targetC != null) _shownTarget = targetC;
            if (want[Loot]) _shownLoot = pile.Top.ItemId;

            List<string> shown = _shownScratch;
            shown.Clear();
            int k = 0;
            Vector2Int v = UiZoom.Virtual(w, h);
            for (int i = 0; i < Count; i++)
            {
                State st = _st[i];
                if (want[i])
                {
                    int slotY = v.y - 54 - 24 * k;
                    if (!st.Shown || st.Hiding)
                    {
                        st.Shown = true;
                        st.Hiding = false;
                        st.ShownAt = now;
                        st.Y = st.FromY = slotY;
                        st.MoveAt = now - SlideSeconds;
                        st.Placed = true;
                    }
                    else if (Mathf.Abs(Target(st) - slotY) > 0.01f)
                    {
                        st.FromY = CurrentY(st, now);
                        st.Y = slotY;
                        st.MoveAt = now;
                    }
                    k++;
                    shown.Add(UiLayout.HudTagOrder[i]);
                }
                else if (st.Shown && !st.Hiding)
                {
                    st.Hiding = true;
                    st.HiddenAt = now;
                    st.FromY = CurrentY(st, now);
                    st.Y = st.FromY;
                    st.MoveAt = now - SlideSeconds;
                }
                _st[i] = st;
            }
            if (!SameNames(Shown, shown)) Shown = new List<string>(shown);   // a new list only when the set changed (F-12)

            Rect col = _hud.Layout(w, h)[UiNames.HudTags];
            UiItem holder = _hud.NewPanel(UiNames.HudTags, col, null, UiStyles.Clear);
            holder.ClickThrough = true;
            into.Add(holder);
            KeyMap keys = _hud.Keys;
            for (int i = 0; i < Count; i++)
            {
                State st = _st[i];
                if (!st.Shown) continue;
                if ((i == Attack && _shownTarget == null) || (i == Loot && _shownLoot == null))
                {
                    st.Shown = false;
                    st.Hiding = false;
                    _st[i] = st;
                    continue;
                }
                float xOff;
                if (st.Hiding)
                {
                    float t = (now - st.HiddenAt) / SlideSeconds;
                    if (t >= 1f)
                    {
                        st.Shown = false;
                        st.Hiding = false;
                        _st[i] = st;
                        continue;
                    }
                    xOff = t * t * 30f;   // InQuad out to the right
                }
                else xOff = (1f - HudLayer.OutQuad((now - st.ShownAt) / SlideSeconds)) * 30f;
                float y = CurrentY(st, now);
                var r = new Rect(Mathf.Round(v.x - 30 + xOff) * u, Mathf.Round(y) * u, 26 * u, 22 * u);
                string name = UiLayout.HudTagOrder[i];
                into.Add(_hud.NewPanel(null, r, null, StyleOf(i)));
                Content(into, i, r, world, danger, _shownTarget, _shownLoot, u);
                if (!st.Hiding)
                {
                    UiItem b = _hud.NewButton(name, r, null, UiStyles.ClearButton, _clicks[i], !_hud.ModalOpen);
                    b.Tooltip = Tip(i, keys, world, danger, _shownTarget, _shownLoot);
                    into.Add(b);
                    float bright = now - st.ShownAt;
                    if (bright < BrightSeconds) into.Add(White(r, 0.5f * (1f - bright / BrightSeconds)));
                    if (i == Attack && now - _targetFlashAt < FlashSeconds) into.Add(White(r, 0.8f));
                }
            }
        }

        /// <summary>
        /// The number of wild creatures the party sees — the count of <c>StepAlerts.VisibleWilds</c> (same test: wild, HP &gt; 0, in
        /// party vision; creature ids are unique) without making its set every frame.
        /// </summary>
        private static int VisibleWildCount(World w)
        {
            if (w?.Floor == null) return 0;
            int n = 0;
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                if (c.Side == Side.Wild && c.Hp > 0 && w.IsPartyVisible(c.Pos)) n++;
            }
            return n;
        }

        /// <summary>The loot tag's icon key and picture for <paramref name="item"/>, looked up again only when the item, the run or the
        /// step changed (an identification happens in a step).</summary>
        private void LootPicture(World world, string item)
        {
            object step = _hud.Services.Host?.Session?.LastResult;
            if (_lootIconKey != null && string.Equals(item, _lootKeyItem, System.StringComparison.Ordinal) && ReferenceEquals(world, _lootWorld) &&
                ReferenceEquals(step, _lootStep)) return;
            BoardView board = _hud.Services.Board;
            _lootKeyItem = item;
            _lootWorld = world;
            _lootStep = step;
            _lootIconKey = ItemIcons.Key(world, item);
            _lootSprite = board != null ? board.ItemSprite(world, item) : null;
        }

        /// <summary><see cref="TipOf"/>, made again only when its inputs changed: the key table, the danger count, the target's name,
        /// the loot item (and for the loot name the run and step — identification).</summary>
        private string Tip(int i, KeyMap keys, World world, int danger, Creature target, string loot)
        {
            int n = i == Danger ? danger : 0;
            string arg = i == Attack ? (target.Species != null ? target.Species.Name : target.SpeciesId) : i == Loot ? loot : null;
            object w = i == Loot ? world : null;
            object step = i == Loot ? _hud.Services.Host?.Session?.LastResult : null;
            if (_tips[i] == null || !ReferenceEquals(keys, _tipKeys[i]) || n != _tipCount[i] || !string.Equals(arg, _tipArg[i], System.StringComparison.Ordinal) ||
                !ReferenceEquals(w, _tipWorld[i]) || !ReferenceEquals(step, _tipStep[i]))
            {
                _tipKeys[i] = keys;
                _tipCount[i] = n;
                _tipArg[i] = arg;
                _tipWorld[i] = w;
                _tipStep[i] = step;
                _tips[i] = TipOf(i, keys, world, danger, target, loot);
            }
            return _tips[i];
        }

        private static float Target(State st) => st.Y;

        private static float CurrentY(State st, float now)
        {
            float p = HudLayer.OutQuad((now - st.MoveAt) / SlideSeconds);
            return st.FromY + (st.Y - st.FromY) * p;
        }

        private UiItem White(Rect r, float alpha)
        {
            UiItem it = _hud.SolidRect(null, r, new Color32(255, 255, 255, 255));
            it.Alpha = alpha;
            return it;
        }

        private void Content(List<UiItem> into, int i, Rect r, World world, int danger, Creature target, string loot, int u)
        {
            AppServices s = _hud.Services;
            string iconName = _iconNames[i];
            switch (i)
            {
                case Danger:
                {
                    into.Add(_hud.IconOr(iconName, new Rect(r.x + 2 * u, r.y + 3 * u, 16 * u, 16 * u), "ui_icon_danger", UiPalette.BodyText, '!'));
                    string n = _hud.Num(danger);
                    Vector2Int sz = PixelTextCache.SizeUp(n, 2);
                    float nx = r.xMax - (sz.x + 1) * u, ny = r.y + (22 - sz.y) / 2 * u;
                    into.Add(_hud.Number(UiNames.HudTagCount, nx, ny, n, UiPalette.BodyText, 2, u));
                    if (_hud.Services.FxTime - _countFlashAt < FlashSeconds)
                        into.Add(White(new Rect(nx, ny, sz.x * u, sz.y * u), 0.8f));
                    break;
                }
                case Attack:
                {
                    UiItem it = _hud.NewIcon(iconName, new Rect(r.x + 5 * u, r.y + 3 * u, 16 * u, 16 * u), _hud.CreatureKey(target.SpeciesId));
                    Sprite live = s.Board != null ? s.Board.CreatureSprite(target.Id) : null;
                    if (live != null) it.Sprite = live;
                    if (target.Id != _attackTextId)
                    {
                        _attackTextId = target.Id;
                        _attackText = _hud.Num(target.Id);
                    }
                    it.Text = _attackText;   // data: the target's id (tests)
                    it.ClickThrough = true;
                    into.Add(it);
                    break;
                }
                case Loot:
                {
                    string item = loot;
                    LootPicture(world, item);
                    UiItem it = _hud.NewIcon(iconName, new Rect(r.x + 5 * u, r.y + 3 * u, 16 * u, 16 * u), _lootIconKey);
                    it.Sprite = _lootSprite;
                    it.Text = item;   // data (tests)
                    it.ClickThrough = true;
                    into.Add(it);
                    break;
                }
                case Stairs:
                    into.Add(_hud.IconOr(iconName, new Rect(r.x + 5 * u, r.y + 3 * u, 16 * u, 16 * u), "ui_stairs_hint", UiPalette.BodyText, 'V'));
                    break;
                default:
                    into.Add(_hud.IconOr(iconName, new Rect(r.x + 5 * u, r.y + 3 * u, 16 * u, 16 * u), "ui_icon_resume", UiPalette.BodyText, 'R'));
                    break;
            }
        }

        private static int StyleOf(int i)
        {
            switch (i)
            {
                case Danger: return UiStyles.TagDanger;
                case Attack: return UiStyles.TagAttack;
                case Loot: return UiStyles.TagLoot;
                case Stairs: return UiStyles.TagStairs;
                default: return UiStyles.TagResume;
            }
        }

        private static KeyAction ActionOf(int i)
        {
            switch (i)
            {
                case Danger: return KeyAction.NextTarget;
                case Attack: return KeyAction.Approach;
                case Loot: return KeyAction.PickUp;
                case Stairs: return KeyAction.Descend;
                default: return KeyAction.Resume;
            }
        }

        private static string TipOf(int i, KeyMap keys, World world, int danger, Creature target, string loot)
        {
            switch (i)
            {
                case Danger: return HudTexts.DangerTip(danger, keys);
                case Attack: return HudTexts.AttackTip(target.Species != null ? target.Species.Name : target.SpeciesId, keys);
                case Loot: return HudTexts.LootTip(Texts.ItemName(world, loot), keys);
                case Stairs: return keys.Format(HudTexts.TipStairs);
                default: return keys.Format(HudTexts.TipResume);
            }
        }
    }
}
