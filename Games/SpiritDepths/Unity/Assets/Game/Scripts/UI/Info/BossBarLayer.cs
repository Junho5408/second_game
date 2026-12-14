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
    /// name, "n/m", a 160×6 up meter made with <see cref="UiItems.AddMeter"/> — see <see cref="Build"/>), so it shrinks with every damage. With two bosses awake the first in creation order is shown.
    /// <para>P-28 (062): a boss whose wake is still to be played (a step with its first Sleeping → awake AiStateChanged came in) stays
    /// hidden until its <c>boss_wake</c> clip starts; then the bar comes down from above over <see cref="RevealSeconds"/> (OutQuad) —
    /// a wake skipped by FinishAll shows the end state at once. A boss already awake on arrival (continue, attach) is shown at once.
    /// Phase 2 (the <c>boss_phase</c> clip start): the frame blinks <see cref="UiStyles.BarFrameDanger"/> 0.2 s on / 0.2 s off three
    /// times (1.2 s) and the bar shakes 1 up sideways for 0.30 s (none when skipped by FinishAll). The phase text label is gone (the
    /// P-22 phase banner replaces it). Alpha × <c>AppServices.HudAlpha</c> (P-23). Time from <see cref="WindowContext.Clock"/>.</para>
    /// </summary>
    public sealed class BossBarLayer : IUiLayer
    {
        public const string Name = "hud-boss";
        public const float FlashSeconds = 1.2f, BlinkSeconds = 0.2f, RevealSeconds = 0.25f, ShakeSeconds = 0.30f, ShakeStep = 0.05f;

        private readonly WindowContext _ctx;
        private readonly HashSet<int> _wakePending = new HashSet<int>();
        private float _flashFrom = -1f, _revealFrom = -1f, _shakeFrom = -1f;
        private int _flashBoss, _revealBoss;

        public BossBarLayer(WindowContext ctx)
        {
            _ctx = ctx;
            EventPlayer p = ctx.S.Player;
            if (p == null) return;
            p.StepStarted += OnStepStarted;
            p.ClipStarted += OnClipStarted;
        }

        public int Order => 210;

        public bool Visible
        {
            get
            {
                if (!_ctx.OnGameScreen || _ctx.S.HudAlpha <= 0f) return false;
                Creature boss = Boss(_ctx.World);
                return boss != null && !_wakePending.Contains(boss.Id);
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
                Creature boss = Boss(_ctx.World);
                if (boss == null || _wakePending.Contains(boss.Id)) return 0f;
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

        /// <summary>The awake living boss of the floor shown by the bar (creation order), or null.</summary>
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

        private void OnStepStarted(StepResult r)
        {
            World w = _ctx.World;
            foreach (GameEvent e in r.Events)
            {
                if (e is FloorEnteredEvent) _wakePending.Clear();
                if (e is AiStateChangedEvent ai && Gameplay.ClipPlanner.IsBossWake(e, w)) _wakePending.Add(ai.Id);
            }
        }

        private void OnClipStarted(Clip c)
        {
            if (c == null) return;
            bool finishing = _ctx.S.Player != null && _ctx.S.Player.Finishing;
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
        }

        /// <summary>
        /// P-28 body (up = <see cref="UiZoom.U"/> px): centred at the top of the <c>hud-boss</c> slot — the boss portrait
        /// <see cref="PortraitUp"/>² on the left (the phase-2 picture from phase 2 when it exists, <see cref="PortraitKey"/>), then a
        /// column <see cref="BarWidthUp"/> wide: the name (<see cref="TextUp"/>, left) and "n/m" (right) above the
        /// <see cref="BarWidthUp"/>×<see cref="BarHeightUp"/> bar (frame <see cref="UiStyles.BarFrame"/> / blinking
        /// <see cref="UiStyles.BarFrameDanger"/>, fill <see cref="UiStyles.FillDanger"/>). Reveal moves it all up, the shake sideways.
        /// </summary>
        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            World w = _ctx.World;
            Creature boss = Boss(w);
            if (boss == null || _wakePending.Contains(boss.Id)) return;
            bool flash = Flashing && _flashBoss == boss.Id;
            Rect slot = UiLayout.Hud(screenWidth, screenHeight)[UiNames.HudBoss];
            int u = UiZoom.U(screenWidth, screenHeight);
            float width = (PortraitUp + GapUp + BarWidthUp) * u;
            float x0 = Mathf.Round(slot.center.x - width / 2f) + ShakeUp * u;
            float y0 = slot.y - (1f - Reveal) * (slot.y + (PortraitUp + 1) * u);
            float bx = x0 + (PortraitUp + GapUp) * u;
            var portrait = new Rect(x0, y0, PortraitUp * u, PortraitUp * u);
            var text = new Rect(bx, y0, BarWidthUp * u, (PortraitUp - BarHeightUp) * u);
            var bar = new Rect(bx, y0 + (PortraitUp - BarHeightUp) * u, BarWidthUp * u, BarHeightUp * u);
            int max = boss.MaxHp;
            float fill = max > 0 ? Mathf.Clamp01(boss.Hp / (float)max) : 0f;
            var items = new List<UiItem>
            {
                UiItems.Icon(PortraitName, portrait, PortraitKey(boss, ShownPhase(boss), _ctx.S.Sprites)),
            };
            UiItems.AddMeter(items, Name, bar, fill, flash ? UiStyles.BarFrameDanger : UiStyles.BarFrame, UiStyles.FillDanger, null);
            items.Add(new UiItem
            {
                Name = NameLabel, Kind = UiItemKind.Label, Rect = text, Text = WindowTexts.CreatureName(boss), Style = UiStyles.Small,
                FontPx = TextUp * u, TextColor = NameColor, Outline = true, ClickThrough = true,
            });
            items.Add(new UiItem
            {
                Name = HpLabel, Kind = UiItemKind.Label, Rect = text, Text = WindowTexts.Num(boss.Hp) + "/" + WindowTexts.Num(max),
                Style = UiStyles.SmallRight, FontPx = TextUp * u, TextColor = NameColor, Outline = true, ClickThrough = true,
            });
            UiItems.AddAllFaded(into, items, Mathf.Clamp01(_ctx.S.HudAlpha));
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
