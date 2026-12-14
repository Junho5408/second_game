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
    /// Sound (ARCHITECTURE §5/§9, IC-18 → IC-21f). The only creator of AudioSources: <see cref="Voices"/> effect sources and one music
    /// source. It only listens: volume 0, no audio device, missing data or a synthesis failure change nothing in the rules (F-024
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

        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private readonly Voice[] _voiceState = new Voice[Voices];
        private readonly AudioSource _music;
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
            for (int i = 0; i < Voices; i++) _voiceState[i] = new Voice();
            if (host == null) return;
            try
            {
                for (int i = 0; i < Voices; i++)
                {
                    _voices[i] = host.AddComponent<AudioSource>();
                    _voices[i].playOnAwake = false;
                }
                _music = host.AddComponent<AudioSource>();
                _music.playOnAwake = false;
                _music.loop = true;
            }
            catch (Exception e)
            {
                Warn("audio sources unavailable: " + e.Message);
                for (int i = 0; i < Voices; i++) _voices[i] = null;
                _music = null;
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

        /// <summary>The music id currently requested (null = none).</summary>
        public string CurrentMusic { get; private set; }

        /// <summary>Logical clock (§1.10): Σ dt of <see cref="Tick"/>, added first thing in Tick.</summary>
        public double Clock { get; private set; }

        /// <summary>Pitch variation source (P-18 2, presentation randomness). GameApp gives it <c>AppServices.FxRandom</c>.</summary>
        public FxRandom Random { get; set; } = new FxRandom(1UL);

        /// <summary>Behave as if there were no audio device: nothing is synthesised or played any more (F-024 AC-06 tests).</summary>
        public void ForceUnavailable()
        {
            Unavailable = true;
            if (_music != null) _music.Stop();
        }

        /// <summary>0..100 each (Profile settings). Output volume = (value / 100)² (P-18 4).</summary>
        public void SetVolumes(int bgm, int sfx)
        {
            BgmVolume = Mathf.Clamp(bgm, 0, 100);
            SfxVolume = Mathf.Clamp(sfx, 0, 100);
            _bgmVolume = Curve(BgmVolume);
            _sfxVolume = Curve(SfxVolume);
            if (_music != null) _music.volume = _bgmVolume;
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

        /// <summary>Effect AudioSources (P-18 / IC-21l ⑤: <see cref="Voices"/> plus the music source).</summary>
        public int SourceCount
        {
            get
            {
                int n = _music != null ? 1 : 0;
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
                _delayed.Add(new Delayed { Cue = cue, Due = Clock + cue.Delay });
                return;
            }
            Fire(cue);
        }

        /// <summary>Music only since 060 (effects go through <see cref="Play"/>): a FloorEntered switches to the region music.</summary>
        public void OnEvent(GameEvent e, World world)
        {
            if (e is FloorEnteredEvent fe && world != null)
            {
                string music = MusicFor(world, fe.IsBoss, fe.RegionId);
                if (music != null) PlayMusic(music);   // no music id → keep what plays (review L3)
            }
        }

        /// <summary>Region music (boss floors: the boss track); null when there is none — callers then keep the current music.</summary>
        public static string MusicFor(World world, bool boss, string regionId)
        {
            if (world == null) return null;
            if (boss) return world.Content.BossMusicId;
            if (regionId != null && world.Content.TryGetRegion(regionId, out var region)) return region.MusicId;
            return null;
        }

        /// <summary>Loops the track (null stops explicitly; event-driven changes never pass null). Same id again → keeps playing.</summary>
        public void PlayMusic(string trackId)
        {
            if (string.Equals(trackId, CurrentMusic, StringComparison.Ordinal)) return;
            CurrentMusic = trackId;
            if (_music == null) return;
            try
            {
                _music.Stop();
                if (trackId == null || Unavailable) return;
                AudioClip clip = Clip(trackId, true);
                if (clip == null) return;
                _music.clip = clip;
                _music.volume = _bgmVolume;
                _music.Play();
            }
            catch (Exception ex)
            {
                Warn("music failed: " + ex.Message);
            }
        }

        /// <summary>Frame step 6: <see cref="Clock"/> += dt, then the delayed effects that are due.</summary>
        public void Tick(float dt)
        {
            if (dt > 0f && !float.IsInfinity(dt)) Clock += dt;
            for (int i = 0; i < _delayed.Count; i++)
            {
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
                if (_music != null) _music.Stop();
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

        private void Fire(SfxCue cue)
        {
            if (_lastAt.TryGetValue(cue.Id, out double last) && Clock - last < DedupeSeconds - 1e-6) return;
            _lastAt[cue.Id] = Clock;
            _requests[cue.Id] = PlayCount(cue.Id) + 1;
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
                    samples = Synth.RenderLoop(t);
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

        private struct Delayed
        {
            public SfxCue Cue;
            public double Due;
        }
    }
}
