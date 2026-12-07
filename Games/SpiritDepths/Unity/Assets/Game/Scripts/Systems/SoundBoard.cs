using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// Sound from events (ARCHITECTURE §5/§9, IC-18 event → sfx table). The only creator of AudioSources. It only listens:
    /// volume 0, no audio device, missing data or a synthesis failure change nothing in the rules (F-024 AC-06) — failures
    /// become one warning and silence. Clips are synthesised on first use (Core <see cref="Synth"/>) and destroyed in
    /// <see cref="Destroy"/>. One step plays each effect at most once (F-024 AC-07): <see cref="BeginStep"/> resets that set.
    /// </summary>
    public sealed class SoundBoard
    {
        public const string ResourcesFolder = "Audio/";

        private readonly AudioSource _sfx;
        private readonly AudioSource _music;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        private readonly HashSet<string> _failed = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _thisStep = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _requests = new Dictionary<string, int>(StringComparer.Ordinal);
        private bool _warned;
        private float _sfxVolume = 0.8f, _bgmVolume = 0.8f;

        /// <summary>Creates the two AudioSources on <paramref name="host"/> (null → no sources: silent).</summary>
        public SoundBoard(GameObject host, AudioLibrary library)
        {
            Library = library ?? AudioLibrary.Parse(null, null);
            if (host == null) return;
            try
            {
                _sfx = host.AddComponent<AudioSource>();
                _sfx.playOnAwake = false;
                _music = host.AddComponent<AudioSource>();
                _music.playOnAwake = false;
                _music.loop = true;
            }
            catch (Exception e)
            {
                Warn("audio sources unavailable: " + e.Message);
                _sfx = null;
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

        /// <summary>Behave as if there were no audio device: nothing is synthesised or played any more (F-024 AC-06 tests).</summary>
        public void ForceUnavailable()
        {
            Unavailable = true;
            if (_music != null) _music.Stop();
        }

        /// <summary>0..100 each (Profile settings).</summary>
        public void SetVolumes(int bgm, int sfx)
        {
            BgmVolume = Mathf.Clamp(bgm, 0, 100);
            SfxVolume = Mathf.Clamp(sfx, 0, 100);
            _bgmVolume = Mathf.Clamp01(bgm / 100f);
            _sfxVolume = Mathf.Clamp01(sfx / 100f);
            if (_music != null) _music.volume = _bgmVolume;
        }

        /// <summary>The music volume of the last <see cref="SetVolumes"/>, clamped to 0..100 (80 before any call — AD-67). Read-only:
        /// tests check that the settings window applied the profile value, not only saved it.</summary>
        public int BgmVolume { get; private set; } = 80;

        /// <summary>The effect volume of the last <see cref="SetVolumes"/>, clamped to 0..100 (80 before any call — AD-67).</summary>
        public int SfxVolume { get; private set; } = 80;

        /// <summary>How often an effect was requested (after the once-per-step filter), whether or not it was audible.</summary>
        public int PlayCount(string sfxId) => sfxId != null && _requests.TryGetValue(sfxId, out int n) ? n : 0;

        /// <summary>AudioClips synthesised so far (effects and music).</summary>
        public int ClipCount => _clips.Count;

        /// <summary>PlayOneShot calls actually made (audible effects: volume &gt; 0, device available, clip synthesised).</summary>
        public int OneShots { get; private set; }

        /// <summary>A new step starts playing: each effect may sound once again.</summary>
        public void BeginStep() => _thisStep.Clear();

        /// <summary>IC-18 table: the effect for this event (null = none). <paramref name="world"/> tells the hero apart.</summary>
        public static string SfxFor(GameEvent e, World world)
        {
            switch (e)
            {
                case CreatureMovedEvent m:
                    return m.How == MoveKind.Step && world != null && m.Id == world.Party.HeroId ? "sfx_move" : null;
                case AttackResolvedEvent a:
                    if (!a.Hit) return "sfx_miss";
                    return a.Effectiveness >= 150 ? "sfx_hit_strong" : "sfx_hit";
                case CommandRejectedEvent _:
                    return "sfx_reject";
                case LeveledUpEvent _:
                    return "sfx_level_up";
                case EvolvedEvent _:
                    return "sfx_evolve";
                case RecruitAttemptedEvent r:
                    return r.Success ? "sfx_recruit_ok" : "sfx_recruit_fail";
                case ItemPickedUpEvent _:
                case ItemUsedEvent _:
                    return "sfx_item";
                case FloorEnteredEvent _:
                    return "sfx_stairs";
                default:
                    return null;
            }
        }

        /// <summary>Plays the event's effect (once per step); a FloorEntered also switches the music.</summary>
        public void OnEvent(GameEvent e, World world)
        {
            if (e == null) return;
            if (e is FloorEnteredEvent fe && world != null)
            {
                string music = MusicFor(world, fe.IsBoss, fe.RegionId);
                if (music != null) PlayMusic(music);   // no music id → keep what plays (review L3)
            }
            string id = SfxFor(e, world);
            if (id == null || !_thisStep.Add(id)) return;
            _requests[id] = PlayCount(id) + 1;
            if (Unavailable || _sfx == null || _sfxVolume <= 0f) return;
            AudioClip clip = Clip(id, false);
            if (clip == null) return;
            try
            {
                _sfx.PlayOneShot(clip, _sfxVolume);
                OneShots++;
            }
            catch (Exception ex)
            {
                Warn("sfx failed: " + ex.Message);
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

        /// <summary>Per frame (nothing time-based yet; kept for the GameApp frame order).</summary>
        public void Tick(float dt)
        {
        }

        /// <summary>Stops playback and destroys the synthesised clips.</summary>
        public void Destroy()
        {
            try
            {
                if (_music != null) _music.Stop();
            }
            catch (Exception)
            {
                // the component may already be gone with its GameObject
            }
            foreach (AudioClip c in _clips.Values)
            {
                if (c != null) UnityEngine.Object.Destroy(c);
            }
            _clips.Clear();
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
    }
}
