using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Board;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// SPIRITDEPTHS-064 P-38 (PRESENTATION §9.2, every row) and P-62 UI sounds. The table rows go through <see cref="SfxTable.For"/>, the
    /// one path the playback (ClipSounds) uses, with a context where everything was seen and one where nothing was: V rows of a wild /
    /// an unseen cell fall silent, H / A / U rows do not (§1.6). Played scenes check the footsteps, dews, windows and buttons.
    /// </summary>
    public class SfxCatalogueTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private const int Hero = 1, Ally = 2, Wild = 3, Boss = 4;

        /// <summary>The wild's cell: in sight of the hero (seen) or 14 cells away, beyond the sight radius (unseen).</summary>
        private static Pos WildCell(bool seen) => new Pos(seen ? 6 : 16, 3);

        /// <summary>A known 20×5 room: hero (1) at (2,3), ally (2) at (3,3), a hunting wild (3) at <see cref="WildCell"/>, a sleeping boss
        /// (4) at (8,1); tall grass (4,2), water (5,2), floor elsewhere (<see cref="Terrain"/> adds ash (6,2) and short grass (7,2)).</summary>
        private static Func<ContentDb, ScenarioBuilder> TableScenario(bool wildSeen)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(20, 5);
                b.Grass((4, 2));
                b.Water((5, 2));
                b.Hero("sparknut", 5, 2, 3);
                b.Put("clodpup", 3, Side.Ally, 3, 3);
                Pos wild = WildCell(wildSeen);
                b.Put("clodpup", 3, Side.Wild, wild.X, wild.Y).Moves().Ai(WildAiState.Hunting).Next(100);
                b.Put("moundmother", 8, Side.Wild, 8, 1).Ai(WildAiState.Sleeping).Next(100);
                return b;
            };
        }

        /// <summary>The tiles the builder has no call for: ash (6,2) and short grass (7,2).</summary>
        private static void Terrain(World w)
        {
            w.Floor.Grid.SetTile(new Pos(6, 2), Tile.Ash);
            w.Floor.Grid.SetTile(new Pos(7, 2), Tile.ShortGrass);
        }

        private static World TableWorld(out ContentDb db)
        {
            db = AppRig.Db(AppRig.Boot());
            World w = TableScenario(true)(db).Build().World;
            Terrain(w);
            return w;
        }

        private sealed class Row
        {
            public string No;
            public GameEvent Event;
            public string[] Seen;
            /// <summary>null = the same as <see cref="Seen"/> (H / A / U rows and party subjects).</summary>
            public string[] Unseen;
        }

        private static Row R(string no, GameEvent e, string[] seen, string[] unseen = null) => new Row { No = no, Event = e, Seen = seen, Unseen = unseen };

        private static string[] Silent => Array.Empty<string>();

        private static string[] S(params string[] ids) => ids;

        private static List<Row> Table(World w, bool wildSeen = true)
        {
            GameTime t = w.Now;
            Pos wildCell = WildCell(wildSeen);
            var rows = new List<Row>
            {
                R("1", new RunStartedEvent(t, 1, "sparknut"), Silent),
                R("2", new FloorEnteredEvent(t, 1, w.Floor.RegionId, false, new Pos(2, 3)), S("sfx_descend_deep")),
                R("2b", new FloorEnteredEvent(t, 2, w.Floor.RegionId, false, new Pos(2, 3)), S("sfx_stairs")),
                R("3", new CreatureSpawnedEvent(t, Wild, "clodpup", Side.Wild, wildCell, SpawnReason.Respawn), S("sfx_spawn"), Silent),
                R("3b", new CreatureSpawnedEvent(t, Wild, "clodpup", Side.Wild, wildCell, SpawnReason.Summon), S("sfx_summon"), Silent),
                R("4", new CreatureMovedEvent(t, Hero, new Pos(2, 3), new Pos(1, 3), MoveKind.Step), S("sfx_step")),
                R("4b", new CreatureMovedEvent(t, Hero, new Pos(3, 3), new Pos(4, 2), MoveKind.Step), S("sfx_step_trample")),
                R("4c", new CreatureMovedEvent(t, Hero, new Pos(4, 3), new Pos(5, 2), MoveKind.Step), S("sfx_step_water")),
                R("4d", new CreatureMovedEvent(t, Hero, new Pos(5, 3), new Pos(6, 2), MoveKind.Step), S("sfx_step_ash")),
                R("4e", new CreatureMovedEvent(t, Hero, new Pos(6, 3), new Pos(7, 2), MoveKind.Step), S("sfx_step_grass")),
                R("4f", new CreatureMovedEvent(t, Hero, new Pos(2, 3), new Pos(3, 3), MoveKind.Swap), S("sfx_swap")),
                R("4g", new CreatureMovedEvent(t, Ally, new Pos(3, 3), new Pos(3, 4), MoveKind.Step), Silent),
                R("4h", new CreatureMovedEvent(t, Wild, wildCell, new Pos(wildCell.X + 1, 3), MoveKind.Teleport), S("sfx_teleport"), Silent),
                R("4i", new CreatureMovedEvent(t, Ally, new Pos(3, 3), new Pos(3, 4), MoveKind.Place), Silent),
                R("5", new DoorChangedEvent(t, wildCell, true), S("sfx_door_open"), Silent),
                R("5b", new DoorChangedEvent(t, wildCell, false), S("sfx_door_close"), Silent),
                R("6", new TileChangedEvent(t, wildCell, Tile.SpringDry), S("sfx_spring"), Silent),
                R("6b", new TileChangedEvent(t, wildCell, Tile.StairsDown), S("sfx_stairs_appear"), Silent),
                R("6c", new TileChangedEvent(t, wildCell, Tile.ShortGrass), Silent),
                R("7", new VisionChangedEvent(t), Silent),
                R("8", new MoveUsedEvent(t, Wild, "cinder_nip", null, null), S("sfx_swing"), Silent),
                R("8b", new MoveUsedEvent(t, Wild, "spark_flick", wildCell, null), S("sfx_cast_fire"), Silent),
                R("8c", new MoveUsedEvent(t, Wild, "splash_shot", wildCell, null), S("sfx_cast_water"), Silent),
                R("8d", new MoveUsedEvent(t, Wild, "frost_flick", wildCell, null), S("sfx_cast_ice"), Silent),
                R("8e", new MoveUsedEvent(t, Wild, "mud_toss", wildCell, null), S("sfx_cast_earth"), Silent),
                R("8f", new MoveUsedEvent(t, Wild, "zap_shot", wildCell, null), S("sfx_cast_electric"), Silent),
                R("9", new AttackResolvedEvent(t, Wild, Wild, "tackle", false, false, 0, 100, 10), S("sfx_miss"), Silent),
                R("9b", new AttackResolvedEvent(t, Wild, Wild, "tackle", true, false, 0, 100, 10), S("sfx_block"), Silent),
                R("9c", new AttackResolvedEvent(t, Wild, Wild, "tackle", true, false, 5, 150, 10), S("sfx_hit_strong"), Silent),
                R("9d", new AttackResolvedEvent(t, Wild, Wild, "tackle", true, false, 5, 50, 10), S("sfx_hit_weak"), Silent),
                R("9e", new AttackResolvedEvent(t, Wild, Wild, "tackle", true, false, 5, 100, 10), S("sfx_hit"), Silent),
                R("10", new HpChangedEvent(t, Wild, -3, 7, 10, HpCause.Burn), S("sfx_dot"), Silent),
                R("10b", new HpChangedEvent(t, Wild, 3, 10, 10, HpCause.Heal), S("sfx_heal"), Silent),
                R("10c", new HpChangedEvent(t, Wild, -3, 7, 10, HpCause.Trap), Silent),
                R("10d", new HpChangedEvent(t, Wild, 3, 10, 10, HpCause.Regrowth), Silent),
                R("10e", new HpChangedEvent(t, Ally, -3, 7, 10, HpCause.Light), S("sfx_dot")),
                R("11", new StatusAppliedEvent(t, Wild, "burn", 3, false), S("sfx_status_burn"), Silent),
                R("11b", new StatusAppliedEvent(t, Wild, "icebound", 3, false), S("sfx_status_ice"), Silent),
                R("11c", new StatusAppliedEvent(t, Wild, "soaked", 3, false), S("sfx_status_soak"), Silent),
                R("11d", new StatusAppliedEvent(t, Wild, "asleep", 3, false), S("sfx_status_sleep"), Silent),
                R("11e", new StatusAppliedEvent(t, Wild, "dazed", 3, false), S("sfx_status_bad"), Silent),
                R("11f", new StatusAppliedEvent(t, Wild, "empowered", 3, false), S("sfx_status_good"), Silent),
                R("12", new StatusResistedEvent(t, Wild, "burn", ResistReason.Immune), S("sfx_resist"), Silent),
                R("12b", new StatusResistedEvent(t, Wild, "asleep", ResistReason.Weaker), Silent),
                R("13", new StatusRemovedEvent(t, Ally, "burn", RemoveReason.Expired), S("sfx_status_off")),
                R("13b", new StatusRemovedEvent(t, Wild, "burn", RemoveReason.Expired), Silent),
                R("14", new StatusTickedEvent(t, Wild, "burn"), Silent),
                R("15", new CreatureFaintedEvent(t, Wild, "clodpup", Side.Wild, wildCell, HpCause.Attack), S("sfx_faint"), Silent),
                R("16", new CreatureRevivedEvent(t, Wild, 5), S("sfx_revive"), Silent),
                R("17", new CreatureRemovedEvent(t, Wild, RemovalReason.SummonDispelled), S("sfx_dispel"), Silent),
                R("17b", new CreatureRemovedEvent(t, Wild, RemovalReason.Fainted), Silent),
                R("18", new AiStateChangedEvent(t, Wild, WildAiState.Wandering, WildAiState.Hunting), S("sfx_alert"), Silent),
                R("18b", new AiStateChangedEvent(t, Wild, WildAiState.Hunting, WildAiState.Investigating), Silent),
                R("18c", new AiStateChangedEvent(t, Boss, WildAiState.Sleeping, WildAiState.Hunting), S("sfx_boss_roar")),
                R("19", new ExpGainedEvent(t, Hero, 5, 50), Silent),
                R("20", new LeveledUpEvent(t, Ally, 4, 3), S("sfx_level_up")),
                R("21", new MoveLearnedEvent(t, Hero, "cinder_nip", 2, null), S("sfx_learn")),
                R("22", new LearnChoiceRequiredEvent(t, Hero, "cinder_nip"), Silent),   // the window's sfx_ui_open (P-62)
                R("23", new LearnSkippedEvent(t, Hero, "cinder_nip", false), Silent),
                R("24", new EvolvedEvent(t, Hero, "sparknut", "hearthtail"), S("sfx_evolve")),
                R("25", new RecruitAttemptedEvent(t, Wild, 30, true, 3), S("sfx_recruit_ok")),
                R("25b", new RecruitAttemptedEvent(t, Wild, 30, false, 3), S("sfx_recruit_fail")),
                R("26", new AllyReleasedEvent(t, Ally), S("sfx_release")),
                R("27", new PartyModeChangedEvent(t, PartyMode.Hold), S("sfx_ui_soft")),
                R("28", new FocusChangedEvent(t, Wild), S("sfx_ui_soft")),
                R("29", new ItemPickedUpEvent(t, "glow_fruit", 1, 0), S("sfx_pickup")),
                R("30", new ItemPlacedEvent(t, wildCell, "glow_fruit", 1, PlaceReason.Loot), S("sfx_item_land"), Silent),
                R("30b", new ItemPlacedEvent(t, wildCell, "glow_fruit", 1, PlaceReason.Thrown), Silent),
                R("31", new ItemUsedEvent(t, Hero, "glow_fruit", null), S("sfx_use_fruit")),
                R("31b", new ItemUsedEvent(t, Hero, "dew_heal", null), S("sfx_use_dew")),
                R("31c", new ItemUsedEvent(t, Hero, "charm_map", null), S("sfx_use_charm")),
                R("31d", new ItemUsedEvent(t, Hero, "bond_ribbon", Wild), Silent),
                R("32", new ItemThrownEvent(t, "glow_fruit", new Pos(2, 3), new[] { new Pos(3, 3), new Pos(4, 3) }, new Pos(4, 3)),
                    S("sfx_throw", "sfx_item_land")),
                R("33", new ItemShatteredEvent(t, wildCell, "dew_heal", new int[0]), S("sfx_shatter"), Silent),
                R("34", new ItemIdentifiedEvent(t, "dew_heal", false), S("sfx_identify")),
                R("35", new ItemChoiceRequiredEvent(t, "charm_temper", new ChoiceRef[0]), Silent),   // the window's sfx_ui_open (P-62)
                R("36", new KnotChangedEvent(t, Ally, "sturdy_knot", null), S("sfx_knot")),
                R("37", new LightChangedEvent(t, 30, LightBand.Dim, true), S("sfx_light_dim")),
                R("37b", new LightChangedEvent(t, 0, LightBand.Out, true), S("sfx_light_out")),
                R("37c", new LightChangedEvent(t, 60, LightBand.Normal, true), S("sfx_light_up")),
                R("37d", new LightChangedEvent(t, 59, LightBand.Normal, false), Silent),
                R("38", new TrapTriggeredEvent(t, wildCell, "trap_spike", Wild), S("sfx_trap"), Silent),
                R("39", new TrapRevealedEvent(t, wildCell, "trap_spike", RevealReason.Search), S("sfx_secret"), Silent),
                R("39b", new TrapRevealedEvent(t, wildCell, "trap_spike", RevealReason.Trigger), Silent),
                R("40", new SecretDoorRevealedEvent(t, wildCell), S("sfx_secret"), Silent),
                R("41", new MapRevealedEvent(t), S("sfx_map_reveal")),
                R("42", new AlarmRaisedEvent(t, wildCell, new[] { Wild }), S("sfx_alarm")),
                R("43", new BossPhaseChangedEvent(t, Boss, 2, "earth"), S("sfx_boss_phase")),
                R("44", new BossDefeatedEvent(t, Boss, "moundmother"), S("sfx_boss_slain")),
                R("45", new RunEndedEvent(t, RunResult.Defeat, "x"), Silent),   // the defeat stage's sfx_run_lost (P-23)
                R("46", new CommandRejectedEvent(t, Command.Wait(), RejectReason.RunEnded), S("sfx_reject")),
                R("47", new AutoStoppedEvent(t, AutoStopReason.NewWildSeen), Silent),
                R("48", new GuideTriggeredEvent(t, "guide_x"), S("sfx_ui_toast")),
                R("49", new LogLineEvent(t, "x", LogCategory.Combat), Silent),
            };
            return rows;
        }

        private static string[] Ids(IReadOnlyList<SfxCue> cues)
        {
            var ids = new string[cues.Count];
            for (int i = 0; i < cues.Count; i++) ids[i] = cues[i].Id;
            return ids;
        }

        /// <summary>Rows whose sound is played by its host, not by the step's clips (checked there): 2 / 2b the floor card
        /// (TransitionDirector — <see cref="P38_BossFloorSoundsAndOneGuideToast"/>, FloorCardTests), 22 / 35 the choice windows
        /// (<see cref="P62_ChoiceWindowOpenSound"/>, <see cref="P62_ItemChoiceWindowOpenSound"/>), 45 the defeat stage (StageTests).</summary>
        private static bool IsHostRow(string no) => no == "2" || no == "2b" || no == "22" || no == "35" || no == "45";

        /// <summary>A step result holding <paramref name="events"/> (accepted, awaiting a command). The constructor is Core-internal;
        /// the played table needs one step per row.</summary>
        private static StepResult Step(params GameEvent[] events)
        {
            ConstructorInfo ctor = typeof(StepResult).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(bool), typeof(RejectReason), typeof(IEnumerable<GameEvent>), typeof(SessionState), typeof(AutoStopReason?) }, null);
            Assert.IsNotNull(ctor, "premise: StepResult(bool, RejectReason, IEnumerable<GameEvent>, SessionState, AutoStopReason?)");
            return (StepResult)ctor.Invoke(new object[] { true, RejectReason.None, events, SessionState.AwaitingCommand, null });
        }

        /// <summary>
        /// P-38 AC-01 / task AC 2: every §9.2 row (49, variants lettered) played as a step through the app — EventPlayer → ClipPlanner
        /// → ClipSounds → SoundBoard — requests exactly the table's ids; with the wild out of sight the V rows of the wild / its cell
        /// request nothing and the H / A / U rows (and party subjects) keep theirs. Silent rows request nothing. The host rows
        /// (<see cref="IsHostRow"/>) are checked with their hosts. The presentation changes no rule state.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void P38_AC01_EveryRowIsPlayed(bool wildSeen)
        {
            FxRig rig = FxRig.Start(TableScenario(wildSeen));
            World w = rig.Session.World;
            Terrain(w);
            Pos wildCell = WildCell(wildSeen);
            Assert.AreEqual(wildSeen, rig.Board.IsCreatureShown(Wild), "premise: the wild is " + (wildSeen ? "" : "not ") + "shown");
            Assert.AreEqual(wildSeen, w.IsPartyVisible(wildCell), "premise: its cell is " + (wildSeen ? "" : "not ") + "seen");
            Assert.IsTrue(rig.Board.IsCreatureShown(Ally) && rig.Board.IsCreatureShown(Boss), "premise: the ally and the boss are shown");
            rig.Settle();
            for (int i = 0; i < 20; i++) rig.Frame(0.05f);
            string before = rig.Session.Fingerprint();
            var wrong = new List<string>();
            int played = 0;
            foreach (Row row in Table(w, wildSeen))
            {
                if (IsHostRow(row.No)) continue;
                int req0 = rig.Sound.Requests.Count;
                rig.Player.Enqueue(Step(row.Event));
                rig.Frame(0f);
                rig.Settle();
                for (int i = 0; i < 30; i++) rig.Frame(0.05f);   // delayed cues (the 0.27 s landing, …)
                var got = new List<string>();
                for (int i = req0; i < rig.Sound.Requests.Count; i++) got.Add(rig.Sound.Requests[i].Id);
                string[] want = wildSeen ? row.Seen : row.Unseen ?? row.Seen;
                if (string.Join(",", want) != string.Join(",", got))
                    wrong.Add("row " + row.No + ": want [" + string.Join(",", want) + "] got [" + string.Join(",", got) + "]");
                played++;
            }
            CollectionAssert.IsEmpty(wrong, string.Join("\n", wrong));
            Assert.Greater(played, 80, "premise: the rows were played");
            Assert.AreEqual(before, rig.Session.Fingerprint(), "playing the rows changed no rule state");
        }

        /// <summary>SfxTable unit check of every §9.2 row (49, variants lettered): the table's ids with everything seen; with nothing
        /// seen the V rows of a wild / an unseen cell are silent and the H / A / U rows (and party subjects) keep theirs.</summary>
        [Test]
        public void SfxTable_EveryRowOfTheTable()
        {
            World w = TableWorld(out _);
            var seen = new SfxContext { HeroId = Hero, CreatureShown = _ => true, CellShown = _ => true };
            var unseen = new SfxContext { HeroId = Hero, CreatureShown = id => id == Hero || id == Ally, CellShown = _ => false };
            var numbers = new HashSet<string>();
            foreach (Row row in Table(w))
            {
                numbers.Add(row.No.TrimEnd('b', 'c', 'd', 'e', 'f', 'g', 'h', 'i'));
                CollectionAssert.AreEqual(row.Seen, Ids(SfxTable.For(row.Event, w, seen)), "row " + row.No + " seen");
                CollectionAssert.AreEqual(row.Unseen ?? row.Seen, Ids(SfxTable.For(row.Event, w, unseen)), "row " + row.No + " unseen");
            }
            Assert.AreEqual(49, numbers.Count, "all 49 rows");
        }

        /// <summary>P-38 / task AC: every catalogue id that belongs to a Core event (§9.3 minus the UI, search, warning and stage sounds
        /// that §9.2 lists as "이벤트가 아닌 소리" or plays elsewhere) is produced by some row.</summary>
        [Test]
        public void P38_EveryEventIdOfTheCatalogueIsMapped()
        {
            World w = TableWorld(out _);
            var seen = new SfxContext { HeroId = Hero, CreatureShown = _ => true, CellShown = _ => true };
            var made = new HashSet<string>();
            foreach (Row row in Table(w))
            {
                foreach (SfxCue c in SfxTable.For(row.Event, w, seen)) made.Add(c.Id);
            }
            // the remaining status sounds and the hero's warning come from the same rows with other values
            foreach (string s in new[] { "slowed", "scared", "guarded", "hasted", "regrowth" })
            {
                foreach (SfxCue c in SfxTable.For(new StatusAppliedEvent(w.Now, Wild, s, 3, false), w, seen)) made.Add(c.Id);
            }
            foreach (SfxCue c in SfxTable.For(new HpChangedEvent(w.Now, Hero, -20, 4, 24, HpCause.Attack), w, seen)) made.Add(c.Id);
            foreach (SfxCue c in SfxTable.For(new HpChangedEvent(w.Now, Hero, -12, 12, 24, HpCause.Attack), w, seen)) made.Add(c.Id);
            var notEvents = new HashSet<string>
            {
                "sfx_search", "sfx_run_lost", "sfx_ui_click", "sfx_ui_open", "sfx_ui_close", "sfx_ui_select", "sfx_ui_confirm", "sfx_ui_ready",
            };
            var missing = new List<string>();
            foreach (string id in MediaValidator.SfxCatalogue)
            {
                if (!notEvents.Contains(id) && !made.Contains(id)) missing.Add(id);
            }
            CollectionAssert.IsEmpty(missing, "catalogue ids no event row plays");
            foreach (string id in made) CollectionAssert.Contains(MediaValidator.SfxCatalogue, id, "a row's id is in the catalogue");
        }

        /// <summary>§9.2 rows 11 / 34: a restarted status and an item known by elimination sound at × 0.6.</summary>
        [Test]
        public void P38_RestartedAndEliminationAreQuieter()
        {
            World w = TableWorld(out _);
            var seen = new SfxContext { HeroId = Hero, CreatureShown = _ => true, CellShown = _ => true };
            Assert.AreEqual(0.6f, SfxTable.For(new StatusAppliedEvent(w.Now, Wild, "burn", 3, true), w, seen)[0].VolumeScale, 1e-4f);
            Assert.AreEqual(0.6f, SfxTable.For(new ItemIdentifiedEvent(w.Now, "dew_heal", true), w, seen)[0].VolumeScale, 1e-4f);
        }

        /// <summary>P-38 AC-02: the hero walking into water → sfx_step_water; onto short grass (trampled before) → sfx_step_grass.</summary>
        [Test]
        public void P38_AC02_FootstepsByTerrain()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Water((3, 3));
                b.Grass((2, 2));
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.D);
            rig.Settle();
            Assert.AreEqual(1, rig.RequestsOf("sfx_step_water", req0), "water");
            rig.Press(GameKey.A);
            rig.Settle();
            int req1 = rig.Sound.Requests.Count;
            rig.Press(GameKey.W);
            rig.Settle();
            Assert.AreEqual(1, rig.RequestsOf("sfx_step_trample", req1), "premise: the tall grass is trampled");
            rig.Press(GameKey.S);
            rig.Settle();
            int req2 = rig.Sound.Requests.Count;
            rig.Press(GameKey.W);
            rig.Settle();
            Assert.AreEqual(1, rig.RequestsOf("sfx_step_grass", req2), "short grass");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-38 AC-03: two unidentified dews of different colours drunk → the same sfx_use_dew each time.</summary>
        [Test]
        public void P38_AC03_DewsSoundByCategory()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Bag("dew_sturdy", 1).Bag("dew_haste", 1);
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            Assert.IsFalse(rig.Session.World.Identify.IsIdentified("dew_sturdy") || rig.Session.World.Identify.IsIdentified("dew_haste"), "premise: unknown");
            int req0 = rig.Sound.Requests.Count;
            int hero = rig.Session.World.Hero.Id;
            StepResult first = rig.Submit(Command.UseItem(0, TargetRef.Creature(hero)));
            rig.Settle();
            StepResult second = rig.Submit(Command.UseItem(1, TargetRef.Creature(hero)));   // slots do not shift
            rig.Settle();
            var drunk = new List<string>();
            foreach (StepResult r in new[] { first, second })
            {
                foreach (GameEvent e in r.Events)
                {
                    if (e is ItemUsedEvent u) drunk.Add(u.ItemId);
                    if (e is CommandRejectedEvent x) drunk.Add("rejected " + x.Reason);
                }
            }
            CollectionAssert.AreEquivalent(new[] { "dew_sturdy", "dew_haste" }, drunk, "premise: both dews drunk");
            Assert.AreEqual(2, rig.RequestsOf("sfx_use_dew", req0), "the same sound twice");
            rig.AssertRulesUnchanged();
        }

        /// <summary>§9.2 row 22 / P-62: a learn choice opens its window with one sfx_ui_open (GameApp's window sounds).</summary>
        [Test]
        public void P62_ChoiceWindowOpenSound()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 4, 2, 3).Moves("spark_flick", "cinder_nip", "bump");
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Settle();
            rig.Frame(1f);
            int hero = rig.Session.World.Hero.Id;
            int req0 = rig.Sound.Requests.Count;
            StepResult r = rig.Outside(s => s.Testing.GiveExp(hero, 60));
            Assert.IsNotNull(FxRig.First<LearnChoiceRequiredEvent>(r), "premise: a learn choice");
            rig.Settle();
            for (int i = 0; i < 20; i++) rig.Frame(0.05f);
            Assert.IsTrue(rig.App.Services.Windows.Get(WindowId.LearnChoice).IsOpen, "premise: the window is open");
            Assert.AreEqual(1, rig.RequestsOf(UiSounds.Open, req0), "one sfx_ui_open");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>§9.2 row 35 / P-62: an item choice (a temper charm: which party member) opens its window with one sfx_ui_open.</summary>
        [Test]
        public void P62_ItemChoiceWindowOpenSound()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Bag("charm_temper", 1);
                b.Hero("sparknut", 4, 2, 3);
                b.Put("clodpup", 3, Side.Ally, 3, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Settle();
            int req0 = rig.Sound.Requests.Count;
            StepResult r = rig.Submit(Command.UseItem(0, TargetRef.None));
            Assert.IsNotNull(FxRig.First<ItemChoiceRequiredEvent>(r), "premise: an item choice");
            rig.Settle();
            for (int i = 0; i < 20; i++) rig.Frame(0.05f);
            Assert.IsTrue(rig.App.Services.Windows.Get(WindowId.ItemChoice).IsOpen, "premise: the window is open");
            Assert.AreEqual(1, rig.RequestsOf(UiSounds.Open, req0), "one sfx_ui_open");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Review 064 F-2 / §9.2 rows 2 and 48: guides on, the hero descends 4 → 5 (the boss floor). The floor card plays sfx_stairs and
        /// sfx_descend_deep once each, and the step's G11 guide (appended after FloorEntered) requests sfx_ui_toast exactly once — it is
        /// not lost in the floor's stage clip.
        /// </summary>
        [Test]
        public void P38_BossFloorSoundsAndOneGuideToast()
        {
            FxRig rig = FxRig.Start(SpiritDepths.Tests.PlayMode.Screens.Wp3Rig.OnStairs(4));
            Assert.IsTrue(rig.App.Services.Host.Profile.GuidesEnabled, "premise: guides on");
            rig.Settle();
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.Enter);
            StepResult r = rig.Session.LastResult;
            Assert.IsNotNull(FxRig.First<FloorEnteredEvent>(r, e => e.IsBoss), "premise: the boss floor");
            Assert.IsNotNull(FxRig.First<GuideTriggeredEvent>(r), "premise: a guide in the same step");
            for (int i = 0; i < 300; i++) rig.Frame(1f / 60f);   // the boss card (2.20 s) and the toast
            rig.Settle();
            Assert.AreEqual(1, rig.RequestsOf("sfx_stairs", req0), "sfx_stairs once");
            Assert.AreEqual(1, rig.RequestsOf("sfx_descend_deep", req0), "sfx_descend_deep once");
            Assert.AreEqual(1, rig.RequestsOf("sfx_ui_toast", req0), "the guide's toast once");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-62 AC-01: each HUD button pressed once requests its rule's sound once (bar buttons and the log: click; move slots:
        /// soft).</summary>
        [Test]
        public void P62_AC01_HudButtons()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3).Moves("hearth_glow");
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Settle();
            var buttons = new[]
            {
                (UiNames.HudBtnWait, UiSounds.Click), (UiNames.HudBtnSearch, UiSounds.Click), (UiNames.HudBtnBag, UiSounds.Click),
                (UiNames.HudBtnMenu, UiSounds.Click), (UiNames.HudLog, UiSounds.Click), (UiNames.HudMove(1), UiSounds.Soft),
                (UiNames.HudBtnRest, UiSounds.Click),
            };
            foreach ((string name, string sound) in buttons)
            {
                rig.Settle();
                for (int i = 0; i < 10; i++) rig.Frame(0.05f);
                for (int k = 0; k < 3 && rig.App.Services.Windows.AnyModalOpen; k++)   // a window the last press opened (bag, menu, log, a guide)
                {
                    rig.App.ProcessFrame(InputFrame.Key(GameKey.Escape), 0.05f);
                    rig.Frame(0.05f);
                }
                Assert.IsNotNull(rig.App.Services.Ui.Find(name), "premise: " + name + " is on the HUD");
                int req0 = rig.Sound.Requests.Count;
                Assert.IsTrue(rig.Click(name), "premise: " + name + " ran; open " + OpenWindows(rig));
                Assert.AreEqual(1, rig.RequestsOf(sound, req0), name + " → " + sound);
                rig.Frame(0f);
            }
            for (int k = 0; k < 3 && rig.App.Services.Windows.AnyModalOpen; k++)
            {
                rig.App.ProcessFrame(InputFrame.Key(GameKey.Escape), 0.05f);
                rig.Frame(0.05f);
            }
            rig.Settle();
            Assert.GreaterOrEqual(rig.Issued.Count, 3, "premise: the wait, search and move commands were recorded");
            rig.AssertRulesUnchanged();
        }

        private static string OpenWindows(FxRig rig)
        {
            string open = "";
            foreach (WindowId id in Enum.GetValues(typeof(WindowId)))
            {
                IWindow win = rig.App.Services.Windows.Get(id);
                if (win != null && win.IsOpen) open += id + " ";
            }
            return open;
        }

        /// <summary>P-62 AC-02: opening and closing the bag → one sfx_ui_open, one sfx_ui_close.</summary>
        [Test]
        public void P62_AC02_BagOpenClose()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Settle();
            int req0 = rig.Sound.Requests.Count;
            rig.App.ProcessFrame(InputFrame.Key(GameKey.I), 0.05f);
            Assert.IsTrue(rig.App.Services.Windows.Get(WindowId.Bag).IsOpen, "premise: the bag opened");
            Assert.AreEqual(1, rig.RequestsOf(UiSounds.Open, req0), "one open");
            rig.Frame(0.05f);
            rig.App.ProcessFrame(InputFrame.Key(GameKey.Escape), 0.05f);
            Assert.IsFalse(rig.App.Services.Windows.Get(WindowId.Bag).IsOpen, "premise: the bag closed");
            rig.Frame(0.05f);
            Assert.AreEqual(1, rig.RequestsOf(UiSounds.Open, req0), "still one open");
            Assert.AreEqual(1, rig.RequestsOf(UiSounds.Close, req0), "one close");
        }

        /// <summary>P-62 AC-03: clicking a disabled button requests no sound (an enabled one beside it does).</summary>
        [Test]
        public void P62_AC03_DisabledButtonIsSilent()
        {
            GameApp app = AppRig.Boot();
            var layer = new UiRootTests.TestLayer(900,
                () => new UiItem { Name = "off", Kind = UiItemKind.Button, Rect = new Rect(0, 0, 10, 10), Enabled = false, OnClick = () => { } },
                () => new UiItem { Name = "on", Kind = UiItemKind.Button, Rect = new Rect(20, 0, 10, 10), OnClick = () => { } });
            app.Services.Ui.Register(layer);
            app.Services.Ui.Refresh();
            int req0 = app.Services.Sound.Requests.Count;
            Assert.IsFalse(app.Services.Ui.Click("off"), "premise: disabled");
            app.Services.Ui.Press(app.Services.Ui.Find("off"));
            app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.AreEqual(req0, app.Services.Sound.Requests.Count, "no request");
            Assert.IsTrue(app.Services.Ui.Click("on"));
            Assert.AreEqual(req0 + 1, app.Services.Sound.Requests.Count, "control: the enabled button clicks");
            Assert.AreEqual(UiSounds.Click, app.Services.Sound.Requests[req0].Id);
        }

        /// <summary>P-62: the spirit choice sounds sfx_ui_select; a button marked silent ("") none.</summary>
        [Test]
        public void P62_ButtonSoundClasses()
        {
            Assert.AreEqual(UiSounds.Click, UiSounds.Of(new UiItem()));
            Assert.AreEqual(UiSounds.Soft, UiSounds.Of(new UiItem().WithSound(UiSounds.Soft)));
            Assert.IsNull(UiSounds.Of(new UiItem().WithSound("")));
            Assert.IsNull(UiSounds.Of(null));
        }
    }
}
