using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// Step → clips (IC-21c). Pure: reads the World and the visibility snapshot only. 058 rules (060·062·064 add theirs in this file):
    /// <list type="number">
    /// <item>Events without a presentation (vision, log, exp, AI state, guide, auto stop, rejection, …) and events of creatures the
    /// board does not show (§1.6) join the previous clip (no time; a new 0 s "instant" clip when there is none).</item>
    /// <item><b>Move clip (P-02)</b>: consecutive <c>CreatureMoved(Step|Swap)</c> of shown creatures are one 0.10 s Blocking "move"
    /// clip — hero, allies and wilds move together. The same creature moving again (a fast species' second step) opens the next move
    /// clip. Overlay events in between (doors, grass, items, HP numbers …) join the open move clip and start with it.</item>
    /// <item><b>Attack</b>: <c>MoveUsed</c> + its <c>AttackResolved</c>s and the hit targets' <c>HpChanged</c>/status events are one
    /// "melee" clip: Blocking 0.20 s, impact 0.10 s (PRESENTATION §1.9; 060 adds bolt/beam/burst…), when its user or a target is
    /// shown; else 0 s. A move without an attack (self skills — 060) is a 0 s "instant" clip.</item>
    /// <item><b>Faint</b> of a shown creature: Blocking "faint" 0.30 s (P-15's overlay fade is 060).</item>
    /// <item>Every other event with a Blocking row in §1.9 (teleport, throw, recruit, evolve, revive, release, trap, boss, floor,
    /// run end …) closes the move clip and is a 0 s "instant" clip until its task adds the real one (060·062·064). A HP change that is
    /// not part of an attack is a 0 s Overlay clip (number only, P-02).</item>
    /// </list>
    /// 060 rules (P-08, P-15, P-16, PRESENTATION §1.9):
    /// <list type="bullet">
    /// <item>The attack clip's kind follows the move's shape: melee 0.20 s (impact 0.10); "bolt" 0.08 + clamp(distance / 12, 0.06,
    /// 0.30) + 0.08 (impact on arrival); "beam" 0.08 + 0.05 + 0.10 (impact 0.13); "burst" 0.10 + 0.06 × radius + 0.10 (impact at the
    /// ring's end); "self" (Self and Ally shapes) 0.15 (+ the ally orb clamp(distance / 12, 0, 0.30)) + 0.10; "summon" 0.20 + 0.10.
    /// Distances are Euclidean cells from the user to the aimed cell, else the first attacked creature (064, P-31). A self / ally /
    /// summon move also takes the HP, status and spawn events that follow it.</item>
    /// <item>Consecutive faints — with their <c>CreatureRemoved(Fainted)</c> and the overlay events between them — are one 0.30 s
    /// Blocking "faint" clip (P-15 AC-04), when one of them is shown.</item>
    /// </list>
    /// 062 rules (P-20, P-23, P-24, P-25, IC-21c rules 4·5):
    /// <list type="bullet">
    /// <item>The first Sleeping → awake <c>AiStateChanged</c> of a boss (alive after the step) is a Blocking "boss_wake" 0.40 s clip;
    /// <c>BossPhaseChanged</c> a Blocking "boss_phase" 0.60 s clip; a defeated boss's faint (with its removal and
    /// <c>BossDefeated</c>) a Blocking "boss_defeat" 1.00 s clip.</item>
    /// <item><c>FloorEntered</c> is a Stage "floor" clip; <c>RunEnded(Defeat)</c> a Stage "defeat" clip; <c>RunEnded(Victory)</c> a
    /// Stage "victory" clip (the bellcrab defeat banner is inside it). Stage clips are played by the player's Stage host
    /// (TransitionDirector).</item>
    /// </list>
    /// 064 rules (P-31 … P-36, §1.9):
    /// <list type="bullet">
    /// <item><c>CreatureMoved(Teleport)</c>: Blocking "teleport" 0.15 s when the creature is shown (the 0.30 s arrival is an overlay of
    /// the board), else 0 s. <c>CreatureMoved(Place)</c> "place", <c>CreatureSpawned</c> "spawn" / "summon_rise" (a summon inside its
    /// move's clip stays there), <c>CreatureRemoved(SummonDispelled)</c> "dispel": overlay clips (an open move clip keeps them).</item>
    /// <item><c>CreatureRevived</c>: Blocking "revive" 0.60 s, 0.90 s (0.30 faint + 0.60) when the step has no faint of that creature (the
    /// hero's lamp revive); <c>AllyReleased</c> + its <c>CreatureRemoved(Released)</c>: "release" 0.90 s; <c>Evolved</c>: "evolve" 1.40 s;
    /// <c>RecruitAttempted</c>: "recruit" 0.50 s (success) / 0.30 s — each when its creature is shown, else 0 s.</item>
    /// <item><c>ItemThrown</c>: Blocking "throw" clamp(path cells / 10, 0.08, 0.35) when a path cell is visible, impact = the landing
    /// (clip end); it takes the following thrown <c>ItemPlaced</c> and <c>ItemShattered</c>.</item>
    /// <item><c>TrapTriggered</c>: "trap" — the spike trap Blocking 0.15 s with the impact at 0.05 s when its cell is visible or a party
    /// member stepped on it, the others overlays; it takes its creature's HP and status events and the <c>AlarmRaised</c>.</item>
    /// </list>
    /// Every event lands in exactly one clip, in step order.
    /// </summary>
    public static class ClipPlanner
    {
        public const float MeleeSeconds = 0.20f, MeleeImpact = 0.10f, FaintSeconds = 0.30f;

        /// <summary>P-24 blocking boss clips (062).</summary>
        public const float BossWakeSeconds = 0.40f, BossPhaseSeconds = 0.60f, BossDefeatSeconds = 1.00f;

        /// <summary>062: a boss's first wake — Sleeping → not Sleeping of a creature that is a boss in <paramref name="w"/> (P-24, F-029 5).</summary>
        public static bool IsBossWake(GameEvent e, World w) =>
            e is AiStateChangedEvent ai && ai.From == WildAiState.Sleeping && ai.To != WildAiState.Sleeping && w?.Get(ai.Id) is Creature c && c.IsBoss;

        /// <summary>064 (P-30 "알아챔"): a wild starts hunting from Sleeping, Wandering or Investigating — the "!" and sfx_alert. Fleeing →
        /// Hunting (the flee time ran out) shows nothing.</summary>
        internal static bool IsNotice(AiStateChangedEvent ai) =>
            ai.To == WildAiState.Hunting &&
            (ai.From == WildAiState.Sleeping || ai.From == WildAiState.Wandering || ai.From == WildAiState.Investigating);

        /// <summary>062: the Stage clip kinds.</summary>
        public static bool IsStage(string kind) => kind == "floor" || kind == "defeat" || kind == "victory";

        /// <summary>§1.9 timings (060): cast, flight / ring, finish.</summary>
        public const float BoltCast = 0.08f, BoltEnd = 0.08f, FlightMin = 0.06f, FlightMax = 0.30f, CellsPerSecond = 12f;
        public const float BeamCast = 0.08f, BeamExtend = 0.05f, BeamEnd = 0.10f;
        public const float BurstCast = 0.10f, BurstRingPerCell = 0.06f, BurstEnd = 0.10f;
        public const float SelfCast = 0.15f, SelfEnd = 0.10f, OrbMax = 0.30f;
        public const float SummonCast = 0.20f, SummonEnd = 0.10f;

        /// <summary>064 (§1.9, P-31 … P-35): teleport out, throw (10 cells/s, clamped), recruit, evolve, revive (+ the hero's 0.30 s
        /// faint part when the step has no faint of its own), release, spike trap (impact = the spikes' peak).</summary>
        public const float TeleportSeconds = 0.15f, TeleportArriveSeconds = 0.30f, ThrowMin = 0.08f, ThrowMax = 0.35f, ThrowCellsPerSecond = 10f,
                           RecruitSeconds = 0.50f, RecruitFailSeconds = 0.30f, EvolveSeconds = 1.40f, ReviveSeconds = 0.60f,
                           ReleaseSeconds = 0.90f, SpikeSeconds = 0.15f, SpikeImpact = 0.05f;

        /// <summary>064: P-31 throw time for a path of <paramref name="cells"/> cells: clamp(cells / 10, 0.08, 0.35).</summary>
        public static float ThrowSeconds(int cells) => Clamp(Math.Max(0, cells) / ThrowCellsPerSecond, ThrowMin, ThrowMax);

        /// <summary>The clip kind of a move shape: Melee → "melee", Bolt → "bolt", Beam → "beam", Burst → "burst", Self/Ally → "self",
        /// Summon → "summon".</summary>
        public static string KindOf(MoveShape shape)
        {
            switch (shape)
            {
                case MoveShape.Bolt: return "bolt";
                case MoveShape.Beam: return "beam";
                case MoveShape.Burst: return "burst";
                case MoveShape.Self:
                case MoveShape.Ally: return "self";
                case MoveShape.Summon: return "summon";
                default: return "melee";
            }
        }

        /// <summary>True for the attack / skill clip kinds (melee, bolt, beam, burst, self, summon).</summary>
        public static bool IsCombat(string kind) =>
            kind == "melee" || kind == "bolt" || kind == "beam" || kind == "burst" || kind == "self" || kind == "summon";

        /// <summary>
        /// §1.9 length and impact moment of a combat clip kind. <paramref name="distance"/> = Euclidean cells to the target (bolt, ally
        /// orb — 064, P-31: "유클리드 거리"), <paramref name="radius"/> = the burst radius (move range). An ally orb flies only when <paramref name="ally"/>.
        /// </summary>
        public static void Timing(string kind, float distance, int radius, bool ally, out float seconds, out float impact)
        {
            switch (kind)
            {
                case "bolt":
                {
                    float flight = Clamp(Math.Max(0, distance) / CellsPerSecond, FlightMin, FlightMax);
                    impact = BoltCast + flight;
                    seconds = impact + BoltEnd;
                    return;
                }
                case "beam":
                    impact = BeamCast + BeamExtend;
                    seconds = impact + BeamEnd;
                    return;
                case "burst":
                    impact = BurstCast + BurstRingPerCell * Math.Max(0, radius);
                    seconds = impact + BurstEnd;
                    return;
                case "self":
                {
                    float orb = ally ? Clamp(Math.Max(0, distance) / CellsPerSecond, 0f, OrbMax) : 0f;
                    impact = SelfCast + orb;
                    seconds = impact + SelfEnd;
                    return;
                }
                case "summon":
                    impact = SummonCast;
                    seconds = impact + SummonEnd;
                    return;
                default:
                    impact = MeleeImpact;
                    seconds = MeleeSeconds;
                    return;
            }
        }

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>064 (P-31): Euclidean distance in cells between two cell centres.</summary>
        public static float Distance(Pos a, Pos b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>064: the spike trap (P-35 Blocking 0.15 s clip); the other traps are overlays.</summary>
        public const string SpikeTrapId = "trap_spike";

        private static bool IsPartyId(World w, int id) => w?.Get(id) is Creature c && c.Side != Side.Wild;

        public static IReadOnlyList<Clip> Plan(StepResult r, World w, ClipVisibility vis)
        {
            var clips = new List<Builder>();
            if (r == null) return new Clip[0];
            if (vis == null) vis = ClipVisibility.All();
            Builder move = null;
            var moved = new HashSet<int>();
            Builder attack = null;
            var targets = new HashSet<int>();
            Builder faint = null;
            var faintCells = new Dictionary<int, Pos>();
            var bossDown = new HashSet<int>();
            Builder bossDefeat = null;
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is CreatureFaintedEvent cf && !faintCells.ContainsKey(cf.Id)) faintCells[cf.Id] = cf.Cell;
                if (r.Events[i] is BossDefeatedEvent bd) bossDown.Add(bd.BossId);
            }

            void Close()
            {
                bossDefeat = null;
                move = null;
                moved.Clear();
                attack = null;
                targets.Clear();
                faint = null;
            }

            // 064 (review F-2): a stage clip (floor / defeat / victory) holds only its own event — its sounds are its host's and
            // ClipSounds skips it, so a later event (e.g. the boss floor's GuideTriggered) starts an overlay clip of its own.
            Builder Last()
            {
                if (clips.Count == 0 || clips[clips.Count - 1].Class == ClipClass.Stage) clips.Add(new Builder(ClipClass.Overlay, "instant", 0f, -1f));
                return clips[clips.Count - 1];
            }

            // 064: an overlay clip of its own (N rows of §1.9) — an open move clip keeps it (it starts with the move, P-02 rule 3).
            void Overlay(GameEvent ev, string kind)
            {
                if (move != null)
                {
                    move.Events.Add(ev);
                    return;
                }
                attack = null;
                targets.Clear();
                var ov = new Builder(ClipClass.Overlay, kind, 0f, -1f);
                ov.Events.Add(ev);
                clips.Add(ov);
            }

            IReadOnlyList<GameEvent> events = r.Events;
            for (int i = 0; i < events.Count; i++)
            {
                GameEvent e = events[i];
                switch (e)
                {
                    // ---- 062: boss moments (P-24) and stages (P-20, P-23, P-25)
                    case CreatureFaintedEvent bf when bossDown.Contains(bf.Id):
                        Close();
                        bossDefeat = new Builder(ClipClass.Blocking, "boss_defeat", BossDefeatSeconds, -1f) { UserId = bf.Id };
                        bossDefeat.Events.Add(e);
                        clips.Add(bossDefeat);
                        break;

                    case CreatureRemovedEvent rb when bossDefeat != null && rb.Id == bossDefeat.UserId:
                        bossDefeat.Events.Add(e);
                        break;

                    case BossDefeatedEvent bd:
                        if (bossDefeat != null && bossDefeat.UserId == bd.BossId)
                        {
                            bossDefeat.Events.Add(e);
                            break;
                        }
                        Close();
                        bossDefeat = new Builder(ClipClass.Blocking, "boss_defeat", BossDefeatSeconds, -1f) { UserId = bd.BossId };
                        bossDefeat.Events.Add(e);
                        clips.Add(bossDefeat);
                        break;

                    case AiStateChangedEvent _ when IsBossWake(e, w):
                    {
                        Close();
                        var wake = new Builder(ClipClass.Blocking, "boss_wake", BossWakeSeconds, -1f);
                        wake.Events.Add(e);
                        clips.Add(wake);
                        break;
                    }

                    case BossPhaseChangedEvent _:
                    {
                        Close();
                        var phase = new Builder(ClipClass.Blocking, "boss_phase", BossPhaseSeconds, -1f);
                        phase.Events.Add(e);
                        clips.Add(phase);
                        break;
                    }

                    case FloorEnteredEvent _:
                    {
                        Close();
                        var floor = new Builder(ClipClass.Stage, "floor", 0f, -1f);
                        floor.Events.Add(e);
                        clips.Add(floor);
                        break;
                    }

                    case RunEndedEvent re:
                    {
                        Close();
                        bool stage = re.Result == RunResult.Defeat || re.Result == RunResult.Victory;
                        var end = new Builder(stage ? ClipClass.Stage : ClipClass.Blocking,
                            re.Result == RunResult.Defeat ? "defeat" : re.Result == RunResult.Victory ? "victory" : "instant", 0f, -1f);
                        end.Events.Add(e);
                        clips.Add(end);
                        break;
                    }

                    case CreatureMovedEvent m when m.How == MoveKind.Step || m.How == MoveKind.Swap:
                        attack = null;
                        targets.Clear();
                        faint = null;
                        if (!vis.CreatureShown(m.Id))
                        {
                            (move ?? Last()).Events.Add(e);
                            break;
                        }
                        if (move == null || moved.Contains(m.Id))
                        {
                            move = new Builder(ClipClass.Blocking, "move", EventPlayer.MoveSeconds, -1f);
                            moved.Clear();
                            clips.Add(move);
                        }
                        moved.Add(m.Id);
                        move.Events.Add(e);
                        move.Shown = true;
                        break;

                    case MoveUsedEvent u:
                    {
                        Close();
                        MoveDef def = w != null && u.MoveId != null && w.Content.TryGetMove(u.MoveId, out MoveDef d) ? d : null;
                        string kind = def != null ? KindOf(def.Shape) : "melee";
                        attack = new Builder(ClipClass.Blocking, kind, 0f, -1f)
                        {
                            UserId = u.UserId,
                            Radius = def != null ? def.Range : 0,
                            Ally = def != null && def.Shape == MoveShape.Ally,
                            Aim = u.TargetCell,
                            UserCell = CellOf(w, u.UserId, faintCells),
                            At = u.Time,
                        };
                        attack.Owned.Add(u.UserId);
                        if (def != null && def.Shape == MoveShape.Ally && u.TargetCell.HasValue && w?.CreatureAt(u.TargetCell.Value) is Creature ally)
                            attack.Owned.Add(ally.Id);
                        attack.Events.Add(e);
                        if (kind != "melee" && vis.CreatureShown(u.UserId)) attack.Shown = true;
                        clips.Add(attack);
                        break;
                    }

                    case AttackResolvedEvent a:
                        if (attack == null || attack.UserId != a.UserId)
                        {
                            Close();
                            attack = new Builder(ClipClass.Blocking, "melee", 0f, -1f) { UserId = a.UserId, UserCell = CellOf(w, a.UserId, faintCells) };
                            clips.Add(attack);
                        }
                        attack.Events.Add(e);
                        attack.Attacks++;
                        if (!attack.Target.HasValue) attack.Target = CellOf(w, a.TargetId, faintCells);
                        targets.Add(a.TargetId);
                        if (vis.CreatureShown(a.UserId) || vis.CreatureShown(a.TargetId)) attack.Shown = true;
                        break;

                    case HpChangedEvent h when attack != null && (targets.Contains(h.Id) || attack.Takes(e, h.Id)):
                        attack.Events.Add(e);
                        break;

                    case StatusAppliedEvent s when attack != null && (targets.Contains(s.Id) || attack.Takes(e, s.Id)):
                        attack.Events.Add(e);
                        break;

                    case StatusResistedEvent s when attack != null && (targets.Contains(s.Id) || attack.Takes(e, s.Id)):
                        attack.Events.Add(e);
                        break;

                    case StatusRemovedEvent sr when attack != null && attack.Takes(e, sr.Id):
                        attack.Events.Add(e);
                        break;

                    case CreatureSpawnedEvent sp when attack != null && attack.Kind == "summon" && attack.At.HasValue && sp.Time == attack.At.Value:
                        attack.Owned.Add(sp.Id);
                        attack.Events.Add(e);
                        break;

                    case CreatureRemovedEvent rm when rm.Reason == RemovalReason.Fainted && faint != null:
                        faint.Events.Add(e);
                        break;

                    case HpChangedEvent _:
                        attack = null;
                        targets.Clear();
                        if (move != null) move.Events.Add(e);
                        else if (faint != null) faint.Events.Add(e);
                        else
                        {
                            var hp = new Builder(ClipClass.Overlay, "instant", 0f, -1f);
                            hp.Events.Add(e);
                            clips.Add(hp);
                        }
                        break;

                    case CreatureFaintedEvent f:
                        if (faint == null)
                        {
                            Close();
                            faint = new Builder(ClipClass.Blocking, "faint", 0f, -1f);
                            clips.Add(faint);
                        }
                        faint.Events.Add(e);
                        if (vis.CreatureShown(f.Id)) faint.Shown = true;
                        break;

                    // ---- 064: WP4 clips (P-31 … P-35)
                    case CreatureMovedEvent t when t.How == MoveKind.Teleport:
                    {
                        Close();
                        bool seen = vis.CreatureShown(t.Id) || vis.CellVisible(t.From) || vis.CellVisible(t.To);
                        var tp = new Builder(ClipClass.Blocking, "teleport", seen && vis.CreatureShown(t.Id) ? TeleportSeconds : 0f, -1f);
                        tp.Events.Add(e);
                        clips.Add(tp);
                        break;
                    }

                    case CreatureMovedEvent pl when pl.How == MoveKind.Place:
                        Overlay(e, "place");
                        break;

                    case CreatureSpawnedEvent sp:
                        Overlay(e, sp.Reason == SpawnReason.Summon ? "summon_rise" : "spawn");
                        break;

                    case CreatureRemovedEvent rd when rd.Reason == RemovalReason.SummonDispelled:
                        Overlay(e, "dispel");
                        break;

                    case CreatureRevivedEvent rv:
                    {
                        Close();
                        bool fainted = faintCells.ContainsKey(rv.Id);
                        float sec = vis.CreatureShown(rv.Id) ? (fainted ? ReviveSeconds : FaintSeconds + ReviveSeconds) : 0f;
                        var revive = new Builder(ClipClass.Blocking, "revive", sec, -1f) { UserId = rv.Id, At = rv.Time, TakesTimed = true };
                        revive.Owned.Add(rv.Id);
                        revive.Events.Add(e);
                        clips.Add(revive);
                        attack = revive;
                        break;
                    }

                    case AllyReleasedEvent ar:
                    {
                        Close();
                        var release = new Builder(ClipClass.Blocking, "release", vis.CreatureShown(ar.Id) ? ReleaseSeconds : 0f, -1f) { UserId = ar.Id };
                        release.Events.Add(e);
                        clips.Add(release);
                        attack = release;
                        break;
                    }

                    case CreatureRemovedEvent rr when rr.Reason == RemovalReason.Released && attack != null && attack.Kind == "release" && attack.UserId == rr.Id:
                        attack.Events.Add(e);
                        break;

                    case EvolvedEvent ev:
                    {
                        Close();
                        var evolve = new Builder(ClipClass.Blocking, "evolve", vis.CreatureShown(ev.Id) ? EvolveSeconds : 0f, -1f);
                        evolve.Events.Add(e);
                        clips.Add(evolve);
                        break;
                    }

                    case RecruitAttemptedEvent ra:
                    {
                        Close();
                        float sec = vis.CreatureShown(ra.TargetId) ? (ra.Success ? RecruitSeconds : RecruitFailSeconds) : 0f;
                        var recruit = new Builder(ClipClass.Blocking, "recruit", sec, -1f) { UserId = ra.TargetId, At = ra.Time, TakesTimed = true };
                        recruit.Owned.Add(ra.TargetId);
                        recruit.Events.Add(e);
                        clips.Add(recruit);
                        attack = recruit;
                        break;
                    }

                    case ItemThrownEvent th:
                    {
                        Close();
                        bool seen = vis.CellVisible(th.From);
                        foreach (Pos p in th.Path) seen |= vis.CellVisible(p);
                        float sec = seen ? ThrowSeconds(th.Path.Count) : 0f;
                        var thr = new Builder(ClipClass.Blocking, "throw", sec, sec > 0f ? sec : -1f) { At = th.Time };
                        thr.Events.Add(e);
                        clips.Add(thr);
                        attack = thr;
                        break;
                    }

                    case ItemPlacedEvent ip when ip.Reason == PlaceReason.Thrown && attack != null && attack.Kind == "throw":
                        attack.Events.Add(e);
                        break;

                    case ItemShatteredEvent _ when attack != null && attack.Kind == "throw":
                        attack.Events.Add(e);
                        break;

                    case TrapTriggeredEvent tt:
                    {
                        Close();
                        bool seen = vis.CellVisible(tt.Cell) || vis.CreatureShown(tt.CreatureId) && IsPartyId(w, tt.CreatureId);
                        bool spike = tt.TrapId == SpikeTrapId;
                        var trap = new Builder(spike ? ClipClass.Blocking : ClipClass.Overlay, "trap", spike && seen ? SpikeSeconds : 0f,
                            spike && seen ? SpikeImpact : -1f) { UserId = tt.CreatureId, At = tt.Time, TakesTimed = true };
                        trap.Owned.Add(tt.CreatureId);
                        trap.Events.Add(e);
                        clips.Add(trap);
                        attack = trap;
                        break;
                    }

                    case AlarmRaisedEvent _ when attack != null && attack.Kind == "trap":
                        attack.Events.Add(e);
                        break;

                    default:
                        if (IsSilent(e.Kind))
                        {
                            (move ?? attack ?? faint ?? Last()).Events.Add(e);
                        }
                        else if (ClosesMoveClip(e))
                        {
                            Close();
                            var inst = new Builder(ClipClass.Blocking, "instant", 0f, -1f);
                            inst.Events.Add(e);
                            clips.Add(inst);
                        }
                        else if (move != null)
                        {
                            move.Events.Add(e);
                        }
                        else if (faint != null)
                        {
                            faint.Events.Add(e);
                        }
                        else
                        {
                            attack = null;
                            targets.Clear();
                            var ov = new Builder(ClipClass.Overlay, "instant", 0f, -1f);
                            ov.Events.Add(e);
                            clips.Add(ov);
                        }
                        break;
                }
            }

            var result = new Clip[clips.Count];
            for (int i = 0; i < clips.Count; i++) result[i] = clips[i].Build();
            return result;
        }

        /// <summary>Events with no presentation (PRESENTATION §9.2 "없음") — they join the previous clip.</summary>
        public static bool IsSilent(EventKind k)
        {
            switch (k)
            {
                case EventKind.VisionChanged:
                case EventKind.LogLine:
                case EventKind.ExpGained:
                case EventKind.AiStateChanged:
                case EventKind.GuideTriggered:
                case EventKind.AutoStopped:
                case EventKind.CommandRejected:
                case EventKind.FocusChanged:
                case EventKind.PartyModeChanged:
                case EventKind.KnotChanged:
                case EventKind.LightChanged:
                case EventKind.MoveLearned:
                case EventKind.LearnSkipped:
                case EventKind.LearnChoiceRequired:
                case EventKind.ItemChoiceRequired:
                case EventKind.ItemIdentified:
                case EventKind.RunStarted:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Events with a Blocking or Stage row in PRESENTATION §1.9 (they close an open move clip, P-02 rule 3).</summary>
        private static bool ClosesMoveClip(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.CreatureMoved:   // Teleport / Place (Step and Swap are handled above)
                case EventKind.CreatureRevived:
                case EventKind.CreatureRemoved:
                case EventKind.Evolved:
                case EventKind.RecruitAttempted:
                case EventKind.AllyReleased:
                case EventKind.ItemThrown:
                case EventKind.TrapTriggered:
                case EventKind.BossPhaseChanged:
                case EventKind.BossDefeated:
                case EventKind.FloorEntered:
                case EventKind.RunEnded:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>A creature's cell for timing: its World cell, else its faint cell in this step; unknown → null.</summary>
        private static Pos? CellOf(World w, int id, Dictionary<int, Pos> faintCells)
        {
            Creature c = w?.Get(id);
            if (c != null) return c.Pos;
            return faintCells.TryGetValue(id, out Pos p) ? p : (Pos?)null;
        }

        private sealed class Builder
        {
            public readonly ClipClass Class;
            public readonly string Kind;
            public readonly float Seconds;
            public readonly float Impact;
            public readonly List<GameEvent> Events = new List<GameEvent>();
            public int UserId;
            public int Attacks;
            public bool Shown;
            public int Radius;
            public bool Ally;
            public Pos? Aim, Target, UserCell;

            /// <summary>Self / ally / summon clips take the move's own effects: HP and status events of the user, its ally target or the
            /// creatures it summoned, at the move's time (time-phase events — light-out, regen, expiry, respawn — come later and open
            /// their own clips; review 060 M-1).</summary>
            public bool TakesAll => Kind == "self" || Kind == "summon" || TakesTimed;

            /// <summary>064: revive / recruit / throw / trap clips take the HP and status events of their creature at their time.</summary>
            public bool TakesTimed;

            /// <summary>The MoveUsed time.</summary>
            public GameTime? At;

            /// <summary>Creatures whose HP / status events belong to this self / ally / summon move.</summary>
            public readonly HashSet<int> Owned = new HashSet<int>();

            public bool Takes(GameEvent e, int creatureId) => TakesAll && At.HasValue && e.Time == At.Value && Owned.Contains(creatureId);

            public Builder(ClipClass cls, string kind, float seconds, float impact)
            {
                Class = cls;
                Kind = kind;
                Seconds = seconds;
                Impact = impact;
            }

            public Clip Build()
            {
                if (Kind == "faint") return new Clip(ClipClass.Blocking, "faint", Shown ? FaintSeconds : 0f, -1f, Events.AsReadOnly());
                if (!IsCombat(Kind)) return new Clip(Class, Kind, Seconds, Impact, Events.AsReadOnly());
                if (Kind == "melee" && Attacks == 0) return new Clip(ClipClass.Blocking, "instant", 0f, -1f, Events.AsReadOnly());
                if (!Shown) return new Clip(ClipClass.Blocking, Kind, 0f, -1f, Events.AsReadOnly());
                // 064 (P-31): the aimed cell first (MoveUsed.TargetCell), else the first attacked creature; Euclidean cells.
                Pos? to = Aim ?? Target;
                float distance = UserCell.HasValue && to.HasValue ? Distance(UserCell.Value, to.Value) : 0f;
                Timing(Kind, distance, Radius, Ally, out float seconds, out float impact);
                return new Clip(ClipClass.Blocking, Kind, seconds, impact, Events.AsReadOnly());
            }
        }
    }
}
