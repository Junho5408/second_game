using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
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
    /// <para>058 board work: the move clip moves all movers together (Linear, 1 ap hop, P-02) and turns them (P-05); a floor arrival
    /// redraws the board. Time = Tick(dt) × <see cref="FxSettings.TimeScale"/> only.</para>
    /// <para>060 (P-08 … P-17): at a combat clip's impact every target reacts in the same frame — the P-13 text, the P-09 white
    /// flash, P-10 sparks, the P-08 flinch / dodge, the P-14 bar, the P-11 shakes and the P-12 hero flash (with <see cref="Impact"/>
    /// for the sounds); status words come 0.10 s later (impact + 0.10 × the speed factor, at the latest at the clip end). The user
    /// plays its P-17 attack / cast clip. HP changes outside an attack show at the clip start. Faints squash and flash (P-15) and leave
    /// a ghost at the clip end. Growth words (level up, evolve, recruit, new move) show at their clip start. A visible Icebound
    /// rejection shakes 1 ap.</para>
    /// </summary>
    public sealed partial class EventPlayer
    {
        /// <summary>P-02 move clip: every mover of a step together.</summary>
        public const float MoveSeconds = 0.10f;

        /// <summary>P-08: status words come 0.10 s after the impact.</summary>
        public const float StatusDelay = 0.10f;

        /// <summary>P-13 words (closed list).</summary>
        public const string MissWord = FloatTexts.MissWord, ImmuneWord = FloatTexts.ImmuneWord, LevelUpWord = FloatTexts.LevelUpWord,
                            EvolveWord = FloatTexts.EvolveWord, RecruitWord = FloatTexts.RecruitWord, RecruitFailWord = FloatTexts.RecruitFailWord,
                            NewMoveWord = FloatTexts.NewMoveWord;

        /// <summary>P-11 shakes (ap, seconds).</summary>
        public const float PartyStrongShake = 1f, PartyStrongShakeSeconds = 0.15f, HeroHurtShake = 2f, HeroHurtShakeSeconds = 0.25f,
                           HeroFaintShake = 2f, HeroFaintShakeSeconds = 0.40f, IceboundShake = 1f, IceboundShakeSeconds = 0.30f;

        /// <summary>P-12: the hero faint flash peak (the severity cap) and every hurt flash's fade.</summary>
        public const float HeroFaintFlash = 0.35f, HurtFadeSeconds = 0.8f;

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
        private ClipVisibility _vis;
        private Pos? _userCell;
        private int _ringMax = -1;          // P-16 burst ring: the move's radius in this burst clip; none → -1
        private Color32 _ringColour;
        private readonly List<KeyValuePair<float, GameEvent>> _later = new List<KeyValuePair<float, GameEvent>>();
        private readonly List<KeyValuePair<float, Action>> _cues = new List<KeyValuePair<float, Action>>();

        /// <summary>P-24 (062): boss clip shakes (ap, seconds) and the creature white flash length.</summary>
        public const float BossWakeShake = 1f, BossWakeShakeSeconds = 0.30f, BossPhaseShake = 2f, BossPhaseShakeSeconds = 0.50f,
                           BossDefeatShake = 3f, BossDefeatShakeSeconds = 0.70f, BossFlashSeconds = 0.05f, BossPictureAt = 0.30f,
                           BossSilhouetteSeconds = 0.10f, BossFaintSeconds = 0.50f;

        /// <summary>P-24: souls of a defeated boss.</summary>
        public const int BossSouls = 12;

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

        /// <summary>The board's visibility when the playing step started (§1.6) — sounds use it (ClipSounds); none → all.</summary>
        public ClipVisibility StepVisibility => _vis ?? ClipVisibility.All();

        /// <summary>060: the P-12 screen flash the hero's hurt / faint flashes go to (AppServices.Flash); null → none.</summary>
        public ScreenFlash Flash { get; set; }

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
        /// gets <see cref="IStageClipHost.FinishNow"/>. <see cref="Finishing"/> is true meanwhile. The creatures' motion effects end too
        /// (<see cref="BoardView.EndMotionEffects"/>); texts, particles and ghosts live on (§1.5).
        /// </summary>
        public void FinishAll()
        {
            if (Finishing) return;
            Finishing = true;
            try
            {
                Advance(float.PositiveInfinity);
                _board?.EndMotionEffects();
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
            _ringMax = -1;
            _later.Clear();
            _cues.Clear();
            _vis = null;
            _board?.EndMoves();
        }

        // ------------------------------------------------------------------ clips

        /// <summary>062: a clip ends when the frame time reaches its length within this tolerance — summed 0.01 s frames (float) must end
        /// a 0.40 s clip on the 40th frame, not the 41st (P-24 AC-05: phase clip at 0.40, step end at 1.00).</summary>
        private const float ClipEndTolerance = 1e-5f;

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
                if (left + ClipEndTolerance >= need)
                {
                    left = float.IsPositiveInfinity(left) ? left : Math.Max(0f, left - need);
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
                    _clipLength = LengthOf(c);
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
                _vis = vis;
                _clips = ClipPlanner.Plan(_step, w, vis);
                _clipIndex = 0;
                StepStarted?.Invoke(_step);
            }
        }

        private float LengthOf(Clip c) => c.Class == ClipClass.Blocking ? _fx.BlockingSeconds(c.Seconds) : 0f;

        /// <summary>Clip seconds → played seconds (the fast setting's factor) for times inside a clip.</summary>
        private float Scaled(Clip c, float seconds) => c.Seconds > 0f ? seconds * (LengthOf(c) / c.Seconds) : 0f;

        /// <summary>064: the clip's played length / its length (fast moves: 0.5 for Blocking clips); 1 for a clip without length.</summary>
        internal float ScaleOf(Clip c) => c != null && c.Seconds > 0f ? LengthOf(c) / c.Seconds : 1f;

        private void BeginClip(Clip c)
        {
            ClipStarted?.Invoke(c);
            for (int i = 0; i < c.Events.Count; i++) EventStarted?.Invoke(c.Events[i]);
            if (_board == null) return;
            World w = WorldSource?.Invoke();
            float length = LengthOf(c);
            _later.Clear();
            switch (c.Kind)
            {
                case "move":
                    foreach (GameEvent e in c.Events)
                    {
                        if (!(e is CreatureMovedEvent m) || (m.How != MoveKind.Step && m.How != MoveKind.Swap)) continue;
                        if (m.To.X != m.From.X) _board.SetFacing(m.Id, m.To.X < m.From.X);
                        _board.BeginMove(m.Id, m.From, m.To);
                        if (length > 0f) _board.PlayCreatureClip(m.Id, "run", length);
                    }
                    break;
                case "faint":
                    foreach (GameEvent e in c.Events)
                    {
                        if (!(e is CreatureFaintedEvent f) || !_board.IsCreatureShown(f.Id)) continue;
                        if (length > 0f) _board.BeginFaint(f.Id, length);
                        if (f.Side == Side.Hero)
                        {
                            _board.Shake.Add(HeroFaintShake, HeroFaintShakeSeconds);
                            Flash?.Flash(FxColors.HurtRed, HeroFaintFlash, HurtFadeSeconds);
                        }
                    }
                    break;
                case "boss_wake":
                case "boss_phase":
                case "boss_defeat":
                    BeginBoss(c, w);
                    break;
                default:
                    if (ClipPlanner.IsCombat(c.Kind))
                    {
                        BeginCombat(c, w, length);
                        BeginFlights(c, w, length);   // 064 P-31
                    }
                    else BeginMoment(c, w, length);   // 064 WP4 clips
                    break;
            }
            // A combat clip shows its HP / status events at the impact; one without an impact (nothing of it is shown) shows them at its
            // start, so nothing that landed in it is lost (review 060 M-1).
            bool combat = ClipPlanner.IsCombat(c.Kind) && c.ImpactAt >= 0f;
            for (int i = 0; i < c.Events.Count; i++)
            {
                switch (c.Events[i])
                {
                    case FloorEnteredEvent _:
                        if (Stage == null) _board.SyncFromWorld(w);   // 062: the floor card syncs on its black frame (P-20)
                        break;
                    case CreatureRemovedEvent dispelled when dispelled.Reason == RemovalReason.SummonDispelled:
                        _board.FadeOut(dispelled.Id, DispelFadeSeconds, true);   // 064 P-32: fade 0.30 s, 5 earth puffs
                        break;
                    case CreatureRemovedEvent released when released.Reason == RemovalReason.Released && c.Kind == "release" && length > 0f:
                        break;   // 064 P-32: the released ally leaves at its clip's end (EndMoment)
                    case CreatureRemovedEvent removed:
                        // A fainted creature leaves at its faint clip's end (P-15 ghost), not when the removal is read.
                        if (!((c.Kind == "faint" || c.Kind == "boss_defeat") && removed.Reason == RemovalReason.Fainted)) _board.HideCreature(removed.Id);
                        break;
                    case HpChangedEvent _ when c.Kind == "trap" && c.Class == ClipClass.Blocking && c.ImpactAt >= 0f:
                        break;   // 064 P-35: the spike's HP shows at its impact (ImpactMoment)
                    case HpChangedEvent h when !combat:
                        ShowHp(h, w);
                        break;
                    case StatusAppliedEvent _ when !combat:
                        ShowFloat(c.Events[i], w, false);
                        StatusVisual(c.Events[i]);   // 064 P-29
                        break;
                    case StatusResistedEvent _ when !combat:
                        ShowFloat(c.Events[i], w, false);
                        break;
                    case CreatureMovedEvent t when t.How == MoveKind.Teleport || t.How == MoveKind.Place:
                        if (t.To.X != t.From.X) _board.SetFacing(t.Id, t.To.X < t.From.X);
                        break;
                    case EvolvedEvent _ when c.Kind == "evolve" && length > 0f:
                        break;   // 064 P-33: "진화!" at the species swap (0.90 s)
                    case EvolvedEvent _:
                    case RecruitAttemptedEvent _:
                    case MoveLearnedEvent _:
                        ShowFloat(c.Events[i], w, false);
                        break;
                    case CommandRejectedEvent rj when rj.Reason == RejectReason.Icebound:
                        // P-11: only visible rejections reach the player (quiet ones are never enqueued, F-027 4).
                        _board.Shake.Add(IceboundShake, IceboundShakeSeconds);
                        break;
                }
                EventVisual(c.Events[i], c, w);   // 064 WP4 board work (level-up: once per creature per step)
            }
        }

        /// <summary>
        /// P-24 (062) boss clips: wake — 1 ap shake 0.30 s; phase — the boss flashes white at 0.00 / 0.10 / 0.20 (0.05 s each), at 0.30
        /// its picture changes through a 0.10 s white silhouette, 2 ap shake 0.50 s; defeat — the boss faints over 0.50 s (its white
        /// flashes ×3 and 12 souls in its element's light colour), 3 ap shake 0.70 s. Times scale with the fast setting; FinishAll fires
        /// what is left at the clip end (the end state: phase picture shown, faint over). Music, the boss bar and the screen flash are
        /// BossMoments' / the bar's (ClipStarted).
        /// </summary>
        private void BeginBoss(Clip c, World w)
        {
            _cues.Clear();
            switch (c.Kind)
            {
                case "boss_wake":
                    _board.Shake.Add(BossWakeShake, BossWakeShakeSeconds);
                    break;
                case "boss_phase":
                {
                    BossPhaseChangedEvent p = null;
                    foreach (GameEvent e in c.Events)
                    {
                        if (e is BossPhaseChangedEvent bp) p = bp;
                    }
                    _board.Shake.Add(BossPhaseShake, BossPhaseShakeSeconds);
                    if (p == null || !_board.IsCreatureShown(p.BossId)) break;
                    int id = p.BossId, phase = p.Phase;
                    for (int k = 0; k < 3; k++) _cues.Add(new KeyValuePair<float, Action>(Scaled(c, 0.10f * k), () => _board.Flash(id, BossFlashSeconds)));
                    _cues.Add(new KeyValuePair<float, Action>(Scaled(c, BossPictureAt), () =>
                    {
                        _board.SetBossPhase(id, phase);
                        _board.Flash(id, BossSilhouetteSeconds);
                    }));
                    break;
                }
                case "boss_defeat":
                {
                    CreatureFaintedEvent f = null;
                    foreach (GameEvent e in c.Events)
                    {
                        if (e is CreatureFaintedEvent cf) f = cf;
                    }
                    _board.Shake.Add(BossDefeatShake, BossDefeatShakeSeconds);
                    if (f == null || !_board.IsCreatureShown(f.Id)) break;
                    int id = f.Id;
                    float faint = Scaled(c, BossFaintSeconds);
                    string element = w != null && w.Content.TryGetSpecies(f.SpeciesId, out SpeciesDef sp) ? sp.ElementId : null;
                    _board.Particles?.Burst(ParticleSpec.Mote.WithColor(_board.ElementLight(element)), _board.SpriteCenter(id), BossSouls);
                    for (int k = 0; k < 3; k++) _cues.Add(new KeyValuePair<float, Action>(Scaled(c, 0.10f * k), () => _board.Flash(id, BossFlashSeconds)));
                    if (faint > 0f)
                    {
                        _board.BeginFaint(id, faint);
                        _cues.Add(new KeyValuePair<float, Action>(faint, () => _board.EndFaint(id)));
                    }
                    else _board.EndFaint(id);
                    break;
                }
            }
        }

        /// <summary>Boss clip actions due at clip time <paramref name="now"/> (∞ = all — the clip end).</summary>
        private void FireCues(float now)
        {
            for (int i = 0; i < _cues.Count;)
            {
                if (_cues[i].Key > now + 1e-5f)
                {
                    i++;
                    continue;
                }
                Action a = _cues[i].Value;
                _cues.RemoveAt(i);
                a();
            }
        }

        /// <summary>Combat clip start: target cells as drawn, the user turns, and its P-17 attack / cast clip starts.</summary>
        private void BeginCombat(Clip c, World w, float length)
        {
            // The cells are taken now, as drawn (review 058 R-6): a target the rules removed in this step (a killing blow)
            // is still on the board until its faint clip, but no longer in the post-step World.
            _targetCells.Clear();
            MoveUsedEvent used = FirstUse(c);
            AttackResolvedEvent first = FirstAttack(c);
            int userId = used != null ? used.UserId : first != null ? first.UserId : 0;
            _userCell = userId != 0 ? DrawnCell(userId, w) : null;
            foreach (GameEvent e in c.Events)
            {
                if (e is AttackResolvedEvent ar && !_targetCells.ContainsKey(ar.TargetId))
                    _targetCells[ar.TargetId] = DrawnCell(ar.TargetId, w) ?? DrawnCell(ar.UserId, w) ?? new Pos(0, 0);
            }
            if (first != null) FaceTowards(first.UserId, TargetCell(first, w), w);
            else if (used != null && used.TargetCell.HasValue) FaceTowards(used.UserId, used.TargetCell.Value, w);
            _ringMax = -1;
            if (userId == 0 || length <= 0f) return;
            if (c.Kind == "burst" && used != null && _userCell.HasValue)
            {
                MoveDef def = w != null && w.Content.TryGetMove(used.MoveId, out MoveDef d) ? d : null;
                _ringMax = def != null ? Math.Max(0, def.Range) : 0;
                _ringColour = _board.ElementLight(def?.ElementId);
            }
            if (c.Kind == "melee")
            {
                _board.PlayCreatureClip(userId, "attack", length);
                return;
            }
            float cast;
            switch (c.Kind)
            {
                case "bolt": cast = ClipPlanner.BoltCast; break;
                case "beam": cast = ClipPlanner.BeamCast; break;
                case "burst": cast = ClipPlanner.BurstCast; break;
                case "summon": cast = ClipPlanner.SummonCast; break;
                default: cast = ClipPlanner.SelfCast; break;
            }
            _board.PlayCreatureClip(userId, "cast", Scaled(c, cast));
        }

        private void Progress(float t)
        {
            Clip c = _clip;
            if (c == null) return;
            if (!_impactDone && c.ImpactAt >= 0f && _clipTime + 1e-5f >= ImpactTime(c)) FireImpact(c);
            FireLater(_clipTime);
            FireCues(_clipTime);
            if (_board == null) return;
            if (c.Kind == "burst") UpdateBurstRing(c);
            ProgressMoment(c);   // 064 P-31 flights
            switch (c.Kind)
            {
                case "move":
                    _board.SetMoveProgress(t);
                    foreach (GameEvent e in c.Events)
                    {
                        if (e is CreatureMovedEvent m && (m.How == MoveKind.Step || m.How == MoveKind.Swap)) _board.SetClipTime(m.Id, _clipTime);
                    }
                    break;
                case "melee":
                    AttackResolvedEvent a = FirstAttack(c);
                    if (a != null)
                    {
                        _board.Lunge(a.UserId, TargetCell(a, WorldSource?.Invoke()), t);
                        _board.SetClipTime(a.UserId, _clipTime);
                    }
                    break;
                case "faint":
                    foreach (GameEvent e in c.Events)
                    {
                        if (e is CreatureFaintedEvent f) _board.SetClipTime(f.Id, _clipTime);
                    }
                    break;
                default:
                    if (ClipPlanner.IsCombat(c.Kind))
                    {
                        int user = UserOf(c);
                        if (user != 0) _board.SetClipTime(user, _clipTime);
                    }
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
            FireLater(float.PositiveInfinity);
            FireCues(float.PositiveInfinity);
            _ringMax = -1;
            if (_board == null) return;
            if (c.Kind == "burst") _board.HideBurstRing();
            switch (c.Kind)
            {
                case "move":
                    _board.EndMoves();
                    foreach (GameEvent e in c.Events)
                    {
                        if (e is CreatureMovedEvent m && (m.How == MoveKind.Step || m.How == MoveKind.Swap)) _board.EndRun(m.Id);
                    }
                    break;
                case "melee":
                    AttackResolvedEvent a = FirstAttack(c);
                    if (a != null)
                    {
                        _board.Lunge(a.UserId, TargetCell(a, WorldSource?.Invoke()), 1f);
                        _board.PlayCreatureClip(a.UserId, "idle", 0f);
                    }
                    break;
                case "faint":
                    foreach (GameEvent e in c.Events)
                    {
                        if (e is CreatureFaintedEvent f) _board.EndFaint(f.Id);
                    }
                    break;
                default:
                    if (ClipPlanner.IsCombat(c.Kind))
                    {
                        int user = UserOf(c);
                        if (user != 0) _board.PlayCreatureClip(user, "idle", 0f);
                    }
                    break;
            }
            EndMoment(c, WorldSource?.Invoke());   // 064 WP4 clip ends
        }

        /// <summary>
        /// P-16 퍼짐 고리 (review 060 M-3): from the end of the cast (0.10 s) the ring around the user's cell shows radius 1, then one
        /// more cell every 0.06 s (both × the fast factor) up to the move's radius; it ends at the impact (고리 끝 = 타격 순간).
        /// </summary>
        private void UpdateBurstRing(Clip c)
        {
            if (_ringMax < 0 || _impactDone || !_userCell.HasValue)
            {
                _board.HideBurstRing();
                return;
            }
            float since = _clipTime - Scaled(c, ClipPlanner.BurstCast), per = Scaled(c, ClipPlanner.BurstRingPerCell);
            if (since < -1e-5f || per <= 0f)
            {
                _board.HideBurstRing();
                return;
            }
            int radius = Math.Min(_ringMax, (int)Math.Floor(Math.Max(0f, since) / per + 1e-4f) + 1);
            _board.SetBurstRing(_userCell.Value, radius, _ringColour);
        }

        private float ImpactTime(Clip c) => c.Seconds > 0f ? c.ImpactAt * (_clipLength / c.Seconds) : 0f;

        private void FireImpact(Clip c)
        {
            _impactDone = true;
            if (_board != null && c.Kind == "burst") _board.HideBurstRing();
            if (_board != null && ClipPlanner.IsCombat(c.Kind)) ImpactEffects(c, WorldSource?.Invoke());
            if (_board != null) ImpactMoment(c, WorldSource?.Invoke());   // 064
            Impact?.Invoke(c);
        }

        /// <summary>Status words queued for impact + 0.10 s (clip time); <paramref name="now"/> = ∞ fires them all (clip end).</summary>
        private void FireLater(float now)
        {
            if (_later.Count == 0) return;
            World w = WorldSource?.Invoke();
            for (int i = 0; i < _later.Count;)
            {
                if (_later[i].Key > now + 1e-5f)
                {
                    i++;
                    continue;
                }
                GameEvent e = _later[i].Value;
                _later.RemoveAt(i);
                ShowFloat(e, w, true);   // P-08: above the clip's damage number
                StatusVisual(e);   // 064 P-29: the display starts with its word
            }
        }

        // ------------------------------------------------------------------ impact (P-08 … P-12, P-16)

        private void ImpactEffects(Clip c, World w)
        {
            MoveUsedEvent used = FirstUse(c);
            MoveDef def = used != null && w != null && w.Content.TryGetMove(used.MoveId, out MoveDef d) ? d : null;
            Color32 light = def == null || def.IsBump ? _board.ElementLight(null) : _board.ElementLight(def.ElementId);
            if (used != null && (c.Kind == "burst" || c.Kind == "beam") && used.Area != null)
            {
                var cells = new List<Pos>();
                foreach (Pos p in used.Area)
                {
                    if (StepVisibility.CellVisible(p)) cells.Add(p);
                }
                _board.TintCells(cells, light, BoardView.TintPeak, BoardView.TintSeconds);
            }
            if (used != null && _board.IsCreatureShown(used.UserId))
            {
                switch (used.MoveId)
                {
                    case "mound_quake":
                    case "bell_storm":
                        _board.Shake.Add(3f, 0.60f);
                        break;
                    case "molten_rain":
                        _board.Shake.Add(2f, 0.30f);
                        break;
                    case "burrow_call":
                        _board.Shake.Add(1f, 0.30f);
                        break;
                }
            }
            var attacked = new HashSet<int>();
            foreach (GameEvent e in c.Events)
            {
                if (!(e is AttackResolvedEvent a)) continue;
                attacked.Add(a.TargetId);
                AttackImpact(a, c, w, light);
            }
            float later = ImpactTime(c) + Scaled(c, StatusDelay);
            foreach (GameEvent e in c.Events)
            {
                switch (e)
                {
                    case HpChangedEvent h when !(h.Cause == HpCause.Attack && attacked.Contains(h.Id)):
                        ShowHp(h, w);
                        break;
                    case StatusAppliedEvent _:
                    case StatusResistedEvent _:
                        _later.Add(new KeyValuePair<float, GameEvent>(later, e));
                        break;
                }
            }
        }

        private void AttackImpact(AttackResolvedEvent a, Clip c, World w, Color32 light)
        {
            if (!_board.IsCreatureShown(a.TargetId)) return;
            Pos target = TargetCell(a, w);
            Pos from = _userCell ?? DrawnCell(a.UserId, w) ?? target;
            FloatTexts.TryFor(a, w, out FloatSpec text);
            if (!a.Hit)
            {
                _board.ShowText(a.TargetId, target, text.Text, text.Colour, text.Size);
                _board.Dodge(a.TargetId, from);
                return;
            }
            int max = MaxHpOf(a.TargetId, c, w);
            _board.SetHp(a.TargetId, a.HpAfter, max);
            Vector2 centre = _board.SpriteCenter(a.TargetId);
            float arc = ArcDegrees(from, target);
            if (a.Damage <= 0)
            {
                _board.ShowText(a.TargetId, target, text.Text, text.Colour, text.Size);
                _board.Particles.Burst(ParticleSpec.Spark.WithColor(FxColors.Weak).WithArc(arc, 100f), centre, 2);
                return;
            }
            _board.ShowText(a.TargetId, target, text.Text, text.Colour, text.Size);
            int matchup = a.Effectiveness > 100 ? 1 : a.Effectiveness < 100 ? -1 : 0;
            if (matchup > 0) _board.FlashStrong(a.TargetId);
            else _board.Flash(a.TargetId, BoardView.HitFlashSeconds);
            int sparks = ParticlePool.HitSparkCount(a.Damage, max > 0 ? max : a.Damage, a.Effectiveness);
            _board.Particles.Burst(ParticleSpec.Spark.WithColor(light).WithArc(arc, 100f), centre, sparks);
            _board.Flinch(a.TargetId, from);
            Side side = SideOf(a.TargetId, w);
            if (side != Side.Wild && matchup > 0) _board.Shake.Add(PartyStrongShake, PartyStrongShakeSeconds);
            if (side == Side.Hero) HeroHurt(a.Damage, a.HpAfter, max);
        }

        /// <summary>P-12 (hero only): the red flash s × FlashScale over 0.8 s and, at s ≥ 0.25, the 2 ap shake. A fainting blow → none (the faint has its own).</summary>
        private void HeroHurt(int lost, int hpAfter, int max)
        {
            if (hpAfter <= 0 || max <= 0) return;
            float s = ScreenFlash.HurtSeverity(lost, hpAfter, max);
            if (s <= 0f) return;
            Flash?.Flash(FxColors.HurtRed, s, HurtFadeSeconds);
            if (s >= 0.25f) _board.Shake.Add(HeroHurtShake, HeroHurtShakeSeconds);
        }

        /// <summary>The P-10 fan centre: the attack direction (attacker → target) in degrees, 0 = east, 90 = up; same cell → up.</summary>
        private static float ArcDegrees(Pos from, Pos to)
        {
            int dx = to.X - from.X, dy = from.Y - to.Y;   // world y is up, rows go down
            if (dx == 0 && dy == 0) return 90f;
            return Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
        }

        private static int MaxHpOf(int id, Clip c, World w)
        {
            foreach (GameEvent e in c.Events)
            {
                if (e is HpChangedEvent h && h.Id == id && h.MaxHp > 0) return h.MaxHp;
            }
            Creature cr = w?.Get(id);
            return cr != null ? cr.MaxHp : 0;
        }

        private Side SideOf(int id, World w)
        {
            Creature c = w?.Get(id);
            if (c != null) return c.Side;
            if (_step != null)
            {
                foreach (GameEvent e in _step.Events)
                {
                    if (e is CreatureFaintedEvent f && f.Id == id) return f.Side;
                }
            }
            return Side.Wild;
        }

        // ------------------------------------------------------------------ texts (P-13)

        private void ShowHp(HpChangedEvent h, World w)
        {
            if (h.Delta == 0 || !_board.IsCreatureShown(h.Id)) return;
            _board.SetHp(h.Id, h.HpAfter, h.MaxHp);
            ShowFloat(h, w, false);
            if (h.Delta < 0 && SideOf(h.Id, w) == Side.Hero) HeroHurt(-h.Delta, h.HpAfter, h.MaxHp);
        }

        /// <summary>The event's P-13 text (<see cref="FloatTexts"/>) over its creature, if the board shows it.</summary>
        private void ShowFloat(GameEvent e, World w, bool above)
        {
            if (!FloatTexts.TryFor(e, w, out FloatSpec f) || !_board.IsCreatureShown(f.CreatureId)) return;
            _board.ShowText(f.CreatureId, DrawnCell(f.CreatureId, w ?? WorldSource?.Invoke()) ?? new Pos(0, 0), f.Text, f.Colour, f.Size, above);
        }

        // ------------------------------------------------------------------ helpers

        private static MoveUsedEvent FirstUse(Clip c)
        {
            foreach (GameEvent e in c.Events)
            {
                if (e is MoveUsedEvent u) return u;
            }
            return null;
        }

        private static int UserOf(Clip c)
        {
            MoveUsedEvent u = FirstUse(c);
            if (u != null) return u.UserId;
            AttackResolvedEvent a = FirstAttack(c);
            return a != null ? a.UserId : 0;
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
    }
}
