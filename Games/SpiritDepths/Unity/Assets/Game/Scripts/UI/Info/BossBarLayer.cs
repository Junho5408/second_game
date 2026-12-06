using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The boss HP bar (F-018 AC-14, IC-18 <c>hud-boss</c> — P14's <see cref="UiLayout.Hud"/> reserves the rectangle, P15 draws
    /// it). Order 210 (over the HUD, under the windows), game screen only. Shown while a living boss of the current floor is awake
    /// (its AI is not <c>Sleeping</c> — R-017: a boss wakes when it sees the party): a meter made with
    /// <see cref="UiItems.AddMeter"/> (AD-45 ④ — frame <see cref="UiStyles.BarFrame"/>, fill <see cref="UiStyles.FillDanger"/>,
    /// text "&lt;name&gt;  HP n/m"), so it shrinks with every damage (it reads the world each rebuild). With two bosses awake the
    /// first in creation order is shown.
    /// <para>Phase 2 (BossPhaseChanged, played by the EventPlayer): a short flash for <see cref="FlashSeconds"/> (≤ 1.5 s) — the
    /// line <c>hud-boss-phase</c> "&lt;name&gt; 2페이즈!" under the bar and the bar text marked; Core writes the log line.
    /// Time from <see cref="WindowContext.Clock"/>.</para>
    /// </summary>
    public sealed class BossBarLayer : IUiLayer
    {
        public const string Name = "hud-boss";
        public const string PhaseName = "hud-boss-phase";
        public const float FlashSeconds = 1.2f;

        private readonly WindowContext _ctx;
        private readonly List<UiItem> _items = new List<UiItem>();
        private float _flashUntil = -1f;
        private int _flashBoss;
        private string _key;

        public BossBarLayer(WindowContext ctx)
        {
            _ctx = ctx;
            if (ctx.S.Player != null) ctx.S.Player.EventStarted += OnEvent;
        }

        public int Order => 210;

        public bool Visible => _ctx.OnGameScreen && Boss(_ctx.World) != null;

        /// <summary>The phase flash is showing.</summary>
        public bool Flashing => _flashUntil >= 0f && _ctx.Now < _flashUntil;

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

        private void OnEvent(GameEvent e)
        {
            if (e is BossPhaseChangedEvent p)
            {
                _flashBoss = p.BossId;
                _flashUntil = _ctx.Now + FlashSeconds;
            }
        }

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            World w = _ctx.World;
            Creature boss = Boss(w);
            if (boss == null) return;
            bool flash = Flashing && _flashBoss == boss.Id;
            string name = WindowTexts.CreatureName(boss);
            string text = name + "  HP " + WindowTexts.Num(boss.Hp) + "/" + WindowTexts.Num(boss.MaxHp) + (boss.BossPhase >= 2 ? "  · 2페이즈" : string.Empty);
            string key = text + "|" + flash + "|" + screenWidth + "x" + screenHeight;
            if (key != _key)
            {
                _key = key;
                _items.Clear();
                Rect r = UiLayout.Hud(screenWidth, screenHeight)[UiNames.HudBoss];
                int max = boss.MaxHp;
                float fill = max > 0 ? Mathf.Clamp01(boss.Hp / (float)max) : 0f;
                UiItems.AddMeter(_items, Name, r, fill, flash ? UiStyles.BarFrameDanger : UiStyles.BarFrame, UiStyles.FillDanger, text);
                if (flash) _items.Add(UiItems.Label(PhaseName, WindowLayout.BossPhase(screenWidth, screenHeight), name + " 2페이즈!", UiStyles.Warning));
            }
            UiItems.AddAll(into, _items);
        }
    }
}
