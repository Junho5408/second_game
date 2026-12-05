using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// Plays Core step results (ARCHITECTURE §5, IC-18). Playback only — it never calls Core, and whatever it shows, the
    /// end-of-step <c>BoardView.SyncFromWorld</c> (GameApp, <see cref="StepFinished"/>) makes the board equal to the rules.
    /// <para>Clip lengths (CONTENT §14): a move 0.12 s (fast setting 0.06 s), consecutive moves of different non-hero creatures
    /// (and the partner of a hero swap) play together; an attack 0.2 s with the damage number at 60 %; an HP change that is not part
    /// of an attack 0.1 s; a faint 0.15 s; everything else 0 s. <see cref="FinishAll"/> ends everything at once (F-024 AC-04: input
    /// during playback).</para>
    /// </summary>
    public sealed class EventPlayer
    {
        public const float NormalMoveSeconds = 0.12f, FastMoveSeconds = 0.06f;
        public const float AttackSeconds = 0.2f, HitPoint = 0.6f, HpSeconds = 0.1f, FaintSeconds = 0.15f;

        private static readonly Color StrongColour = new Color(1f, 0.86f, 0.25f, 1f);
        private static readonly Color WeakColour = new Color(0.62f, 0.62f, 0.62f, 1f);
        private static readonly Color HealColour = new Color(0.45f, 0.9f, 0.45f, 1f);

        private readonly BoardView _board;
        private readonly Queue<StepResult> _queue = new Queue<StepResult>();
        private StepResult _step;
        private List<Clip> _clips;
        private int _clipIndex;
        private Clip _clip;
        private float _clipTime;

        public EventPlayer(BoardView board)
        {
            _board = board;
        }

        /// <summary>The world being shown (GameApp: the host session's world). Used to tell the hero apart; may return null.</summary>
        public Func<World> WorldSource { get; set; }

        /// <summary>Seconds per one-cell move: 0.12 (normal) / 0.06 (fast setting).</summary>
        public float MoveSeconds { get; set; } = NormalMoveSeconds;

        /// <summary>Raised when a step starts playing (sound step reset, HUD refresh).</summary>
        public event Action<StepResult> StepStarted;

        /// <summary>Raised for every event when its clip starts (sound).</summary>
        public event Action<GameEvent> EventStarted;

        /// <summary>Raised when a step has finished playing (GameApp syncs the board, RunEnded → result screen).</summary>
        public event Action<StepResult> StepFinished;

        /// <summary>A step is playing or waiting.</summary>
        public bool Busy => _step != null || _queue.Count > 0;

        public int StepsFinished { get; private set; }

        /// <summary>Queues a step (null ignored).</summary>
        public void Enqueue(StepResult r)
        {
            if (r != null) _queue.Enqueue(r);
        }

        /// <summary>Advances playback by <paramref name="dt"/> seconds; zero-length clips finish within the call.</summary>
        public void Tick(float dt)
        {
            float left = dt < 0f ? 0f : dt;
            while (true)
            {
                if (_clip == null && !NextClip()) return;
                float need = _clip.Duration - _clipTime;
                if (left >= need)
                {
                    left -= need;
                    EndClip();
                    continue;
                }
                _clipTime += left;
                Progress(_clip, _clip.Duration > 0f ? _clipTime / _clip.Duration : 1f);
                return;
            }
        }

        /// <summary>Plays every queued step to its end immediately (all events still reach <see cref="EventStarted"/>).</summary>
        public void FinishAll() => Tick(float.PositiveInfinity);

        /// <summary>Drops the queue and the current step without playing them (AttachHost, new run).</summary>
        public void Clear()
        {
            _queue.Clear();
            _step = null;
            _clips = null;
            _clip = null;
            _clipTime = 0f;
            _board?.EndMoves();
        }

        // ------------------------------------------------------------------ clips

        private enum ClipKind
        {
            Instant,
            Move,
            Attack,
            Hp,
            Faint,
        }

        private sealed class Clip
        {
            public ClipKind Kind;
            public float Duration;
            public readonly List<GameEvent> Events = new List<GameEvent>();
            public bool NumberShown;
        }

        private bool NextClip()
        {
            while (true)
            {
                if (_step != null && _clipIndex < _clips.Count)
                {
                    _clip = _clips[_clipIndex++];
                    _clipTime = 0f;
                    BeginClip(_clip);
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
                _clips = BuildClips(_step);
                _clipIndex = 0;
                StepStarted?.Invoke(_step);
            }
        }

        private List<Clip> BuildClips(StepResult r)
        {
            World w = WorldSource?.Invoke();
            int heroId = w != null ? w.Party.HeroId : 0;
            var clips = new List<Clip>();
            IReadOnlyList<GameEvent> events = r.Events;
            for (int i = 0; i < events.Count; i++)
            {
                GameEvent e = events[i];
                switch (e)
                {
                    case CreatureMovedEvent m when m.How == MoveKind.Step || m.How == MoveKind.Swap:
                    {
                        var clip = new Clip { Kind = ClipKind.Move, Duration = MoveSeconds };
                        clip.Events.Add(e);
                        var ids = new HashSet<int> { m.Id };
                        bool heroLead = m.Id == heroId;
                        while (i + 1 < events.Count && events[i + 1] is CreatureMovedEvent n && (n.How == MoveKind.Step || n.How == MoveKind.Swap) &&
                               !ids.Contains(n.Id) && n.Id != heroId && (!heroLead || n.How == MoveKind.Swap))
                        {
                            clip.Events.Add(n);
                            ids.Add(n.Id);
                            i++;
                        }
                        clips.Add(clip);
                        break;
                    }
                    case AttackResolvedEvent a:
                    {
                        var clip = new Clip { Kind = ClipKind.Attack, Duration = AttackSeconds };
                        clip.Events.Add(a);
                        // The HP change of this hit belongs to the attack (no extra time).
                        if (i + 1 < events.Count && events[i + 1] is HpChangedEvent h && h.Id == a.TargetId)
                        {
                            clip.Events.Add(h);
                            i++;
                        }
                        clips.Add(clip);
                        break;
                    }
                    case HpChangedEvent _:
                        clips.Add(Single(ClipKind.Hp, HpSeconds, e));
                        break;
                    case CreatureFaintedEvent _:
                        clips.Add(Single(ClipKind.Faint, FaintSeconds, e));
                        break;
                    default:
                        clips.Add(Single(ClipKind.Instant, 0f, e));
                        break;
                }
            }
            return clips;
        }

        private static Clip Single(ClipKind kind, float duration, GameEvent e)
        {
            var c = new Clip { Kind = kind, Duration = duration };
            c.Events.Add(e);
            return c;
        }

        private void BeginClip(Clip c)
        {
            for (int i = 0; i < c.Events.Count; i++) EventStarted?.Invoke(c.Events[i]);
            if (_board == null) return;
            switch (c.Kind)
            {
                case ClipKind.Move:
                    foreach (GameEvent e in c.Events)
                    {
                        var m = (CreatureMovedEvent)e;
                        _board.BeginMove(m.Id, m.From, m.To);
                    }
                    break;
                case ClipKind.Hp:
                    ShowHp((HpChangedEvent)c.Events[0]);
                    c.NumberShown = true;
                    break;
                case ClipKind.Instant:
                    GameEvent first = c.Events[0];
                    if (first is FloorEnteredEvent) _board.SyncFromWorld(WorldSource?.Invoke());
                    else if (first is CreatureRemovedEvent removed) _board.HideCreature(removed.Id);
                    break;
            }
        }

        private void Progress(Clip c, float t)
        {
            if (_board == null) return;
            switch (c.Kind)
            {
                case ClipKind.Move:
                    _board.SetMoveProgress(t);
                    break;
                case ClipKind.Attack:
                    var a = (AttackResolvedEvent)c.Events[0];
                    _board.Lunge(a.UserId, TargetCell(a), t);
                    if (!c.NumberShown && t >= HitPoint)
                    {
                        ShowAttackNumber(a);
                        c.NumberShown = true;
                    }
                    break;
            }
        }

        private void EndClip()
        {
            Clip c = _clip;
            _clip = null;
            _clipTime = 0f;
            if (_board == null) return;
            switch (c.Kind)
            {
                case ClipKind.Move:
                    _board.EndMoves();
                    break;
                case ClipKind.Attack:
                    var a = (AttackResolvedEvent)c.Events[0];
                    _board.Lunge(a.UserId, TargetCell(a), 1f);
                    if (!c.NumberShown) ShowAttackNumber(a);
                    break;
                case ClipKind.Faint:
                    _board.HideCreature(((CreatureFaintedEvent)c.Events[0]).Id);
                    break;
            }
        }

        private Pos TargetCell(AttackResolvedEvent a)
        {
            World w = WorldSource?.Invoke();
            Creature target = w?.Get(a.TargetId);
            if (target != null) return target.Pos;
            Creature user = w?.Get(a.UserId);
            return user != null ? user.Pos : new Pos(0, 0);
        }

        private void ShowAttackNumber(AttackResolvedEvent a)
        {
            World w = WorldSource?.Invoke();
            Creature target = w?.Get(a.TargetId);
            Pos cell = target != null ? target.Pos : TargetCell(a);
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

        private void ShowHp(HpChangedEvent h)
        {
            if (h.Delta == 0) return;
            World w = WorldSource?.Invoke();
            Creature c = w?.Get(h.Id);
            if (c == null) return;
            string n = Math.Abs(h.Delta).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (h.Delta > 0) _board.ShowNumber(c.Pos, "+" + n, HealColour, 1.5f, h.Id);
            else _board.ShowNumber(c.Pos, n, Color.white, 1.5f, h.Id);
        }
    }
}
