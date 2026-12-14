using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>P-26 music cue kinds (all curves Linear, review 057 R-19).</summary>
    public enum MusicCueKind
    {
        Cut,
        FadeIn,
        FadeOut,
        Crossfade,
    }

    /// <summary>
    /// One P-26 music curve (IC-21f, 062): <see cref="Cut"/> (old track stops, new at position 0 with f 1), <see cref="FadeIn"/> (old
    /// track stops, new at position 0 with f 0 → 1), <see cref="FadeOut"/> (the current track from its current f to 0, then no track)
    /// and <see cref="Crossfade"/> (old f → 0 over 0.60; the new track starts at the request + 0.40, f 0 → 1 over 0.60).
    /// </summary>
    public readonly struct MusicCue
    {
        /// <summary>P-26 default crossfade: the old track's fade, the new track's delay and its fade (seconds).</summary>
        public const float CrossfadeOut = 0.60f, CrossfadeDelay = 0.40f, CrossfadeIn = 0.60f;

        private MusicCue(MusicCueKind kind, float seconds)
        {
            Kind = kind;
            Seconds = seconds > 0f && !float.IsNaN(seconds) ? seconds : 0f;
        }

        public MusicCueKind Kind { get; }

        public float Seconds { get; }

        public static MusicCue Cut() => new MusicCue(MusicCueKind.Cut, 0f);

        public static MusicCue FadeIn(float seconds) => new MusicCue(MusicCueKind.FadeIn, seconds);

        public static MusicCue FadeOut(float seconds) => new MusicCue(MusicCueKind.FadeOut, seconds);

        public static MusicCue Crossfade() => new MusicCue(MusicCueKind.Crossfade, CrossfadeIn);

        public override string ToString() => Kind + "(" + Seconds + ")";
    }

    /// <summary>
    /// P-26 music transitions (IC-21f, 062) — logical values only (§1.10): the current track and its position, the fade gain f, the duck
    /// gain d, at most one outgoing track (crossfade) and one scheduled request. <see cref="SoundBoard"/> owns it, ticks it after its
    /// clock (<see cref="Tick"/>) and binds the two music AudioSources to <see cref="Current"/> / <see cref="Outgoing"/>; nothing here
    /// depends on an audio device, the volume or synthesis (F-024 AC-06).
    /// <para><b>Requests</b>: within one frame only the last <see cref="Request"/> counts; it is applied in the next <see cref="Tick"/>,
    /// whose clock is the curve's 0 s. Requests of different frames apply in order, the later taking over from the f of that moment
    /// (P-26 AC-07, P-24 AC-05). The same id as the current track or playlist (or the pending crossfade's) again with FadeIn /
    /// Crossfade / Cut continues it (f back to 1 over the cue's length). A FadeIn / Crossfade / Cut that starts another track cancels
    /// the schedule.</para>
    /// <para><b>Playlists</b> (DS-34, <c>AudioLibrary.TryGetPlaylist</c>) play their tracks in order and wrap; the time past a track's
    /// end is the next track's position (§1.10). A single track loops. An id that is neither a track nor a playlist plays nothing
    /// (silence, no error — before 061's data).</para>
    /// </summary>
    public sealed class MusicDirector
    {
        /// <summary>P-26 duck curve: down over 0.20 s, back up over 1.00 s after the hold.</summary>
        public const float DuckDownSeconds = 0.20f, DuckUpSeconds = 1.00f;

        /// <summary>Tracks kept in <see cref="StartedTracks"/>.</summary>
        public const int StartHistory = 64;

        private readonly AudioLibrary _library;
        private readonly Func<double> _clock;
        private readonly List<string> _started = new List<string>();
        private Voice _cur, _out, _pending;
        private bool _hasRequest;
        private string _requestId;
        private MusicCue _requestCue;
        private bool _hasSchedule, _scheduleResolved;
        private string _scheduleId;
        private MusicCue _scheduleCue;
        private double _scheduleDelay, _scheduleAt;
        private bool _duckPending, _duckActive;
        private float _duckGain = 1f, _duckHold, _duckFrom = 1f;
        private double _duckStart;

        /// <summary>Made by <see cref="SoundBoard"/>: <paramref name="clock"/> = its logical clock.</summary>
        internal MusicDirector(AudioLibrary library, Func<double> clock)
        {
            _library = library ?? AudioLibrary.Parse(null, null);
            _clock = clock ?? (() => 0d);
        }

        /// <summary>The current track id (inside a playlist: that track); none → null.</summary>
        public string CurrentTrack => _cur?.Track;

        /// <summary>The id last requested and applied (track or playlist, e.g. "bgm_moss"; a pending crossfade's id); stopped → null.</summary>
        public string CurrentRequest { get; private set; }

        /// <summary>Logical position (s) inside <see cref="CurrentTrack"/>; none → 0.</summary>
        public double Position => _cur != null ? _cur.Position : 0d;

        /// <summary>f of the current track (P-26); none → 0.</summary>
        public float FadeGain => _cur != null ? _cur.F : 0f;

        /// <summary>d (P-26) — moves even without a track.</summary>
        public float DuckGain { get; private set; } = 1f;

        /// <summary>062 (tests): the outgoing track of a crossfade and its f; none → null / 0.</summary>
        public string OutgoingTrack => _out?.Track;

        public float OutgoingGain => _out != null ? _out.F : 0f;

        /// <summary>062 (tests): the track a crossfade starts at request + 0.40 s, before it started; none → null.</summary>
        public string PendingTrack => _pending?.Track;

        /// <summary>062 (tests): every track that became the current one (also playlist steps), oldest first, the last 64.</summary>
        public IReadOnlyList<string> StartedTracks => _started;

        /// <summary>The scheduled request (IC-21f, tests): its id and the logical time it applies; none → null.</summary>
        public (string Id, double At)? Scheduled
        {
            get
            {
                if (!_hasSchedule) return null;
                return (_scheduleId, _scheduleResolved ? _scheduleAt : _clock() + _scheduleDelay);
            }
        }

        internal Voice Current => _cur;

        internal Voice Outgoing => _out;

        /// <summary>See class remarks. Applied in the next <see cref="Tick"/>; the last request of a frame wins.</summary>
        public void Request(string trackOrPlaylistId, MusicCue cue)
        {
            _hasRequest = true;
            _requestId = trackOrPlaylistId;
            _requestCue = cue;
        }

        /// <summary>One scheduled request (a new one replaces it): applied in the first Tick at or after this frame's clock + delay.</summary>
        public void Schedule(string trackOrPlaylistId, MusicCue cue, double delaySeconds)
        {
            _hasSchedule = true;
            _scheduleResolved = false;
            _scheduleId = trackOrPlaylistId;
            _scheduleCue = cue;
            _scheduleDelay = delaySeconds > 0d ? delaySeconds : 0d;
        }

        /// <summary>The floor card start (TransitionDirector) and a screen change start (ScreenFlow / router) cancel the schedule.</summary>
        public void CancelScheduled()
        {
            _hasSchedule = false;
            _scheduleId = null;
        }

        /// <summary>= Request(null, FadeOut(s)); 0 → at once.</summary>
        public void Stop(float fadeSeconds) => Request(null, fadeSeconds > 0f ? MusicCue.FadeOut(fadeSeconds) : MusicCue.Cut());

        /// <summary>P-26 duck: from the next Tick d goes to <paramref name="gain"/> over 0.20 s, stays until <paramref name="seconds"/>
        /// after that moment, then back to 1 over 1.00 s.</summary>
        public void Duck(float gain, float seconds)
        {
            _duckPending = true;
            _duckGain = gain < 0f ? 0f : gain > 1f ? 1f : gain;
            _duckHold = seconds > 0f ? seconds : 0f;
        }

        /// <summary>
        /// P-26: the id the run's floor asks for — a boss floor while its boss is engaged: <c>bgm_boss</c> (<c>bgm_boss_finale</c> when
        /// <paramref name="finalePhase"/>); a boss floor whose boss is not engaged: the region music once no boss is left, else null
        /// (silence until the wake); any other floor: its region's music (a DS-34 playlist id). No floor → null.
        /// </summary>
        public static string RegionRequest(World w, ContentDb db, bool bossEngaged, bool finalePhase)
        {
            if (w?.Floor == null) return null;
            db = db ?? w.Content;
            string region = db != null && w.Floor.RegionId != null && db.TryGetRegion(w.Floor.RegionId, out RegionDef r) ? r.MusicId : null;
            if (w.Floor.Kind != FloorKind.Boss) return region;
            if (bossEngaged) return finalePhase ? FinaleTrack : (db?.BossMusicId ?? "bgm_boss");
            foreach (Creature c in w.Creatures)
            {
                if (c.IsBoss && c.Hp > 0) return null;
            }
            return region;
        }

        /// <summary>P-26 / P-66 ids.</summary>
        public const string TitleTrack = "bgm_title", VictoryTrack = "bgm_victory", FinaleTrack = "bgm_boss_finale";

        /// <summary>The track ids of a track or playlist id (a playlist's tracks in order; unknown → empty).</summary>
        public IReadOnlyList<string> TracksOf(string id)
        {
            if (id == null) return new string[0];
            if (_library.TryGetPlaylist(id, out IReadOnlyList<string> list)) return list;
            return _library.TryGetTrack(id, out _) ? new[] { id } : new string[0];
        }

        /// <summary>SoundBoard.Tick after its clock: positions and curves → a crossfade's new track → the scheduled request → this
        /// frame's request (curve 0 s = now) → d.</summary>
        public void Tick(float dt)
        {
            double now = _clock();
            if (dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) dt = 0f;
            Advance(_cur, dt, now);
            Advance(_out, dt, now);
            if (_cur != null && _cur.Gone) _cur = null;
            if (_out != null && _out.Gone) _out = null;
            if (_pending != null && now + 1e-6 >= _pending.StartAt)
            {
                Voice v = _pending;
                _pending = null;
                v.Position = Math.Max(0d, now - v.StartAt);
                v.F = v.GainAt(now);
                _out = _cur;
                _cur = v;
                Started(v.Track);
            }
            if (_hasSchedule && !_scheduleResolved)
            {
                _scheduleResolved = true;   // the frame of the Schedule call is its 0 s (like a request)
                _scheduleAt = now + _scheduleDelay;
            }
            if (_hasSchedule && now + 1e-6 >= _scheduleAt)
            {
                string id = _scheduleId;
                MusicCue cue = _scheduleCue;
                _hasSchedule = false;
                _scheduleId = null;
                Apply(id, cue, now);
            }
            if (_hasRequest)
            {
                _hasRequest = false;
                Apply(_requestId, _requestCue, now);
            }
            UpdateDuck(now);
        }

        // ------------------------------------------------------------------ helpers

        private void Apply(string id, MusicCue cue, double now)
        {
            if (cue.Kind == MusicCueKind.FadeOut || id == null)
            {
                _pending = null;
                CurrentRequest = null;
                if (_cur == null) return;
                if (cue.Kind == MusicCueKind.FadeOut && cue.Seconds > 0f) _cur.SetCurve(_cur.F, 0f, now, cue.Seconds, true);
                else _cur = null;
                return;
            }
            if (Continues(id))
            {
                CurrentRequest = id;
                if (_pending != null) return;   // the crossfade's track starts as planned
                float s = cue.Kind == MusicCueKind.Cut ? 0f : cue.Seconds;
                if (_cur.F < 1f || _cur.StopAtZero) _cur.SetCurve(_cur.F, 1f, now, s, false);
                return;
            }
            CancelScheduled();
            CurrentRequest = id;
            Voice v = Make(id);
            switch (cue.Kind)
            {
                case MusicCueKind.Crossfade:
                    if (_cur != null) _cur.SetCurve(_cur.F, 0f, now, MusicCue.CrossfadeOut, true);
                    _out = null;
                    _pending = null;
                    if (v == null) return;
                    v.StartAt = now + MusicCue.CrossfadeDelay;
                    v.SetCurve(0f, 1f, v.StartAt, MusicCue.CrossfadeIn, false);
                    v.F = 0f;
                    _pending = v;
                    return;
                default:
                    _out = null;
                    _pending = null;
                    _cur = v;
                    if (v == null) return;
                    if (cue.Kind == MusicCueKind.FadeIn && cue.Seconds > 0f) v.SetCurve(0f, 1f, now, cue.Seconds, false);
                    else v.SetCurve(1f, 1f, now, 0f, false);
                    v.F = v.GainAt(now);
                    Started(v.Track);
                    return;
            }
        }

        private bool Continues(string id)
        {
            if (_pending != null) return string.Equals(_pending.Request, id, StringComparison.Ordinal);
            if (_cur == null) return false;
            return string.Equals(_cur.Request, id, StringComparison.Ordinal) || string.Equals(_cur.Track, id, StringComparison.Ordinal);
        }

        private Voice Make(string id)
        {
            IReadOnlyList<string> tracks = TracksOf(id);
            if (tracks.Count == 0) return null;
            var v = new Voice { Request = id, Tracks = tracks, Playlist = _library.TryGetPlaylist(id, out _) };
            v.SetTrack(0, LengthOf(tracks[0]));
            return v;
        }

        private double LengthOf(string track) => _library.TryGetTrack(track, out MusicTrack t) ? t.LoopSeconds : 0d;

        private void Advance(Voice v, float dt, double now)
        {
            if (v == null) return;
            v.Position += dt;
            int guard = 0;
            while (v.Length > 0d && v.Position + 1e-9 >= v.Length && guard++ < 64)
            {
                v.Position -= v.Length;
                if (v.Position < 0d) v.Position = 0d;
                if (!v.Playlist) continue;
                int next = (v.Index + 1) % v.Tracks.Count;
                v.SetTrack(next, LengthOf(v.Tracks[next]));
                if (ReferenceEquals(v, _cur)) Started(v.Track);
            }
            v.F = v.GainAt(now);
            if (v.StopAtZero && v.F <= 0f && now + 1e-6 >= v.FStart + v.FSeconds) v.Gone = true;
        }

        private void Started(string track)
        {
            _started.Add(track);
            if (_started.Count > StartHistory) _started.RemoveAt(0);
        }

        private void UpdateDuck(double now)
        {
            if (_duckPending)
            {
                _duckPending = false;
                _duckFrom = DuckGain;
                _duckStart = now;
                _duckActive = true;
            }
            if (!_duckActive)
            {
                DuckGain = 1f;
                return;
            }
            double t = now - _duckStart;
            if (t < DuckDownSeconds) DuckGain = Lerp(_duckFrom, _duckGain, (float)(t / DuckDownSeconds));
            else if (t < _duckHold) DuckGain = _duckGain;
            else if (t < _duckHold + DuckUpSeconds) DuckGain = Lerp(_duckGain, 1f, (float)((t - _duckHold) / DuckUpSeconds));
            else
            {
                DuckGain = 1f;
                _duckActive = false;
            }
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * (t < 0f ? 0f : t > 1f ? 1f : t);

        /// <summary>One sounding (or starting) track of the logical model — SoundBoard binds an AudioSource to it.</summary>
        internal sealed class Voice
        {
            public string Request;
            public IReadOnlyList<string> Tracks;
            public bool Playlist;
            public int Index;
            public string Track;
            public double Length;
            public double Position;
            public float F;
            public float FFrom, FTo, FSeconds;
            public double FStart, StartAt;
            public bool StopAtZero, Gone;

            public void SetTrack(int index, double length)
            {
                Index = index;
                Track = Tracks[index];
                Length = length;
            }

            public void SetCurve(float from, float to, double start, float seconds, bool stopAtZero)
            {
                FFrom = from;
                FTo = to;
                FStart = start;
                FSeconds = seconds > 0f ? seconds : 0f;
                StopAtZero = stopAtZero;
                F = GainAt(start);
            }

            public float GainAt(double now)
            {
                if (FSeconds <= 0f) return FTo;
                // the curve's end within the clock tolerance (1e-6 s, like the starts above): summed frame times must not leave a
                // faded-out voice playing one more frame (P-24 AC-05: from 1.00 only the finale).
                if (now + 1e-6 >= FStart + FSeconds) return FTo;
                double u = (now - FStart) / FSeconds;
                if (u <= 0d) return FFrom;
                return (float)(FFrom + (FTo - FFrom) * u);
            }
        }
    }
}
