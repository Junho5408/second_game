using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Util
{
    /// <summary>
    /// IC-05 surface: every event class of the table exists as "sealed class &lt;Name&gt;Event : GameEvent" with a constructor
    /// (GameTime time, fields in table order), read-only properties of the listed types, and Kind = EventKind.&lt;Name&gt;.
    /// (Lives in GT/Util because P01's test scope has no GT/Events folder.)
    /// </summary>
    public class EventsSurfaceTests
    {
        private static readonly Dictionary<string, Type> Types = new Dictionary<string, Type>
        {
            { "int", typeof(int) }, { "uint", typeof(uint) }, { "bool", typeof(bool) }, { "string", typeof(string) },
            { "int?", typeof(int?) }, { "Pos", typeof(Pos) }, { "Pos?", typeof(Pos?) }, { "Tile", typeof(Tile) },
            { "IReadOnlyList<Pos>", typeof(IReadOnlyList<Pos>) }, { "IReadOnlyList<int>", typeof(IReadOnlyList<int>) },
            { "IReadOnlyList<ChoiceRef>", typeof(IReadOnlyList<ChoiceRef>) }, { "Command", typeof(Command) },
            { "RejectReason", typeof(RejectReason) }, { "PartyMode", typeof(PartyMode) }, { "Side", typeof(Side) },
            { "SpawnReason", typeof(SpawnReason) }, { "MoveKind", typeof(MoveKind) }, { "HpCause", typeof(HpCause) },
            { "ResistReason", typeof(ResistReason) }, { "RemoveReason", typeof(RemoveReason) }, { "RemovalReason", typeof(RemovalReason) },
            { "WildAiState", typeof(WildAiState) }, { "PlaceReason", typeof(PlaceReason) }, { "LightBand", typeof(LightBand) },
            { "RevealReason", typeof(RevealReason) }, { "RunResult", typeof(RunResult) }, { "AutoStopReason", typeof(AutoStopReason) },
            { "LogCategory", typeof(LogCategory) },
        };

        [TestCase("RunStarted", "uint Seed, string StarterId")]
        [TestCase("FloorEntered", "int Floor, string RegionId, bool IsBoss, Pos Arrival")]
        [TestCase("CreatureSpawned", "int Id, string SpeciesId, Side Side, Pos Cell, SpawnReason Reason")]
        [TestCase("CreatureMoved", "int Id, Pos From, Pos To, MoveKind How")]
        [TestCase("DoorChanged", "Pos Cell, bool Open")]
        [TestCase("TileChanged", "Pos Cell, Tile NewTile")]
        [TestCase("VisionChanged", "")]
        [TestCase("MoveUsed", "int UserId, string MoveId, Pos? TargetCell, IReadOnlyList<Pos> Area")]
        [TestCase("AttackResolved", "int UserId, int TargetId, string MoveId, bool Hit, bool AlwaysHit, int Damage, int Effectiveness, int HpAfter")]
        [TestCase("HpChanged", "int Id, int Delta, int HpAfter, int MaxHp, HpCause Cause")]
        [TestCase("StatusApplied", "int Id, string StatusId, int Amount, bool Restarted")]
        [TestCase("StatusResisted", "int Id, string StatusId, ResistReason Reason")]
        [TestCase("StatusRemoved", "int Id, string StatusId, RemoveReason Reason")]
        [TestCase("StatusTicked", "int Id, string StatusId")]
        [TestCase("CreatureFainted", "int Id, string SpeciesId, Side Side, Pos Cell, HpCause Cause")]
        [TestCase("CreatureRevived", "int Id, int HpAfter")]
        [TestCase("CreatureRemoved", "int Id, RemovalReason Reason")]
        [TestCase("AiStateChanged", "int Id, WildAiState From, WildAiState To")]
        [TestCase("ExpGained", "int Id, int Amount, int ExpAfter")]
        [TestCase("LeveledUp", "int Id, int Level, int MaxHpDelta")]
        [TestCase("MoveLearned", "int Id, string MoveId, int Slot, string ReplacedMoveId")]
        [TestCase("LearnChoiceRequired", "int Id, string MoveId")]
        [TestCase("LearnSkipped", "int Id, string MoveId, bool AlreadyKnown")]
        [TestCase("Evolved", "int Id, string FromSpeciesId, string ToSpeciesId")]
        [TestCase("RecruitAttempted", "int TargetId, int ChancePct, bool Success, int NewLevel")]
        [TestCase("AllyReleased", "int Id")]
        [TestCase("PartyModeChanged", "PartyMode Mode")]
        [TestCase("FocusChanged", "int? TargetId")]
        [TestCase("ItemPickedUp", "string ItemId, int Count, int LeftOnFloor")]
        [TestCase("ItemPlaced", "Pos Cell, string ItemId, int Count, PlaceReason Reason")]
        [TestCase("ItemUsed", "int UserId, string ItemId, int? TargetId")]
        [TestCase("ItemThrown", "string ItemId, Pos From, IReadOnlyList<Pos> Path, Pos Landing")]
        [TestCase("ItemShattered", "Pos Center, string ItemId, IReadOnlyList<int> AffectedIds")]
        [TestCase("ItemIdentified", "string ItemId, bool ByElimination")]
        [TestCase("ItemChoiceRequired", "string ItemId, IReadOnlyList<ChoiceRef> Candidates")]
        [TestCase("KnotChanged", "int MemberId, string NewKnotId, string OldKnotId")]
        [TestCase("LightChanged", "int Value, LightBand Band, bool Crossed")]
        [TestCase("TrapTriggered", "Pos Cell, string TrapId, int CreatureId")]
        [TestCase("TrapRevealed", "Pos Cell, string TrapId, RevealReason Reason")]
        [TestCase("SecretDoorRevealed", "Pos Cell")]
        [TestCase("MapRevealed", "")]
        [TestCase("AlarmRaised", "Pos Cell, IReadOnlyList<int> AffectedIds")]
        [TestCase("BossPhaseChanged", "int BossId, int Phase, string ElementId")]
        [TestCase("BossDefeated", "int BossId, string SpeciesId")]
        [TestCase("RunEnded", "RunResult Result, string Cause")]
        [TestCase("CommandRejected", "Command Command, RejectReason Reason")]
        [TestCase("AutoStopped", "AutoStopReason Reason")]
        [TestCase("GuideTriggered", "string GuideId")]
        [TestCase("LogLine", "string Text, LogCategory Category")]
        public void IC05_EventClassSurface(string name, string fields)
        {
            Type t = typeof(GameEvent).Assembly.GetType("SpiritDepths.Core.Events." + name + "Event");
            Assert.IsNotNull(t, name + "Event missing");
            Assert.IsTrue(t.IsSealed && t.IsPublic && t.BaseType == typeof(GameEvent), name + "Event must be public sealed : GameEvent");

            var paramTypes = new List<Type> { typeof(GameTime) };
            var names = new List<string>();
            if (fields.Length > 0)
            {
                foreach (string f in fields.Split(new[] { ", " }, StringSplitOptions.None))
                {
                    int space = f.LastIndexOf(' ');
                    Type ft = Types[f.Substring(0, space)];
                    string fn = f.Substring(space + 1);
                    paramTypes.Add(ft);
                    names.Add(fn);
                    PropertyInfo p = t.GetProperty(fn);
                    Assert.IsNotNull(p, name + "." + fn + " missing");
                    Assert.AreEqual(ft, p.PropertyType, name + "." + fn);
                    Assert.IsNull(p.GetSetMethod(true), name + "." + fn + " must be read-only");
                }
            }
            ConstructorInfo ctor = t.GetConstructor(paramTypes.ToArray());
            Assert.IsNotNull(ctor, name + "Event(GameTime, " + fields + ") constructor missing");
            Assert.AreEqual(1, t.GetConstructors().Length, name + "Event has exactly one public constructor");

            // Review C-03: the argument order is the contract (IC-05 "생성자 인자 = 표의 필드 순서").
            // Every argument gets a distinct value and must land in the property of the same position.
            ParameterInfo[] ps = ctor.GetParameters();
            Assert.AreEqual("time", ps[0].Name, name + " first parameter");
            var args = new object[paramTypes.Count];
            args[0] = new GameTime(6);
            for (int i = 1; i < args.Length; i++)
            {
                string camel = char.ToLowerInvariant(names[i - 1][0]) + names[i - 1].Substring(1);
                Assert.AreEqual(camel, ps[i].Name, name + " parameter " + i);
                args[i] = Distinct(paramTypes[i], i);
            }
            var ev = (GameEvent)ctor.Invoke(args);
            Assert.AreEqual(new GameTime(6), ev.Time);
            Assert.AreEqual((EventKind)Enum.Parse(typeof(EventKind), name), ev.Kind);
            for (int i = 1; i < args.Length; i++)
            {
                object actual = t.GetProperty(names[i - 1]).GetValue(ev);
                if (args[i] is System.Collections.IEnumerable list && !(args[i] is string))
                    CollectionAssert.AreEqual(list, (System.Collections.IEnumerable)actual, name + "." + names[i - 1]);
                else
                    Assert.AreEqual(args[i], actual, name + "." + names[i - 1]);
            }
        }

        /// <summary>A value of the type that differs for every argument position i (1-based).</summary>
        private static object Distinct(Type type, int i)
        {
            if (type == typeof(int) || type == typeof(int?)) return 100 + i;
            if (type == typeof(uint)) return (uint)(1000 + i);
            if (type == typeof(bool)) return i % 2 == 1;
            if (type == typeof(string)) return "s" + i;
            if (type == typeof(Pos) || type == typeof(Pos?)) return new Pos(i, 20 + i);
            if (type == typeof(IReadOnlyList<Pos>)) return new List<Pos> { new Pos(i, 40 + i) };
            if (type == typeof(IReadOnlyList<int>)) return new List<int> { 200 + i };
            if (type == typeof(IReadOnlyList<ChoiceRef>)) return new List<ChoiceRef> { ChoiceRef.Creature(300 + i) };
            if (type == typeof(Command)) return Command.Focus(400 + i);
            if (type.IsEnum)
            {
                Array values = Enum.GetValues(type);
                return values.GetValue(i % values.Length);
            }
            throw new ArgumentException("no distinct value for " + type);
        }

        [Test]
        public void IC05_EventKindFollowsTableOrder()
        {
            string[] order =
            {
                "RunStarted",
                "FloorEntered",
                "CreatureSpawned",
                "CreatureMoved",
                "DoorChanged",
                "TileChanged",
                "VisionChanged",
                "MoveUsed",
                "AttackResolved",
                "HpChanged",
                "StatusApplied",
                "StatusResisted",
                "StatusRemoved",
                "StatusTicked",
                "CreatureFainted",
                "CreatureRevived",
                "CreatureRemoved",
                "AiStateChanged",
                "ExpGained",
                "LeveledUp",
                "MoveLearned",
                "LearnChoiceRequired",
                "LearnSkipped",
                "Evolved",
                "RecruitAttempted",
                "AllyReleased",
                "PartyModeChanged",
                "FocusChanged",
                "ItemPickedUp",
                "ItemPlaced",
                "ItemUsed",
                "ItemThrown",
                "ItemShattered",
                "ItemIdentified",
                "ItemChoiceRequired",
                "KnotChanged",
                "LightChanged",
                "TrapTriggered",
                "TrapRevealed",
                "SecretDoorRevealed",
                "MapRevealed",
                "AlarmRaised",
                "BossPhaseChanged",
                "BossDefeated",
                "RunEnded",
                "CommandRejected",
                "AutoStopped",
                "GuideTriggered",
                "LogLine",
            };
            CollectionAssert.AreEqual(order, Enum.GetNames(typeof(EventKind)));
            int eventClasses = 0;
            foreach (Type t in typeof(GameEvent).Assembly.GetTypes())
            {
                if (t.IsSubclassOf(typeof(GameEvent))) eventClasses++;
            }
            Assert.AreEqual(order.Length, eventClasses, "every GameEvent subclass is in the IC-05 table");
        }

        [Test]
        public void IC05_EventValuesAndListCopies()
        {
            var area = new List<Pos> { new Pos(1, 2), new Pos(2, 2) };
            var used = new MoveUsedEvent(GameTime.FromTurns(3), 7, "geyser", new Pos(4, 2), area);
            area.Add(new Pos(9, 9));
            Assert.AreEqual(2, used.Area.Count, "list fields are copies");
            Assert.AreEqual(new Pos(4, 2), used.TargetCell);
            Assert.AreEqual(EventKind.MoveUsed, used.Kind);
            Assert.AreEqual(0, new ItemShatteredEvent(GameTime.Zero, new Pos(0, 0), "dew_heal", null).AffectedIds.Count);

            var hit = new AttackResolvedEvent(GameTime.FromTurns(1), 1, 2, "bump", true, false, 6, 100, 10);
            Assert.AreEqual(6, hit.Damage);
            Assert.AreEqual(10, hit.HpAfter);
            var rejected = new CommandRejectedEvent(GameTime.Zero, Command.Move(Dir.E), RejectReason.Blocked);
            Assert.AreEqual(CommandKind.Move, rejected.Command.Kind);
            Assert.AreEqual(RejectReason.Blocked, rejected.Reason);
            Assert.IsNull(new FocusChangedEvent(GameTime.Zero, null).TargetId);
        }

        [Test]
        public void IC05_AuxiliaryEnums()
        {
            CollectionAssert.AreEqual(new[] { "Hero", "Ally", "Wild" }, Enum.GetNames(typeof(Side)));
            CollectionAssert.AreEqual(new[] { "Sleeping", "Wandering", "Hunting", "Investigating", "Fleeing" }, Enum.GetNames(typeof(WildAiState)));
            CollectionAssert.AreEqual(new[] { "None", "Victory", "Defeat", "Abandon" }, Enum.GetNames(typeof(RunResult)));
            CollectionAssert.AreEqual(new[] { "Combat", "Status", "Growth", "Party", "Item", "Trap", "Floor", "Boss", "System", "Reject" }, Enum.GetNames(typeof(LogCategory)));
            CollectionAssert.AreEqual(new[] { "Step", "Swap", "Teleport", "Place" }, Enum.GetNames(typeof(MoveKind)));
            CollectionAssert.AreEqual(new[] { "Expired", "Water", "Soaked", "Damage", "Item", "Shrine", "Revive", "Recruit", "Phase" }, Enum.GetNames(typeof(RemoveReason)));
            CollectionAssert.AreEqual(new[] { "Fainted", "Released", "SummonDispelled" }, Enum.GetNames(typeof(RemovalReason)));
            CollectionAssert.AreEqual(new[] { "Drop", "Loot", "KnotFall", "Reward", "Thrown", "BagOverflow" }, Enum.GetNames(typeof(PlaceReason)));
            CollectionAssert.AreEqual(new[] { "Normal", "Dim", "Out" }, Enum.GetNames(typeof(LightBand)));
            CollectionAssert.AreEqual(new[] { "Manual", "Search", "Trigger" }, Enum.GetNames(typeof(RevealReason)));
            CollectionAssert.AreEqual(new[] { "Immune", "DazeImmune", "Weaker" }, Enum.GetNames(typeof(ResistReason)));
            // Review L-01: Recruit appended (R-015 step 3 changes HP on recruitment).
            CollectionAssert.AreEqual(new[]
            {
                "Attack", "Burn", "Regrowth", "Trap", "Light", "NaturalRegen", "Heal", "Drain", "LevelUp", "Evolve", "Revive", "Shrine", "Dew", "Recruit",
            }, Enum.GetNames(typeof(HpCause)));
            Assert.AreEqual(1, (int)AutoStopReason.NewWildSeen);
            Assert.AreEqual(2, (int)AutoStopReason.WildAdjacent);
            Assert.AreEqual(3, (int)AutoStopReason.PartyHurt);
            Assert.AreEqual(4, (int)AutoStopReason.LightBand);
            Assert.AreEqual(5, (int)AutoStopReason.GrowthOrChoice);
            Assert.AreEqual(6, (int)AutoStopReason.TrapEvent);
            Assert.AreEqual(7, (int)AutoStopReason.NoStep);
            Assert.IsTrue(Enum.IsDefined(typeof(AutoStopReason), "Arrived"));
            Assert.IsTrue(Enum.IsDefined(typeof(AutoStopReason), "RestFull"));
            Assert.IsTrue(Enum.IsDefined(typeof(AutoStopReason), "RestLimit"));
            Assert.IsTrue(Enum.IsDefined(typeof(AutoStopReason), "Interrupted"));
            Assert.AreEqual(12, (int)AutoStopReason.TargetLost, "IC-19b (SPIRITDEPTHS-059)");
            Assert.AreEqual(13, (int)AutoStopReason.AwakeWild, "IC-19b (SPIRITDEPTHS-059)");
            Assert.AreEqual(11, (int)AutoStopReason.Interrupted, "8..11 unchanged by the IC-19b additions");
        }
    }
}
