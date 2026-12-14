using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>PRESENTATION §1.5 clip classes: Blocking (B), Overlay (N), Stage (S).</summary>
    public enum ClipClass
    {
        Blocking,
        Overlay,
        Stage,
    }

    /// <summary>
    /// One playback unit of a step (IC-21c, immutable apart from the serial <see cref="Id"/> the player gives it when it starts).
    /// Every event of a step is in exactly one clip.
    /// </summary>
    public sealed class Clip
    {
        public Clip(ClipClass cls, string kind, float seconds, float impactAt, IReadOnlyList<GameEvent> events)
        {
            Class = cls;
            Kind = kind ?? throw new ArgumentNullException(nameof(kind));
            Seconds = seconds > 0f ? seconds : 0f;
            ImpactAt = impactAt;
            Events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public ClipClass Class { get; }

        /// <summary>PRESENTATION §1.9 row name: "move", "melee", "faint", "instant", … .</summary>
        public string Kind { get; }

        /// <summary>Length at normal speed (fast: Blocking only × 0.5, at least 1/60 — applied by the player).</summary>
        public float Seconds { get; }

        /// <summary>The impact moment (seconds from the clip start); −1 = none.</summary>
        public float ImpactAt { get; }

        /// <summary>The events this clip plays, in step order.</summary>
        public IReadOnlyList<GameEvent> Events { get; }

        /// <summary>Playback serial (sound "once per clip" key, IC-21f); 0 until the clip starts.</summary>
        public int Id { get; internal set; }

        public override string ToString() => Class + " " + Kind + " " + Seconds + "s (" + Events.Count + " events)";
    }

    /// <summary>
    /// What the board showed when the playback of a step started (IC-21c, PRESENTATION §1.6): creatures drawn on the board (party
    /// always) and cells in party vision. Made by <c>BoardView.Visibility()</c>; a copy, later syncs do not change it.
    /// </summary>
    public sealed class ClipVisibility
    {
        private readonly HashSet<int> _shown;
        private readonly bool[] _cells;
        private readonly int _width, _height;
        private readonly bool _all;

        /// <summary>Snapshot: <paramref name="shownCreatures"/> + party members of <paramref name="w"/>, cells by
        /// <c>World.IsPartyVisible</c> now. w null → no cells visible.</summary>
        public ClipVisibility(IEnumerable<int> shownCreatures, World w)
        {
            _shown = shownCreatures != null ? new HashSet<int>(shownCreatures) : new HashSet<int>();
            if (w?.Floor == null)
            {
                _cells = new bool[0];
                return;
            }
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                if (w.Creatures[i].Side != Side.Wild) _shown.Add(w.Creatures[i].Id);
            }
            _width = w.Floor.Grid.Width;
            _height = w.Floor.Grid.Height;
            _cells = new bool[_width * _height];
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++) _cells[y * _width + x] = w.IsPartyVisible(new Pos(x, y));
            }
        }

        private ClipVisibility()
        {
            _all = true;
            _shown = new HashSet<int>();
            _cells = new bool[0];
        }

        /// <summary>Everything counts as visible (tests of the clip rules).</summary>
        public static ClipVisibility All() => new ClipVisibility();

        public bool CreatureShown(int id) => _all || _shown.Contains(id);

        public bool CellVisible(Pos p)
        {
            if (_all) return true;
            if (p.X < 0 || p.Y < 0 || p.X >= _width || p.Y >= _height) return false;
            return _cells[p.Y * _width + p.X];
        }
    }

    /// <summary>
    /// Receives Stage clips (floor card, defeat, victory — 062's TransitionDirector). The player hands a Stage clip over and waits for
    /// <see cref="Done"/>. IC-21c.
    /// </summary>
    public interface IStageClipHost
    {
        void Begin(Clip clip, StepResult step);

        bool Done { get; }

        /// <summary>True while the stage plays (no input except its own, F-027 2).</summary>
        bool BlocksInput { get; }

        /// <summary>The stage's own fixed input ("계속" of the region story); true = used.</summary>
        bool HandleInput(Systems.InputFrame f);

        void Tick(float dt);

        /// <summary>Only on the FinishAll path of a screen change (input never ends a stage, F-027 2).</summary>
        void FinishNow();
    }
}
