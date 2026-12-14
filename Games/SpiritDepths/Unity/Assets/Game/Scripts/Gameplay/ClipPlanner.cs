using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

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
    /// Every event lands in exactly one clip, in step order.
    /// </summary>
    public static class ClipPlanner
    {
        public const float MeleeSeconds = 0.20f, MeleeImpact = 0.10f, FaintSeconds = 0.30f;

        public static IReadOnlyList<Clip> Plan(StepResult r, World w, ClipVisibility vis)
        {
            var clips = new List<Builder>();
            if (r == null) return new Clip[0];
            if (vis == null) vis = ClipVisibility.All();
            Builder move = null;
            var moved = new HashSet<int>();
            Builder attack = null;
            var targets = new HashSet<int>();

            void Close()
            {
                move = null;
                moved.Clear();
                attack = null;
                targets.Clear();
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
                    case CreatureMovedEvent m when m.How == MoveKind.Step || m.How == MoveKind.Swap:
                        attack = null;
                        targets.Clear();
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
                        Close();
                        attack = new Builder(ClipClass.Blocking, "melee", 0f, -1f) { UserId = u.UserId };
                        attack.Events.Add(e);
                        clips.Add(attack);
                        break;

                    case AttackResolvedEvent a:
                        if (attack == null || attack.UserId != a.UserId)
                        {
                            Close();
                            attack = new Builder(ClipClass.Blocking, "melee", 0f, -1f) { UserId = a.UserId };
                            clips.Add(attack);
                        }
                        attack.Events.Add(e);
                        attack.Attacks++;
                        targets.Add(a.TargetId);
                        if (vis.CreatureShown(a.UserId) || vis.CreatureShown(a.TargetId)) attack.Shown = true;
                        break;

                    case HpChangedEvent h when attack != null && targets.Contains(h.Id):
                        attack.Events.Add(e);
                        break;

                    case StatusAppliedEvent s when attack != null && targets.Contains(s.Id):
                        attack.Events.Add(e);
                        break;

                    case StatusResistedEvent s when attack != null && targets.Contains(s.Id):
                        attack.Events.Add(e);
                        break;

                    case HpChangedEvent _:
                        attack = null;
                        targets.Clear();
                        if (move != null) move.Events.Add(e);
                        else
                        {
                            var hp = new Builder(ClipClass.Overlay, "instant", 0f, -1f);
                            hp.Events.Add(e);
                            clips.Add(hp);
                        }
                        break;

                    case CreatureFaintedEvent f:
                        Close();
                        var faint = new Builder(ClipClass.Blocking, "faint", vis.CreatureShown(f.Id) ? FaintSeconds : 0f, -1f);
                        faint.Events.Add(e);
                        faint.Shown = true;
                        clips.Add(faint);
                        break;

                    default:
                        if (IsSilent(e.Kind))
                        {
                            (move ?? attack ?? Last()).Events.Add(e);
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

            public Builder(ClipClass cls, string kind, float seconds, float impact)
            {
                Class = cls;
                Kind = kind;
                Seconds = seconds;
                Impact = impact;
            }

            public Clip Build()
            {
                if (Kind == "melee")
                {
                    if (Attacks == 0) return new Clip(ClipClass.Blocking, "instant", 0f, -1f, Events.AsReadOnly());
                    return Shown
                        ? new Clip(ClipClass.Blocking, "melee", MeleeSeconds, MeleeImpact, Events.AsReadOnly())
                        : new Clip(ClipClass.Blocking, "melee", 0f, -1f, Events.AsReadOnly());
                }
                return new Clip(Class, Kind, Seconds, Impact, Events.AsReadOnly());
            }
        }
    }
}
