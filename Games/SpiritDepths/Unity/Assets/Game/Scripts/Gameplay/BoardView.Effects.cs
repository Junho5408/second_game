using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>A creature's HP bar as drawn now (P-14, tests). Sizes in ap.</summary>
    public readonly struct HpBarView
    {
        public HpBarView(bool shown, int widthAp, int heightAp, int fillAp, Color32 fill, int lostFromAp, int lostToAp)
        {
            Shown = shown;
            WidthAp = widthAp;
            HeightAp = heightAp;
            FillAp = fillAp;
            Fill = fill;
            LostFromAp = lostFromAp;
            LostToAp = lostToAp;
        }

        public bool Shown { get; }
        public int WidthAp { get; }
        public int HeightAp { get; }
        public int FillAp { get; }
        public Color32 Fill { get; }

        /// <summary>The lost part drawn #F4F1E8 for 0.15 s: [from, to) ap from the left; none → from == to.</summary>
        public int LostFromAp { get; }

        public int LostToAp { get; }

        public override string ToString() =>
            Shown ? WidthAp + "x" + HeightAp + " fill " + FillAp + (LostToAp > LostFromAp ? " lost " + LostFromAp + "-" + LostToAp : "") : "hidden";
    }

    /// <summary>
    /// 060 board effects (IC-21g, PRESENTATION P-08 … P-17): floating texts, particles and the shake (<see cref="Text"/>,
    /// <see cref="Particles"/>, <see cref="Shake"/> — ticked by <see cref="Tick"/>), the P-09 white flash, P-08 flinch / dodge,
    /// P-14 HP bars, the P-15 faint squash and ghost, P-16 cell tints and the P-17 creature clips with their fallbacks. Everything here
    /// is presentation: no Core call, no Core randomness (<see cref="FxRandom"/>). Timers started during this frame's playback are
    /// "fresh": the same frame's <see cref="Tick"/> does not age them, so an effect started at an impact frame is at 0 s in that frame.
    /// </summary>
    public sealed partial class BoardView
    {
        /// <summary>P-14 bar sizes (ap), the gap above the picture and the lost-part time.</summary>
        public const int BarWidthAp = 12, BarHeightAp = 1, MarkedBarWidthAp = 14, MarkedBarHeightAp = 2, BarGapAp = 1;

        public const float BarLostSeconds = 0.15f;

        /// <summary>P-09: one white flash; a strong hit flashes white 0–0.05, normal 0.05–0.09, white 0.09–0.14.</summary>
        public const float HitFlashSeconds = 0.05f;

        private static readonly float[] StrongFlash = { 0f, 0.05f, 0.09f, 0.14f };

        /// <summary>P-08 flinch (1 ap away, held 0.06 s, back over 0.04 s) and miss dodge (2 ap sideways, out 0.05 s, back 0.07 s).</summary>
        public const float FlinchHoldSeconds = 0.06f, FlinchBackSeconds = 0.04f, DodgeOutSeconds = 0.05f, DodgeBackSeconds = 0.07f;

        public const int FlinchAp = 1, DodgeAp = 2;

        /// <summary>P-15: the faint clip (0.30 s at normal speed) with white flashes 0–0.05 and 0.10–0.15, then the 1.0 s ghost.</summary>
        public const float FaintClipSeconds = 0.30f, GhostSeconds = 1.0f, GhostSinkAp = 2f, GhostMoteSpacing = 0.10f;

        public const int GhostMotes = 5;

        private static readonly float[] FaintFlash = { 0f, 0.05f, 0.10f, 0.15f };

        /// <summary>P-16 cell tint: alpha 0.5 → 0 over 0.25 s. P-17 cast fallback: 1 ap lift.</summary>
        public const float TintPeak = 0.5f, TintSeconds = 0.25f;

        public const int CastLiftAp = 1;

        /// <summary>P-02 AC-07: a move clip that starts within 0.05 s of the previous one's end continues the run animation.</summary>
        public const float RunContinueSeconds = 0.05f;

        /// <summary>P-17 default clip fps when the picture gives none (normal / boss).</summary>
        private static int DefaultClipFps(string clip, bool boss)
        {
            switch (clip)
            {
                case "run": return boss ? 8 : 12;
                case "attack": return 15;
                case "cast": return boss ? 8 : 10;
                case "faint": return boss ? 8 : 10;
                default: return PixelSprite.DefaultFps;
            }
        }

        private readonly List<Ghost> _ghosts = new List<Ghost>();
        private readonly List<Tint> _tints = new List<Tint>();
        private readonly List<SpriteRenderer> _tintPool = new List<SpriteRenderer>();
        private int? _markAttack, _markAim;

        /// <summary>P-13 floating texts over creatures (the model; numbers drawn here, words by <see cref="FloatingWordLayer"/>).</summary>
        public FloatingTextLayer Text { get; }

        /// <summary>P-10 particles (combat 96 + ambient 48).</summary>
        public ParticlePool Particles { get; }

        /// <summary>P-11 camera shake (CameraRig adds <see cref="ShakeState.Offset"/>).</summary>
        public ShakeState Shake { get; }

        /// <summary>Presentation randomness of this board (particles, shake, dodge side).</summary>
        public FxRandom FxRandom { get; }

        /// <summary>The presentation settings (shake scale); null → full strength.</summary>
        public FxSettings FxOptions { get; set; }

        // ------------------------------------------------------------------ queries

        /// <summary>World → GUI pixels (top-left origin) through <see cref="ViewCamera"/>; no camera → null (IC-21g).</summary>
        public Vector2? WorldToGui(Vector2 world)
        {
            Camera cam = ViewCamera;
            if (cam == null) return null;
            Vector3 p = _root != null ? _root.TransformPoint(new Vector3(world.x, world.y, 0f)) : new Vector3(world.x, world.y, 0f);
            Vector3 sp = cam.WorldToScreenPoint(p);
            return new Vector2(sp.x, cam.pixelHeight - sp.y);
        }

        /// <summary>The top centre of a shown creature's picture at rest (no lunge / flinch), world units; not shown → null.</summary>
        public Vector2? SpriteTop(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return null;
            return TopOf(a);
        }

        /// <summary>The picture's top centre in board space: its position, half its height and (066, P-49) its lift.</summary>
        private static Vector2 TopOf(Actor a) => new Vector2(a.Pos.x, a.Pos.y + a.LiftNow) + LocalTop(a);

        /// <summary>The picture's top above the actor's own origin (children of the actor: bars, dots — the lift is in the transform).</summary>
        private static Vector2 LocalTop(Actor a)
        {
            Sprite s = a.BaseSprite != null ? a.BaseSprite : a.Renderer.sprite;
            float half = s != null ? s.rect.height / s.pixelsPerUnit / 2f : 0.5f;
            return new Vector2(0f, half);
        }

        /// <summary>The P-17 clip a shown creature plays now ("idle" when none); not shown → null.</summary>
        public string CurrentClip(int creatureId) =>
            _actors.TryGetValue(creatureId, out Actor a) ? a.ClipName ?? "idle" : null;

        /// <summary>P-15: the creature's body is fainting (no bar, tooltip or aim target any more).</summary>
        public bool IsFainting(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) && a.Fainting;

        /// <summary>P-09: the creature is drawn as its white silhouette now.</summary>
        public bool IsWhite(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) && FlashOn(a);

        /// <summary>The effect offset (flinch + dodge + cast lift) in whole ap; not shown → zero.</summary>
        public Vector2Int EffectOffsetAp(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return Vector2Int.zero;
            Vector3 o = EffectOffset(a) * CellPixels;
            return new Vector2Int(Mathf.RoundToInt(o.x), Mathf.RoundToInt(o.y));
        }

        /// <summary>The lunge offset towards the target in whole ap (P-08 AC-02); not shown → zero.</summary>
        public Vector2Int LungeOffsetAp(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return Vector2Int.zero;
            return new Vector2Int(Mathf.RoundToInt(a.Lunge.x * CellPixels), Mathf.RoundToInt(a.Lunge.y * CellPixels));
        }

        /// <summary>
        /// Height in ap of the opaque part of the picture drawn now (P-15 AC-05: the squash); not shown or unreadable → 0.
        /// </summary>
        public int DrawnHeightAp(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return 0;
            uint[] px = SpriteBank.PixelsOf(a.Renderer.sprite, out int w, out int h);
            if (px == null) return 0;
            int top = -1, bottom = -1;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if ((px[y * w + x] & 0xFF) == 0) continue;
                    if (top < 0) top = y;
                    bottom = y;
                    break;
                }
            }
            return top < 0 ? 0 : bottom - top + 1;
        }

        /// <summary>P-15 ghosts (the fading bodies after a faint) alive now (064: afterimages and fade-outs not counted).</summary>
        public int GhostCount
        {
            get
            {
                int n = 0;
                foreach (Ghost g in _ghosts)
                {
                    if (g.Kind == GhostKind.Faint) n++;
                }
                return n;
            }
        }

        /// <summary>The alpha of a creature's ghost; none → null.</summary>
        public float? GhostAlpha(int creatureId)
        {
            foreach (Ghost g in _ghosts)
            {
                if (g.Id == creatureId) return g.Alpha;
            }
            return null;
        }

        /// <summary>P-16: the strongest live tint alpha on a cell (0 = none).</summary>
        public float TintAlphaAt(Pos cell)
        {
            float best = 0f;
            foreach (Tint t in _tints)
            {
                if (t.Cell == cell) best = Mathf.Max(best, t.Alpha);
            }
            return best;
        }

        /// <summary>Live P-16 tints (tests).</summary>
        public int TintCount => _tints.Count;

        // ------------------------------------------------------------------ P-17 creature clips

        /// <summary>
        /// P-17: plays a creature clip ("run", "attack", "cast", "faint"; "idle" or null → back to idle) over <paramref name="seconds"/>
        /// (already halved by the fast setting). Effective fps = max(fps, frames / seconds); attack, cast and faint play once and hold
        /// the last frame, run loops. Without the clip picture: run / attack = idle frame 0 (the hop / lunge move the body), cast =
        /// idle frame 0 lifted 1 ap, faint = the P-15 squash. Not shown → nothing.
        /// </summary>
        public void PlayCreatureClip(int creatureId, string clip, float seconds)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            if (clip == null || clip == "idle")
            {
                a.ClipName = null;
                a.ClipHeld = false;
                a.Lifted = false;
                a.RunBase = 0f;
                a.RunLinger = -1f;
            }
            else
            {
                // P-02 AC-07: a run that is still going (or lingering after the last move clip, EndRun) carries its clock on.
                bool carry = clip == "run" && a.ClipName == "run" && !a.ClipHeld;
                a.RunBase = carry ? a.RunBase + a.ClipTime : 0f;
                a.RunLinger = -1f;
                a.ClipName = clip;
                a.ClipHeld = false;
                a.ClipTime = 0f;
                a.ClipSeconds = Mathf.Max(1f / 60f, seconds);
                a.ClipFresh = true;
                a.Lifted = clip == "cast" && !HasClip(a, "cast");
            }
            ApplyActorSprite(a);
            ApplyTransform(a);
        }

        /// <summary>
        /// ShotTour (BoardPoses "creature_clips"): plays a clip and holds it at <paramref name="at"/> seconds — the board's Tick does
        /// not advance it until another clip (or "idle") is played. Not shown → nothing.
        /// </summary>
        public void HoldCreatureClip(int creatureId, string clip, float seconds, float at)
        {
            PlayCreatureClip(creatureId, clip, seconds);
            if (!_actors.TryGetValue(creatureId, out Actor a) || a.ClipName == null) return;
            a.ClipTime = Mathf.Max(0f, at);
            a.ClipHeld = true;
            ApplyActorSprite(a);
            ApplyTransform(a);
        }

        /// <summary>
        /// The end of a move clip (EventPlayer): the run keeps going for <see cref="RunContinueSeconds"/> so that a next move clip
        /// starting within that time continues it (P-02 AC-07); after that the creature is idle. Not running → idle at once; a frozen
        /// creature (tempo 0: asleep / icebound, review 064 W-1) too — its run clock would never reach the linger.
        /// </summary>
        public void EndRun(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            if (a.ClipName != "run" || a.ClipHeld || Tempo(a) <= 0f)
            {
                PlayCreatureClip(creatureId, "idle", 0f);
                return;
            }
            // 062: the move clip ended — its run segment counts its full length (the player set the clip time up to its last frame
            // before the end, SetClipTime; the end frame's own time would be lost otherwise).
            a.RunBase += Mathf.Max(a.ClipTime, a.ClipSeconds);
            a.ClipTime = 0f;
            a.ClipFresh = true;
            a.RunLinger = RunContinueSeconds;
            ApplyActorSprite(a);
        }

        /// <summary>The run clock of a running creature (seconds since its run began, across continued move clips); not running → null.</summary>
        public float? RunClock(int creatureId) =>
            _actors.TryGetValue(creatureId, out Actor a) && a.ClipName == "run" ? a.RunBase + a.ClipTime : (float?)null;

        /// <summary>
        /// P-17 run frame: fps = the picture's, else the table's (12, boss 8); steps = its "seq", else 0..n−1 (never the idle default
        /// [0, 0, 0, 1]); frame = steps[floor(t × fps) mod steps].
        /// </summary>
        public static int RunFrame(PixelSprite clip, float seconds, bool boss)
        {
            if (clip == null || clip.Frames.Count == 0) return 0;
            int fps = clip.Fps > 0 ? clip.Fps : DefaultClipFps("run", boss);
            int n = clip.Sequence != null && clip.Sequence.Count > 0 ? clip.Sequence.Count : clip.Frames.Count;
            if (seconds < 0f || float.IsNaN(seconds) || float.IsInfinity(seconds)) seconds = 0f;
            int step = (int)(Math.Floor(seconds * (double)fps + 1e-4) % n);
            if (step < 0) step = 0;
            int frame = clip.Sequence != null && clip.Sequence.Count > 0 ? clip.Sequence[step] : step;
            return Math.Max(0, Math.Min(clip.Frames.Count - 1, frame));
        }

        /// <summary>Playback sets the clip time of a creature's clip directly (EventPlayer: exact frame at the impact).</summary>
        internal void SetClipTime(int creatureId, float t)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a) || a.ClipName == null) return;
            a.ClipTime = Mathf.Max(0f, t) * (a.ClipName == "run" ? Tempo(a) : 1f);   // P-29 tempo (run too)
            a.ClipFresh = true;
            ApplyActorSprite(a);
            ApplyTransform(a);
        }

        private bool HasClip(Actor a, string clip) => a.SpeciesId != null && clip != null && ClipArtOf(a, clip).Picture != null;

        /// <summary>089 (review 088 W-1): what the board knows of one clip picture of one creature picture key (<c>creature_&lt;id&gt;[_p2]_&lt;clip&gt;</c>):
        /// its key, its picture data (null = no such picture) and its frames, filled on first use.</summary>
        private sealed class ClipArt
        {
            public string Key;
            public PixelSprite Picture;
            public Sprite[] Frames;
        }

        // 089 (review 088 W-1, CODING_CONVENTION §3): picture key → clip name → ClipArt, made once per pair. The board's bank is fixed
        // (constructor), so whether a clip picture exists and its frame count never change for a key. Looked up with the kept strings
        // (no key string is built after the first use).
        private readonly Dictionary<string, Dictionary<string, ClipArt>> _clipArt = new Dictionary<string, Dictionary<string, ClipArt>>(StringComparer.Ordinal);

        /// <summary>
        /// 089 (review 088 W-1): the clip picture <paramref name="clip"/> of the creature's picture key (<see cref="BaseKey"/>). The
        /// actor keeps the last answer with the (picture key, clip name) it was made for and asks the board's table again only when
        /// either changes — so HasClip (lunge, hop window, faint squash) and ClipSprite build no key string per frame.
        /// </summary>
        private ClipArt ClipArtOf(Actor a, string clip)
        {
            string art = BaseKey(a);
            ClipArt kept = a.ClipArtNow;
            if (kept != null && ReferenceEquals(a.ClipArtKey, art) && string.Equals(a.ClipArtName, clip, StringComparison.Ordinal)) return kept;
            if (!_clipArt.TryGetValue(art, out Dictionary<string, ClipArt> byClip))
            {
                byClip = new Dictionary<string, ClipArt>(StringComparer.Ordinal);
                _clipArt.Add(art, byClip);
            }
            if (!byClip.TryGetValue(clip, out ClipArt made))
            {
                string key = SpriteKeys.CreatureClip(art, clip);
                PixelSprite picture = _sprites.Library.TryGet(key, out PixelSprite p) ? p : null;
                int n = picture != null ? picture.Frames.Count : 0;
                made = new ClipArt { Key = key, Picture = picture, Frames = n > 0 ? new Sprite[n] : Array.Empty<Sprite>() };
                byClip.Add(clip, made);
            }
            a.ClipArtNow = made;
            a.ClipArtKey = art;
            a.ClipArtName = clip;
            return made;
        }

        /// <summary>089: the bank's frame <paramref name="frame"/> of a clip picture, kept in its slot (a torn-down sprite — Unity null — is
        /// fetched again); a frame outside the slots goes to the bank as before.</summary>
        private Sprite ClipFrame(ClipArt c, int frame)
        {
            Sprite[] frames = c.Frames;
            if (frame < 0 || frame >= frames.Length) return _sprites.Get(c.Key, frame);
            if (frames[frame] == null) frames[frame] = _sprites.Get(c.Key, frame);
            return frames[frame];
        }

        /// <summary>The frame of the clip picture now; no clip or no picture → null (the fallback uses the idle picture).</summary>
        private Sprite ClipSprite(Actor a)
        {
            if (a.ClipName == null || a.SpeciesId == null) return null;
            ClipArt art = ClipArtOf(a, a.ClipName);
            PixelSprite clip = art.Picture;
            if (clip != null)
            {
                int n = clip.Frames.Count;
                int frame;
                if (a.ClipName == "run")
                {
                    frame = RunFrame(clip, a.RunBase + a.ClipTime, a.Boss);
                }
                else
                {
                    int fps = clip.Fps > 0 ? clip.Fps : DefaultClipFps(a.ClipName, a.Boss);
                    float eff = Mathf.Max(fps, n / Mathf.Max(1e-4f, a.ClipSeconds));
                    frame = Math.Min(n - 1, (int)Math.Floor(a.ClipTime * eff + 1e-4));
                }
                return ClipFrame(art, Math.Max(0, frame));
            }
            // Fallbacks (P-17): idle frame 0 for run / attack / cast (089: the kept idle frame, the same bank sprite); faint squashes
            // whatever the idle shows.
            return a.ClipName == "faint" ? null : IdlePicture(a, 0);
        }

        /// <summary>The faint squash percent at the clip's time: 100 / 75 / 50 at 0 / ⅓ / ⅔ of the clip (P-15).</summary>
        private static int SquashPercent(Actor a)
        {
            float f = a.ClipSeconds > 0f ? a.ClipTime / a.ClipSeconds : 1f;
            if (f + 1e-4f < 1f / 3f) return 100;
            return f + 1e-4f < 2f / 3f ? 75 : 50;
        }

        private Sprite DecorateSprite(Actor a, Sprite s)
        {
            if (s == null) return null;
            // UnityEngine.Object results: explicit != null, never ?? (review 060 L-2).
            if (a.ClipName == "faint" && !HasClip(a, "faint"))
            {
                Sprite squashed = _sprites.Squash(s, SquashPercent(a));
                if (squashed != null) s = squashed;
            }
            if (Crouched(a))
            {
                // P-29 asleep: the picture is 1 ap lower every other second (bottom fixed).
                int h = Mathf.RoundToInt(s.rect.height);
                Sprite low = h > 1 ? _sprites.Squash(s, (int)Math.Ceiling((h - 1) * 100.0 / h)) : null;
                if (low != null) s = low;
            }
            if (FlashOn(a))
            {
                Sprite white = _sprites.Silhouette(s);
                if (white != null) s = white;
            }
            return s;
        }

        // ------------------------------------------------------------------ P-09 flash, P-08 flinch / dodge

        /// <summary>P-09: the creature's picture is white for <paramref name="seconds"/>. Not shown → nothing.</summary>
        public void Flash(int creatureId, float seconds)
        {
            if (seconds <= 0f) return;
            FlashPattern(creatureId, 0f, seconds);
        }

        /// <summary>P-09 strong hit: white 0–0.05, normal 0.05–0.09, white 0.09–0.14.</summary>
        public void FlashStrong(int creatureId) => FlashPattern(creatureId, StrongFlash);

        /// <summary>White windows [w0, w1), [w2, w3) … in seconds from now.</summary>
        public void FlashPattern(int creatureId, params float[] windows)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a) || windows == null || windows.Length < 2) return;
            a.FlashWindows = (float[])windows.Clone();
            a.FlashTime = 0f;
            a.FlashFresh = true;
            ApplyActorSprite(a);
        }

        private static bool FlashOn(Actor a)
        {
            float[] w = a.FlashWindows;
            if (w == null) return false;
            for (int i = 0; i + 1 < w.Length; i += 2)
            {
                if (a.FlashTime + 1e-5f >= w[i] && a.FlashTime < w[i + 1] - 1e-5f) return true;
            }
            return false;
        }

        /// <summary>P-08 flinch: 1 ap away from <paramref name="from"/> (the attacker's cell), held 0.06 s, back over 0.04 s.</summary>
        public void Flinch(int creatureId, Pos from)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            Vector2 d = DirFrom(from, a);
            a.FlinchAp = d;
            a.FlinchTime = 0f;
            a.FlinchFresh = true;
            ApplyTransform(a);
        }

        /// <summary>P-08 miss dodge: 2 ap to a random side of the attack direction, out 0.05 s (OutQuad), back 0.07 s.</summary>
        public void Dodge(int creatureId, Pos from)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            Vector2 d = DirFrom(from, a);
            if (d == Vector2.zero) d = new Vector2(1f, 0f);
            Vector2 side = FxRandom.Below(2) == 0 ? new Vector2(-d.y, d.x) : new Vector2(d.y, -d.x);
            a.DodgeAp = side;
            a.DodgeTime = 0f;
            a.DodgeFresh = true;
            ApplyTransform(a);
        }

        /// <summary>Unit axis signs (−1, 0, 1) from a cell to the creature (world: y up).</summary>
        private static Vector2 DirFrom(Pos from, Actor a)
        {
            Vector3 c = a.Rest - CellCenter(from);
            float sx = Math.Abs(c.x) < 0.25f ? 0f : Math.Sign(c.x), sy = Math.Abs(c.y) < 0.25f ? 0f : Math.Sign(c.y);
            return new Vector2(sx, sy);
        }

        /// <summary>Whole-ap offset along unit axis signs: diagonal axes get round(v × 0.707) (P-08).</summary>
        private static Vector2 AxisAp(Vector2 dir, float v)
        {
            bool diagonal = dir.x != 0f && dir.y != 0f;
            float axis = diagonal ? Mathf.Round(v * 0.707f) : Mathf.Round(v);
            return new Vector2(dir.x * axis, dir.y * axis);
        }

        private Vector3 EffectOffset(Actor a)
        {
            Vector2 ap = Vector2.zero;
            if (a.FlinchTime >= 0f)
            {
                float t = a.FlinchTime;
                float v = t < FlinchHoldSeconds ? FlinchAp : FlinchAp * (1f - Mathf.Clamp01((t - FlinchHoldSeconds) / FlinchBackSeconds));
                ap += AxisAp(a.FlinchAp, v);
            }
            if (a.DodgeTime >= 0f)
            {
                float t = a.DodgeTime;
                float v = t < DodgeOutSeconds
                    ? DodgeAp * Ease.Apply(EaseKind.OutQuad, t / DodgeOutSeconds)
                    : DodgeAp * (1f - Mathf.Clamp01((t - DodgeOutSeconds) / DodgeBackSeconds));
                ap += AxisAp(a.DodgeAp, v);
            }
            if (a.Lifted) ap.y += CastLiftAp;
            return new Vector3(ap.x / CellPixels, ap.y / CellPixels, 0f);
        }

        /// <summary>Manual cast lift (P-17 cast fallback / P-16 burst cast); <see cref="PlayCreatureClip"/> sets it for "cast".</summary>
        public void SetCastLift(int creatureId, bool lifted)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            a.Lifted = lifted;
            DrawOutline(a);
            ApplyTransform(a);
        }

        /// <summary>P-16 / P-17 cast fallback (review 060 M-3): the creature is lifted and drawn with its 1 ap outline now.</summary>
        public bool CastOutlineShown(int creatureId) =>
            _actors.TryGetValue(creatureId, out Actor a) && a.Outline != null && a.Outline.enabled && a.Outline.gameObject.activeInHierarchy;

        /// <summary>The cast-fallback outline's colour (the creature's light element colour, §1.3); not shown → null.</summary>
        public Color32? CastOutlineColour(int creatureId) =>
            CastOutlineShown(creatureId) ? (Color32)_actors[creatureId].Outline.color : (Color32?)null;

        /// <summary>
        /// P-17 대체 표현 "cast = idle 0번 장 + 1 ap 떠오름 + 속성 밝은 색 외곽선 1 ap" (also P-16's burst cast): while the creature is
        /// <see cref="Actor.Lifted"/> a child renderer draws <see cref="SpriteBank.OutlineOf"/> of the picture in the creature's light
        /// element colour (<see cref="ElementLight"/>), facing and sorting with the body; otherwise it is off. Assumption: "속성" is the
        /// creature's element (the move's element colours the P-16 tint and ring).
        /// </summary>
        private void DrawOutline(Actor a)
        {
            bool on = a.Lifted && a.SpeciesId != null && a.Renderer.sprite != null;
            Sprite outline = on ? _sprites.OutlineOf(a.Renderer.sprite) : null;
            if (outline == null)
            {
                if (a.Outline != null) a.Outline.enabled = false;
                return;
            }
            if (a.Outline == null)
            {
                var go = new GameObject("Outline");
                go.transform.SetParent(a.Go.transform, false);
                a.Outline = go.AddComponent<SpriteRenderer>();
            }
            a.Outline.sprite = outline;
            a.Outline.flipX = a.Renderer.flipX;
            a.Outline.sortingOrder = a.Renderer.sortingOrder;
            Color32 c = ElementLight(a.ElementId);
            a.Outline.color = new Color(c.r / 255f, c.g / 255f, c.b / 255f, 1f);
            a.Outline.enabled = true;
        }

        // ------------------------------------------------------------------ P-16 burst ring

        private readonly SpriteRenderer[] _ringSides = new SpriteRenderer[4];
        private Pos _ringCentre;
        private int _ringRadius = -1;
        private Color32 _ringColour;

        /// <summary>The burst ring's Chebyshev radius in cells now (0 = the border of the centre cell); none → -1.</summary>
        public int BurstRingRadius => _ringRadius;

        /// <summary>The burst ring's centre cell; none → null.</summary>
        public Pos? BurstRingCentre => _ringRadius >= 0 ? _ringCentre : (Pos?)null;

        /// <summary>The burst ring's colour (the move's light element colour); meaningful while <see cref="BurstRingRadius"/> ≥ 0.</summary>
        public Color32 BurstRingColour => _ringColour;

        /// <summary>
        /// P-16 퍼짐 고리 (review 060 M-3): a 1 ap border in <paramref name="colour"/> along the outer edge of the cells at Chebyshev
        /// distance ≤ <paramref name="radius"/> from <paramref name="centre"/> (a square of 2r + 1 cells); drawn on the ground (under
        /// the creatures, over the P-16 tints). <paramref name="radius"/> &lt; 0 → hidden. The EventPlayer grows it one cell per
        /// 0.06 s (× the fast factor) and hides it at the impact.
        /// </summary>
        public void SetBurstRing(Pos centre, int radius, Color32 colour)
        {
            if (radius < 0)
            {
                HideBurstRing();
                return;
            }
            _ringCentre = centre;
            _ringRadius = radius;
            _ringColour = colour;
            float x0 = centre.X - radius, x1 = centre.X + radius + 1f;          // world x of the square's left / right edge
            float yTop = -(centre.Y - radius), yBottom = -(centre.Y + radius + 1f);   // world y (rows go down)
            float ap = 1f / CellPixels, width = x1 - x0, height = yTop - yBottom;
            var c = new Color(colour.r / 255f, colour.g / 255f, colour.b / 255f, 1f);
            PlaceRing(0, (x0 + x1) / 2f, yTop - ap / 2f, width, ap, c);            // top
            PlaceRing(1, (x0 + x1) / 2f, yBottom + ap / 2f, width, ap, c);         // bottom
            PlaceRing(2, x0 + ap / 2f, (yTop + yBottom) / 2f, ap, height - 2f * ap, c);   // left (between top and bottom)
            PlaceRing(3, x1 - ap / 2f, (yTop + yBottom) / 2f, ap, height - 2f * ap, c);   // right
        }

        /// <summary>Hides the burst ring (impact, clip end, FinishAll, a new floor).</summary>
        public void HideBurstRing()
        {
            _ringRadius = -1;
            foreach (SpriteRenderer r in _ringSides)
            {
                if (r != null) r.gameObject.SetActive(false);
            }
        }

        private void PlaceRing(int i, float x, float y, float width, float height, Color c)
        {
            SpriteRenderer r = _ringSides[i];
            if (r == null)
            {
                var go = new GameObject("BurstRing");
                go.transform.SetParent(_root, false);
                r = go.AddComponent<SpriteRenderer>();
                r.sprite = Pixel();
                r.sortingOrder = BoardLayers.Decal + 60;
                _ringSides[i] = r;
            }
            r.gameObject.SetActive(true);
            r.transform.localPosition = new Vector3(x, y, 0f);
            r.transform.localScale = new Vector3(width * CellPixels, height * CellPixels, 1f);
            r.color = c;
        }

        // ------------------------------------------------------------------ P-13 texts

        /// <summary>
        /// A P-13 floating text over a shown creature (<paramref name="creatureId"/> 0 → over <paramref name="cell"/>'s centre, top
        /// half). A creature the board does not show gets nothing (§1.6). Returns the text model, or null.
        /// </summary>
        public FloatingText ShowText(int creatureId, Pos cell, string text, Color32 color, FloatSize size) =>
            ShowText(creatureId, cell, text, color, size, false);

        /// <summary><see cref="ShowText(int, Pos, string, Color32, FloatSize)"/>; <paramref name="above"/> = place it above the
        /// creature's newest text without pushing it (<see cref="FloatingTextLayer.ShowAbove"/>, P-08 status words).</summary>
        public FloatingText ShowText(int creatureId, Pos cell, string text, Color32 color, FloatSize size, bool above)
        {
            if (string.IsNullOrEmpty(text)) return null;
            Vector2 top;
            if (creatureId != 0)
            {
                if (!_actors.TryGetValue(creatureId, out Actor a)) return null;
                top = TopOf(a);
            }
            else
            {
                top = (Vector2)CellCenter(cell) + new Vector2(0f, 0.5f);
            }
            LastNumberCell = cell;
            NumbersShown++;
            return above ? Text.ShowAbove(creatureId, cell, top, text, color, size) : Text.Show(creatureId, cell, top, text, color, size);
        }

        // ------------------------------------------------------------------ P-14 HP bars

        /// <summary>P-14 AC-06 / AC-03: the attack target and the aim target get the 14×2 bar, even at full HP.</summary>
        public void SetMarkedIds(int? attackTargetId, int? aimTargetId)
        {
            if (_markAttack == attackTargetId && _markAim == aimTargetId) return;
            _markAttack = attackTargetId;
            _markAim = aimTargetId;
            foreach (Actor a in _actors.Values) DrawBar(a);
        }

        /// <summary>Bars shown now (P-14).</summary>
        public int HpBarsShown
        {
            get
            {
                int n = 0;
                foreach (Actor a in _actors.Values)
                {
                    if (BarVisible(a)) n++;
                }
                return n;
            }
        }

        /// <summary>A creature's bar as drawn now; not shown → hidden.</summary>
        public HpBarView HpBar(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a) || !BarVisible(a)) return new HpBarView(false, 0, 0, 0, default, 0, 0);
            bool marked = Marked(a);
            int w = marked ? MarkedBarWidthAp : BarWidthAp, h = marked ? MarkedBarHeightAp : BarHeightAp;
            int fill = FillAp(a.BarHp, a.BarMax, w);
            int lostTo = a.LostTime >= 0f ? Math.Max(fill, FillAp(a.LostHp, a.BarMax, w)) : fill;
            return new HpBarView(true, w, h, fill, FillColour(a.BarHp, a.BarMax), fill, lostTo);
        }

        /// <summary>P-14 fill: ceil(W × hp / max) when hp &gt; 0, else 0.</summary>
        public static int FillAp(int hp, int max, int width)
        {
            if (hp <= 0 || max <= 0) return 0;
            if (hp >= max) return width;
            return (int)Math.Ceiling(width * (double)hp / max - 1e-9);
        }

        /// <summary>P-14: #FF9A3C at HP ≤ 25 %, else #5BD16A.</summary>
        public static Color32 FillColour(int hp, int max) => max > 0 && hp * 4 <= max ? FxColors.BarLow : FxColors.BarFill;

        /// <summary>
        /// The bar shows a new HP (an impact, or a non-attack HpChanged at its clip start). A loss leaves the lost part #F4F1E8 for
        /// 0.15 s; a gain shows at once. Not shown → nothing.
        /// </summary>
        public void SetHp(int creatureId, int hpAfter, int maxHp)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            if (maxHp <= 0) maxHp = a.BarMax;
            if (a.BarHp >= 0 && hpAfter < a.BarHp && maxHp == a.BarMax)
            {
                a.LostHp = a.LostTime >= 0f ? Math.Max(a.LostHp, a.BarHp) : a.BarHp;
                a.LostTime = 0f;
                a.LostFresh = true;
            }
            a.BarHp = hpAfter;
            a.BarMax = maxHp;
            DrawBar(a);
        }

        private void SyncBarHp(Actor a, int hp, int max)
        {
            if (a.BarHp == hp && a.BarMax == max) return;
            a.BarHp = hp;
            a.BarMax = max;
            a.LostTime = -1f;
            DrawBar(a);
        }

        private bool Marked(Actor a) => (_markAttack.HasValue && _markAttack.Value == a.Id) || (_markAim.HasValue && _markAim.Value == a.Id);

        private bool BarVisible(Actor a) =>
            a.SpeciesId != null && !a.Boss && !a.Fainting && a.BarMax > 0 && a.BarHp >= 0 && (a.BarHp < a.BarMax || Marked(a));

        private void UpdateBar(Actor a, float dt)
        {
            if (a.LostTime >= 0f)
            {
                if (a.LostFresh) a.LostFresh = false;
                else a.LostTime += dt;
                if (a.LostTime + 1e-5f >= BarLostSeconds) a.LostTime = -1f;
            }
            DrawBar(a);
        }

        private void DrawBar(Actor a)
        {
            if (!BarVisible(a))
            {
                HideBar(a);
                return;
            }
            HpBarView v = HpBar(a.Id);
            if (a.BarBack == null)
            {
                a.BarBack = BarPart(a, "HpBack", BoardLayers.Front - 3);
                a.BarLost = BarPart(a, "HpLost", BoardLayers.Front - 2);
                a.BarFill = BarPart(a, "HpFill", BoardLayers.Front - 1);
            }
            Vector2 top = LocalTop(a);   // local: the picture's top above the actor's origin
            float y = top.y + (BarGapAp + v.HeightAp / 2f) / CellPixels;
            float left = -v.WidthAp / 2f / CellPixels;
            PlaceBar(a.BarBack, left, 0, v.WidthAp, v.HeightAp, y, FxColors.BarBack);
            PlaceBar(a.BarLost, left, v.LostFromAp, v.LostToAp - v.LostFromAp, v.HeightAp, y, FxColors.BarLost);
            PlaceBar(a.BarFill, left, 0, v.FillAp, v.HeightAp, y, v.Fill);
        }

        private SpriteRenderer BarPart(Actor a, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(a.Go.transform, false);
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sprite = Pixel();
            r.sortingOrder = order;
            return r;
        }

        private static void PlaceBar(SpriteRenderer r, float left, int fromAp, int widthAp, int heightAp, float y, Color32 c)
        {
            if (widthAp <= 0)
            {
                r.enabled = false;
                return;
            }
            r.enabled = true;
            r.color = c;
            r.transform.localScale = new Vector3(widthAp, heightAp, 1f);
            r.transform.localPosition = new Vector3(left + (fromAp + widthAp / 2f) / CellPixels, y, 0f);
        }

        private void HideBar(Actor a)
        {
            if (a.BarBack == null) return;
            a.BarBack.enabled = false;
            a.BarLost.enabled = false;
            a.BarFill.enabled = false;
        }

        private Sprite Pixel() => _sprites.Pattern("px1", 1, 1, "#");

        // ------------------------------------------------------------------ P-15 faint

        /// <summary>
        /// P-15 faint start: the bar goes, the faint clip (or the generated squash) plays over <paramref name="seconds"/> (the faint clip
        /// length after the fast setting) and the picture flashes white at 0–⅙ and ⅓–½ of it. Not shown → nothing.
        /// </summary>
        public void BeginFaint(int creatureId, float seconds)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            a.Fainting = true;
            HideBar(a);
            float k = seconds > 0f ? seconds / FaintClipSeconds : 1f;
            var windows = new float[FaintFlash.Length];
            for (int i = 0; i < windows.Length; i++) windows[i] = FaintFlash[i] * k;
            a.FlashWindows = windows;
            a.FlashTime = 0f;
            a.FlashFresh = true;
            PlayCreatureClip(creatureId, "faint", seconds);
        }

        /// <summary>
        /// P-15 faint end: the creature leaves the board and its last picture stays as a ghost for 1.0 s (alpha 1 → 0, sinking 2 ap,
        /// 5 motes in its first 0.5 s in the light element colour). Ghosts are not creatures: no click, tooltip or aim. Not shown → nothing.
        /// </summary>
        public void EndFaint(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            if (a.ClipName == "faint") a.ClipTime = a.ClipSeconds;
            a.FlashWindows = null;
            ApplyActorSprite(a);
            var go = new GameObject("Ghost " + creatureId);
            go.transform.SetParent(_root, false);
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sprite = a.Renderer.sprite;
            r.flipX = a.Renderer.flipX;
            r.sortingOrder = a.Renderer.sortingOrder;
            var g = new Ghost
            {
                Id = creatureId,
                Go = go,
                Renderer = r,
                Start = a.Pos + new Vector3(0f, a.LiftNow, 0f),   // 066: where the lifted picture is (P-49)
                Fresh = true,
                MoteColour = ElementLight(a.ElementId),
            };
            _ghosts.Add(g);
            DrawGhost(g);
            EmitMotes(g);
            Release(a);
        }

        private void TickGhosts(float dt)
        {
            for (int i = _ghosts.Count - 1; i >= 0; i--)
            {
                Ghost g = _ghosts[i];
                if (g.Fresh) g.Fresh = false;
                else g.Age += dt;
                if (g.Age + 1e-5f >= g.Life)
                {
                    UnityEngine.Object.Destroy(g.Go);
                    _ghosts.RemoveAt(i);
                    continue;
                }
                EmitMotes(g);
                DrawGhost(g);
            }
        }

        private void EmitMotes(Ghost g)
        {
            while (g.Motes < g.MoteCount && g.Age + 1e-5f >= g.Motes * GhostMoteSpacing)
            {
                g.Motes++;
                Particles.Burst(ParticleSpec.Mote.WithColor(g.MoteColour), g.Start, 1);
            }
        }

        private static void DrawGhost(Ghost g)
        {
            float t = Mathf.Clamp01(g.Age / g.Life);
            float sink = Mathf.Round(g.SinkAp * t) / CellPixels;
            g.Go.transform.localPosition = new Vector3(g.Start.x, g.Start.y - sink, 0f);
            g.Renderer.color = new Color(1f, 1f, 1f, g.Alpha);
        }

        // ------------------------------------------------------------------ P-16 tints

        /// <summary>P-16: tints each cell in <paramref name="color"/> at <paramref name="alpha"/>, fading to 0 over <paramref name="seconds"/>.</summary>
        public void TintCells(IEnumerable<Pos> cells, Color32 color, float alpha, float seconds)
        {
            if (cells == null || alpha <= 0f || seconds <= 0f) return;
            foreach (Pos p in cells)
            {
                SpriteRenderer r;
                if (_tintPool.Count > 0)
                {
                    r = _tintPool[_tintPool.Count - 1];
                    _tintPool.RemoveAt(_tintPool.Count - 1);
                    r.gameObject.SetActive(true);
                }
                else
                {
                    var go = new GameObject("Tint");
                    go.transform.SetParent(_root, false);
                    r = go.AddComponent<SpriteRenderer>();
                    r.sprite = Pixel();
                    r.sortingOrder = BoardLayers.Decal + 50;
                }
                r.transform.localPosition = CellCenter(p);
                r.transform.localScale = new Vector3(CellPixels, CellPixels, 1f);
                var t = new Tint { Cell = p, Renderer = r, Colour = color, Peak = alpha, Seconds = seconds, Fresh = true };
                _tints.Add(t);
                DrawTint(t);
            }
        }

        private void TickTints(float dt)
        {
            for (int i = _tints.Count - 1; i >= 0; i--)
            {
                Tint t = _tints[i];
                if (t.Fresh) t.Fresh = false;
                else t.Age += dt;
                if (t.Age + 1e-5f >= t.Seconds)
                {
                    t.Renderer.gameObject.SetActive(false);
                    _tintPool.Add(t.Renderer);
                    _tints.RemoveAt(i);
                    continue;
                }
                DrawTint(t);
            }
        }

        private static void DrawTint(Tint t) =>
            t.Renderer.color = new Color(t.Colour.r / 255f, t.Colour.g / 255f, t.Colour.b / 255f, t.Alpha);

        // ------------------------------------------------------------------ colours

        /// <summary>§1.3 light element colour (element colour 40 % towards white); unknown / plain → #DEDEDE.</summary>
        public Color32 ElementLight(string elementId)
        {
            if (World != null && elementId != null && World.Content.TryGetElement(elementId, out ElementDef e) && e.ColorHex != null)
                return FxColors.Light(SpriteBank.ColorOf(e.ColorHex));
            return FxColors.Light(FxColors.Hex(0xC8C8C8));
        }

        // ------------------------------------------------------------------ ticking

        private void TickActorEffects(Actor a, float dt)
        {
            if (a.ClipName != null && !a.ClipHeld)
            {
                if (a.ClipFresh) a.ClipFresh = false;
                else a.ClipTime += dt * (a.ClipName == "run" ? Tempo(a) : 1f);
                if (a.ClipName == "run" && a.RunLinger >= 0f && (a.ClipTime + 1e-5f >= a.RunLinger || Tempo(a) <= 0f))
                {
                    a.ClipName = null;   // no next move clip within 0.05 s: idle
                    a.RunBase = 0f;
                    a.RunLinger = -1f;
                }
            }
            if (a.FlashWindows != null)
            {
                if (a.FlashFresh) a.FlashFresh = false;
                else a.FlashTime += dt;
                if (a.FlashTime >= a.FlashWindows[a.FlashWindows.Length - 1]) a.FlashWindows = null;
            }
            if (a.FlinchTime >= 0f)
            {
                if (a.FlinchFresh) a.FlinchFresh = false;
                else a.FlinchTime += dt;
                if (a.FlinchTime + 1e-5f >= FlinchHoldSeconds + FlinchBackSeconds) a.FlinchTime = -1f;
            }
            if (a.DodgeTime >= 0f)
            {
                if (a.DodgeFresh) a.DodgeFresh = false;
                else a.DodgeTime += dt;
                if (a.DodgeTime + 1e-5f >= DodgeOutSeconds + DodgeBackSeconds) a.DodgeTime = -1f;
            }
        }

        private void TickBoardEffects(float dt)
        {
            Text.Tick(dt);
            Particles.Tick(dt);
            Shake.Tick(dt, FxRandom, FxOptions != null ? FxOptions.ShakeScale : 1f);
            TickGhosts(dt);
            TickTints(dt);
        }

        private static void ResetEffects(Actor a)
        {
            a.ClipName = null;
            a.ClipHeld = false;
            a.ClipTime = 0f;
            a.ClipFresh = false;
            a.RunBase = 0f;
            a.RunLinger = -1f;
            a.FlashWindows = null;
            a.FlinchTime = -1f;
            a.DodgeTime = -1f;
            a.Lifted = false;
            a.Fainting = false;
            a.BarHp = -1;
            a.BarMax = 0;
            a.LostTime = -1f;
        }

        /// <summary>
        /// <c>EventPlayer.FinishAll</c> (IC-21c "겹침 연출도 끝남", P-03 AC-04): the motion attached to creatures (flinch, dodge, white
        /// flash, cast lift, creature clips) ends so every creature is drawn on its cell. Texts, particles and ghosts live on.
        /// </summary>
        public void EndMotionEffects()
        {
            foreach (Actor a in _actors.Values)
            {
                a.FlinchTime = -1f;
                a.DodgeTime = -1f;
                a.FlashWindows = null;
                a.Lifted = false;
                a.ClipName = null;
                a.RunBase = 0f;
                a.RunLinger = -1f;
                a.Lunge = Vector3.zero;
                a.ShakeSeconds = 0f;
                if (a.Morph == MorphKind.TeleportOut || a.Morph == MorphKind.Release) a.Morph = MorphKind.None;
                ApplyMorph(a);
                ApplyActorSprite(a);
                ApplyTransform(a);
            }
            HideBurstRing();
            EndFlight();
        }

        /// <summary>§1.5: overlay effects end when the board draws a new floor or the screen changes.</summary>
        public void ClearOverlays()
        {
            Text.Clear();
            Particles.Clear();
            Shake.Clear();
            foreach (Ghost g in _ghosts) UnityEngine.Object.Destroy(g.Go);
            _ghosts.Clear();
            foreach (Tint t in _tints)
            {
                t.Renderer.gameObject.SetActive(false);
                _tintPool.Add(t.Renderer);
            }
            _tints.Clear();
            HideBurstRing();
            ClearMoments();
            ClearTerrainFx(false);
            foreach (Actor a in _actors.Values)
            {
                ClearZ(a);
                a.Emo = EmoKind.None;
                if (a.EmoR != null) a.EmoR.enabled = false;
            }
        }

        // ------------------------------------------------------------------ composition (tests, CODING_CONVENTION §4)

        /// <summary>
        /// CPU composition of an ap rectangle of the board (IC-21g): every enabled renderer under the board, back to front by sorting
        /// order, sampled at each ap centre (nearest texel, flipX, renderer colour, alpha blend). Pixels are left-bottom first, row
        /// major (index = y × width + x); ap (x, y) is world (x / 16, y / 16), so the board's rows are negative y.
        /// </summary>
        public Color32[] ComposeRegion(RectInt apRect) => ComposeRegion(apRect, int.MaxValue);

        /// <summary>
        /// 066: <see cref="ComposeRegion(RectInt)"/> of the renderers whose sorting order is at most <paramref name="throughOrder"/> —
        /// e.g. <see cref="BoardLayers.Fog"/>: the board under the P-48 light (halos above the fog) and the cursor marks, so a test can
        /// read an effect's own colour next to the hero.
        /// </summary>
        public Color32[] ComposeRegion(RectInt apRect, int throughOrder)
        {
            int w = Math.Max(0, apRect.width), h = Math.Max(0, apRect.height);
            var outPx = new Color32[w * h];
            if (w == 0 || h == 0) return outPx;
            SpriteRenderer[] all = _root.GetComponentsInChildren<SpriteRenderer>(false);
            var list = new List<SpriteRenderer>();
            foreach (SpriteRenderer r in all)
            {
                if (r != null && r.enabled && r.sprite != null && r.gameObject.activeInHierarchy && r.sortingOrder <= throughOrder) list.Add(r);
            }
            // Stable: sorting order, then hierarchy order.
            var order = new List<KeyValuePair<int, SpriteRenderer>>();
            for (int i = 0; i < list.Count; i++) order.Add(new KeyValuePair<int, SpriteRenderer>(i, list[i]));
            order.Sort((x, y) =>
            {
                int c = x.Value.sortingOrder.CompareTo(y.Value.sortingOrder);
                if (c != 0) return c;
                // 066 (P-49): the same order sorts by depth — the farther (larger z) first, as the camera draws it
                c = y.Value.transform.position.z.CompareTo(x.Value.transform.position.z);
                return c != 0 ? c : x.Key.CompareTo(y.Key);
            });
            var cache = new Dictionary<Sprite, uint[]>();
            foreach (KeyValuePair<int, SpriteRenderer> kv in order)
            {
                SpriteRenderer r = kv.Value;
                Sprite s = r.sprite;
                if (!cache.TryGetValue(s, out uint[] px))
                {
                    px = SpriteBank.PixelsOf(s, out _, out _);
                    cache[s] = px;
                }
                if (px == null) continue;
                int sw = Mathf.RoundToInt(s.rect.width), sh = Mathf.RoundToInt(s.rect.height);
                Vector3 pos = _root.InverseTransformPoint(r.transform.position);
                Vector3 scale = r.transform.lossyScale;
                Vector3 rootScale = _root.lossyScale;
                float scx = rootScale.x != 0f ? scale.x / rootScale.x : scale.x, scy = rootScale.y != 0f ? scale.y / rootScale.y : scale.y;
                if (scx == 0f || scy == 0f) continue;
                float ppu = s.pixelsPerUnit > 0f ? s.pixelsPerUnit : SpriteBank.PixelsPerUnit;
                Vector2 pivot = s.pivot;
                Color tint = r.color;
                bool bilinear = s.texture != null && s.texture.filterMode != FilterMode.Point;   // 066: the soft fog (P-42)
                for (int y = 0; y < h; y++)
                {
                    float wy = (apRect.y + y + 0.5f) / CellPixels;
                    float v = (wy - pos.y) / scy * ppu + pivot.y;
                    if (v < 0f || v >= sh) continue;
                    int ty = (int)Math.Floor(v);
                    for (int x = 0; x < w; x++)
                    {
                        float wx = (apRect.x + x + 0.5f) / CellPixels;
                        float u = (wx - pos.x) / scx * ppu + pivot.x;
                        if (r.flipX) u = sw - u;
                        if (u < 0f || u >= sw) continue;
                        int tx = (int)Math.Floor(u);
                        Color32 src = bilinear ? Bilinear(px, sw, sh, u, v) : SpriteBank.Unpack(px[(sh - 1 - ty) * sw + tx]);
                        float a = src.a / 255f * tint.a;
                        if (a <= 0f) continue;
                        int i = y * w + x;
                        Color32 dst = outPx[i];
                        float da = dst.a / 255f;
                        float oa = a + da * (1f - a);
                        float Blend(float sc, float dc) => oa > 0f ? (sc * a + dc * da * (1f - a)) / oa : 0f;
                        outPx[i] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(Blend(src.r * tint.r, dst.r)), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(Blend(src.g * tint.g, dst.g)), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(Blend(src.b * tint.b, dst.b)), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(oa * 255f), 0, 255));
                    }
                }
            }
            return outPx;
        }

        /// <summary>Bilinear sample (texel centres at +0.5, clamped edges) of top-row-first RGBA at sprite pixel (u, v), v up.</summary>
        private static Color32 Bilinear(uint[] px, int w, int h, float u, float v)
        {
            float fx = u - 0.5f, fy = v - 0.5f;
            int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
            float tx = fx - x0, ty = fy - y0;
            Color32 Texel(int x, int y)
            {
                x = Mathf.Clamp(x, 0, w - 1);
                y = Mathf.Clamp(y, 0, h - 1);
                return SpriteBank.Unpack(px[(h - 1 - y) * w + x]);
            }
            Color32 a = Color32.Lerp(Texel(x0, y0), Texel(x0 + 1, y0), tx), b = Color32.Lerp(Texel(x0, y0 + 1), Texel(x0 + 1, y0 + 1), tx);
            return Color32.Lerp(a, b, ty);
        }

        // ------------------------------------------------------------------ types

        private sealed class Ghost
        {
            public int Id;
            public GameObject Go;
            public SpriteRenderer Renderer;
            public Vector3 Start;
            public float Age;
            public bool Fresh;
            public int Motes;
            public Color32 MoteColour;

            // 064: afterimages (P-29 hasted) and fade-outs (P-32 dispel) reuse the ghost with their own life / alpha / sink / motes.
            public GhostKind Kind = GhostKind.Faint;
            public float Life = GhostSeconds, AlphaScale = 1f, SinkAp = GhostSinkAp;
            public int MoteCount = GhostMotes;

            public float Alpha => AlphaScale * Mathf.Clamp01(1f - Age / Life);
        }

        private enum GhostKind
        {
            Faint,
            Afterimage,
            Fade,
        }

        private sealed class Tint
        {
            public Pos Cell;
            public SpriteRenderer Renderer;
            public Color32 Colour;
            public float Peak, Seconds, Age;
            public bool Fresh;

            public float Alpha => Peak * Mathf.Clamp01(1f - Age / Seconds);
        }
    }
}
