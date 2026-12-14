using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Fx;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>One effect request that passed the filters (IC-21f, tests): the requested id, the logical time, the pitch, the gain
    /// (recipe volume × volume scale × (SfxVolume/100)², 0 when the data has no recipe) and the cue's volume scale.</summary>
    public readonly struct SfxRequest
    {
        public SfxRequest(string id, double time, float pitch, float gain, float volumeScale, string played)
        {
            Id = id;
            Time = time;
            Pitch = pitch;
            Gain = gain;
            VolumeScale = volumeScale;
            Played = played;
        }

        public string Id { get; }
        public double Time { get; }
        public float Pitch { get; }
        public float Gain { get; }
        public float VolumeScale { get; }

        /// <summary>The recipe actually used (<see cref="SoundBoard.Resolve"/>); null = silent.</summary>
        public string Played { get; }

        public override string ToString() => Id + "@" + Time.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " p" + Pitch + " g" + Gain;
    }

    /// <summary>
    /// Sound (ARCHITECTURE §5/§9, IC-18 → IC-21f). The only creator of AudioSources: <see cref="Voices"/> effect sources and
    /// <see cref="MusicSources"/> music sources (062: A and B for crossfades, bound to <see cref="Music"/>'s logical tracks). It only listens: volume 0, no audio device, missing data or a synthesis failure change nothing in the rules (F-024
    /// AC-06) — failures become one warning and silence. Clips are synthesised on first use (Core <see cref="Synth"/>) and destroyed in
    /// <see cref="Destroy"/>.
    /// <para>060 (P-18): effects are requested with <see cref="Play"/> (cues from <see cref="SfxTable"/>, sent by the clip player at
    /// the clip start or the impact). Filters: the same id once per clip, and not again within <see cref="DedupeSeconds"/> of logical
    /// time (<see cref="Clock"/> = Σ dt of <see cref="Tick"/>). A request that passes is recorded (<see cref="Requests"/>,
    /// <see cref="PlayCount"/>) whatever the volume or device; it takes one of the <see cref="Voices"/> logical voices (a free one,
    /// else the one that started first — same start: the one requested first) when its sound exists (<see cref="Resolve"/>: catalogue
    /// id, else the legacy fallback), with a pitch drawn from the recipe's range (<see cref="Random"/>, never a Core roll) and the
    /// volume cue scale × (SfxVolume/100)² (the recipe volume is in the synthesised samples).</para>
    /// </summary>
    public sealed class SoundBoard
    {
        public const string ResourcesFolder = "Audio/";

        /// <summary>P-18: 8 effect voices; a 9th steals the oldest.</summary>
        public const int Voices = 8;

        /// <summary>P-18: the same id again within 0.04 s is dropped.</summary>
        public const float DedupeSeconds = 0.04f;

        /// <summary>Requests kept in <see cref="Requests"/>.</summary>
        public const int RequestHistory = 256;

        /// <summary>062 (IC-21l ⑤): two music sources (crossfade A·B).</summary>
        public const int MusicSources = 2;

        /// <summary>P-26: a source further than this from its track's logical position is moved to it (IC-21f W-10).</summary>
        public const float ResyncSeconds = 0.10f;

        /// <summary>P-26: <c>sfx_descend_deep</c> ducks the music to 0.40 for 2.50 s.</summary>
        public const string DuckSfx = "sfx_descend_deep";
        public const float DescendDuckGain = 0.40f, DescendDuckSeconds = 2.50f;

        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private readonly Voice[] _voiceState = new Voice[Voices];
        private readonly AudioSource[] _music = new AudioSource[MusicSources];
        private readonly MusicDirector.Voice[] _bound = new MusicDirector.Voice[MusicSources];
        private readonly string[] _boundTrack = new string[MusicSources];
        private bool _prewarming;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        private readonly HashSet<string> _failed = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _requests = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, double> _lastAt = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly Dictionary<int, HashSet<string>> _perClip = new Dictionary<int, HashSet<string>>();
        private readonly Queue<int> _clipOrder = new Queue<int>();
        private readonly List<SfxRequest> _history = new List<SfxRequest>();
        private readonly List<Delayed> _delayed = new List<Delayed>();
        private bool _warned;
        private float _sfxVolume = 0.8f, _bgmVolume = 0.8f;
        private int _serial;

        /// <summary>Creates the effect voices and the music source on <paramref name="host"/> (null → no sources: silent).</summary>
        public SoundBoard(GameObject host, AudioLibrary library)
        {
            Library = library ?? AudioLibrary.Parse(null, null);
            Music = new MusicDirector(Library, () => Clock);
            for (int i = 0; i < Voices; i++) _voiceState[i] = new Voice();
            if (host == null) return;
            try
            {
                for (int i = 0; i < Voices; i++)
                {
                    _voices[i] = host.AddComponent<AudioSource>();
                    _voices[i].playOnAwake = false;
                }
                for (int i = 0; i < MusicSources; i++)
                {
                    _music[i] = host.AddComponent<AudioSource>();
                    _music[i].playOnAwake = false;
                    _music[i].loop = true;
                }
            }
            catch (Exception e)
            {
                Warn("audio sources unavailable: " + e.Message);
                for (int i = 0; i < Voices; i++) _voices[i] = null;
                for (int i = 0; i < MusicSources; i++) _music[i] = null;
            }
        }

        /// <summary>Loads Resources "Audio/sfx" and "Audio/music" (missing → empty lists; invalid → one warning, empty).</summary>
        public static SoundBoard FromResources(GameObject host)
        {
            var sfx = Resources.Load<TextAsset>(ResourcesFolder + "sfx");
            var music = Resources.Load<TextAsset>(ResourcesFolder + "music");
            AudioLibrary lib;
            string error = null;
            try
            {
                lib = AudioLibrary.Parse(sfx != null ? sfx.text : null, music != null ? music.text : null);
            }
            catch (MediaException e)
            {
                lib = null;
                error = e.Message;
            }
            var board = new SoundBoard(host, lib);
            if (error != null) board.Warn("sound data invalid — silent: " + error);
            return board;
        }

        public AudioLibrary Library { get; }

        /// <summary>True after <see cref="ForceUnavailable"/> (tests: "no output device").</summary>
        public bool Unavailable { get; private set; }

        /// <summary>062 (IC-21f): the P-26 music transitions (logical). Never null.</summary>
        public MusicDirector Music { get; }

        /// <summary>062: music AudioClips are synthesised at all (AppOptions.MusicSynthesis — PlayMode tests turn it off unless they
        /// check synthesis; the logical music is the same either way, §1.10).</summary>
        public bool SynthesizeMusic { get; set; } = true;

        /// <summary>062 (IC-21l ⑥): tracks synthesised outside <see cref="Prewarm"/> (needed by a source before they were ready).</summary>
        public int LateRenders { get; private set; }

        /// <summary>Logical clock (§1.10): Σ dt of <see cref="Tick"/>, added first thing in Tick.</summary>
        public double Clock { get; private set; }

        /// <summary>Pitch variation source (P-18 2, presentation randomness). GameApp gives it <c>AppServices.FxRandom</c>.</summary>
        public FxRandom Random { get; set; } = new FxRandom(1UL);

        /// <summary>Behave as if there were no audio device: nothing is synthesised or played any more (F-024 AC-06 tests).</summary>
        public void ForceUnavailable()
        {
            Unavailable = true;
            StopMusicSources();
        }

        /// <summary>0..100 each (Profile settings). Output volume = (value / 100)² (P-18 4).</summary>
        public void SetVolumes(int bgm, int sfx)
        {
            BgmVolume = Mathf.Clamp(bgm, 0, 100);
            SfxVolume = Mathf.Clamp(sfx, 0, 100);
            _bgmVolume = Curve(BgmVolume);
            _sfxVolume = Curve(SfxVolume);
        }

        /// <summary>P-18 4: (value / 100)² — 80 → 0.64, 50 → 0.25.</summary>
        public static float Curve(int volume0To100)
        {
            float v = Mathf.Clamp(volume0To100, 0, 100) / 100f;
            return v * v;
        }

        /// <summary>The music volume of the last <see cref="SetVolumes"/>, clamped to 0..100 (80 before any call — AD-67). Read-only:
        /// tests check that the settings window applied the profile value, not only saved it.</summary>
        public int BgmVolume { get; private set; } = 80;

        /// <summary>The effect volume of the last <see cref="SetVolumes"/>, clamped to 0..100 (80 before any call — AD-67).</summary>
        public int SfxVolume { get; private set; } = 80;

        /// <summary>How often an effect id was requested (after the per-clip and 0.04 s filters), whether or not it was audible.</summary>
        public int PlayCount(string sfxId) => sfxId != null && _requests.TryGetValue(sfxId, out int n) ? n : 0;

        /// <summary>The last <see cref="RequestHistory"/> requests that passed the filters, oldest first.</summary>
        public IReadOnlyList<SfxRequest> Requests => _history;

        /// <summary>AudioClips synthesised so far (effects and music).</summary>
        public int ClipCount => _clips.Count;

        /// <summary>Effect plays actually started on an AudioSource (audible: volume &gt; 0, device available, clip synthesised).</summary>
        public int OneShots { get; private set; }

        /// <summary>AudioSources (IC-21l ⑤: <see cref="Voices"/> plus the <see cref="MusicSources"/> music sources).</summary>
        public int SourceCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MusicSources; i++)
                {
                    if (_music[i] != null) n++;
                }
                for (int i = 0; i < Voices; i++)
                {
                    if (_voices[i] != null) n++;
                }
                return n;
            }
        }

        /// <summary>P-18 AC-05: logical voices sounding at <see cref="Clock"/>.</summary>
        public int ActiveVoices
        {
            get
            {
                int n = 0;
                foreach (Voice v in _voiceState)
                {
                    if (v.Id != null && v.End > Clock) n++;
                }
                return n;
            }
        }

        /// <summary>Requested ids of the voices sounding now (tests: which one was cut).</summary>
        public IReadOnlyList<string> SoundingIds
        {
            get
            {
                var ids = new List<string>();
                foreach (Voice v in _voiceState)
                {
                    if (v.Id != null && v.End > Clock) ids.Add(v.Id);
                }
                return ids;
            }
        }

        /// <summary>
        /// 060 fallback (IC-21f): the id itself when the data has it; else sfx_step* and sfx_swap → sfx_move, sfx_pickup → sfx_item,
        /// sfx_hit_weak and sfx_block → sfx_hit (when that legacy sound exists); anything else → null (silent).
        /// </summary>
        public string Resolve(string sfxId)
        {
            if (sfxId == null) return null;
            if (Library.TryGetSound(sfxId, out _)) return sfxId;
            string legacy = null;
            if (sfxId.StartsWith("sfx_step", StringComparison.Ordinal) || sfxId == "sfx_swap") legacy = "sfx_move";
            else if (sfxId == "sfx_pickup") legacy = "sfx_item";
            else if (sfxId == "sfx_hit_weak" || sfxId == "sfx_block") legacy = "sfx_hit";
            return legacy != null && Library.TryGetSound(legacy, out _) ? legacy : null;
        }

        /// <summary>
        /// Requests one effect (see class remarks). <paramref name="clipId"/> = the playing clip's serial (once per clip); 0 = no clip
        /// (UI sounds — only the 0.04 s filter). A cue with a <see cref="SfxCue.Delay"/> waits for that much logical time.
        /// </summary>
        public void Play(SfxCue cue, int clipId)
        {
            if (cue.Id == null) return;
            if (clipId != 0)
            {
                if (!_perClip.TryGetValue(clipId, out HashSet<string> set))
                {
                    set = new HashSet<string>(StringComparer.Ordinal);
                    _perClip.Add(clipId, set);
                    _clipOrder.Enqueue(clipId);
                    while (_clipOrder.Count > 64) _perClip.Remove(_clipOrder.Dequeue());
                }
                if (!set.Add(cue.Id)) return;
            }
            if (cue.Delay > 0f)
            {
                _delayed.Add(new Delayed { Cue = cue, Due = double.NaN });   // resolved in this frame's Tick (062: clip time 0 = this frame)
                return;
            }
            Fire(cue);
        }

        /// <summary>
        /// 062 (review R-6): true once a <see cref="Prewarm"/> synthesised a track, until <see cref="TakePrewarmStall"/>. The frame
        /// after such a stall must not carry it into presentation time (GameApp clamps that frame's dt).
        /// </summary>
        public bool PrewarmStalled { get; private set; }

        /// <summary>Returns <see cref="PrewarmStalled"/> and clears it (GameApp.ProcessFrame, at the start of the next frame).</summary>
        public bool TakePrewarmStall()
        {
            bool stalled = PrewarmStalled;
            PrewarmStalled = false;
            return stalled;
        }

        /// <summary>
        /// 062 (IC-21f "곡 합성 시점"): synthesises the AudioClips of these tracks or playlists now (already there → nothing). Callers:
        /// GameApp.Boot (<c>bgm_title</c>) and the floor / continue card's black moment only. No sources, no device or synthesis off →
        /// nothing.
        /// </summary>
        public void Prewarm(IEnumerable<string> trackIds)
        {
            if (trackIds == null || !CanSynthesizeMusic) return;
            _prewarming = true;
            try
            {
                foreach (string id in trackIds)
                {
                    foreach (string track in Music.TracksOf(id)) Clip(track, true);
                }
            }
            finally
            {
                _prewarming = false;
            }
        }

        private bool CanSynthesizeMusic => SynthesizeMusic && !Unavailable && _music[0] != null;

        /// <summary>Frame step 6: <see cref="Clock"/> += dt → <see cref="Music"/>.Tick → the music sources follow it → the delayed
        /// effects that are due.</summary>
        public void Tick(float dt)
        {
            if (dt > 0f && !float.IsInfinity(dt)) Clock += dt;
            Music.Tick(dt > 0f && !float.IsInfinity(dt) ? dt : 0f);
            SyncMusicSources();
            for (int i = 0; i < _delayed.Count; i++)
            {
                // 062: a delay counts from the end of the frame that asked for it (the frame's own Tick is the clip's 0 s), so a cue
                // with delay d asked in frame N plays in the frame whose clock is N's + d (P-24 "0.30초 sfx_boss_slain").
                if (double.IsNaN(_delayed[i].Due)) _delayed[i].Due = Clock + _delayed[i].Cue.Delay;
                if (_delayed[i].Due > Clock + 1e-6) continue;
                SfxCue cue = _delayed[i].Cue;
                _delayed.RemoveAt(i--);
                Fire(cue);
            }
        }

        /// <summary>Stops playback and destroys the synthesised clips.</summary>
        public void Destroy()
        {
            try
            {
                StopMusicSources();
                foreach (AudioSource v in _voices)
                {
                    if (v != null) v.Stop();
                }
            }
            catch (Exception)
            {
                // the components may already be gone with their GameObject
            }
            foreach (AudioClip c in _clips.Values)
            {
                if (c != null) UnityEngine.Object.Destroy(c);
            }
            _clips.Clear();
        }

        /// <summary>
        /// IC-21f W-10: source A/B follow the logical current / outgoing track — a bound source keeps its voice; a single track loops
        /// (<c>loop = true</c>), a playlist's track does not and is switched to the next track at the logical track end with
        /// <c>timeSamples</c> = the overflow; a source more than <see cref="ResyncSeconds"/> from the logical position is moved to it
        /// (its position is only read). Volume = f × d × (BgmVolume/100)².
        /// </summary>
        private void SyncMusicSources()
        {
            if (_music[0] == null) return;
            MusicDirector.Voice cur = Music.Current, old = Music.Outgoing;
            try
            {
                for (int i = 0; i < MusicSources; i++)
                {
                    if (_bound[i] != null && !ReferenceEquals(_bound[i], cur) && !ReferenceEquals(_bound[i], old)) Unbind(i);
                }
                if (Unavailable || !SynthesizeMusic) return;
                Bind(cur);
                Bind(old);
                for (int i = 0; i < MusicSources; i++)
                {
                    MusicDirector.Voice v = _bound[i];
                    AudioSource src = _music[i];
                    if (v == null || src == null) continue;
                    if (!string.Equals(_boundTrack[i], v.Track, StringComparison.Ordinal)) Start(i, v);
                    src.volume = Mathf.Clamp01(v.F * Music.DuckGain * _bgmVolume);
                    AudioClip clip = src.clip;
                    if (clip == null || clip.frequency <= 0) continue;
                    double at = src.timeSamples / (double)clip.frequency;
                    if (Math.Abs(at - v.Position) > ResyncSeconds) src.timeSamples = SampleOf(v.Position, clip);
                }
            }
            catch (Exception ex)
            {
                Warn("music failed: " + ex.Message);
            }
        }

        private void Bind(MusicDirector.Voice v)
        {
            if (v == null) return;
            int free = -1;
            for (int i = 0; i < MusicSources; i++)
            {
                if (ReferenceEquals(_bound[i], v)) return;
                if (_bound[i] == null && free < 0) free = i;
            }
            if (free < 0) return;
            _bound[free] = v;
            _boundTrack[free] = null;
        }

        private void Start(int i, MusicDirector.Voice v)
        {
            AudioSource src = _music[i];
            _boundTrack[i] = v.Track;
            src.Stop();
            AudioClip clip = Clip(v.Track, true);
            if (clip == null) return;
            src.clip = clip;
            src.loop = !v.Playlist;
            src.timeSamples = SampleOf(v.Position, clip);
            src.Play();
        }

        private static int SampleOf(double seconds, AudioClip clip)
        {
            int n = (int)Math.Round(seconds * clip.frequency);
            return n < 0 ? 0 : clip.samples > 0 && n >= clip.samples ? clip.samples - 1 : n;
        }

        private void Unbind(int i)
        {
            _bound[i] = null;
            _boundTrack[i] = null;
            if (_music[i] == null) return;
            _music[i].Stop();
            _music[i].clip = null;
        }

        /// <summary>062 (tests, P-66 AC-03): the synthesised clip of a sound or track id, or null when it was not made yet (no
        /// synthesis here).</summary>
        public AudioClip CachedClip(string id) => id != null && _clips.TryGetValue(id, out AudioClip c) ? c : null;

        /// <summary>062 (tests): the track each music source was started with (its clip is that track's), in source order; an idle
        /// source → null. Independent of an audio device (<c>AudioSource.isPlaying</c> is not).</summary>
        public IReadOnlyList<string> MusicSourceTracks
        {
            get
            {
                var list = new string[MusicSources];
                for (int i = 0; i < MusicSources; i++)
                {
                    AudioSource src = _music[i];
                    list[i] = src != null && src.clip != null && _bound[i] != null ? _boundTrack[i] : null;
                }
                return list;
            }
        }

        private void StopMusicSources()
        {
            for (int i = 0; i < MusicSources; i++)
            {
                _bound[i] = null;
                _boundTrack[i] = null;
                if (_music[i] != null) _music[i].Stop();
            }
        }

        private void Fire(SfxCue cue)
        {
            if (_lastAt.TryGetValue(cue.Id, out double last) && Clock - last < DedupeSeconds - 1e-6) return;
            _lastAt[cue.Id] = Clock;
            _requests[cue.Id] = PlayCount(cue.Id) + 1;
            if (cue.Id == DuckSfx) Music.Duck(DescendDuckGain, DescendDuckSeconds);   // P-26: logical, whatever the volume or data
            string played = Resolve(cue.Id);
            SoundRecipe recipe = null;
            if (played != null) Library.TryGetSound(played, out recipe);
            float pitch = 1f;
            if (cue.Pitch > 0f) pitch = cue.Pitch;
            else if (recipe != null)
                pitch = recipe.PitchMax > recipe.PitchMin ? Random.Range((float)recipe.PitchMin, (float)recipe.PitchMax) : (float)recipe.PitchMin;
            float scale = cue.VolumeScale > 0f ? cue.VolumeScale : 0f;
            float gain = recipe != null ? (float)recipe.Volume * scale * _sfxVolume : 0f;
            _history.Add(new SfxRequest(cue.Id, Clock, pitch, gain, scale, played));
            if (_history.Count > RequestHistory) _history.RemoveAt(0);
            if (recipe == null) return;

            int voice = TakeVoice();
            Voice state = _voiceState[voice];
            state.Id = cue.Id;
            state.Start = Clock;
            state.End = Clock + recipe.Duration / Math.Max(0.01f, pitch);
            state.Serial = ++_serial;

            AudioSource src = _voices[voice];
            if (Unavailable || src == null || _sfxVolume <= 0f || scale <= 0f) return;
            AudioClip clip = Clip(played, false);
            if (clip == null) return;
            try
            {
                src.Stop();
                src.clip = clip;
                src.pitch = pitch;
                src.volume = Mathf.Clamp01(scale * _sfxVolume);
                src.Play();
                OneShots++;
            }
            catch (Exception ex)
            {
                Warn("sfx failed: " + ex.Message);
            }
        }

        /// <summary>A free voice, else the one that started first (same start: requested first).</summary>
        private int TakeVoice()
        {
            int best = 0;
            for (int i = 0; i < Voices; i++)
            {
                Voice v = _voiceState[i];
                if (v.Id == null || v.End <= Clock) return i;
                Voice b = _voiceState[best];
                if (v.Start < b.Start || (v.Start == b.Start && v.Serial < b.Serial)) best = i;
            }
            return best;
        }

        private AudioClip Clip(string id, bool music)
        {
            if (_clips.TryGetValue(id, out AudioClip c)) return c;
            if (_failed.Contains(id)) return null;
            try
            {
                float[] samples;
                if (music)
                {
                    if (!Library.TryGetTrack(id, out MusicTrack t)) return Fail(id, null);
                    if (!_prewarming)
                    {
                        LateRenders++;
                        Debug.LogWarning("[SoundBoard] music '" + id + "' synthesised late (not prewarmed)");
                    }
                    samples = Synth.RenderLoop(t);
                    if (_prewarming) PrewarmStalled = true;
                }
                else
                {
                    if (!Library.TryGetSound(id, out SoundRecipe r)) return Fail(id, null);
                    samples = Synth.Render(r);
                }
                if (samples.Length == 0) return Fail(id, null);
                AudioClip clip = AudioClip.Create(id, samples.Length, 1, Synth.SampleRate, false);
                clip.SetData(samples, 0);
                clip.hideFlags = HideFlags.HideAndDontSave;
                _clips.Add(id, clip);
                return clip;
            }
            catch (Exception e)
            {
                return Fail(id, e.Message);
            }
        }

        private AudioClip Fail(string id, string why)
        {
            _failed.Add(id);
            Warn("sound '" + id + "' unavailable" + (why != null ? ": " + why : " (no data)") + " — silent");
            return null;
        }

        private void Warn(string message)
        {
            if (_warned) return;
            _warned = true;
            Debug.LogWarning("[SoundBoard] " + message);
        }

        private sealed class Voice
        {
            public string Id;
            public double Start, End;
            public int Serial;
        }

        private sealed class Delayed
        {
            public SfxCue Cue;
            public double Due;
        }
    }
}
