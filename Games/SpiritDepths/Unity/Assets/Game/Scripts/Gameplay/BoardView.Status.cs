using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>P-30 emotion icon kinds over a creature.</summary>
    public enum EmoKind
    {
        None,
        Alert,
        Lost,
    }

    /// <summary>
    /// 064 status and emotion display (PRESENTATION P-29, P-30). Only creatures the board shows get anything (§1.6). The statuses shown
    /// come from the World at every sync (floor arrival and continue included — a missed event still ends right) and from the
    /// StatusApplied / StatusRemoved / StatusTicked events the player passes on (<see cref="OnStatusApplied"/> …), which add the
    /// "걸릴 때 / 풀릴 때" bursts. Rules of the P-29 table:
    /// <list type="bullet">
    /// <item>Displays (particles, dots, z, crouch, jitter, afterimage, ice overlay): the first two statuses in the priority order
    /// icebound &gt; asleep &gt; burn &gt; dazed &gt; scared &gt; soaked &gt; slowed &gt; regrowth &gt; empowered &gt; guarded &gt; hasted.</item>
    /// <item>Tint: the highest-priority status with a tint (icebound #B8E8FF 60 % — 0 → 60 % over 0.30 s when applied, → 0 over 0.20 s
    /// when removed; soaked #D0E4FF 20 %; slowed #C8B8A0 30 %), drawn as the picture's non-outline mask (<see cref="SpriteBank.TintMask"/>)
    /// in that colour at that alpha.</item>
    /// <item>Glow (1 ap outside the picture): empowered #FF6B5A 0.3 ↔ 0.8 Pulse(0.8 s) &gt; guarded #E8ECF4 0.2 ↔ 0.6 Pulse(1.2 s); icebound
    /// without its 065 picture (<c>fx_status_icebound</c>) glows #DDF4FF.</item>
    /// <item>Tempo: dazed × 0.5, slowed × 0.5, hasted × 2 (multiplied; idle and run); icebound or asleep freeze the picture at frame 0.</item>
    /// </list>
    /// Bosses double the particle range and the dazed ellipse. Missing 065 pictures (<c>emo_*</c>, <c>fx_status_icebound*</c>) fall back
    /// to code-drawn glyphs / the glow.
    /// </summary>
    public sealed partial class BoardView
    {
        /// <summary>P-29 display priority (highest first).</summary>
        public static readonly IReadOnlyList<string> StatusPriority = Array.AsReadOnly(new[]
        {
            "icebound", "asleep", "burn", "dazed", "scared", "soaked", "slowed", "regrowth", "empowered", "guarded", "hasted",
        });

        /// <summary>P-29: at most two particle displays.</summary>
        public const int MaxStatusDisplays = 2;

        /// <summary>P-29 timers (seconds).</summary>
        public const float EmberEvery = 0.12f, DropEvery = 0.40f, SandEvery = 0.50f, LeafEvery = 0.50f, SweatEvery = 0.80f, GuardSparkEvery = 1.5f,
                           JitterEvery = 0.06f, DazeTurnSeconds = 1.0f, CrouchSeconds = 2.0f, IceTintIn = 0.30f, IceTintOut = 0.20f,
                           DazeFadeSeconds = 0.20f, AfterimageSeconds = 0.15f, AfterimageAlpha = 0.4f;

        /// <summary>P-30 timings: a "z" every 0.90 s (6 ap/s up, 3 ap/s right, 1.5 s, at most 2), "!" 0.15 OutBack + 0.80 + 0.15, "?" 0.10 +
        /// 0.80 + 0.20, the hero's rest z fade 0.20 s.</summary>
        public const float ZEvery = 0.90f, ZLife = 1.5f, ZUp = 6f, ZRight = 3f, AlertIn = 0.15f, AlertHold = 0.80f, AlertOut = 0.15f,
                           LostIn = 0.10f, LostHold = 0.80f, LostOut = 0.20f, RestFadeSeconds = 0.20f;

        public const int MaxZ = 2;

        private static readonly Color32 IceTint = FxColors.Hex(0xB8E8FF), SoakTint = FxColors.Hex(0xD0E4FF), SlowTint = FxColors.Hex(0xC8B8A0),
                                        IceGlow = FxColors.Hex(0xDDF4FF), PowerGlow = FxColors.Hex(0xFF6B5A), GuardGlow = FxColors.Hex(0xE8ECF4),
                                        DazeDot = FxColors.Hex(0xFFE36A), Smoke = FxColors.Hex(0x8A8A8A), ZColour = FxColors.Hex(0xF4F1E8),
                                        AlertColour = FxColors.Hex(0xFFE36A), LostColour = FxColors.Hex(0xBFE3FF);

        private bool _heroResting;

        // ------------------------------------------------------------------ queries (tests)

        /// <summary>The statuses a shown creature is displayed with (World + events), priority order; not shown → empty.</summary>
        public IReadOnlyList<string> ShownStatuses(int creatureId)
        {
            var list = new List<string>();
            if (!_actors.TryGetValue(creatureId, out Actor a)) return list;
            foreach (string id in StatusPriority)
            {
                if (a.Statuses.Contains(id)) list.Add(id);
            }
            return list;
        }

        /// <summary>P-29: the statuses with a particle display now (at most two, priority order); not shown → empty. 085: a read-only
        /// view of the actor's own display list, refilled by this call and by every board frame (no allocation — CODING_CONVENTION §3);
        /// read it at once, it is not a snapshot.</summary>
        public IReadOnlyList<string> StatusDisplays(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return NoDisplays;
            Displays(a);
            return a.DisplaysView ?? (a.DisplaysView = a.Displays.AsReadOnly());
        }

        private static readonly IReadOnlyList<string> NoDisplays = Array.AsReadOnly(new string[0]);

        /// <summary>P-29 tint now: its colour and strength 0..1 (none → strength 0).</summary>
        public float StatusTintStrength(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? TintNow(a) : 0f;

        /// <summary>P-29 tint colour of a shown creature (meaningful while <see cref="StatusTintStrength"/> &gt; 0).</summary>
        public Color32 StatusTintColour(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? a.TintColour : default;

        /// <summary>P-29 glow colour now; none → null.</summary>
        public Color32? StatusGlowColour(int creatureId) =>
            _actors.TryGetValue(creatureId, out Actor a) && a.Glow != null && a.Glow.enabled ? a.GlowColour : (Color32?)null;

        /// <summary>P-29 glow alpha now (0 when none).</summary>
        public float StatusGlowAlpha(int creatureId) =>
            _actors.TryGetValue(creatureId, out Actor a) && a.Glow != null && a.Glow.enabled ? a.Glow.color.a : 0f;

        /// <summary>P-29 idle / run tempo factor (dazed × 0.5, slowed × 0.5, hasted × 2; 0 = frozen).</summary>
        public float StatusTempo(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? Tempo(a) : 1f;

        /// <summary>P-29: one idle cycle now in seconds (<see cref="IdleCycle"/> / tempo); frozen → +∞.</summary>
        public float IdleCycleNow(int creatureId)
        {
            float t = StatusTempo(creatureId);
            return t > 0f ? IdleCycle(creatureId) / t : float.PositiveInfinity;
        }

        /// <summary>P-29 dazed: dots drawn over the head now.</summary>
        public int DazeDotsShown(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a) || a.Dots == null) return 0;
            int n = 0;
            foreach (SpriteRenderer r in a.Dots)
            {
                if (r != null && r.enabled && r.color.a > 0f) n++;
            }
            return n;
        }

        /// <summary>P-29 scared: the jitter's x offset in ap (+1 / −1; 0 when not scared).</summary>
        public int StatusJitterAp(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? JitterAp(a) : 0;

        /// <summary>P-29 asleep: the 1 ap crouch is drawn now.</summary>
        public bool IsCrouched(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) && Crouched(a);

        /// <summary>P-29 hasted: afterimages alive now.</summary>
        public int AfterimageCount
        {
            get
            {
                int n = 0;
                foreach (Ghost g in _ghosts)
                {
                    if (g.Kind == GhostKind.Afterimage) n++;
                }
                return n;
            }
        }

        /// <summary>P-30: the "z" icons over a creature now.</summary>
        public int SleepZCount(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? a.Zs.Count : 0;

        /// <summary>P-30: the alphas of the "z" icons over a creature, oldest first.</summary>
        public IReadOnlyList<float> SleepZAlphas(int creatureId)
        {
            var list = new List<float>();
            if (_actors.TryGetValue(creatureId, out Actor a))
            {
                foreach (ZIcon z in a.Zs) list.Add(z.Alpha);
            }
            return list;
        }

        /// <summary>P-30: the emotion icon over a creature now (None when none / not shown).</summary>
        public EmoKind EmoShown(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) && a.Emo != EmoKind.None ? a.Emo : EmoKind.None;

        /// <summary>P-30: the icon's scale now (1 when none).</summary>
        public float EmoScale(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) && a.Emo != EmoKind.None ? EmoScaleOf(a) : 1f;

        /// <summary>P-30: the icon's alpha now (0 when none).</summary>
        public float EmoAlpha(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) && a.Emo != EmoKind.None ? EmoAlphaOf(a) : 0f;

        /// <summary>077 (review 065 W-5): the 065 ice overlay (<c>fx_status_icebound</c> / <c>_boss</c>) is drawn over the creature now;
        /// false without the picture (then the #DDF4FF glow, <see cref="StatusGlowColour"/>) or when icebound is not displayed.</summary>
        public bool IceOverlayShown(int creatureId) =>
            _actors.TryGetValue(creatureId, out Actor a) && a.Ice != null && a.Ice.enabled && a.Ice.sprite != null;

        /// <summary>077 (review 065 W-5): the colour the "!" / "?" icon is multiplied with now — white over 065's own coloured pictures
        /// (<c>emo_alert</c> / <c>emo_lost</c>), #FFE36A / #BFE3FF over the code glyphs; no icon → null.</summary>
        public Color32? EmoTint(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a) || a.Emo == EmoKind.None || a.EmoR == null || !a.EmoR.enabled) return null;
            Color c = a.EmoR.color;
            return new Color32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f), (byte)Mathf.RoundToInt(c.b * 255f), 255);
        }

        // ------------------------------------------------------------------ playback API (EventPlayer)

        /// <summary>
        /// P-29 "걸릴 때": a shown creature gets the status (if new) and its burst; icebound starts its 0.30 s tint, asleep its first "z".
        /// Not shown → nothing (§1.6).
        /// </summary>
        public void OnStatusApplied(int creatureId, string statusId)
        {
            if (statusId == null || !_actors.TryGetValue(creatureId, out Actor a)) return;
            bool fresh = a.Statuses.Add(statusId);
            Vector2 c = a.Pos;
            float k = a.Boss ? 2f : 1f;
            switch (statusId)
            {
                case "burn": Emit(ParticleSpec.StatusEmber, a, 4, true); break;
                case "icebound":
                    Particles.Burst(ParticleSpec.Sparkle.WithColor(IceGlow), c, 3);
                    if (fresh) StartTint(a, IceTint, 0f, 0.6f, IceTintIn);
                    break;
                case "soaked": Emit(ParticleSpec.StatusDrop, a, 3, false); break;
                case "dazed": Particles.Burst(ParticleSpec.Sparkle.WithColor(DazeDot), TopOf(a) + new Vector2(0f, 2f * k / CellPixels), 1); break;
                case "slowed": Particles.Burst(ParticleSpec.Puff, c, 2); break;
                case "asleep":
                    if (fresh) a.ZClock = ZEvery;   // the first "z" at once (next update)
                    break;
                case "empowered": Particles.Burst(ParticleSpec.Spark.WithColor(PowerGlow).WithArc(90f, 60f), c, 6); break;
                case "guarded": Particles.Burst(ParticleSpec.Sparkle.WithColor(GuardGlow), c, 4); break;
                case "hasted": Particles.Burst(ParticleSpec.Mote.WithColor(FxColors.White), c, 4); break;
                case "regrowth": Emit(ParticleSpec.StatusLeaf, a, 4, true); break;
                case "scared": Emit(ParticleSpec.StatusSweat, a, 2, false); break;
            }
            if (statusId == "asleep") UpdateSleep(a, 0f);
            RefreshStatusLook(a);
        }

        /// <summary>P-29 "풀릴 때": the status leaves a shown creature with its burst (icebound: 5 shards and the tint → 0 over 0.20 s).</summary>
        public void OnStatusRemoved(int creatureId, string statusId)
        {
            if (statusId == null || !_actors.TryGetValue(creatureId, out Actor a)) return;
            if (!a.Statuses.Remove(statusId)) return;
            Vector2 c = a.Pos;
            switch (statusId)
            {
                case "burn": Particles.Burst(ParticleSpec.Puff.WithColor(Smoke), c, 3); break;
                case "icebound":
                    Particles.Burst(ParticleSpec.IceShard, c, 5);
                    StartTint(a, a.TintColour, TintNow(a), 0f, IceTintOut);
                    break;
                case "soaked": Emit(ParticleSpec.StatusDrop, a, 2, false); break;
                case "dazed": a.DazeFade = DazeFadeSeconds; break;
                case "slowed": Particles.Burst(ParticleSpec.Puff, c, 2); break;
                case "empowered": Particles.Burst(ParticleSpec.Mote.WithColor(PowerGlow), c, 4); break;
                case "guarded": Particles.Burst(ParticleSpec.Mote.WithColor(GuardGlow), c, 4); break;
                case "hasted": Particles.Burst(ParticleSpec.Mote.WithColor(FxColors.White), c, 2); break;
                case "regrowth": Emit(ParticleSpec.StatusLeaf, a, 2, true); break;
            }
            RefreshStatusLook(a);
        }

        /// <summary>P-29 StatusTicked: burn → 3 embers at once, regrowth → 2 leaves; the rest nothing.</summary>
        public void OnStatusTicked(int creatureId, string statusId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            if (statusId == "burn") Emit(ParticleSpec.StatusEmber, a, 3, true);
            else if (statusId == "regrowth") Emit(ParticleSpec.StatusLeaf, a, 2, true);
        }

        /// <summary>
        /// P-30 알아챔 / 놓침 / 경보: the icon over a shown creature replaces its previous one; "!" also clears its "z" icons and ends the
        /// AI sleep. Not shown → nothing.
        /// </summary>
        public void ShowEmo(int creatureId, EmoKind kind)
        {
            if (kind == EmoKind.None || !_actors.TryGetValue(creatureId, out Actor a)) return;
            a.Emo = kind;
            a.EmoAge = 0f;
            a.EmoFresh = true;
            if (kind == EmoKind.Alert)
            {
                a.SleepAi = false;
                ClearZ(a);
            }
            DrawEmo(a);
        }

        /// <summary>P-30: a wild's AI sleep (AiStateChanged → Sleeping / away from it) for a shown creature.</summary>
        public void SetAiSleep(int creatureId, bool sleeping)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            if (sleeping && !a.SleepAi) a.ZClock = ZEvery;
            a.SleepAi = sleeping;
            UpdateSleep(a, 0f);
        }

        /// <summary>
        /// P-30 / F-027 10: the hero rests (GameApp, every frame). When it turns false — the frame the rest's last step finished playing —
        /// no new "z" comes and the hero's remaining ones fade from their alpha to 0 over 0.20 s (Linear).
        /// </summary>
        public void SetResting(bool resting)
        {
            if (resting == _heroResting) return;
            _heroResting = resting;
            Creature hero = World?.Hero;
            if (hero == null || !_actors.TryGetValue(hero.Id, out Actor a)) return;
            if (resting)
            {
                a.ZClock = ZEvery;
                UpdateSleep(a, 0f);
                return;
            }
            foreach (ZIcon z in a.Zs)
            {
                if (z.FadeFrom >= 0f) continue;
                z.FadeFrom = z.Alpha;
                z.FadeAge = 0f;
                z.FadeFresh = true;
            }
        }

        /// <summary>The hero rests now (<see cref="SetResting"/>).</summary>
        public bool HeroResting => _heroResting;

        // ------------------------------------------------------------------ internals

        private void SyncStatus(Actor a, Creature c, bool fresh)
        {
            a.Statuses.Clear();
            for (int i = 0; i < c.Statuses.Count; i++) a.Statuses.Add(c.Statuses[i].StatusId);
            bool sleepAi = c.Side == Side.Wild && c.Ai == WildAiState.Sleeping;
            if (fresh)
            {
                a.SleepAi = sleepAi;
                a.ZClock = ZEvery;   // P-30 AC-01: a sleeper seen at a sync gets its first "z" at once
                SnapTint(a);
            }
            else
            {
                if (sleepAi && !a.SleepAi) a.ZClock = ZEvery;
                a.SleepAi = sleepAi;
                if (!a.TintRamping) SnapTint(a);
            }
            UpdateSleep(a, 0f);
            RefreshStatusLook(a);
        }

        /// <summary>P-29: the actor's displays now (at most two, priority order), refilled in the actor's own list — no allocation per
        /// frame (085, CODING_CONVENTION §3). The list is overwritten by the next call for the same actor; callers do not keep it across
        /// a call and do not call this while enumerating it.</summary>
        private static List<string> Displays(Actor a)
        {
            List<string> list = a.Displays;
            list.Clear();
            for (int i = 0; i < StatusPriority.Count && list.Count < MaxStatusDisplays; i++)
            {
                string id = StatusPriority[i];
                if (a.Statuses.Contains(id)) list.Add(id);
            }
            return list;
        }

        /// <summary>P-29: <paramref name="statusId"/> is one of the actor's displays now (among the first two present statuses in the
        /// priority order) — counts without a list (085).</summary>
        private static bool Displayed(Actor a, string statusId)
        {
            int before = 0;
            for (int i = 0; i < StatusPriority.Count && before < MaxStatusDisplays; i++)
            {
                string id = StatusPriority[i];
                if (!a.Statuses.Contains(id)) continue;
                if (string.Equals(id, statusId, StringComparison.Ordinal)) return true;
                before++;
            }
            return false;
        }

        private static float Tempo(Actor a)
        {
            if (a.Statuses.Contains("icebound") || a.Statuses.Contains("asleep")) return 0f;
            float t = 1f;
            if (a.Statuses.Contains("dazed")) t *= 0.5f;
            if (a.Statuses.Contains("slowed")) t *= 0.5f;
            if (a.Statuses.Contains("hasted")) t *= 2f;
            return t;
        }

        private static bool TintOf(Actor a, out Color32 colour, out float strength)
        {
            for (int i = 0; i < StatusPriority.Count; i++)   // 085: no boxed enumerator
            {
                string id = StatusPriority[i];
                if (!a.Statuses.Contains(id)) continue;
                switch (id)
                {
                    case "icebound": colour = IceTint; strength = 0.6f; return true;
                    case "soaked": colour = SoakTint; strength = 0.2f; return true;
                    case "slowed": colour = SlowTint; strength = 0.3f; return true;
                }
            }
            colour = default;
            strength = 0f;
            return false;
        }

        private static void SnapTint(Actor a)
        {
            if (TintOf(a, out Color32 c, out float s)) a.TintColour = c;
            a.TintFrom = s;
            a.TintTo = s;
            a.TintSeconds = 0f;
            a.TintAge = 0f;
        }

        private static void StartTint(Actor a, Color32 colour, float from, float to, float seconds)
        {
            a.TintColour = colour;
            a.TintFrom = from;
            a.TintTo = to;
            a.TintSeconds = seconds;
            a.TintAge = 0f;
            a.TintFresh = true;
        }

        private static float TintNow(Actor a)
        {
            if (a.TintSeconds <= 0f) return a.TintTo;
            float t = Mathf.Clamp01(a.TintAge / a.TintSeconds);
            return a.TintFrom + (a.TintTo - a.TintFrom) * t;
        }

        private static int JitterAp(Actor a)
        {
            if (!a.Statuses.Contains("scared") || !Displayed(a, "scared")) return 0;
            return ((int)Math.Floor(a.StatusClock / JitterEvery + 1e-4)) % 2 == 0 ? 1 : -1;
        }

        private static bool Crouched(Actor a) =>
            a.Statuses.Contains("asleep") && Displayed(a, "asleep") && Ease.Pulse(a.StatusClock, CrouchSeconds) >= 0.5f;

        private void Emit(ParticleSpec spec, Actor a, int count, bool lowerHalf)
        {
            Sprite s = a.BaseSprite != null ? a.BaseSprite : a.Renderer.sprite;
            float half = s != null ? s.rect.width / s.pixelsPerUnit / 2f : 0.5f;
            float hh = s != null ? s.rect.height / s.pixelsPerUnit / 2f : 0.5f;
            for (int i = 0; i < count; i++)
            {
                float x = a.Pos.x + FxRandom.Range(-half * 0.8f, half * 0.8f);
                float y = lowerHalf ? a.Pos.y - FxRandom.Range(0f, hh) : a.Pos.y - hh;
                Particles.Burst(spec, new Vector2(x, y), 1);
            }
        }

        private void TickStatus(Actor a, float dt)
        {
            a.StatusClock += dt;
            if (a.TintFresh) a.TintFresh = false;
            else if (a.TintSeconds > 0f)
            {
                a.TintAge += dt;
                if (a.TintAge >= a.TintSeconds)
                {
                    a.TintFrom = a.TintTo;
                    a.TintSeconds = 0f;
                    if (a.TintTo <= 0f) SnapTint(a);
                }
            }
            if (a.DazeFade > 0f) a.DazeFade = Math.Max(0f, a.DazeFade - dt);
            List<string> shown = Displays(a);
            foreach (string id in shown)
            {
                float every;
                switch (id)
                {
                    case "burn": every = EmberEvery; break;
                    case "soaked": every = DropEvery; break;
                    case "slowed": every = SandEvery; break;
                    case "regrowth": every = LeafEvery; break;
                    case "scared": every = SweatEvery; break;
                    case "guarded": every = GuardSparkEvery; break;
                    default: continue;
                }
                int slot = SlotOf(id);
                a.EmitClock[slot] += dt;
                while (a.EmitClock[slot] + 1e-5f >= every)
                {
                    a.EmitClock[slot] -= every;
                    switch (id)
                    {
                        case "burn": Emit(ParticleSpec.StatusEmber, a, 1, true); break;
                        case "soaked": Emit(ParticleSpec.StatusDrop, a, 1, false); break;
                        case "slowed": Emit(ParticleSpec.StatusSand, a, 1, false); break;
                        case "regrowth": Emit(ParticleSpec.StatusLeaf, a, 1, true); break;
                        case "scared": Emit(ParticleSpec.StatusSweat, a, 1, false); break;
                        case "guarded": Particles.Burst(ParticleSpec.Sparkle.WithColor(GuardGlow), TopOf(a) + new Vector2(0.3f, 0f), 1); break;
                    }
                }
            }
            for (int i = 0; i < StatusSlots.Count; i++)
            {
                if (!shown.Contains(StatusSlots[i])) a.EmitClock[i] = 0f;
            }
            UpdateSleep(a, dt);
            TickEmo(a, dt);
            RefreshStatusLook(a);
        }

        /// <summary>The timed particle displays (one emit clock each).</summary>
        private static readonly IReadOnlyList<string> StatusSlots = Array.AsReadOnly(new[] { "burn", "soaked", "slowed", "regrowth", "scared", "guarded" });

        private static int SlotOf(string statusId)
        {
            for (int i = 0; i < StatusSlots.Count; i++)
            {
                if (StatusSlots[i] == statusId) return i;
            }
            return -1;
        }

        /// <summary>Tint, glow, ice overlay and dazed dots of an actor as its statuses say now.</summary>
        private void RefreshStatusLook(Actor a)
        {
            Sprite body = a.Renderer.sprite;
            // Tint
            float tint = TintNow(a);
            if (tint > 0f && body != null)
            {
                Sprite mask = _sprites.TintMask(body);
                if (a.Tint == null) a.Tint = Child(a, "StatusTint");
                a.Tint.sprite = mask;
                a.Tint.flipX = a.Renderer.flipX;
                a.Tint.sortingOrder = a.Renderer.sortingOrder;
                a.Tint.color = new Color(a.TintColour.r / 255f, a.TintColour.g / 255f, a.TintColour.b / 255f, tint);
                a.Tint.enabled = mask != null;
            }
            else if (a.Tint != null) a.Tint.enabled = false;

            // Ice overlay (065 picture) or glows
            bool ice = a.Statuses.Contains("icebound") && Displayed(a, "icebound");
            string iceKey = a.Boss ? SpriteKeys.FxStatusIceboundBoss : SpriteKeys.FxStatusIcebound;
            bool iceArt = ice && _sprites.Has(iceKey);
            if (iceArt)
            {
                if (a.Ice == null)
                {
                    a.Ice = Child(a, "IceOverlay");
                    // 077 (review 065 W-1, P-29 "덮개"): nearer than the tint and the glow (both at OverlayZ) in the same order, so the
                    // overlay is drawn above them on the event path and the sync path alike (the creation order does not matter).
                    a.Ice.transform.localPosition = new Vector3(0f, 0f, IceOverlayZ);
                }
                Sprite iceSprite = a.Boss ? CachedArt(ref _iceBossArt, iceKey) : CachedArt(ref _iceArt, iceKey);
                if (a.Ice.sprite != iceSprite) a.Ice.sprite = iceSprite;
                if (a.Ice.sortingOrder != a.Renderer.sortingOrder) a.Ice.sortingOrder = a.Renderer.sortingOrder;
                a.Ice.enabled = true;
            }
            else if (a.Ice != null) a.Ice.enabled = false;
            Color32? glow = null;
            float glowAlpha = 0f;
            if (a.Statuses.Contains("empowered"))
            {
                glow = PowerGlow;
                glowAlpha = 0.3f + 0.5f * Ease.Pulse(a.StatusClock, 0.8f);
            }
            else if (a.Statuses.Contains("guarded"))
            {
                glow = GuardGlow;
                glowAlpha = 0.2f + 0.4f * Ease.Pulse(a.StatusClock, 1.2f);
            }
            else if (ice && !iceArt)
            {
                glow = IceGlow;
                glowAlpha = 1f;
            }
            if (glow.HasValue && body != null)
            {
                Sprite outline = _sprites.OutlineOf(body);
                if (a.Glow == null) a.Glow = Child(a, "StatusGlow");
                a.Glow.sprite = outline;
                a.Glow.flipX = a.Renderer.flipX;
                a.Glow.sortingOrder = a.Renderer.sortingOrder;
                a.GlowColour = glow.Value;
                a.Glow.color = new Color(glow.Value.r / 255f, glow.Value.g / 255f, glow.Value.b / 255f, glowAlpha);
                a.Glow.enabled = outline != null;
            }
            else if (a.Glow != null) a.Glow.enabled = false;

            // Dazed dots: 3 dots on a 5 × 2 ap ellipse (boss × 2) 2 ap above the head, one turn per second, 120° apart.
            bool dazed = a.Statuses.Contains("dazed") && Displayed(a, "dazed");
            if (dazed || a.DazeFade > 0f)
            {
                if (a.Dots == null)
                {
                    a.Dots = new SpriteRenderer[3];
                    for (int i = 0; i < 3; i++) a.Dots[i] = Child(a, "DazeDot");
                }
                float k = a.Boss ? 2f : 1f;
                Vector2 top = LocalTop(a);
                float alpha = dazed ? 1f : a.DazeFade / DazeFadeSeconds;
                for (int i = 0; i < 3; i++)
                {
                    float ang = 2f * Mathf.PI * (a.StatusClock / DazeTurnSeconds) + i * 2f * Mathf.PI / 3f;
                    float x = Mathf.Round(5f * k * Mathf.Cos(ang)), y = Mathf.Round(2f * k * Mathf.Sin(ang)) + 2f * k;
                    SpriteRenderer r = a.Dots[i];
                    Sprite dot = DotPixel();
                    if (r.sprite != dot) r.sprite = dot;
                    r.sortingOrder = BoardLayers.Effect;
                    r.transform.localPosition = new Vector3(x / CellPixels, top.y + y / CellPixels, -0.001f);
                    r.color = new Color(DazeDot.r / 255f, DazeDot.g / 255f, DazeDot.b / 255f, alpha);
                    r.enabled = alpha > 0f;
                }
            }
            else if (a.Dots != null)
            {
                foreach (SpriteRenderer r in a.Dots) r.enabled = false;
            }
        }

        // 077: 065 pictures drawn every frame, looked up once (the bank's Get builds a key string — CODING_CONVENTION §3).
        private Sprite _iceArt, _iceBossArt, _emoAlertArt, _emoLostArt;

        // 085: the dazed dots' 1×1 pixel, looked up once (the bank's Pattern builds its cache key string on every call).
        private Sprite _dotPixel;

        private Sprite DotPixel()
        {
            if (_dotPixel == null) _dotPixel = Pixel();
            return _dotPixel;
        }

        /// <summary>The bank's frame 0 of <paramref name="key"/>, kept in <paramref name="slot"/>; a torn-down sprite (Unity null) is fetched again.</summary>
        private Sprite CachedArt(ref Sprite slot, string key)
        {
            if (slot == null) slot = _sprites.Get(key);
            return slot;
        }

        /// <summary>
        /// 081 (review 077 W-A, P-49 "같은 줄이면 id가 큰 쪽이 앞"): the local depth of the overlays that sort with their creature (status
        /// tint and glow, recruit outline — <see cref="Child"/>; the lift outline has <see cref="LiftOutlineZ"/>). Every overlay stays strictly
        /// inside its creature's one <c>ActorZ</c> step (0.0001), so at an equal sorting order it is drawn over its own body and never over
        /// a same-row creature with a larger id (a lunge or the end of a move clip can overlap them). Float resolution near the largest
        /// |ActorZ| (1.64) is about 1.2e-7, far below the steps used here.
        /// </summary>
        private const float OverlayZ = -0.00002f;

        /// <summary>077 / 081: the ice overlay's local depth — nearer than the tint and the glow (<see cref="OverlayZ"/>) of the same actor
        /// and still inside its <c>ActorZ</c> step (review 077 W-A).</summary>
        private const float IceOverlayZ = -0.00004f;

        /// <summary>068 (review 081 W-1): the lift outline's local depth — farther than the tint, the glow and the recruit outline
        /// (<see cref="OverlayZ"/>), nearer than the body. All of them draw <c>OutlineOf(body)</c> pixels, so without a depth of its own the
        /// outline tied them exactly; this restores the pre-081 order body &lt; lift outline &lt; tint / glow / recruit &lt; ice.</summary>
        internal const float LiftOutlineZ = -0.00001f;

        private static SpriteRenderer Child(Actor a, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(a.Go.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, OverlayZ);
            return go.AddComponent<SpriteRenderer>();
        }

        /// <summary>081 (review 077 W-A) / 068 (review 081 W-1): puts the lift outline (made elsewhere, at local 0) at
        /// <see cref="LiftOutlineZ"/> inside its actor's ActorZ step; writes the transform only when the depth differs (no per-frame
        /// write, no allocation).</summary>
        private static void KeepOverlayDepth(SpriteRenderer r)
        {
            if (r == null) return;
            Transform t = r.transform;
            Vector3 p = t.localPosition;
            if (p.z != LiftOutlineZ) t.localPosition = new Vector3(p.x, p.y, LiftOutlineZ);
        }

        // ---- P-30

        private bool Sleeping(Actor a)
        {
            if (a.SleepAi) return true;
            if (a.Statuses.Contains("asleep") && Displayed(a, "asleep")) return true;
            return _heroResting && World?.Hero != null && World.Hero.Id == a.Id;
        }

        private void UpdateSleep(Actor a, float dt)
        {
            for (int i = a.Zs.Count - 1; i >= 0; i--)
            {
                ZIcon z = a.Zs[i];
                if (z.Fresh) z.Fresh = false;
                else z.Age += dt;
                if (z.FadeFrom >= 0f)
                {
                    if (z.FadeFresh) z.FadeFresh = false;
                    else z.FadeAge += dt;
                }
                if (z.Age + 1e-5f >= ZLife || (z.FadeFrom >= 0f && z.FadeAge + 1e-5f >= RestFadeSeconds))
                {
                    a.Zs.RemoveAt(i);
                    PutZ(z);
                    continue;
                }
                DrawZ(a, z);
            }
            if (!Sleeping(a))
            {
                a.ZClock = 0f;
                return;
            }
            a.ZClock += dt;
            if (a.ZClock + 1e-5f < ZEvery) return;
            a.ZClock = 0f;
            if (a.Zs.Count >= MaxZ) return;
            ZIcon icon = TakeZ();
            SpriteRenderer r = icon.Renderer;
            bool art = _sprites.Has(SpriteKeys.EmoZ);
            Sprite zs = art ? CachedArt(ref _zArt, SpriteKeys.EmoZ) : ZGlyph();
            if (r.sprite != zs) r.sprite = zs;
            r.sortingOrder = BoardLayers.Effect + 1;
            // 077 (review 065 W-6): the icon stands on the anchor (its bottom centre) — half its height up, like the 8×8 "!" / "?"
            float half = zs != null ? zs.rect.height / zs.pixelsPerUnit / 2f : 2.5f / CellPixels;
            icon.Tint = art ? FxColors.White : ZColour;
            icon.Start = EmoAnchor(a) + new Vector2(0f, half);
            icon.Age = 0f;
            icon.Fresh = true;
            icon.FadeFrom = -1f;
            icon.FadeAge = 0f;
            icon.FadeFresh = false;
            a.Zs.Add(icon);
            DrawZ(a, icon);
        }

        // 089 (088 report, CODING_CONVENTION §3): the "z" icons that went (life over, faded, cleared), shown again by TakeZ — a new
        // GameObject was made every 0.9 s for every sleeper. Their pictures are kept (the bank's Get / GlyphSprite build key strings).
        private readonly List<ZIcon> _zPool = new List<ZIcon>();
        private Sprite _zArt, _zGlyph;

        /// <summary>089: a pooled "z" icon shown again, or a new one (the old GameObject "Z" under the board root with a SpriteRenderer).
        /// A pooled icon torn down with its object (Unity null) is dropped. The caller sets every icon field.</summary>
        private ZIcon TakeZ()
        {
            while (_zPool.Count > 0)
            {
                ZIcon z = _zPool[_zPool.Count - 1];
                _zPool.RemoveAt(_zPool.Count - 1);
                if (z.Go == null || z.Renderer == null) continue;
                z.Go.SetActive(true);
                return z;
            }
            var go = new GameObject("Z");
            go.transform.SetParent(_root, false);
            return new ZIcon { Go = go, Renderer = go.AddComponent<SpriteRenderer>() };
        }

        /// <summary>089: hides a "z" icon (it was destroyed before) and keeps it for <see cref="TakeZ"/>.</summary>
        private void PutZ(ZIcon z)
        {
            if (z.Go == null) return;
            z.Go.SetActive(false);
            _zPool.Add(z);
        }

        /// <summary>089: the code-drawn "Z" (the bank's 5×7 glyph), kept; a torn-down sprite (Unity null) is fetched again.</summary>
        private Sprite ZGlyph()
        {
            if (_zGlyph == null) _zGlyph = _sprites.GlyphSprite('Z');
            return _zGlyph;
        }

        private static void DrawZ(Actor a, ZIcon z)
        {
            float x = Mathf.Round(ZRight * z.Age) / CellPixels, y = Mathf.Round(ZUp * z.Age) / CellPixels;
            z.Go.transform.localPosition = new Vector3(z.Start.x + x, z.Start.y + y, 0f);
            z.Renderer.color = new Color(z.Tint.r / 255f, z.Tint.g / 255f, z.Tint.b / 255f, z.Alpha);
        }

        private void ClearZ(Actor a)
        {
            foreach (ZIcon z in a.Zs) PutZ(z);
            a.Zs.Clear();
        }

        /// <summary>P-30 place: 1 ap above the picture's top, its centre + 4 ap (the icon's bottom centre; the "z" and the "!" / "?" are
        /// raised by half their height so their bottom row sits on it).</summary>
        private static Vector2 EmoAnchor(Actor a) => TopOf(a) + new Vector2(4f / CellPixels, 1f / CellPixels);

        private void TickEmo(Actor a, float dt)
        {
            if (a.Emo == EmoKind.None) return;
            if (a.EmoFresh) a.EmoFresh = false;
            else a.EmoAge += dt;
            float total = a.Emo == EmoKind.Alert ? AlertIn + AlertHold + AlertOut : LostIn + LostHold + LostOut;
            if (a.EmoAge + 1e-5f >= total)
            {
                a.Emo = EmoKind.None;
                if (a.EmoR != null) a.EmoR.enabled = false;
                return;
            }
            DrawEmo(a);
        }

        private static float EmoScaleOf(Actor a)
        {
            if (a.Emo != EmoKind.Alert) return 1f;
            if (a.EmoAge >= AlertIn) return 1f;
            return Ease.Apply(EaseKind.OutBack, Mathf.Clamp01(a.EmoAge / AlertIn));
        }

        private static float EmoAlphaOf(Actor a)
        {
            float t = a.EmoAge;
            if (a.Emo == EmoKind.Alert)
            {
                if (t < AlertIn + AlertHold) return 1f;
                return Mathf.Clamp01(1f - (t - AlertIn - AlertHold) / AlertOut);
            }
            if (t < LostIn) return Mathf.Clamp01(t / LostIn);
            if (t < LostIn + LostHold) return 1f;
            return Mathf.Clamp01(1f - (t - LostIn - LostHold) / LostOut);
        }

        private void DrawEmo(Actor a)
        {
            if (a.EmoR == null)
            {
                var go = new GameObject("Emo");
                go.transform.SetParent(_root, false);
                a.EmoR = go.AddComponent<SpriteRenderer>();
                a.EmoR.sortingOrder = BoardLayers.Effect + 2;
            }
            string key = a.Emo == EmoKind.Alert ? SpriteKeys.EmoAlert : SpriteKeys.EmoLost;
            bool art = _sprites.Has(key);
            Sprite icon = art ? a.Emo == EmoKind.Alert ? CachedArt(ref _emoAlertArt, key) : CachedArt(ref _emoLostArt, key) : EmoGlyph(a.Emo);
            if (a.EmoR.sprite != icon) a.EmoR.sprite = icon;
            Color32 tint = art ? FxColors.White : a.Emo == EmoKind.Alert ? AlertColour : LostColour;
            float scale = EmoScaleOf(a);
            Vector2 anchor = EmoAnchor(a);
            a.EmoR.transform.localPosition = new Vector3(anchor.x, anchor.y + 4f * scale / CellPixels, 0f);   // 8 ap icon: bottom at the anchor
            a.EmoR.transform.localScale = new Vector3(scale, scale, 1f);
            a.EmoR.color = new Color(tint.r / 255f, tint.g / 255f, tint.b / 255f, EmoAlphaOf(a));
            a.EmoR.enabled = true;
        }

        /// <summary>Code-drawn 8×8 "!" / "?" (white with the #1B1426 outline; tinted by the renderer) until 065's pictures.</summary>
        private Sprite EmoGlyph(EmoKind kind)
        {
            Sprite cached = kind == EmoKind.Alert ? _emoAlertGlyph : _emoLostGlyph;
            if (cached != null) return cached;
            string rows = kind == EmoKind.Alert
                ? "..kkkk....k##k....k##k....k##k....k##k....kkkk....k##k....kkkk.."
                : ".kkkkkk.k######kk#kkk##kkkk.k##k...k##kk...kkkk....k##k....kkkk.";
            var px = new uint[64];
            for (int i = 0; i < 64; i++) px[i] = rows[i] == '#' ? 0xFFFFFFFFu : rows[i] == 'k' ? 0x1B1426FFu : 0u;
            Sprite made = _sprites.FromPixels(kind == EmoKind.Alert ? "emo_alert_code" : "emo_lost_code", 8, 8, px);
            if (kind == EmoKind.Alert) _emoAlertGlyph = made;
            else _emoLostGlyph = made;
            return made;
        }

        private Sprite _emoAlertGlyph, _emoLostGlyph;

        private void ResetStatus(Actor a)
        {
            a.Statuses.Clear();
            a.StatusClock = 0f;
            Array.Clear(a.EmitClock, 0, a.EmitClock.Length);
            a.TintFrom = a.TintTo = 0f;
            a.TintSeconds = 0f;
            a.DazeFade = 0f;
            a.SleepAi = false;
            a.ZClock = 0f;
            ClearZ(a);
            a.Emo = EmoKind.None;
            if (a.EmoR != null) a.EmoR.enabled = false;
            if (a.Tint != null) a.Tint.enabled = false;
            if (a.Glow != null) a.Glow.enabled = false;
            if (a.Ice != null) a.Ice.enabled = false;
            if (a.Dots != null)
            {
                foreach (SpriteRenderer r in a.Dots) r.enabled = false;
            }
        }

        private sealed class ZIcon
        {
            public GameObject Go;
            public SpriteRenderer Renderer;
            public Color32 Tint;
            public Vector2 Start;
            public float Age;
            public bool Fresh;
            public float FadeFrom = -1f, FadeAge;
            public bool FadeFresh;

            public float Alpha
            {
                get
                {
                    float life = Mathf.Clamp01(1f - Age / ZLife);
                    if (FadeFrom < 0f) return life;
                    return Mathf.Min(life, FadeFrom * Mathf.Clamp01(1f - FadeAge / RestFadeSeconds));
                }
            }
        }

        private sealed partial class Actor
        {
            public readonly HashSet<string> Statuses = new HashSet<string>(StringComparer.Ordinal);
            public readonly List<string> Displays = new List<string>(MaxStatusDisplays);   // 085: refilled by BoardView.Displays
            public IReadOnlyList<string> DisplaysView;   // 085: made once (StatusDisplays)
            public float StatusClock;
            public readonly float[] EmitClock = new float[6];
            public float TintFrom, TintTo, TintAge, TintSeconds;
            public bool TintFresh;
            public Color32 TintColour;
            public bool TintRamping => TintSeconds > 0f;
            public float DazeFade;
            public SpriteRenderer Tint, Glow, Ice;
            public Color32 GlowColour;
            public SpriteRenderer[] Dots;
            public bool SleepAi;
            public float ZClock;
            public readonly List<ZIcon> Zs = new List<ZIcon>();
            public EmoKind Emo;
            public float EmoAge;
            public bool EmoFresh;
            public SpriteRenderer EmoR;
        }
    }
}
