using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// 064 (WP4, PRESENTATION P-29 … P-37, P-12 flashes, P-22 small notifies): what the player does with the WP4 clips and events.
    /// <list type="bullet">
    /// <item>Flights: a bolt's orb from the cast end to the impact (P-31, a miss runs on), the beam extending to the impact and fading
    /// 0.25 s after the clip, the ally orb (spring_mend) with 6 #92C3F1 sparkles on arrival, the thrown item along its path.</item>
    /// <item>Teleport (out 0.15 s, in 0.30 s, the hero's #B08AF0 flash 0.25 / 0.40), place / spawn / summon rise, dispel fade, revive
    /// (the hero's 0.30 s faint part, then the faint backwards, gold flash 0.35 / 0.80), release (hops, fade, hearts — the body leaves
    /// at the clip end).</item>
    /// <item>Growth (P-33): level-up word + white flash + 6 sparkles once per creature per step; evolve pulse (white segments 0.10 →
    /// 0.03 s), souls converging, the species swap at 0.90 with its 0.10 s silhouette, the white screen flash 0.50 / 0.50, 10 sparkles,
    /// "진화!" and the small notify "&lt;이전&gt; → &lt;새&gt;"; recruit success hearts, outline pulse, gold flash 0.25 / 0.60, notify
    /// "새 동료: &lt;종&gt;"; failure puffs and head shake. Notifies queue on <see cref="Banner"/> (IC-21b: one after the other).</item>
    /// <item>Terrain (P-34, P-35): door phases, cross-fades, secret door, trap reveal, alarm rings and "?", the map charm's #8FD8FF flash
    /// 0.20 / 0.60, trap flash / spikes (impact at 0.05 s — the HP number then) / bog / warp and the used mark; P-36 drops.</item>
    /// <item>Status and emotion (P-29, P-30): applied (at the clip start, or 0.10 s after a combat impact with its word), removed and
    /// ticked statuses, "!" / "?" from AiStateChanged, the AI sleep.</item>
    /// </list>
    /// Fast setting: every time inside a Blocking clip × 0.5 (<see cref="Scaled"/>); overlays keep their own times.
    /// </summary>
    public sealed partial class EventPlayer
    {
        /// <summary>P-12 screen flashes (peak, fade seconds).</summary>
        public const float EvolveFlashPeak = 0.50f, EvolveFlashFade = 0.50f, RecruitFlashPeak = 0.25f, RecruitFlashFade = 0.60f,
                           ReviveFlashPeak = 0.35f, ReviveFlashFade = 0.80f, TeleportFlashPeak = 0.25f, TeleportFlashFade = 0.40f,
                           MapFlashPeak = 0.20f, MapFlashFade = 0.60f;

        /// <summary>P-33 evolve: the species picture changes at 0.90 s; the pulse segments shrink from 0.10 to 0.03 s before it.</summary>
        public const float EvolveSwapAt = 0.90f, EvolvePulseFrom = 0.10f, EvolvePulseTo = 0.03f, EvolveSilhouette = 0.10f;

        /// <summary>P-32 dispel: the summon's picture fades over 0.30 s.</summary>
        public const float DispelFadeSeconds = 0.30f;

        /// <summary>P-22 small notify kinds.</summary>
        public const string NotifyRecruit = "notify_recruit", NotifyEvolve = "notify_evolve";

        public static readonly Color32 TeleportPurple = FxColors.Hex(0xB08AF0), MapBlue = FxColors.Hex(0x8FD8FF);

        /// <summary>The step playing now (sounds' once-per-step rules, ClipSounds); none → null.</summary>
        public StepResult PlayingStep => _step;

        /// <summary>064: the banner the P-22 small notifies (new ally, evolve) go to (AppServices.Banner); null → none.</summary>
        public Banner Banner { get; set; }

        /// <summary>
        /// P-33 evolve pulse windows (clip seconds, before the fast factor): white / normal alternating from 0, each segment
        /// 0.10 − 0.07 × t / 0.90 s long, up to 0.90 s; white segments listed as [start, end) pairs.
        /// </summary>
        public static float[] EvolvePulseWindows()
        {
            var list = new List<float>();
            float t = 0f;
            bool white = true;
            while (t < EvolveSwapAt - 1e-5f)
            {
                float len = EvolvePulseFrom - (EvolvePulseFrom - EvolvePulseTo) * (t / EvolveSwapAt);
                float end = Math.Min(EvolveSwapAt, t + len);
                if (white)
                {
                    list.Add(t);
                    list.Add(end);
                }
                t = end;
                white = !white;
            }
            return list.ToArray();
        }

        private void BeginMoment(Clip c, World w, float length)
        {
            _cues.Clear();
            switch (c.Kind)
            {
                case "teleport":
                {
                    if (!(First<CreatureMovedEvent>(c) is CreatureMovedEvent m)) break;
                    if (SideOf(m.Id, w) == Side.Hero) Flash?.Flash(TeleportPurple, TeleportFlashPeak, TeleportFlashFade);
                    if (length > 0f && _board.IsCreatureShown(m.Id)) _board.BeginMorph(m.Id, MorphKind.TeleportOut, length);
                    else if (StepVisibility.CellVisible(m.To)) _board.PendMorph(m.Id, MorphKind.TeleportIn);
                    break;
                }
                case "revive":
                {
                    if (!(First<CreatureRevivedEvent>(c) is CreatureRevivedEvent rv) || length <= 0f) break;
                    int id = rv.Id;
                    bool faintPart = c.Seconds > ClipPlanner.ReviveSeconds + 1e-4f;
                    float rise = faintPart ? Scaled(c, ClipPlanner.FaintSeconds) : 0f;
                    bool hero = SideOf(id, w) == Side.Hero;
                    if (faintPart) _board.BeginFaint(id, rise);
                    _cues.Add(new KeyValuePair<float, Action>(rise, () =>
                    {
                        _board.BeginRevive(id, Scaled(c, ClipPlanner.FaintSeconds));
                        if (hero) Flash?.Flash(FxColors.Gold, ReviveFlashPeak, ReviveFlashFade);
                    }));
                    _cues.Add(new KeyValuePair<float, Action>(float.MaxValue, () => _board.EndRevive(id)));
                    break;
                }
                case "release":
                {
                    if (First<AllyReleasedEvent>(c) is AllyReleasedEvent ar && length > 0f) _board.BeginMorph(ar.Id, MorphKind.Release, length);
                    break;
                }
                case "evolve":
                {
                    if (!(First<EvolvedEvent>(c) is EvolvedEvent ev) || length <= 0f) break;
                    int id = ev.Id;
                    float[] windows = EvolvePulseWindows();
                    for (int i = 0; i < windows.Length; i++) windows[i] = Scaled(c, windows[i]);
                    _board.FlashPattern(id, windows);
                    string element = w != null && w.Content.TryGetSpecies(ev.ToSpeciesId, out SpeciesDef to) ? to.ElementId : null;
                    _board.ConvergeSouls(id, _board.ElementLight(element), 8, 16f, Scaled(c, EvolveSwapAt));
                    _cues.Add(new KeyValuePair<float, Action>(Scaled(c, EvolveSwapAt), () =>
                    {
                        _board.SetSpecies(id, ev.ToSpeciesId);
                        _board.Flash(id, Scaled(c, EvolveSilhouette));
                        Flash?.Flash(FxColors.White, EvolveFlashPeak, EvolveFlashFade);
                        _board.Particles?.Burst(ParticleSpec.RiseSparkle.WithColor(FxColors.White).WithArc(90f, 360f).WithSpeed(20f, 40f),
                            _board.SpriteCenter(id), 10);
                        ShowFloat(ev, WorldSource?.Invoke(), false);
                        Banner?.Notify(BannerSpec.Notify(NotifyEvolve, SpeciesName(w, ev.FromSpeciesId) + " → " + SpeciesName(w, ev.ToSpeciesId), FxColors.Evolve));
                    }));
                    break;
                }
                case "recruit":
                {
                    if (!(First<RecruitAttemptedEvent>(c) is RecruitAttemptedEvent ra)) break;
                    if (ra.Success) Banner?.Notify(BannerSpec.Notify(NotifyRecruit, "새 동료: " + SpeciesName(w, w?.Get(ra.TargetId)?.SpeciesId), FxColors.Recruit));
                    if (length <= 0f) break;
                    Vector2 centre = _board.SpriteCenter(ra.TargetId);
                    if (ra.Success)
                    {
                        _board.Particles?.Burst(ParticleSpec.Heart, centre, 6);
                        _board.RecruitPulse(ra.TargetId);
                        Flash?.Flash(FxColors.Gold, RecruitFlashPeak, RecruitFlashFade);
                    }
                    else
                    {
                        _board.Particles?.Burst(ParticleSpec.Puff.WithColor(FxColors.Hex(0x9A9AA0)), centre, 3);
                        _board.HeadShake(ra.TargetId, length);
                    }
                    break;
                }
                case "throw":
                {
                    if (!(First<ItemThrownEvent>(c) is ItemThrownEvent th) || length <= 0f || w == null) break;
                    bool spins = w.Content.TryGetItem(th.ItemId, out ItemDef def) && (def.Category == ItemCategory.Dew || def.Category == ItemCategory.Charm);
                    _board.BeginThrow(_board.ItemSprite(w, th.ItemId), th.From, th.Path, length, spins, StepVisibility.CellVisible);
                    break;
                }
                case "trap":
                {
                    if (!(First<TrapTriggeredEvent>(c) is TrapTriggeredEvent tt)) break;
                    if (StepVisibility.CellVisible(tt.Cell) || (SideOf(tt.CreatureId, w) != Side.Wild && length > 0f))
                        _board.OnTrapTriggered(tt.Cell, tt.TrapId, length);
                    break;
                }
            }
        }

        /// <summary>Per-event board work at a clip's start (any clip kind; status applications are <see cref="StatusVisual"/>).</summary>
        private void EventVisual(GameEvent e, Clip c, World w)
        {
            switch (e)
            {
                case DoorChangedEvent d:
                    _board.BeginDoor(d.Cell, d.Open);
                    break;
                case TileChangedEvent t when !SecretDoorAt(t.Cell):
                    _board.OnTileChanged(t.Cell, t.NewTile);
                    break;
                case SecretDoorRevealedEvent s:
                    _board.OnSecretDoor(s.Cell);
                    break;
                case TrapRevealedEvent r when r.Reason != RevealReason.Trigger:
                    _board.OnTrapRevealed(r.Cell);
                    break;
                case AlarmRaisedEvent a:
                    _board.BeginAlarm(a.Cell);
                    foreach (int id in a.AffectedIds)
                    {
                        if (SideOf(id, w) == Side.Wild) _board.ShowEmo(id, EmoKind.Lost);
                    }
                    break;
                case MapRevealedEvent _:
                    Flash?.Flash(MapBlue, MapFlashPeak, MapFlashFade);
                    _board.OnMapRevealed();   // 066 P-42: the cells it reveals keep the map fog until seen
                    break;
                case LightChangedEvent light:
                    _board.SetLightBand(light.Band);   // 066 P-48: the halo changes when the light event plays
                    break;
                case ItemPlacedEvent ip when ip.Reason != PlaceReason.Thrown && w != null:
                    _board.BeginDrop(ip.Cell, _board.ItemSprite(w, ip.ItemId));
                    break;
                case AiStateChangedEvent ai:
                    if (ClipPlanner.IsNotice(ai)) _board.ShowEmo(ai.Id, EmoKind.Alert);
                    else if (ai.From == WildAiState.Hunting && (ai.To == WildAiState.Wandering || ai.To == WildAiState.Investigating))
                        _board.ShowEmo(ai.Id, EmoKind.Lost);
                    if (ai.To == WildAiState.Sleeping) _board.SetAiSleep(ai.Id, true);
                    else if (ai.From == WildAiState.Sleeping) _board.SetAiSleep(ai.Id, false);
                    break;
                case StatusRemovedEvent sr:
                    _board.OnStatusRemoved(sr.Id, sr.StatusId);
                    break;
                case StatusTickedEvent st:
                    _board.OnStatusTicked(st.Id, st.StatusId);
                    break;
                case CreatureMovedEvent pl when pl.How == MoveKind.Place:
                    _board.Relocate(pl.Id, pl.To);
                    _board.PendMorph(pl.Id, MorphKind.Place);
                    break;
                case CreatureSpawnedEvent sp when StepVisibility.CellVisible(sp.Cell) || sp.Side != Side.Wild:
                    _board.PendMorph(sp.Id, sp.Reason == SpawnReason.Summon ? MorphKind.Summon : MorphKind.Spawn);
                    break;
                case LeveledUpEvent lu when FirstOfStep(lu):
                    ShowFloat(lu, w, false);
                    if (_board.IsCreatureShown(lu.Id))
                    {
                        _board.Flash(lu.Id, 0.05f);
                        _board.Particles?.Burst(ParticleSpec.RiseSparkle, _board.SpriteCenter(lu.Id), 6);
                    }
                    break;
            }
        }

        /// <summary>A status applied to a shown creature: its board display (P-29) — with its word, at the clip start or impact + 0.10.</summary>
        private void StatusVisual(GameEvent e)
        {
            if (e is StatusAppliedEvent sa) _board?.OnStatusApplied(sa.Id, sa.StatusId);
        }

        /// <summary>Combat clip start: the P-31 orb / beam / ally orb.</summary>
        private void BeginFlights(Clip c, World w, float length)
        {
            if (length <= 0f || c.ImpactAt < 0f) return;
            MoveUsedEvent used = FirstUse(c);
            AttackResolvedEvent first = FirstAttack(c);
            int userId = used != null ? used.UserId : first != null ? first.UserId : 0;
            if (userId == 0) return;
            MoveDef def = used != null && w != null && w.Content.TryGetMove(used.MoveId, out MoveDef d) ? d : null;
            Vector2 from = _userCell.HasValue ? (Vector2)BoardView.CellCenter(_userCell.Value) : _board.SpriteCenter(userId);
            Pos? aim = used?.TargetCell;
            Pos? target = aim ?? (first != null ? TargetCell(first, w) : (Pos?)null);
            float impact = ImpactTime(c);
            switch (c.Kind)
            {
                case "bolt":
                    if (!target.HasValue) return;
                    bool miss = first != null && !first.Hit;
                    _board.BeginOrb(from, BoardView.CellCenter(target.Value), def?.ElementId, Scaled(c, ClipPlanner.BoltCast), impact,
                        StepVisibility.CellVisible, miss, false);
                    break;
                case "beam":
                {
                    Pos? end = used?.Area != null && used.Area.Count > 0 ? used.Area[used.Area.Count - 1] : target;
                    if (!end.HasValue) return;
                    _board.BeginBeam(from, BoardView.CellCenter(end.Value), def?.ElementId, Scaled(c, ClipPlanner.BeamCast), impact);
                    break;
                }
                case "self":
                    if (def == null || def.Shape != MoveShape.Ally || !target.HasValue || target.Value == _userCell) return;
                    _board.BeginOrb(from, BoardView.CellCenter(target.Value), null, Scaled(c, ClipPlanner.SelfCast), impact,
                        StepVisibility.CellVisible, false, true);
                    break;
            }
        }

        /// <summary>Frame progress of the WP4 clips.</summary>
        private void ProgressMoment(Clip c)
        {
            switch (c.Kind)
            {
                case "bolt":
                case "self":
                case "throw":
                    _board.SetFlightTime(_clipTime);
                    break;
                case "beam":
                    _board.SetBeamTime(_clipTime);
                    break;
            }
        }

        /// <summary>The impact of a WP4 clip: the flight ends (miss run / landing / ally sparkles), the spike trap's HP.</summary>
        private void ImpactMoment(Clip c, World w)
        {
            switch (c.Kind)
            {
                case "bolt":
                case "throw":
                    _board.SetFlightTime(ImpactTime(c));
                    _board.EndFlight();
                    break;
                case "self":
                {
                    if (_board.OrbPosition is Vector2 at)
                    {
                        _board.EndFlight();
                        _board.Particles?.Burst(ParticleSpec.Sparkle.WithColor(FxColors.Hex(0x92C3F1)), at, 6);
                    }
                    break;
                }
                case "beam":
                    _board.SetBeamTime(ImpactTime(c));
                    break;
                case "trap":
                    foreach (GameEvent e in c.Events)
                    {
                        if (!(e is HpChangedEvent h)) continue;
                        ShowHp(h, w);
                        if (h.Delta < 0 && SideOf(h.Id, w) != Side.Wild && _board.IsCreatureShown(h.Id)) _board.Shake.Add(1f, 0.20f);
                    }
                    break;
            }
        }

        /// <summary>The end of a WP4 Blocking clip.</summary>
        private void EndMoment(Clip c, World w)
        {
            switch (c.Kind)
            {
                case "beam":
                    _board.FadeBeam();
                    break;
                case "bolt":
                case "self":
                case "throw":
                    _board.EndFlight();
                    break;
                case "teleport":
                    if (First<CreatureMovedEvent>(c) is CreatureMovedEvent m && _board.MorphOf(m.Id) == MorphKind.TeleportOut)
                        _board.EndTeleportOut(m.Id, m.To, StepVisibility.CellVisible(m.To));
                    break;
                case "release":
                    if (First<AllyReleasedEvent>(c) is AllyReleasedEvent ar) _board.HideCreature(ar.Id);
                    break;
            }
        }

        private static T First<T>(Clip c) where T : GameEvent
        {
            foreach (GameEvent e in c.Events)
            {
                if (e is T t) return t;
            }
            return null;
        }

        /// <summary>P-33 AC-04: the first level-up of that creature in the playing step.</summary>
        private bool FirstOfStep(LeveledUpEvent lu)
        {
            if (_step == null) return true;
            foreach (GameEvent e in _step.Events)
            {
                if (e is LeveledUpEvent other && other.Id == lu.Id) return ReferenceEquals(other, lu);
            }
            return true;
        }

        /// <summary>A secret door revealed on that cell in the playing step (its TileChanged is the secret door's fade).</summary>
        private bool SecretDoorAt(Pos cell)
        {
            if (_step == null) return false;
            foreach (GameEvent e in _step.Events)
            {
                if (e is SecretDoorRevealedEvent s && s.Cell == cell) return true;
            }
            return false;
        }

        private static string SpeciesName(World w, string speciesId)
        {
            if (speciesId == null) return "?";
            return w != null && w.Content.TryGetSpecies(speciesId, out SpeciesDef sp) && sp.Name != null ? sp.Name : speciesId;
        }
    }
}
