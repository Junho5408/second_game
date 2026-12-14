using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Json;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// Sound recipes and music tracks parsed from DS-32 (sfx.json, music.json) with the DS-34 additions (layer "decay"/"lowpass",
    /// sound "echo"/"pitch", voice "vibrato"/"decay"/"lowpass", track "echo", music "playlists" — all optional, so pre-060 files read
    /// and sound exactly as before). Numbers are read with <see cref="JsonValue.AsDouble"/> (invariant culture). Errors →
    /// <see cref="MediaException"/> (file "sfx.json"/"music.json").
    /// </summary>
    public sealed class AudioLibrary
    {
        public const string SfxFile = "sfx.json";
        public const string MusicFile = "music.json";

        /// <summary>DS-34 (AD-77): a sound lasts at most 3.5 s (layers + echo tail); a loop at most 120 s.</summary>
        public const double MaxSoundSeconds = 3.5;
        public const double MaxLoopSeconds = 120.0;

        /// <summary>DS-34 ranges of the new fields.</summary>
        public const double MinDecay = 0.01, MaxDecay = 3.0, MaxVoiceDecay = 3.0, MinLowpass = 50.0, MaxLowpass = 8000.0,
            MinPitch = 0.5, MaxPitch = 2.0, MaxVibratoDepth = 1.0, MinVibratoRate = 0.5, MaxVibratoRate = 10.0;

        /// <summary>DS-34: a playlist lists 1..4 tracks.</summary>
        public const int MaxPlaylistTracks = 4;
        public const double MinFreq = 20.0;
        public const double MaxFreq = 8000.0;

        private static readonly IReadOnlyList<string> SfxRootKeys = Array.AsReadOnly(new[] { "version", "sounds" });
        private static readonly IReadOnlyList<string> SoundKeys = Array.AsReadOnly(new[] { "id", "volume", "pitch", "echo", "layers" });
        private static readonly IReadOnlyList<string> LayerKeys = Array.AsReadOnly(new[] { "wave", "freq", "duty", "start", "length", "attack", "release", "gain", "decay", "lowpass" });
        private static readonly IReadOnlyList<string> MusicRootKeys = Array.AsReadOnly(new[] { "version", "tracks", "playlists" });
        private static readonly IReadOnlyList<string> TrackKeys = Array.AsReadOnly(new[] { "id", "bpm", "beatsPerBar", "bars", "volume", "echo", "voices" });
        private static readonly IReadOnlyList<string> VoiceKeys = Array.AsReadOnly(new[] { "wave", "duty", "gain", "vibrato", "decay", "lowpass", "notes" });
        private static readonly IReadOnlyList<string> EchoKeys = Array.AsReadOnly(new[] { "delay", "taps", "feedback" });
        private static readonly IReadOnlyList<string> PlaylistKeys = Array.AsReadOnly(new[] { "id", "tracks" });

        private readonly List<SoundRecipe> _sounds = new List<SoundRecipe>();
        private readonly List<MusicTrack> _tracks = new List<MusicTrack>();
        private readonly Dictionary<string, SoundRecipe> _soundById = new Dictionary<string, SoundRecipe>(StringComparer.Ordinal);
        private readonly Dictionary<string, MusicTrack> _trackById = new Dictionary<string, MusicTrack>(StringComparer.Ordinal);
        private readonly List<string> _playlists = new List<string>();
        private readonly Dictionary<string, IReadOnlyList<string>> _playlistById = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);

        private AudioLibrary()
        {
            Sounds = _sounds.AsReadOnly();
            Tracks = _tracks.AsReadOnly();
            Playlists = _playlists.AsReadOnly();
        }

        /// <summary>Either text may be null (that list is then empty — Runtime plays silence for missing data).</summary>
        public static AudioLibrary Parse(string sfxJson, string musicJson)
        {
            var lib = new AudioLibrary();
            if (sfxJson != null) lib.ParseSfx(sfxJson);
            if (musicJson != null) lib.ParseMusic(musicJson);
            return lib;
        }

        public IReadOnlyList<SoundRecipe> Sounds { get; }

        public IReadOnlyList<MusicTrack> Tracks { get; }

        public bool TryGetSound(string id, out SoundRecipe r)
        {
            if (id != null && _soundById.TryGetValue(id, out r)) return true;
            r = null;
            return false;
        }

        public bool TryGetTrack(string id, out MusicTrack t)
        {
            if (id != null && _trackById.TryGetValue(id, out t)) return true;
            t = null;
            return false;
        }

        /// <summary>DS-34 playlist ids (definition order).</summary>
        public IReadOnlyList<string> Playlists { get; }

        /// <summary>DS-34 "playlists": the track ids of a playlist (1..4, all existing tracks); unknown → false (null).</summary>
        public bool TryGetPlaylist(string id, out IReadOnlyList<string> trackIds)
        {
            if (id != null && _playlistById.TryGetValue(id, out trackIds)) return true;
            trackIds = null;
            return false;
        }

        // ------------------------------------------------------------------ sfx

        private void ParseSfx(string text)
        {
            var rd = new MediaReader(SfxFile);
            JsonValue root = rd.ParseRoot(text, SfxRootKeys);
            IReadOnlyList<JsonValue> sounds = rd.Arr(root, "", "sounds");
            for (int i = 0; i < sounds.Count; i++)
            {
                rd.ItemId = null;
                string sp = MediaReader.Index("", "sounds", i);
                JsonValue s = sounds[i];
                if (s.Kind != JsonKind.Object) throw rd.Error(sp, "object expected");
                string id = rd.Id(s, sp);
                rd.ItemId = id;
                rd.Obj(s, sp, SoundKeys);
                if (_soundById.ContainsKey(id)) throw rd.Error(sp, "duplicate sound id");
                double volume = rd.Number(s, sp, "volume", 0, 1);
                double pitchMin = 1.0, pitchMax = 1.0;
                JsonValue pitch = s["pitch"];
                if (pitch != null)
                {
                    string pp = MediaReader.Join(sp, "pitch");
                    if (pitch.Kind != JsonKind.Array || pitch.Items.Count != 2) throw rd.Error(pp, "[min, max] expected");
                    pitchMin = rd.Number(pitch.Items[0], MediaReader.Index(sp, "pitch", 0), MinPitch, MaxPitch);
                    pitchMax = rd.Number(pitch.Items[1], MediaReader.Index(sp, "pitch", 1), MinPitch, MaxPitch);
                    if (pitchMin > pitchMax) throw rd.Error(pp, "min must be ≤ max");
                }
                EchoSpec echo = ParseEcho(rd, s, sp);
                IReadOnlyList<JsonValue> layers = rd.Arr(s, sp, "layers");
                if (layers.Count == 0) throw rd.Error(MediaReader.Join(sp, "layers"), "at least one layer");
                var parsed = new List<SoundLayer>();
                for (int li = 0; li < layers.Count; li++) parsed.Add(ParseLayer(rd, layers[li], MediaReader.Index(sp, "layers", li)));
                var recipe = new SoundRecipe(id, volume, parsed.AsReadOnly(), echo, pitchMin, pitchMax);
                if (recipe.Duration > MaxSoundSeconds + 1e-9) throw rd.Error(sp, "sound longer than " + MaxSoundSeconds.ToString(CultureInfo.InvariantCulture) + " s");
                _sounds.Add(recipe);
                _soundById.Add(id, recipe);
            }
        }

        private static SoundLayer ParseLayer(MediaReader rd, JsonValue l, string path)
        {
            rd.Obj(l, path, LayerKeys);
            Waveform wave = ParseWave(rd, l, path);
            double f0 = 0, f1 = 0;
            JsonValue freq = l["freq"];
            if (wave == Waveform.Noise)
            {
                if (freq != null) throw rd.Error(MediaReader.Join(path, "freq"), "noise has no freq");
            }
            else
            {
                if (freq == null) throw rd.Error(MediaReader.Join(path, "freq"), "required key missing");
                if (freq.Kind != JsonKind.Array || freq.Items.Count != 2) throw rd.Error(MediaReader.Join(path, "freq"), "[start Hz, end Hz] expected");
                f0 = rd.Number(freq.Items[0], MediaReader.Index(path, "freq", 0), MinFreq, MaxFreq);
                f1 = rd.Number(freq.Items[1], MediaReader.Index(path, "freq", 1), MinFreq, MaxFreq);
            }
            double duty = ParseDuty(rd, l, path, wave);
            double start = rd.Number(l, path, "start", 0, MaxSoundSeconds);
            double length = rd.Number(l, path, "length", 0, MaxSoundSeconds);
            if (length <= 0) throw rd.Error(MediaReader.Join(path, "length"), "must be > 0");
            double attack = rd.Number(l, path, "attack", 0, MaxSoundSeconds);
            double release = rd.Number(l, path, "release", 0, MaxSoundSeconds);
            double gain = rd.Number(l, path, "gain", 0, 1);
            double decay = l["decay"] != null ? rd.Number(l, path, "decay", MinDecay, MaxDecay) : 0;
            double lowpass = l["lowpass"] != null ? rd.Number(l, path, "lowpass", MinLowpass, MaxLowpass) : 0;
            return new SoundLayer(wave, f0, f1, duty, start, length, attack, release, gain, decay, lowpass);
        }

        /// <summary>DS-34 "echo": {"delay": 0.04..0.20, "taps": 1..3, "feedback": 0..0.6}; absent → null.</summary>
        private static EchoSpec ParseEcho(MediaReader rd, JsonValue obj, string path)
        {
            JsonValue e = obj["echo"];
            if (e == null) return null;
            string ep = MediaReader.Join(path, "echo");
            rd.Obj(e, ep, EchoKeys);
            double delay = rd.Number(e, ep, "delay", EchoSpec.MinDelay, EchoSpec.MaxDelay);
            int taps = rd.Int(e, ep, "taps", EchoSpec.MinTaps, EchoSpec.MaxTaps);
            double feedback = rd.Number(e, ep, "feedback", 0, EchoSpec.MaxFeedback);
            return new EchoSpec(delay, taps, feedback);
        }

        private static Waveform ParseWave(MediaReader rd, JsonValue obj, string path)
        {
            string w = rd.Str(obj, path, "wave");
            switch (w)
            {
                case "square": return Waveform.Square;
                case "triangle": return Waveform.Triangle;
                case "saw": return Waveform.Saw;
                case "sine": return Waveform.Sine;
                case "noise": return Waveform.Noise;
                default: throw rd.Error(MediaReader.Join(path, "wave"), "unknown wave \"" + w + "\" (square/triangle/saw/sine/noise)");
            }
        }

        private static double ParseDuty(MediaReader rd, JsonValue obj, string path, Waveform wave)
        {
            if (obj["duty"] == null) return 0.5;
            if (wave != Waveform.Square) throw rd.Error(MediaReader.Join(path, "duty"), "duty is for square only");
            return rd.Number(obj, path, "duty", 0.1, 0.9);
        }

        // ------------------------------------------------------------------ music

        private void ParseMusic(string text)
        {
            var rd = new MediaReader(MusicFile);
            JsonValue root = rd.ParseRoot(text, MusicRootKeys);
            IReadOnlyList<JsonValue> tracks = rd.Arr(root, "", "tracks");
            for (int i = 0; i < tracks.Count; i++)
            {
                rd.ItemId = null;
                string tp = MediaReader.Index("", "tracks", i);
                JsonValue t = tracks[i];
                if (t.Kind != JsonKind.Object) throw rd.Error(tp, "object expected");
                string id = rd.Id(t, tp);
                rd.ItemId = id;
                rd.Obj(t, tp, TrackKeys);
                if (_trackById.ContainsKey(id)) throw rd.Error(tp, "duplicate track id");
                double bpm = rd.Number(t, tp, "bpm", 1, 600);
                int beatsPerBar = rd.Int(t, tp, "beatsPerBar", 1, 16);
                int bars = rd.Int(t, tp, "bars", 1, 256);
                double volume = rd.Number(t, tp, "volume", 0, 1);
                int totalQuarters = bars * beatsPerBar * 4;
                if (bars * beatsPerBar * 60.0 / bpm > MaxLoopSeconds + 1e-9)
                    throw rd.Error(tp, "loop longer than " + MaxLoopSeconds.ToString(CultureInfo.InvariantCulture) + " s");
                EchoSpec echo = ParseEcho(rd, t, tp);
                IReadOnlyList<JsonValue> voices = rd.Arr(t, tp, "voices");
                if (voices.Count == 0) throw rd.Error(MediaReader.Join(tp, "voices"), "at least one voice");
                var parsed = new List<MusicVoice>();
                for (int vi = 0; vi < voices.Count; vi++)
                {
                    string vp = MediaReader.Index(tp, "voices", vi);
                    JsonValue v = voices[vi];
                    rd.Obj(v, vp, VoiceKeys);
                    Waveform wave = ParseWave(rd, v, vp);
                    double duty = ParseDuty(rd, v, vp, wave);
                    double gain = rd.Number(v, vp, "gain", 0, 1);
                    double depth = 0, rate = 0;
                    JsonValue vib = v["vibrato"];
                    if (vib != null)
                    {
                        string vbp = MediaReader.Join(vp, "vibrato");
                        if (vib.Kind != JsonKind.Array || vib.Items.Count != 2) throw rd.Error(vbp, "[depth semitones, rate Hz] expected");
                        depth = rd.Number(vib.Items[0], MediaReader.Index(vp, "vibrato", 0), 0, MaxVibratoDepth);
                        rate = rd.Number(vib.Items[1], MediaReader.Index(vp, "vibrato", 1), MinVibratoRate, MaxVibratoRate);
                    }
                    double decay = v["decay"] != null ? rd.Number(v, vp, "decay", 0, MaxVoiceDecay) : 0;
                    double lowpass = v["lowpass"] != null ? rd.Number(v, vp, "lowpass", MinLowpass, MaxLowpass) : 0;
                    List<MusicNote> notes = ParseNotes(rd, rd.Str(v, vp, "notes"), MediaReader.Join(vp, "notes"), totalQuarters);
                    long sum = 0;
                    foreach (MusicNote n in notes) sum += n.Quarters;
                    if (sum != totalQuarters)
                        throw rd.Error(MediaReader.Join(vp, "notes"), "beats add up to " + (sum / 4.0).ToString(CultureInfo.InvariantCulture) +
                                                                       ", expected bars × beatsPerBar = " + (totalQuarters / 4).ToString(CultureInfo.InvariantCulture));
                    parsed.Add(new MusicVoice(wave, duty, gain, notes.AsReadOnly(), depth, rate, decay, lowpass));
                }
                var track = new MusicTrack(id, bpm, beatsPerBar, bars, volume, parsed.AsReadOnly(), echo);
                _tracks.Add(track);
                _trackById.Add(id, track);
            }
            JsonValue lists = root["playlists"];
            if (lists == null) return;
            if (lists.Kind != JsonKind.Array) throw rd.Error("playlists", "array expected");
            for (int i = 0; i < lists.Items.Count; i++)
            {
                rd.ItemId = null;
                string pp = MediaReader.Index("", "playlists", i);
                JsonValue p = lists.Items[i];
                if (p.Kind != JsonKind.Object) throw rd.Error(pp, "object expected");
                string id = rd.Id(p, pp);
                rd.ItemId = id;
                rd.Obj(p, pp, PlaylistKeys);
                if (_trackById.ContainsKey(id)) throw rd.Error(pp, "playlist id is also a track id");
                if (_playlistById.ContainsKey(id)) throw rd.Error(pp, "duplicate playlist id");
                IReadOnlyList<JsonValue> ids = rd.Arr(p, pp, "tracks");
                if (ids.Count < 1 || ids.Count > MaxPlaylistTracks) throw rd.Error(MediaReader.Join(pp, "tracks"), "1.." + MaxPlaylistTracks + " track ids expected");
                var tracksOf = new List<string>();
                for (int k = 0; k < ids.Count; k++)
                {
                    string kp = MediaReader.Index(pp, "tracks", k);
                    if (ids[k].Kind != JsonKind.String) throw rd.Error(kp, "string expected");
                    string tid = ids[k].AsString;
                    if (!_trackById.ContainsKey(tid)) throw rd.Error(kp, "unknown track \"" + tid + "\"");
                    tracksOf.Add(tid);
                }
                _playlists.Add(id);
                _playlistById.Add(id, tracksOf.AsReadOnly());
            }
        }

        /// <summary>"C4/1 E4/0.5 R/2 F#3/1.5 Bb2/1": name A–G, optional # or b, octave 1–7; beats &gt; 0 in steps of 0.25.</summary>
        /// <remarks>A token longer than the whole loop (<paramref name="maxQuarters"/>) is rejected before it is converted, so
        /// huge lengths cannot overflow and wrap the beat sum (review L2).</remarks>
        private static List<MusicNote> ParseNotes(MediaReader rd, string text, string path, int maxQuarters)
        {
            var notes = new List<MusicNote>();
            string[] tokens = text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0) throw rd.Error(path, "no notes");
            foreach (string tok in tokens)
            {
                int slash = tok.IndexOf('/');
                if (slash <= 0 || slash == tok.Length - 1) throw rd.Error(path, "token \"" + tok + "\" must be <note>/<beats> or R/<beats>");
                string name = tok.Substring(0, slash);
                string beats = tok.Substring(slash + 1);
                if (!double.TryParse(beats, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double b) || b <= 0)
                    throw rd.Error(path, "bad beats in \"" + tok + "\"");
                double q = b * 4;
                if (q > maxQuarters) throw rd.Error(path, "\"" + tok + "\" is longer than the loop (" + (maxQuarters / 4).ToString(CultureInfo.InvariantCulture) + " beats)");
                int quarters = (int)Math.Round(q);
                if (Math.Abs(q - quarters) > 1e-9 || quarters <= 0) throw rd.Error(path, "beats must be a multiple of 0.25: \"" + tok + "\"");
                int midi = name == "R" ? -1 : Midi(name);
                if (name != "R" && midi < 0) throw rd.Error(path, "bad note name \"" + name + "\" (A–G, #/b, octave 1–7)");
                notes.Add(new MusicNote(midi, quarters));
            }
            return notes;
        }

        /// <summary>"C4" → 60, "A4" → 69; invalid → −1.</summary>
        internal static int Midi(string name)
        {
            if (name.Length < 2 || name.Length > 3) return -1;
            int semitone;
            switch (name[0])
            {
                case 'C': semitone = 0; break;
                case 'D': semitone = 2; break;
                case 'E': semitone = 4; break;
                case 'F': semitone = 5; break;
                case 'G': semitone = 7; break;
                case 'A': semitone = 9; break;
                case 'B': semitone = 11; break;
                default: return -1;
            }
            int i = 1;
            if (name.Length == 3)
            {
                if (name[1] == '#') semitone++;
                else if (name[1] == 'b') semitone--;
                else return -1;
                i = 2;
            }
            char o = name[i];
            if (o < '1' || o > '7') return -1;
            int octave = o - '0';
            return (octave + 1) * 12 + semitone;
        }
    }
}
