using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// Step events → Korean message-log lines (R-030, F-024 AC-05). Every R-030 judgement gives at least one line. Kinds
    /// without a line: <see cref="SilentKinds"/> (presentation-only events, or ones whose information another event of the
    /// same step already logs) plus these cases — HpChanged caused by an attack (AttackResolved has the damage),
    /// StatusResisted Weaker (IC-05: "로그 없음"), CreatureRemoved Fainted/Released (CreatureFainted / AllyReleased log it),
    /// AiStateChanged to a state other than Hunting/Fleeing, LightChanged that did not cross a band.
    /// Names: creatures by species name ("야생 " prefix for wilds), items by their shown name (unidentified → colour/glyph).
    /// The session passes the step-start creatures (CreatureNames) so creatures that left during the step keep their names.
    /// </summary>
    public static class LogWriter
    {
        /// <summary>Kinds that never produce a line.</summary>
        public static readonly IReadOnlyList<EventKind> SilentKinds = Array.AsReadOnly(new[]
        {
            EventKind.CreatureMoved,
            EventKind.DoorChanged,
            EventKind.TileChanged,
            EventKind.VisionChanged,
            EventKind.StatusTicked,
            EventKind.GuideTriggered,
            EventKind.LogLine,
        });

        private const string WildPrefix = "야생 ";

        /// <summary>Lines for <paramref name="stepEvents"/>, in event order; each line carries its event's time. Creatures are
        /// named from the current World (then from this step's faint/spawn events).</summary>
        public static IReadOnlyList<LogLineEvent> Describe(World w, IReadOnlyList<GameEvent> stepEvents) => Describe(w, stepEvents, null);

        /// <summary>
        /// Session form (review F2): <paramref name="atStepStart"/> = the creatures at the start of the step (null = none). It is
        /// walked along the events, so a line names a creature as it was at that point — an ally released or a summon
        /// dismissed in this step, the species before an evolution, "야생" before a successful recruit.
        /// </summary>
        internal static IReadOnlyList<LogLineEvent> Describe(World w, IReadOnlyList<GameEvent> stepEvents, CreatureNames atStepStart)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (stepEvents == null) throw new ArgumentNullException(nameof(stepEvents));
            var ctx = new StepContext(stepEvents, atStepStart?.Copy());
            var lines = new List<LogLineEvent>();
            for (int i = 0; i < stepEvents.Count; i++)
            {
                GameEvent e = stepEvents[i];
                string text = Line(w, e, ctx, out LogCategory category);
                if (text != null) lines.Add(new LogLineEvent(e.Time, text, category));
                ctx.Names?.After(e);
            }
            return lines.AsReadOnly();
        }

        private static string Line(World w, GameEvent e, StepContext step, out LogCategory cat)
        {
            ContentDb db = w.Content;
            cat = LogCategory.System;
            switch (e.Kind)
            {
                case EventKind.RunStarted:
                {
                    var x = (RunStartedEvent)e;
                    return Texts.IGa(SpeciesName(db, x.StarterId)) + " 빛샘을 되살리러 굴에 들어섰다. (시드 " + N((long)x.Seed) + ")";
                }
                case EventKind.FloorEntered:
                {
                    var x = (FloorEnteredEvent)e;
                    cat = LogCategory.Floor;
                    string region = db.TryGetRegion(x.RegionId, out RegionDef r) ? r.Name : x.RegionId;
                    return N(x.Floor) + "층 " + region + (x.IsBoss ? "의 깊은 방" : "") + "에 도착했다.";
                }
                case EventKind.CreatureSpawned:
                {
                    var x = (CreatureSpawnedEvent)e;
                    cat = x.Reason == SpawnReason.Summon ? LogCategory.Boss : LogCategory.Combat;
                    string who = Named(db, x.SpeciesId, x.Side);
                    return x.Reason == SpawnReason.Summon ? Texts.IGa(who) + " 불려 나왔다!" : Texts.IGa(who) + " 나타났다.";
                }
                case EventKind.MoveUsed:
                {
                    var x = (MoveUsedEvent)e;
                    cat = LogCategory.Combat;
                    return Who(w, x.UserId, step) + "의 " + MoveName(db, x.MoveId) + "!";
                }
                case EventKind.AttackResolved:
                {
                    var x = (AttackResolvedEvent)e;
                    cat = LogCategory.Combat;
                    string target = Who(w, x.TargetId, step);
                    if (!x.Hit) return target + "에게 빗나갔다.";
                    string line = target + "에게 " + N(x.Damage) + " 피해.";
                    if (x.Effectiveness > db.Elements.Normal) line += " " + Texts.Strong;
                    else if (x.Effectiveness < db.Elements.Normal) line += " " + Texts.Weak;
                    return line;
                }
                case EventKind.HpChanged:
                {
                    var x = (HpChangedEvent)e;
                    if (x.Cause == HpCause.Attack || x.Delta == 0) return null;
                    cat = x.Cause == HpCause.Burn || x.Cause == HpCause.Regrowth ? LogCategory.Status : LogCategory.Combat;
                    string who = Who(w, x.Id, step);
                    if (x.Delta < 0) return Texts.IGa(who) + " " + CauseWord(x.Cause) + " " + N(-x.Delta) + " 피해를 입었다.";
                    return Texts.IGa(who) + " " + CauseWord(x.Cause) + " HP를 " + N(x.Delta) + " 회복했다.";
                }
                case EventKind.StatusApplied:
                {
                    var x = (StatusAppliedEvent)e;
                    cat = LogCategory.Status;
                    string status = StatusName(db, x.StatusId);
                    return x.Restarted
                        ? Who(w, x.Id, step) + "의 " + Texts.IGa(status) + " 다시 시작되었다."
                        : Texts.IGa(Who(w, x.Id, step)) + " " + status + " 상태가 되었다.";
                }
                case EventKind.StatusResisted:
                {
                    var x = (StatusResistedEvent)e;
                    if (x.Reason == ResistReason.Weaker) return null;
                    cat = LogCategory.Status;
                    return Who(w, x.Id, step) + ": " + StatusName(db, x.StatusId) + " " + Texts.Immune;
                }
                case EventKind.StatusRemoved:
                {
                    var x = (StatusRemovedEvent)e;
                    cat = LogCategory.Status;
                    return Who(w, x.Id, step) + "의 " + Texts.IGa(StatusName(db, x.StatusId)) + " 풀렸다.";
                }
                case EventKind.CreatureFainted:
                {
                    var x = (CreatureFaintedEvent)e;
                    cat = LogCategory.Combat;
                    return Texts.IGa(Named(db, x.SpeciesId, x.Side)) + " 쓰러졌다.";
                }
                case EventKind.CreatureRevived:
                {
                    var x = (CreatureRevivedEvent)e;
                    cat = LogCategory.Item;
                    return Texts.IGa(Who(w, x.Id, step)) + " 되살아났다! (HP " + N(x.HpAfter) + ")";
                }
                case EventKind.CreatureRemoved:
                {
                    var x = (CreatureRemovedEvent)e;
                    if (x.Reason != RemovalReason.SummonDispelled) return null;
                    cat = LogCategory.Boss;
                    return Texts.IGa(Who(w, x.Id, step)) + " 흙으로 돌아갔다.";
                }
                case EventKind.AiStateChanged:
                {
                    var x = (AiStateChangedEvent)e;
                    cat = LogCategory.Combat;
                    if (x.To == WildAiState.Hunting) return Texts.IGa(Who(w, x.Id, step)) + " 이쪽을 알아챘다!";
                    if (x.To == WildAiState.Fleeing) return Texts.IGa(Who(w, x.Id, step)) + " 달아나려 한다!";
                    return null;
                }
                case EventKind.ExpGained:
                {
                    var x = (ExpGainedEvent)e;
                    cat = LogCategory.Growth;
                    return Texts.IGa(Who(w, x.Id, step)) + " " + Texts.EulReul("경험치 " + N(x.Amount)) + " 얻었다.";
                }
                case EventKind.LeveledUp:
                {
                    var x = (LeveledUpEvent)e;
                    cat = LogCategory.Growth;
                    return Texts.IGa(Who(w, x.Id, step)) + " " + Texts.IGa("Lv " + N(x.Level)) + " 되었다!";
                }
                case EventKind.MoveLearned:
                {
                    var x = (MoveLearnedEvent)e;
                    cat = LogCategory.Growth;
                    string who = Texts.IGa(Who(w, x.Id, step));
                    string learned = Texts.EulReul(MoveName(db, x.MoveId));
                    return x.ReplacedMoveId == null
                        ? who + " " + learned + " 배웠다!"
                        : who + " " + Texts.EulReul(MoveName(db, x.ReplacedMoveId)) + " 잊고 " + learned + " 배웠다!";
                }
                case EventKind.LearnChoiceRequired:
                {
                    var x = (LearnChoiceRequiredEvent)e;
                    cat = LogCategory.Growth;
                    return Texts.IGa(Who(w, x.Id, step)) + " " + Texts.EulReul(MoveName(db, x.MoveId)) + " 배우려 한다. 잊을 기술을 고르자.";
                }
                case EventKind.LearnSkipped:
                {
                    var x = (LearnSkippedEvent)e;
                    cat = LogCategory.Growth;
                    string move = MoveName(db, x.MoveId);
                    return x.AlreadyKnown
                        ? Texts.EunNeun(Who(w, x.Id, step)) + " 이미 " + Texts.EulReul(move) + " 알고 있다."
                        : Texts.EunNeun(Who(w, x.Id, step)) + " " + Texts.EulReul(move) + " 배우지 않았다.";
                }
                case EventKind.Evolved:
                {
                    var x = (EvolvedEvent)e;
                    cat = LogCategory.Growth;
                    return Texts.IGa(SpeciesName(db, x.FromSpeciesId)) + " " + Texts.EuroRo(SpeciesName(db, x.ToSpeciesId)) + " 진화했다!";
                }
                case EventKind.RecruitAttempted:
                {
                    var x = (RecruitAttemptedEvent)e;
                    cat = LogCategory.Party;
                    string who = Who(w, x.TargetId, step);
                    return x.Success
                        ? Texts.IGa(who) + " 동료가 되었다!"
                        : Texts.EunNeun(who) + " 동료가 되지 않았다… (" + N(x.ChancePct) + "%)";
                }
                case EventKind.AllyReleased:
                {
                    var x = (AllyReleasedEvent)e;
                    cat = LogCategory.Party;
                    return Texts.EulReul(Who(w, x.Id, step)) + " 떠나보냈다.";
                }
                case EventKind.PartyModeChanged:
                {
                    var x = (PartyModeChangedEvent)e;
                    cat = LogCategory.Party;
                    return "파티 명령: " + ModeWord(x.Mode);
                }
                case EventKind.FocusChanged:
                {
                    var x = (FocusChangedEvent)e;
                    cat = LogCategory.Party;
                    return x.TargetId.HasValue ? Who(w, x.TargetId.Value, step) + "에게 집중!" : "집중을 풀었다.";
                }
                case EventKind.ItemPickedUp:
                {
                    var x = (ItemPickedUpEvent)e;
                    cat = LogCategory.Item;
                    string line = Texts.EulReul(Texts.ItemName(w, x.ItemId) + " " + N(x.Count) + "개") + " 주웠다.";
                    if (x.LeftOnFloor > 0) line += " (가방이 가득 차서 " + N(x.LeftOnFloor) + "개는 두었다)";
                    return line;
                }
                case EventKind.ItemPlaced:
                {
                    var x = (ItemPlacedEvent)e;
                    cat = LogCategory.Item;
                    string item = Texts.ItemName(w, x.ItemId);
                    switch (x.Reason)
                    {
                        case PlaceReason.Drop: return Texts.EulReul(item) + " 내려놓았다.";
                        case PlaceReason.BagOverflow: return "가방이 가득 차서 " + Texts.EulReul(item) + " 바닥에 두었다.";
                        case PlaceReason.Reward: return Texts.IGa(item) + " 나타났다!";
                        default: return Texts.IGa(item) + " 바닥에 떨어졌다.";
                    }
                }
                case EventKind.ItemUsed:
                {
                    var x = (ItemUsedEvent)e;
                    cat = LogCategory.Item;
                    string item = Texts.ItemName(w, x.ItemId);
                    string user = Who(w, x.UserId, step);
                    return x.TargetId.HasValue && x.TargetId.Value != x.UserId
                        ? Texts.IGa(user) + " " + Who(w, x.TargetId.Value, step) + "에게 " + Texts.EulReul(item) + " 썼다."
                        : Texts.IGa(user) + " " + Texts.EulReul(item) + " 썼다.";
                }
                case EventKind.ItemThrown:
                {
                    var x = (ItemThrownEvent)e;
                    cat = LogCategory.Item;
                    return Texts.EulReul(Texts.ItemName(w, x.ItemId)) + " 던졌다.";
                }
                case EventKind.ItemShattered:
                {
                    var x = (ItemShatteredEvent)e;
                    cat = LogCategory.Item;
                    return Texts.IGa(Texts.ItemName(w, x.ItemId)) + " 깨져 흩어졌다.";
                }
                case EventKind.ItemIdentified:
                {
                    var x = (ItemIdentifiedEvent)e;
                    cat = LogCategory.Item;
                    string real = db.TryGetItem(x.ItemId, out ItemDef d) ? d.Name : x.ItemId;
                    return x.ByElimination
                        ? "남은 하나는 " + real + (Texts.HasFinal(real) ? "이었다!" : "였다!")
                        : "정체를 알아냈다: " + real;
                }
                case EventKind.ItemChoiceRequired:
                {
                    var x = (ItemChoiceRequiredEvent)e;
                    cat = LogCategory.Item;
                    return Texts.ItemName(w, x.ItemId) + ": 대상을 고르자.";
                }
                case EventKind.KnotChanged:
                {
                    var x = (KnotChangedEvent)e;
                    cat = LogCategory.Item;
                    string member = Who(w, x.MemberId, step);
                    return x.NewKnotId != null
                        ? member + "에게 " + Texts.EulReul(Texts.ItemName(w, x.NewKnotId)) + " 달았다."
                        : member + "의 " + Texts.EulReul(Texts.ItemName(w, x.OldKnotId)) + " 풀었다.";
                }
                case EventKind.LightChanged:
                {
                    var x = (LightChangedEvent)e;
                    if (!x.Crossed) return null;
                    switch (x.Band)
                    {
                        case LightBand.Dim: return "빛이 희미해졌다…";
                        case LightBand.Out: return "빛이 꺼져 간다!";
                        default: return "빛이 다시 밝아졌다.";
                    }
                }
                case EventKind.TrapTriggered:
                {
                    var x = (TrapTriggeredEvent)e;
                    cat = LogCategory.Trap;
                    return Texts.IGa(Who(w, x.CreatureId, step)) + " " + Texts.EulReul(TrapName(db, x.TrapId)) + " 밟았다!";
                }
                case EventKind.TrapRevealed:
                {
                    var x = (TrapRevealedEvent)e;
                    cat = LogCategory.Trap;
                    return Texts.EulReul(TrapName(db, x.TrapId)) + " 찾아냈다.";
                }
                case EventKind.SecretDoorRevealed:
                    cat = LogCategory.Trap;
                    return "숨겨진 문을 찾아냈다!";
                case EventKind.MapRevealed:
                    cat = LogCategory.Item;
                    return "층의 지도가 머릿속에 그려졌다.";
                case EventKind.AlarmRaised:
                    cat = LogCategory.Trap;
                    return "경보가 울려 퍼졌다!";
                case EventKind.BossPhaseChanged:
                {
                    var x = (BossPhaseChangedEvent)e;
                    cat = LogCategory.Boss;
                    return Texts.IGa(Who(w, x.BossId, step)) + " 모습을 바꾸었다!";
                }
                case EventKind.BossDefeated:
                {
                    var x = (BossDefeatedEvent)e;
                    cat = LogCategory.Boss;
                    return Texts.EulReul(SpeciesName(db, x.SpeciesId)) + " 쓰러뜨렸다!";
                }
                case EventKind.RunEnded:
                {
                    var x = (RunEndedEvent)e;
                    switch (x.Result)
                    {
                        case RunResult.Victory: return "빛샘이 다시 밝아졌다! 승리!";
                        case RunResult.Defeat: return "쓰러지고 말았다… (" + (x.Cause ?? Texts.Unknown) + ")";
                        default: return "모험을 그만두었다.";
                    }
                }
                case EventKind.CommandRejected:
                {
                    var x = (CommandRejectedEvent)e;
                    cat = LogCategory.Reject;
                    return Texts.Reject(x.Reason);
                }
                case EventKind.AutoStopped:
                    return AutoStopText(((AutoStoppedEvent)e).Reason);
                case EventKind.CreatureMoved:
                case EventKind.DoorChanged:
                case EventKind.TileChanged:
                case EventKind.VisionChanged:
                case EventKind.StatusTicked:
                case EventKind.GuideTriggered:
                case EventKind.LogLine:
                    return null;
                default:
                    throw new ArgumentOutOfRangeException(nameof(e), "no log rule for " + e.Kind);
            }
        }

        private static string AutoStopText(AutoStopReason r)
        {
            switch (r)
            {
                case AutoStopReason.NewWildSeen: return "야생 정령이 보여서 멈췄다.";
                case AutoStopReason.WildAdjacent: return "야생 정령이 바로 옆에 있어 멈췄다.";
                case AutoStopReason.PartyHurt: return "파티가 위험해서 멈췄다.";
                case AutoStopReason.LightBand: return "빛이 약해져서 멈췄다.";
                case AutoStopReason.GrowthOrChoice: return "할 일이 생겨서 멈췄다.";
                case AutoStopReason.TrapEvent: return "함정 때문에 멈췄다.";
                case AutoStopReason.NoStep: return "더 나아갈 수 없어 멈췄다.";
                case AutoStopReason.Arrived: return "목적지에 도착했다.";
                case AutoStopReason.RestFull: return "충분히 쉬었다.";
                case AutoStopReason.RestLimit: return "오래 쉬어서 일어났다.";
                case AutoStopReason.TargetLost: return "노리던 정령을 놓쳐서 멈췄다.";        // CONTENT §16.7 (R-031 ③)
                case AutoStopReason.AwakeWild: return "깨어 있는 야생 정령이 보여서 일어났다."; // CONTENT §16.7 (R-010)
                default: return "멈췄다.";
            }
        }

        private static string CauseWord(HpCause c)
        {
            switch (c)
            {
                case HpCause.Burn: return "그을음으로";
                case HpCause.Regrowth: return "재생으로";
                case HpCause.Trap: return "함정으로";
                case HpCause.Light: return "어둠 속에서";
                case HpCause.NaturalRegen: return "쉬면서";
                case HpCause.Drain: return "기운을 빨아들여";
                case HpCause.LevelUp: return "레벨이 올라";
                case HpCause.Evolve: return "진화로";
                case HpCause.Revive: return "되살아나며";
                case HpCause.Shrine: return "샘터에서";
                case HpCause.Dew: return "이슬로";
                case HpCause.Recruit: return "동료가 되며";
                default: return "치유로";
            }
        }

        private static string ModeWord(PartyMode m)
        {
            switch (m)
            {
                case PartyMode.Fight: return "싸워";
                case PartyMode.Hold: return "기다려";
                default: return "따라와";
            }
        }

        /// <summary>Creature name by Id: the step-start names walked so far, else the World, else this step's faint/spawn event.</summary>
        private static string Who(World w, int id, StepContext step)
        {
            if (step.Names != null && step.Names.TryGet(id, out string speciesId, out Side side)) return Named(w.Content, speciesId, side);
            Creature c = w.Get(id);
            if (c != null) return Named(w.Content, c.SpeciesId, c.Side);
            for (int i = 0; i < step.Events.Count; i++)
            {
                if (step.Events[i] is CreatureFaintedEvent f && f.Id == id) return Named(w.Content, f.SpeciesId, f.Side);
                if (step.Events[i] is CreatureSpawnedEvent s && s.Id == id) return Named(w.Content, s.SpeciesId, s.Side);
            }
            return "누군가";
        }

        private sealed class StepContext
        {
            internal StepContext(IReadOnlyList<GameEvent> events, CreatureNames names)
            {
                Events = events;
                Names = names;
            }

            internal IReadOnlyList<GameEvent> Events { get; }

            /// <summary>Walked copy of the step-start names; null = not given.</summary>
            internal CreatureNames Names { get; }
        }

        private static string Named(ContentDb db, string speciesId, Side side) =>
            side == Side.Wild ? WildPrefix + SpeciesName(db, speciesId) : SpeciesName(db, speciesId);

        private static string SpeciesName(ContentDb db, string id) =>
            id != null && db.TryGetSpecies(id, out SpeciesDef s) ? s.Name : (id ?? "누군가");

        private static string MoveName(ContentDb db, string id) =>
            id != null && db.TryGetMove(id, out MoveDef m) ? m.Name : (id ?? Texts.Unknown);

        private static string StatusName(ContentDb db, string id) =>
            id != null && db.TryGetStatus(id, out StatusDef s) ? s.Name : (id ?? Texts.Unknown);

        private static string TrapName(ContentDb db, string id) =>
            id != null && db.TryGetTrap(id, out TrapDef t) ? t.Name : (id ?? Texts.Unknown);

        private static string N(long v) => v.ToString(CultureInfo.InvariantCulture);
    }
}
