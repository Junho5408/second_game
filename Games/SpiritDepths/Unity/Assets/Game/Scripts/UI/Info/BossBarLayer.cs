using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Session;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The boss HP bar (F-018 AC-14, IC-18 <c>hud-boss</c>, P-28 — 062). Order 210 (over the HUD, under the windows), game screen only.
    /// Shown while a living boss of the current floor is awake (its AI is not <c>Sleeping</c> — R-017): the P-28 body (portrait,
    /// name, "n/m", a 160×6 up meter — see <see cref="Build"/>). With two bosses awake the first in creation order is shown.
    /// <para>P-28 (062): a boss whose wake is still to be played (a step with its first Sleeping → awake AiStateChanged came in) stays
    /// hidden until its <c>boss_wake</c> clip starts; then the bar comes down from above over <see cref="RevealSeconds"/> (OutQuad) —
    /// a wake skipped by FinishAll shows the end state at once. A boss already awake on arrival (continue, attach) is shown at once.
    /// Phase 2 (the <c>boss_phase</c> clip start): the frame blinks <see cref="UiStyles.BarFrameDanger"/> 0.2 s on / 0.2 s off three
    /// times (1.2 s) and the bar shakes 1 up sideways for 0.30 s (none when skipped by FinishAll). The phase text label is gone (the
    /// P-22 phase banner replaces it). Alpha × <c>AppServices.HudAlpha</c> (P-23). Time from <see cref="WindowContext.Clock"/>.</para>
    /// <para><b>Played HP (068, P-28 AC-04 / AC-05, IC-21i)</b>: while a step that changes the shown boss's HP plays, n and the fill
    /// show the step-start HP (its first <c>HpChanged</c>'s HpAfter − Delta) and change on the frame the board's HP bar does — at the
    /// clip's <c>Impact</c> for combat clips (and blocking traps) with an impact, else at the clip's start. <c>StepFinished</c> returns
    /// to the rule state. A defeating step keeps the bar at "0/m" (fill 0, alpha 1) until its <c>boss_defeat</c> clip (1.00 s) ends;
    /// from the <b>next</b> frame (<c>AppServices.FrameNumber</c> + 1) the bar is cut and does not return on that floor. Under
    /// FinishAll (<c>Player.Finishing</c>) the end state is on that frame — a defeat skipped then cuts the bar at once. Items are made
    /// once and updated in place.</para>
    /// </summary>
    public sealed class BossBarLayer : IUiLayer
    {
        public const string Name = "hud-boss";
        public const float FlashSeconds = 1.2f, BlinkSeconds = 0.2f, RevealSeconds = 0.25f, ShakeSeconds = 0.30f, ShakeStep = 0.05f;

        private readonly WindowContext _ctx;
        private readonly HashSet<int> _wakePending = new HashSet<int>();
        private float _flashFrom = -1f, _revealFrom = -1f, _shakeFrom = -1f;
        private int _flashBoss, _revealBoss;

        // 068: played HP
        private GameSession _session;
        private Creature _lastShown;
        private Creature _hold;
        private int _holdHp, _holdMax;
        private Clip _impactClip;
        private bool _defeatPlaying;
        private readonly HashSet<int> _gone = new HashSet<int>();
        private int _cutBoss, _cutFrom = int.MaxValue;

        // 068: items made once
        private readonly UiItem _portrait, _bar, _fill, _name, _hp;
        private int _hpShown = -1, _maxShown = -1;

        public BossBarLayer(WindowContext ctx)
        {
            _ctx = ctx;
            _portrait = new UiItem { Name = PortraitName, Kind = UiItemKind.Icon };
            _bar = new UiItem { Name = Name, Kind = UiItemKind.Bar };
            _fill = new UiItem { Kind = UiItemKind.Panel, Style = UiStyles.FillDanger };
            _name = new UiItem { Name = NameLabel, Kind = UiItemKind.Label, Style = UiStyles.Small, TextColor = NameColor, Outline = true, ClickThrough = true };
            _hp = new UiItem { Name = HpLabel, Kind = UiItemKind.Label, Style = UiStyles.SmallRight, TextColor = NameColor, Outline = true, ClickThrough = true };
            EventPlayer p = ctx.S.Player;
            if (p == null) return;
            p.StepStarted += OnStepStarted;
            p.ClipStarted += OnClipStarted;
            p.Impact += OnImpact;
            p.StepFinished += OnStepFinished;
        }

        public int Order => 210;

        public bool Visible
        {
            get
            {
                if (!_ctx.OnGameScreen || _ctx.S.HudAlpha <= 0f) return false;
                return Shown() != null;
            }
        }

        /// <summary>The phase-2 blink is on now (0.2 s on / 0.2 s off × 3).</summary>
        public bool Flashing
        {
            get
            {
                if (_flashFrom < 0f) return false;
                float t = _ctx.Now - _flashFrom;
                if (t < 0f || t + 1e-4f >= FlashSeconds) return false;
                return ((int)(t / BlinkSeconds + 1e-4f)) % 2 == 0;
            }
        }

        /// <summary>How far the bar has come down (0 = above the screen, 1 = in place).</summary>
        public float Reveal
        {
            get
            {
                Creature boss = Shown();
                if (boss == null) return 0f;
                if (_revealFrom < 0f || _revealBoss != boss.Id) return 1f;
                return Fx.Ease.Apply(Fx.EaseKind.OutQuad, (_ctx.Now - _revealFrom) / RevealSeconds);
            }
        }

        /// <summary>The sideways shake now (up; ±1 alternating every 0.05 s for 0.30 s, else 0).</summary>
        public int ShakeUp
        {
            get
            {
                if (_shakeFrom < 0f) return 0;
                float t = _ctx.Now - _shakeFrom;
                if (t < 0f || t + 1e-4f >= ShakeSeconds) return 0;
                return ((int)(t / ShakeStep)) % 2 == 0 ? 1 : -1;
            }
        }

        /// <summary>The awake living boss of the floor (creation order), or null — the rule state.</summary>
        public static Creature Boss(World w)
        {
            if (w == null) return null;
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                Creature c = all[i];
                if (c.IsBoss && c.Hp > 0 && c.Ai != WildAiState.Sleeping) return c;
            }
            return null;
        }

        /// <summary>068: the HP the bar shows now (the played HP during a step, else the rule state); no bar → −1.</summary>
        public int ShownHp
        {
            get
            {
                Creature b = Shown();
                if (b == null) return -1;
                return ReferenceEquals(b, _hold) ? _holdHp : b.Hp;
            }
        }

        /// <summary>The boss the bar shows now: the one whose played HP is held (also a defeated one until its cut), else the rule
        /// state's awake boss; a pending wake or a cut boss → none.</summary>
        private Creature Shown()
        {
            SyncSession();
            if (_hold != null)
            {
                if (_hold.Id == _cutBoss && _ctx.S.FrameNumber >= _cutFrom)
                {
                    _gone.Add(_hold.Id);
                    _hold = null;
                    _defeatPlaying = false;
                }
                else return _wakePending.Contains(_hold.Id) ? null : _hold;
            }
            Creature boss = Boss(_ctx.World);
            if (boss == null || _wakePending.Contains(boss.Id) || _gone.Contains(boss.Id)) return null;
            return boss;
        }

        /// <summary>A new session (AttachHost, a new run) starts from the rule state.</summary>
        private void SyncSession()
        {
            GameSession session = _ctx.Session;
            if (ReferenceEquals(session, _session)) return;
            _session = session;
            ResetPlayed();
            _gone.Clear();
            _lastShown = null;
        }

        private void ResetPlayed()
        {
            _hold = null;
            _impactClip = null;
            _defeatPlaying = false;
            _cutBoss = 0;
            _cutFrom = int.MaxValue;
        }

        private void OnStepStarted(StepResult r)
        {
            SyncSession();
            World w = _ctx.World;
            foreach (GameEvent e in r.Events)
            {
                if (e is FloorEnteredEvent)
                {
                    _wakePending.Clear();
                    _gone.Clear();
                    ResetPlayed();
                    _lastShown = null;
                }
                if (e is AiStateChangedEvent ai && Gameplay.ClipPlanner.IsBossWake(e, w)) _wakePending.Add(ai.Id);
            }
            // 068: the boss shown before this step (the defeated one is no longer in the world) holds its step-start HP.
            if (_hold != null) return;   // a defeat still waiting for its cut
            Creature boss = _lastShown ?? Boss(w);
            if (boss == null) return;
            foreach (GameEvent e in r.Events)
            {
                if (!(e is HpChangedEvent h) || h.Id != boss.Id) continue;
                _hold = boss;
                _holdHp = h.HpAfter - h.Delta;
                _holdMax = h.MaxHp > 0 ? h.MaxHp : boss.MaxHp;
                _impactClip = null;
                _defeatPlaying = false;
                return;
            }
        }

        private void OnClipStarted(Clip c)
        {
            if (c == null) return;
            bool finishing = _ctx.S.Player != null && _ctx.S.Player.Finishing;
            if (_defeatPlaying) EndDefeat(finishing);   // the defeat clip ended (this frame) — another clip starts
            foreach (GameEvent e in c.Events)
            {
                if (c.Kind == "boss_wake" && e is AiStateChangedEvent ai && _wakePending.Remove(ai.Id))
                {
                    _revealBoss = ai.Id;
                    _revealFrom = finishing ? -1f : _ctx.Now;
                }
                if (c.Kind == "boss_phase" && e is BossPhaseChangedEvent p)
                {
                    _flashBoss = p.BossId;
                    _flashFrom = finishing ? -1f : _ctx.Now;
                    _shakeFrom = finishing ? -1f : _ctx.Now;
                }
            }
            if (_hold == null) return;
            if (c.Kind == "boss_defeat" && DefeatOf(c) == _hold.Id) _defeatPlaying = true;
            if (!HasHpOf(c, _hold.Id)) return;
            if (HpAtImpact(c)) _impactClip = c;
            else ApplyHp(c);
        }

        private void OnImpact(Clip c)
        {
            if (c == null || _hold == null || !ReferenceEquals(c, _impactClip)) return;
            _impactClip = null;
            ApplyHp(c);
        }

        private void OnStepFinished(StepResult r)
        {
            if (_hold == null) return;
            bool finishing = _ctx.S.Player != null && _ctx.S.Player.Finishing;
            if (_defeatPlaying)
            {
                EndDefeat(finishing);
                return;
            }
            if (_hold.Hp <= 0 || !ReferenceEquals(_ctx.World?.Get(_hold.Id), _hold))
            {
                // defeated without a defeat clip of its own (none planned): cut like the clip's end
                _cutBoss = _hold.Id;
                _cutFrom = finishing ? _ctx.S.FrameNumber : _ctx.S.FrameNumber + 1;
                _holdHp = 0;
                return;
            }
            _hold = null;   // the rule state again
            _impactClip = null;
        }

        /// <summary>The defeat clip ended on this frame: the bar is cut from the next frame (under FinishAll from this one).</summary>
        private void EndDefeat(bool finishing)
        {
            _defeatPlaying = false;
            if (_hold == null) return;
            _holdHp = 0;
            _cutBoss = _hold.Id;
            _cutFrom = finishing ? _ctx.S.FrameNumber : _ctx.S.FrameNumber + 1;
        }

        private void ApplyHp(Clip c)
        {
            for (int i = 0; i < c.Events.Count; i++)
            {
                if (c.Events[i] is HpChangedEvent h && h.Id == _hold.Id)
                {
                    _holdHp = h.HpAfter;
                    if (h.MaxHp > 0) _holdMax = h.MaxHp;
                }
            }
        }

        /// <summary>IC-21c ③ (the board's HP bar): combat clips with an impact and blocking traps with an impact show HP at the impact.</summary>
        private static bool HpAtImpact(Clip c) =>
            c.ImpactAt >= 0f && (Gameplay.ClipPlanner.IsCombat(c.Kind) || (c.Kind == "trap" && c.Class == ClipClass.Blocking));

        private static bool HasHpOf(Clip c, int id)
        {
            for (int i = 0; i < c.Events.Count; i++)
            {
                if (c.Events[i] is HpChangedEvent h && h.Id == id) return true;
            }
            return false;
        }

        private static int DefeatOf(Clip c)
        {
            for (int i = 0; i < c.Events.Count; i++)
            {
                if (c.Events[i] is CreatureFaintedEvent f) return f.Id;
                if (c.Events[i] is BossDefeatedEvent d) return d.BossId;
            }
            return 0;
        }

        /// <summary>
        /// P-28 body (up = <see cref="UiZoom.U"/> px): centred at the top of the <c>hud-boss</c> slot — the boss portrait
        /// <see cref="PortraitUp"/>² on the left (the phase-2 picture from phase 2 when it exists, <see cref="PortraitKey"/>), then a
        /// column <see cref="BarWidthUp"/> wide: the name (<see cref="TextUp"/>, left) and "n/m" (right) above the
        /// <see cref="BarWidthUp"/>×<see cref="BarHeightUp"/> bar (frame <see cref="UiStyles.BarFrame"/> / blinking
        /// <see cref="UiStyles.BarFrameDanger"/>, fill <see cref="UiStyles.FillDanger"/>). Reveal moves it all up, the shake sideways.
        /// The values are the played HP (<see cref="ShownHp"/>).
        /// </summary>
        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            Creature boss = Shown();
            if (boss == null) return;
            _lastShown = boss;
            bool flash = Flashing && _flashBoss == boss.Id;
            Rect slot = UiLayout.Hud(screenWidth, screenHeight)[UiNames.HudBoss];
            int u = UiZoom.U(screenWidth, screenHeight);
            float width = (PortraitUp + GapUp + BarWidthUp) * u;
            float x0 = Mathf.Round(slot.center.x - width / 2f) + ShakeUp * u;
            float y0 = slot.y - (1f - Reveal) * (slot.y + (PortraitUp + 1) * u);
            float bx = x0 + (PortraitUp + GapUp) * u;
            bool held = ReferenceEquals(boss, _hold);
            int hp = held ? _holdHp : boss.Hp;
            int max = held ? _holdMax : boss.MaxHp;
            float fill = max > 0 ? Mathf.Clamp01(hp / (float)max) : 0f;
            float alpha = Mathf.Clamp01(_ctx.S.HudAlpha);

            _portrait.Rect = new Rect(x0, y0, PortraitUp * u, PortraitUp * u);
            _portrait.SpriteKey = PortraitKey(boss, ShownPhase(boss), _ctx.S.Sprites);
            _portrait.Alpha = alpha;
            into.Add(_portrait);

            _bar.Rect = new Rect(bx, y0 + (PortraitUp - BarHeightUp) * u, BarWidthUp * u, BarHeightUp * u);
            _bar.Fill = fill;
            _bar.Style = flash ? UiStyles.BarFrameDanger : UiStyles.BarFrame;
            _bar.Alpha = alpha;
            into.Add(_bar);
            if (fill > 0f)
            {
                _fill.Rect = UiItems.FillRect(_bar.Rect, fill);
                _fill.Alpha = alpha;
                into.Add(_fill);
            }

            var text = new Rect(bx, y0, BarWidthUp * u, (PortraitUp - BarHeightUp) * u);
            _name.Rect = text;
            _name.Text = WindowTexts.CreatureName(boss);
            _name.FontPx = TextUp * u;
            _name.Alpha = alpha;
            into.Add(_name);
            if (hp != _hpShown || max != _maxShown || _hp.Text == null)
            {
                _hpShown = hp;
                _maxShown = max;
                _hp.Text = WindowTexts.Num(hp) + "/" + WindowTexts.Num(max);
            }
            _hp.Rect = text;
            _hp.FontPx = TextUp * u;
            _hp.Alpha = alpha;
            into.Add(_hp);
        }

        /// <summary>P-28 sizes (up).</summary>
        public const int PortraitUp = 16, GapUp = 4, BarWidthUp = 160, BarHeightUp = 6, TextUp = 8;

        /// <summary>Item names: the portrait, the name and the "n/m" labels (the bar keeps <see cref="Name"/>).</summary>
        public const string PortraitName = "hud-boss-portrait", NameLabel = "hud-boss-name", HpLabel = "hud-boss-hp";

        private static readonly Color32 NameColor = new Color32(0xF4, 0xF1, 0xE8, 0xFF);

        /// <summary>
        /// P-28 / IC-21c: the portrait key of <paramref name="boss"/> drawn in <paramref name="phase"/> — its phase-2 picture
        /// (<c>creature_&lt;id&gt;_p2</c>) from phase 2 when the bank has that picture, else its own picture (둔덕어미 keeps hers).
        /// </summary>
        public static string PortraitKey(Creature boss, int phase, SpriteBank sprites)
        {
            if (boss == null) return null;
            string p2 = SpriteKeys.CreaturePhase2(boss.SpeciesId);
            return phase >= 2 && sprites != null && sprites.Has(p2) ? p2 : SpriteKeys.Creature(boss.SpeciesId);
        }

        /// <summary>The phase the portrait shows: the board's picture phase (it swaps at the phase clip's 0.30 s, and at once when
        /// FinishAll skips the clip — IC-21c end state); a boss the board does not show → its Core phase.</summary>
        private int ShownPhase(Creature boss)
        {
            BoardView board = _ctx.S.Board;
            int shown = board != null ? board.ShownPhase(boss.Id) : 0;
            return shown > 0 ? shown : boss.BossPhase;
        }
    }
}
