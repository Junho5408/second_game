using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// The sound path of playback (IC-21f, P-18, SPIRITDEPTHS-060): every clip's events go through <see cref="SfxTable.For"/> with
    /// the step's visibility (<see cref="EventPlayer.StepVisibility"/>, §1.6) and the hero id. Cues marked <c>AtImpact</c> are played
    /// on <see cref="EventPlayer.Impact"/>, the rest on <see cref="EventPlayer.ClipStarted"/> — so a hit sounds in the impact frame and
    /// only the swing at the clip start (P-08 AC-03). <see cref="SoundBoard.Play"/> filters once per clip id and 0.04 s. Clips skipped
    /// by <c>FinishAll</c> still raise both events once, so their sounds go through the same filters.
    /// </summary>
    public sealed class ClipSounds
    {
        private readonly EventPlayer _player;
        private readonly Func<SoundBoard> _sound;
        private readonly Func<World> _world;

        public ClipSounds(EventPlayer player, Func<SoundBoard> sound, Func<World> world)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _sound = sound;
            _world = world;
            _player.ClipStarted += OnClipStarted;
            _player.Impact += OnImpact;
        }

        /// <summary>Unsubscribes (GameApp teardown).</summary>
        public void Detach()
        {
            _player.ClipStarted -= OnClipStarted;
            _player.Impact -= OnImpact;
        }

        /// <summary>The cues one clip asks for at its start (<paramref name="impact"/> false) or at its impact (true) — tests. 064: a
        /// clip without an impact moment plays its impact cues at its start; <paramref name="step"/> (the step the clip belongs to) feeds
        /// the once-per-step rules of <see cref="SfxTable"/> (null → each event on its own).</summary>
        public static IReadOnlyList<SfxCue> CuesFor(Clip c, World w, ClipVisibility vis, bool impact) => CuesFor(c, w, vis, impact, null);

        /// <summary><see cref="CuesFor(Clip, World, ClipVisibility, bool)"/> with the clip's step (064).</summary>
        public static IReadOnlyList<SfxCue> CuesFor(Clip c, World w, ClipVisibility vis, bool impact, StepResult step) =>
            CuesFor(c, w, vis, impact, step, 1f);

        /// <summary>064 (review W-2): <paramref name="scale"/> = the clip's played length / its length (fast moves 0.5) for delays
        /// inside the clip.</summary>
        internal static IReadOnlyList<SfxCue> CuesFor(Clip c, World w, ClipVisibility vis, bool impact, StepResult step, float scale)
        {
            var list = new List<SfxCue>();
            if (c == null) return list;
            var ctx = new SfxContext
            {
                CreatureShown = vis != null ? (Func<int, bool>)vis.CreatureShown : null,
                HeroId = w?.Hero != null ? w.Hero.Id : 0,
                InAttackClip = ClipPlanner.IsCombat(c.Kind) && c.ImpactAt >= 0f,
                InThrowClip = c.Kind == "throw" && c.ImpactAt >= 0f,
                InTrapClip = c.Kind == "trap" && c.ImpactAt >= 0f,
                ReviveDelay = c.Kind == "revive" && c.Seconds > ClipPlanner.ReviveSeconds + 1e-4f ? ClipPlanner.FaintSeconds * scale : 0f,
                CellShown = vis != null ? (Func<Pos, bool>)vis.CellVisible : null,
                Step = step,
            };
            bool noImpact = c.ImpactAt < 0f;
            foreach (GameEvent e in c.Events)
            {
                foreach (SfxCue cue in SfxTable.For(e, w, ctx))
                {
                    if ((noImpact ? false : cue.AtImpact) == impact) list.Add(cue);
                }
            }
            return list;
        }

        private void OnClipStarted(Clip c) => Play(c, false);

        private void OnImpact(Clip c) => Play(c, true);

        private void Play(Clip c, bool impact)
        {
            SoundBoard sound = _sound?.Invoke();
            if (sound == null || c == null || c.Class == ClipClass.Stage) return;   // 062: a stage's sounds are its host's (P-20, P-23)
            foreach (SfxCue cue in CuesFor(c, _world?.Invoke(), _player.StepVisibility, impact, _player.PlayingStep, _player.ScaleOf(c)))
                sound.Play(cue, c.Id);
        }
    }
}
