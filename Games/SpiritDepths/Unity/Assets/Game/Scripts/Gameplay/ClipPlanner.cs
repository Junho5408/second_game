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
    /// Distances are Chebyshev cells from the user to the target (the first attacked creature, else the aimed cell). A self / ally /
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

        /// <summary>062: the Stage clip kinds.</summary>
        public static bool IsStage(string kind) => kind == "floor" || kind == "defeat" || kind == "victory";

        /// <summary>§1.9 timings (060): cast, flight / ring, finish.</summary>
        public const float BoltCast = 0.08f, BoltEnd = 0.08f, FlightMin = 0.06f, FlightMax = 0.30f, CellsPerSecond = 12f;
        public const float BeamCast = 0.08f, BeamExtend = 0.05f, BeamEnd = 0.10f;
        public const float BurstCast = 0.10f, BurstRingPerCell = 0.06f, BurstEnd = 0.10f;
        public const float SelfCast = 0.15f, SelfEnd = 0.10f, OrbMax = 0.30f;
        public const float SummonCast = 0.20f, SummonEnd = 0.10f;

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
        /// §1.9 length and impact moment of a combat clip kind. <paramref name="distance"/> = Chebyshev cells to the target (bolt, ally
        /// orb), <paramref name="radius"/> = the burst radius (move range). An ally orb flies only when <paramref name="ally"/>.
        /// </summary>
        public static void Timing(string kind, int distance, int radius, bool ally, out float seconds, out float impact)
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

            Builder Last()
            {
                if (clips.Count == 0) clips.Add(new Builder(ClipClass.Overlay, "instant", 0f, -1f));
                return clips[clips.Count - 1];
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
            public bool TakesAll => Kind == "self" || Kind == "summon";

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
                Pos? to = Target ?? Aim;
                int distance = UserCell.HasValue && to.HasValue
                    ? Math.Max(Math.Abs(UserCell.Value.X - to.Value.X), Math.Abs(UserCell.Value.Y - to.Value.Y))
                    : 0;
                Timing(Kind, distance, Radius, Ally, out float seconds, out float impact);
                return new Clip(ClipClass.Blocking, Kind, seconds, impact, Events.AsReadOnly());
            }
        }
    }
}
