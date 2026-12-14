using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// Plays Core step results as clips (IC-21c, replaces IC-18's player). Playback only — it never calls Core, and whatever it shows,
    /// the end-of-step <c>BoardView.SyncFromWorld</c> (GameApp, <see cref="StepFinished"/>) makes the board equal to the rules.
    /// <para>A step is planned when it starts (<see cref="ClipPlanner"/> with the board's visibility at that moment) and its clips
    /// play in order. Blocking clips hold the queue for their length (fast setting × 0.5, at least 1/60 s); Overlay clips start and
    /// let the next clip start in the same frame; Stage clips are handed to <see cref="Stage"/> (none before 062 → 0 s). Input never
    /// cuts a clip (P-03): only <see cref="FinishAll"/> — window-opening input and screen changes — ends everything at once.</para>
    /// <para>058 board work: the move clip moves all movers together (Linear, 1 ap hop, P-02) and turns them (P-05); the melee clip
    /// turns the attacker, lunges and shows the numbers at the impact (0.10 s); HP changes outside an attack show their number at the
    /// clip start (0 s, P-02); a faint hides the creature at its end; a floor arrival redraws the board. Time = Tick(dt) ×
    /// <see cref="FxSettings.TimeScale"/> only.</para>
    /// </summary>
    public sealed class EventPlayer
    {
        /// <summary>P-02 move clip: every mover of a step together.</summary>
        public const float MoveSeconds = 0.10f;

        private static readonly Color StrongColour = new Color(1f, 0.86f, 0.25f, 1f);
        private static readonly Color WeakColour = new Color(0.62f, 0.62f, 0.62f, 1f);
        private static readonly Color HealColour = new Color(0.45f, 0.9f, 0.45f, 1f);

        private readonly BoardView _board;
        private readonly FxSettings _fx;
        private readonly Queue<StepResult> _queue = new Queue<StepResult>();
        private StepResult _step;
        private readonly Dictionary<int, Pos> _targetCells = new Dictionary<int, Pos>();
        private IReadOnlyList<Clip> _clips;
        private int _clipIndex;
        private Clip _clip;
        private float _clipTime, _clipLength;
        private bool _impactDone, _stageBegun;
        private int _serial;

        public EventPlayer(BoardView board, FxSettings fx)
        {
            _board = board;
            _fx = fx ?? new FxSettings();
        }

        /// <summary>The world being shown (GameApp: the host session's world). May return null.</summary>
        public Func<World> WorldSource { get; set; }

        /// <summary>The presentation settings this player reads (Fast, TimeScale).</summary>
        public FxSettings Fx => _fx;

        /// <summary>A step started playing (sound step reset, HUD refresh — AppServices.StepPlayed).</summary>
        public event Action<StepResult> StepStarted;

        /// <summary>A clip started (also clips skipped by <see cref="FinishAll"/>, in order).</summary>
        public event Action<Clip> ClipStarted;

        /// <summary>The impact moment of a clip (<see cref="Clip.ImpactAt"/> ≥ 0).</summary>
        public event Action<Clip> Impact;

        /// <summary>Compatibility: every event of a clip when the clip starts.</summary>
        public event Action<GameEvent> EventStarted;

        /// <summary>All Blocking/Stage clips of a step are over (board sync, buffer drop rules, RunEnded → result flow).</summary>
        public event Action<StepResult> StepFinished;

        /// <summary>A clip (overlay included) runs or a step waits.</summary>
        public bool Busy => Blocking;

        /// <summary>A Blocking/Stage clip runs or a step waits — input is ready only when this is false (F-027 2).</summary>
        public bool Blocking => _step != null || _queue.Count > 0;

        /// <summary>= !<see cref="Blocking"/>.</summary>
        public bool InputReady => !Blocking;

        /// <summary>True only inside <see cref="FinishAll"/>.</summary>
        public bool Finishing { get; private set; }

        /// <summary>The Blocking/Stage clip playing now; none → null.</summary>
        public Clip Current => _clip;

        /// <summary>A Stage clip runs on the <see cref="Stage"/> host.</summary>
        public bool StageActive => _clip != null && _clip.Class == ClipClass.Stage && _stageBegun && Stage != null;

        /// <summary>062: the host of Stage clips; null → Stage clips last 0 s.</summary>
        public IStageClipHost Stage { get; set; }

        public int StepsFinished { get; private set; }

        /// <summary>Clips started so far (tests).</summary>
        public int ClipsStarted => _serial;

        /// <summary>Seconds into <see cref="Current"/> (tests).</summary>
        public float ClipTime => _clipTime;

        /// <summary>Length of <see cref="Current"/> under the speed setting (tests).</summary>
        public float ClipLength => _clipLength;

        /// <summary>Queues a step (null ignored). Its clips are planned when it starts.</summary>
        public void Enqueue(StepResult r)
        {
            if (r != null) _queue.Enqueue(r);
        }

        /// <summary>Advances playback by dt × TimeScale; zero-length clips finish within the call.</summary>
        public void Tick(float dt)
        {
            float scale = _fx.TimeScale > 0f ? _fx.TimeScale : 0f;
            float left = dt < 0f || float.IsNaN(dt) ? 0f : dt * scale;
            if (float.IsPositiveInfinity(dt)) left = float.PositiveInfinity;
            Advance(left);
        }

        /// <summary>
        /// Window-opening input and screen changes only (F-027 2): every queued step to its end now — clips not started yet still raise
        /// <see cref="ClipStarted"/>/<see cref="Impact"/> once and the steps' <see cref="StepFinished"/> follow in order. A Stage clip
        /// gets <see cref="IStageClipHost.FinishNow"/>. <see cref="Finishing"/> is true meanwhile.
        /// </summary>
        public void FinishAll()
        {
            if (Finishing) return;
            Finishing = true;
            try
            {
                Advance(float.PositiveInfinity);
            }
            finally
            {
                Finishing = false;
            }
        }

        /// <summary>Drops the queue and the current step without playing them (AttachHost, new run).</summary>
        public void Clear()
        {
            _queue.Clear();
            _step = null;
            _clips = null;
            _clip = null;
            _clipTime = 0f;
            _clipLength = 0f;
            _stageBegun = false;
            _board?.EndMoves();
        }

        // ------------------------------------------------------------------ clips

        private void Advance(float left)
        {
            int guard = 0;
            while (guard++ < 100000)
            {
                if (_clip == null && !NextClip()) return;
                if (_clip.Class == ClipClass.Stage && _stageBegun)
                {
                    if (Finishing) Stage.FinishNow();
                    else if (left > 0f && !float.IsPositiveInfinity(left)) Stage.Tick(left);
                    if (!Stage.Done && !Finishing) return;
                    EndClip();
                    left = 0f;
                    continue;
                }
                float need = _clipLength - _clipTime;
                if (left >= need)
                {
                    left = float.IsPositiveInfinity(left) ? left : left - need;
                    _clipTime = _clipLength;
                    EndClip();
                    continue;
                }
                _clipTime += left;
                Progress(_clipLength > 0f ? _clipTime / _clipLength : 1f);
                return;
            }
        }

        private bool NextClip()
        {
            while (true)
            {
                if (_step != null && _clipIndex < _clips.Count)
                {
                    Clip c = _clips[_clipIndex++];
                    c.Id = ++_serial;
                    BeginClip(c);
                    if (c.Class == ClipClass.Overlay)
                    {
                        // Overlay clips do not hold the queue (PRESENTATION §1.5); their board work is done at the start.
                        if (c.ImpactAt >= 0f) Impact?.Invoke(c);
                        continue;
                    }
                    _clip = c;
                    _clipTime = 0f;
                    _impactDone = false;
                    _stageBegun = false;
                    _clipLength = c.Class == ClipClass.Blocking ? _fx.BlockingSeconds(c.Seconds) : 0f;
                    if (c.Class == ClipClass.Stage && Stage != null)
                    {
                        Stage.Begin(c, _step);
                        _stageBegun = true;
                    }
                    return true;
                }
                if (_step != null)
                {
                    StepResult done = _step;
                    _step = null;
                    _clips = null;
                    StepsFinished++;
                    StepFinished?.Invoke(done);
                }
                if (_queue.Count == 0) return false;
                _step = _queue.Dequeue();
                World w = WorldSource?.Invoke();
                ClipVisibility vis = _board != null ? _board.Visibility() : ClipVisibility.All();
                _clips = ClipPlanner.Plan(_step, w, vis);
                _clipIndex = 0;
                StepStarted?.Invoke(_step);
            }
        }

        private void BeginClip(Clip c)
        {
            ClipStarted?.Invoke(c);
            for (int i = 0; i < c.Events.Count; i++) EventStarted?.Invoke(c.Events[i]);
            if (_board == null) return;
            World w = WorldSource?.Invoke();
            switch (c.Kind)
            {
                case "move":
                    foreach (GameEvent e in c.Events)
                    {
                        if (!(e is CreatureMovedEvent m) || (m.How != MoveKind.Step && m.How != MoveKind.Swap)) continue;
                        if (m.To.X != m.From.X) _board.SetFacing(m.Id, m.To.X < m.From.X);
                        _board.BeginMove(m.Id, m.From, m.To);
                    }
                    break;
                case "melee":
                    // The cells are taken now, as drawn (review 058 R-6): a target the rules removed in this step (a killing blow)
                    // is still on the board until its faint clip, but no longer in the post-step World.
                    _targetCells.Clear();
                    foreach (GameEvent e in c.Events)
                    {
                        if (e is AttackResolvedEvent ar && !_targetCells.ContainsKey(ar.TargetId))
                            _targetCells[ar.TargetId] = DrawnCell(ar.TargetId, w) ?? DrawnCell(ar.UserId, w) ?? new Pos(0, 0);
                    }
                    foreach (GameEvent e in c.Events)
                    {
                        if (!(e is AttackResolvedEvent a)) continue;
                        FaceTowards(a.UserId, TargetCell(a, w), w);
                        break;
                    }
                    break;
            }
            for (int i = 0; i < c.Events.Count; i++)
            {
                switch (c.Events[i])
                {
                    case FloorEnteredEvent _:
                        _board.SyncFromWorld(w);
                        break;
                    case CreatureRemovedEvent removed:
                        _board.HideCreature(removed.Id);
                        break;
                    case HpChangedEvent h when c.Kind != "melee":
                        ShowHp(h, w);
                        break;
                    case CreatureMovedEvent t when t.How == MoveKind.Teleport || t.How == MoveKind.Place:
                        if (t.To.X != t.From.X) _board.SetFacing(t.Id, t.To.X < t.From.X);
                        break;
                }
            }
        }

        private void Progress(float t)
        {
            Clip c = _clip;
            if (c == null) return;
            if (!_impactDone && c.ImpactAt >= 0f && _clipTime + 1e-5f >= ImpactTime(c)) FireImpact(c);
            if (_board == null) return;
            switch (c.Kind)
            {
                case "move":
                    _board.SetMoveProgress(t);
                    break;
                case "melee":
                    AttackResolvedEvent a = FirstAttack(c);
                    if (a != null) _board.Lunge(a.UserId, TargetCell(a, WorldSource?.Invoke()), t);
                    break;
            }
        }

        private void EndClip()
        {
            Clip c = _clip;
            _clip = null;
            _clipTime = 0f;
            _clipLength = 0f;
            _stageBegun = false;
            if (c == null) return;
            if (!_impactDone && c.ImpactAt >= 0f) FireImpact(c);
            if (_board == null) return;
            switch (c.Kind)
            {
                case "move":
                    _board.EndMoves();
                    break;
                case "melee":
                    AttackResolvedEvent a = FirstAttack(c);
                    if (a != null) _board.Lunge(a.UserId, TargetCell(a, WorldSource?.Invoke()), 1f);
                    break;
                case "faint":
                    foreach (GameEvent e in c.Events)
                    {
                        if (e is CreatureFaintedEvent f) _board.HideCreature(f.Id);
                    }
                    break;
            }
        }

        private float ImpactTime(Clip c) => c.Seconds > 0f ? c.ImpactAt * (_clipLength / c.Seconds) : 0f;

        private void FireImpact(Clip c)
        {
            _impactDone = true;
            if (_board != null && c.Kind == "melee")
            {
                World w = WorldSource?.Invoke();
                foreach (GameEvent e in c.Events)
                {
                    if (e is AttackResolvedEvent a) ShowAttackNumber(a, w);
                }
            }
            Impact?.Invoke(c);
        }

        private static AttackResolvedEvent FirstAttack(Clip c)
        {
            foreach (GameEvent e in c.Events)
            {
                if (e is AttackResolvedEvent a) return a;
            }
            return null;
        }

        private void FaceTowards(int id, Pos target, World w)
        {
            Pos? self = DrawnCell(id, w);
            if (!self.HasValue) return;
            if (target.X != self.Value.X) _board.SetFacing(id, target.X < self.Value.X);
        }

        /// <summary>
        /// The cell a creature is drawn on now (review 058 R-6): its board sprite while shown (also after the rules removed it in
        /// this step), else this step's <c>CreatureFainted</c> cell, else its World cell; unknown → null.
        /// </summary>
        private Pos? DrawnCell(int id, World w)
        {
            if (_board != null && _board.IsCreatureShown(id))
            {
                Vector2 c = _board.SpriteCenter(id);
                return new Pos(Mathf.FloorToInt(c.x), Mathf.FloorToInt(-c.y));
            }
            if (_step != null)
            {
                foreach (GameEvent e in _step.Events)
                {
                    if (e is CreatureFaintedEvent f && f.Id == id) return f.Cell;
                }
            }
            Creature cr = w?.Get(id);
            return cr != null ? cr.Pos : (Pos?)null;
        }

        /// <summary>The attack's target cell as taken when its clip began (<see cref="DrawnCell"/>); the user's cell as a fallback.</summary>
        private Pos TargetCell(AttackResolvedEvent a, World w)
        {
            if (_targetCells.TryGetValue(a.TargetId, out Pos p)) return p;
            return DrawnCell(a.TargetId, w) ?? DrawnCell(a.UserId, w) ?? new Pos(0, 0);
        }

        private void ShowAttackNumber(AttackResolvedEvent a, World w)
        {
            Pos cell = TargetCell(a, w);
            if (!a.Hit)
            {
                _board.ShowNumber(cell, "-", WeakColour, 1.2f, a.TargetId);
                return;
            }
            string text = a.Damage.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (a.Effectiveness > 100) _board.ShowNumber(cell, text, StrongColour, 2f, a.TargetId);
            else if (a.Effectiveness < 100) _board.ShowNumber(cell, text, WeakColour, 1.1f, a.TargetId);
            else _board.ShowNumber(cell, text, Color.white, 1.5f, a.TargetId);
        }

        private void ShowHp(HpChangedEvent h, World w)
        {
            if (h.Delta == 0) return;
            Creature c = w?.Get(h.Id);
            if (c == null) return;
            string n = Math.Abs(h.Delta).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (h.Delta > 0) _board.ShowNumber(c.Pos, "+" + n, HealColour, 1.5f, h.Id);
            else _board.ShowNumber(c.Pos, n, Color.white, 1.5f, h.Id);
        }
    }
}
