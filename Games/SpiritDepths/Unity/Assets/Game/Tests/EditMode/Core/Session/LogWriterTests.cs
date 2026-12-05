using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Session
{
    /// <summary>LogWriter / Texts (R-030, F-024 AC-05, IP phrases).</summary>
    public class LogWriterTests
    {
        private static readonly GameTime T = GameTime.FromDouble(3.5);

        /// <summary>A world with hero #1 (sparknut), ally #2 (clodpup), wild #3 (frostcap).</summary>
        private static World SampleWorld()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 2, 1);
            b.Put("frostcap", 1, Side.Wild, 5, 5);
            return b.BuildWithoutStart().World;
        }

        /// <summary>One loggable example per kind (a silent kind gets any example). New kinds must be added here.</summary>
        private static GameEvent Sample(EventKind k)
        {
            switch (k)
            {
                case EventKind.RunStarted: return new RunStartedEvent(T, 42, "sparknut");
                case EventKind.FloorEntered: return new FloorEnteredEvent(T, 3, "moss", false, new Pos(1, 1));
                case EventKind.CreatureSpawned: return new CreatureSpawnedEvent(T, 9, "clodpup", Side.Wild, new Pos(2, 2), SpawnReason.Respawn);
                case EventKind.CreatureMoved: return new CreatureMovedEvent(T, 1, new Pos(1, 1), new Pos(1, 2), MoveKind.Step);
                case EventKind.DoorChanged: return new DoorChangedEvent(T, new Pos(2, 2), true);
                case EventKind.TileChanged: return new TileChangedEvent(T, new Pos(2, 2), Tile.ShortGrass);
                case EventKind.VisionChanged: return new VisionChangedEvent(T);
                case EventKind.MoveUsed: return new MoveUsedEvent(T, 1, "spark_flick", new Pos(5, 5), null);
                case EventKind.AttackResolved: return new AttackResolvedEvent(T, 1, 3, "spark_flick", true, false, 6, 150, 7);
                case EventKind.HpChanged: return new HpChangedEvent(T, 1, -2, 18, 20, HpCause.Burn);
                case EventKind.StatusApplied: return new StatusAppliedEvent(T, 3, "burn", 3, false);
                case EventKind.StatusResisted: return new StatusResistedEvent(T, 3, "icebound", ResistReason.Immune);
                case EventKind.StatusRemoved: return new StatusRemovedEvent(T, 1, "burn", RemoveReason.Water);
                case EventKind.StatusTicked: return new StatusTickedEvent(T, 1, "burn");
                case EventKind.CreatureFainted: return new CreatureFaintedEvent(T, 3, "frostcap", Side.Wild, new Pos(5, 5), HpCause.Attack);
                case EventKind.CreatureRevived: return new CreatureRevivedEvent(T, 1, 10);
                case EventKind.CreatureRemoved: return new CreatureRemovedEvent(T, 3, RemovalReason.SummonDispelled);
                case EventKind.AiStateChanged: return new AiStateChangedEvent(T, 3, WildAiState.Sleeping, WildAiState.Hunting);
                case EventKind.ExpGained: return new ExpGainedEvent(T, 1, 12, 12);
                case EventKind.LeveledUp: return new LeveledUpEvent(T, 1, 2, 4);
                case EventKind.MoveLearned: return new MoveLearnedEvent(T, 1, "cinder_nip", 2, null);
                case EventKind.LearnChoiceRequired: return new LearnChoiceRequiredEvent(T, 1, "hearth_glow");
                case EventKind.LearnSkipped: return new LearnSkippedEvent(T, 1, "hearth_glow", false);
                case EventKind.Evolved: return new EvolvedEvent(T, 1, "sparknut", "hearthtail");
                case EventKind.RecruitAttempted: return new RecruitAttemptedEvent(T, 3, 40, true, 1);
                case EventKind.AllyReleased: return new AllyReleasedEvent(T, 2);
                case EventKind.PartyModeChanged: return new PartyModeChangedEvent(T, PartyMode.Fight);
                case EventKind.FocusChanged: return new FocusChangedEvent(T, 3);
                case EventKind.ItemPickedUp: return new ItemPickedUpEvent(T, "glow_fruit", 2, 0);
                case EventKind.ItemPlaced: return new ItemPlacedEvent(T, new Pos(2, 2), "glow_fruit", 1, PlaceReason.Drop);
                case EventKind.ItemUsed: return new ItemUsedEvent(T, 1, "small_glow_fruit", null);
                case EventKind.ItemThrown: return new ItemThrownEvent(T, "dew_heal", new Pos(1, 1), null, new Pos(3, 1));
                case EventKind.ItemShattered: return new ItemShatteredEvent(T, new Pos(3, 1), "dew_heal", null);
                case EventKind.ItemIdentified: return new ItemIdentifiedEvent(T, "dew_heal", false);
                case EventKind.ItemChoiceRequired: return new ItemChoiceRequiredEvent(T, "charm_temper", null);
                case EventKind.KnotChanged: return new KnotChangedEvent(T, 1, "sturdy_knot", null);
                case EventKind.LightChanged: return new LightChangedEvent(T, 100, LightBand.Dim, true);
                case EventKind.TrapTriggered: return new TrapTriggeredEvent(T, new Pos(2, 2), "trap_spike", 1);
                case EventKind.TrapRevealed: return new TrapRevealedEvent(T, new Pos(2, 2), "trap_bog", RevealReason.Search);
                case EventKind.SecretDoorRevealed: return new SecretDoorRevealedEvent(T, new Pos(2, 2));
                case EventKind.MapRevealed: return new MapRevealedEvent(T);
                case EventKind.AlarmRaised: return new AlarmRaisedEvent(T, new Pos(2, 2), null);
                case EventKind.BossPhaseChanged: return new BossPhaseChangedEvent(T, 3, 2, "fire");
                case EventKind.BossDefeated: return new BossDefeatedEvent(T, 3, "bellcrab");
                case EventKind.RunEnded: return new RunEndedEvent(T, RunResult.Defeat, "흙강아지 · 기본 공격");
                case EventKind.CommandRejected: return new CommandRejectedEvent(T, Command.Wait(), RejectReason.Blocked);
                case EventKind.AutoStopped: return new AutoStoppedEvent(T, AutoStopReason.NewWildSeen);
                case EventKind.GuideTriggered: return new GuideTriggeredEvent(T, "G01");
                case EventKind.LogLine: return new LogLineEvent(T, "x", LogCategory.System);
                default: throw new ArgumentOutOfRangeException(nameof(k), "add a sample for " + k);
            }
        }

        [Test]
        public void F024_AC05_EveryEventKindHasAKoreanLineOrIsDeclaredSilent()
        {
            World w = SampleWorld();
            foreach (EventKind k in (EventKind[])Enum.GetValues(typeof(EventKind)))
            {
                GameEvent e = Sample(k);
                IReadOnlyList<LogLineEvent> lines = LogWriter.Describe(w, new[] { e });
                bool silent = false;
                foreach (EventKind s in LogWriter.SilentKinds) silent |= s == k;
                if (silent)
                {
                    Assert.AreEqual(0, lines.Count, k + " is silent");
                    continue;
                }
                Assert.AreEqual(1, lines.Count, k.ToString());
                Assert.IsTrue(HasHangul(lines[0].Text), k + ": " + lines[0].Text);
                Assert.AreEqual(T, lines[0].Time, k.ToString());
                Assert.IsFalse(lines[0].Text.Contains("_"), k + " shows ids: " + lines[0].Text);
            }
        }

        [Test]
        public void R030_LinesUseNamesFromContent()
        {
            World w = SampleWorld();

            Assert.AreEqual("불씨톨의 불티 튕기기!", Line(w, Sample(EventKind.MoveUsed)));
            Assert.AreEqual("야생 서리갓에게 6 피해. " + Texts.Strong, Line(w, Sample(EventKind.AttackResolved)));
            Assert.AreEqual("야생 서리갓에게 2 피해. " + Texts.Weak, Line(w, new AttackResolvedEvent(T, 1, 3, "bump", true, false, 2, 67, 9)));
            Assert.AreEqual("야생 서리갓에게 빗나갔다.", Line(w, new AttackResolvedEvent(T, 1, 3, "bump", false, false, 0, 100, 13)));
            Assert.AreEqual("야생 서리갓이 쓰러졌다.", Line(w, Sample(EventKind.CreatureFainted)));
            Assert.AreEqual("불씨톨이 화롯다람쥐로 진화했다!", Line(w, Sample(EventKind.Evolved)));
            Assert.AreEqual("야생 서리갓: 꽁꽁 " + Texts.Immune, Line(w, Sample(EventKind.StatusResisted)));
            Assert.AreEqual("3층 이끼 굴에 도착했다.", Line(w, Sample(EventKind.FloorEntered)));
            Assert.AreEqual(Texts.Reject(RejectReason.Blocked), Line(w, Sample(EventKind.CommandRejected)));
        }

        [Test]
        public void R030_ConditionallySilentEvents()
        {
            World w = SampleWorld();

            Assert.IsNull(Line(w, new HpChangedEvent(T, 3, -6, 7, 13, HpCause.Attack)), "the attack line has the damage");
            Assert.IsNull(Line(w, new StatusResistedEvent(T, 3, "burn", ResistReason.Weaker)), "IC-05: Weaker has no line");
            Assert.IsNull(Line(w, new CreatureRemovedEvent(T, 3, RemovalReason.Fainted)));
            Assert.IsNull(Line(w, new AiStateChangedEvent(T, 3, WildAiState.Hunting, WildAiState.Investigating)));
            Assert.IsNull(Line(w, new LightChangedEvent(T, 250, LightBand.Normal, false)));
            Assert.IsNotNull(Line(w, new HpChangedEvent(T, 1, 1, 20, 20, HpCause.NaturalRegen)));
        }

        [Test]
        public void R030_ACreatureThatLeftIsNamedFromTheStepEvents()
        {
            World w = SampleWorld();
            var fainted = new CreatureFaintedEvent(T, 99, "clodpup", Side.Wild, new Pos(3, 3), HpCause.Attack);
            var attack = new AttackResolvedEvent(T, 1, 99, "bump", true, false, 5, 100, 0);

            IReadOnlyList<LogLineEvent> lines = LogWriter.Describe(w, new GameEvent[] { attack, fainted });

            Assert.AreEqual("야생 흙강아지에게 5 피해.", lines[0].Text);
            Assert.AreEqual("야생 흙강아지가 쓰러졌다.", lines[1].Text);
        }

        [Test]
        public void F024_AC05_ReleasedAllyAndDismissedSummonAreNamed()
        {
            // Review F2: the creatures are already gone from the World when the step is described.
            var release = new FakeReleaseHandler();
            var b = SessionFixtures.SessionOnly(r => r.CommandHandlers[CommandKind.Release] = release);
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 1).Next(50);
            PutSpec summon = b.Put("frostcap", 1, Side.Wild, 5, 5).Next(50).Summon();
            GameSession s = b.Build();
            release.SummonId = summon.Id;

            StepResult r = s.Submit(Command.Release(ally.Id));

            var texts = new List<string>();
            foreach (LogLineEvent l in SessionFixtures.Events<LogLineEvent>(r.Events)) texts.Add(l.Text);
            CollectionAssert.AreEqual(new[] { "흙강아지를 떠나보냈다.", "야생 서리갓이 흙으로 돌아갔다." }, texts);
        }

        [Test]
        public void R030_NamesFollowTheStepOrderForEvolutionAndRecruitment()
        {
            // Lines before Evolved use the old species; a recruited wild is "야생" until RecruitAttempted(success).
            var growth = new EvolvingGrowth();
            var b = SessionFixtures.SessionOnly(r => r.Growth = growth);
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("frostcap", 1, Side.Wild, 5, 5).Next(50);
            GameSession s = b.Build();
            growth.RecruitId = wild.Id;

            StepResult r = s.Testing.GiveExp(1, 10);

            var texts = new List<string>();
            foreach (LogLineEvent l in SessionFixtures.Events<LogLineEvent>(r.Events)) texts.Add(l.Text);
            CollectionAssert.AreEqual(new[]
            {
                "야생 서리갓은 동료가 되지 않았다… (40%)",
                "야생 서리갓이 동료가 되었다!",
                "서리갓이 경험치 10을 얻었다.",
                "불씨톨이 Lv 7이 되었다!",
                "불씨톨이 화롯다람쥐로 진화했다!",
                "화롯다람쥐가 화롯불 지피기를 배웠다!",
            }, texts);
        }

        [Test]
        public void R023_UnidentifiedItemsShowTheirAssignedName()
        {
            World w = SampleWorld();
            w.Identify.Assign("dew_heal", "red");
            w.Identify.Assign("charm_map", "star");

            Assert.AreEqual("붉은 이슬", Texts.ItemName(w, "dew_heal"));
            Assert.AreEqual("별 부적", Texts.ItemName(w, "charm_map"));
            Assert.AreEqual("빛열매", Texts.ItemName(w, "glow_fruit"));
            StringAssert.Contains("붉은 이슬", Line(w, new ItemPickedUpEvent(T, "dew_heal", 1, 0)));
            w.Identify.Identify("dew_heal");
            Assert.AreEqual("회복 이슬", Texts.ItemName(w, "dew_heal"));
        }

        [Test]
        public void R027_DeathCauseTexts()
        {
            // AD-35: the source is a species Id (the attacker may be gone at the end of the step).
            World w = SampleWorld();

            Assert.AreEqual("서리갓 · 기본 공격", Texts.DeathCause(w, HpCause.Attack, "frostcap", "bump"));
            Assert.AreEqual("흙강아지 · 기본 공격", Texts.DeathCause(w, HpCause.Drain, "clodpup", "bump"), "Drain like Attack");
            Assert.AreEqual("알 수 없음 · 기본 공격", Texts.DeathCause(w, HpCause.Attack, null, "bump"));
            Assert.AreEqual("알 수 없음 · 기본 공격", Texts.DeathCause(w, HpCause.Attack, "nobody", "bump"));
            Assert.AreEqual("흙강아지 · 알 수 없음", Texts.DeathCause(w, HpCause.Attack, "clodpup", null));
            Assert.AreEqual("흙강아지 · 알 수 없음", Texts.DeathCause(w, HpCause.Attack, "clodpup", "no_such_move"));
            Assert.AreEqual("그을음", Texts.DeathCause(w, HpCause.Burn, "clodpup", "bump"), "source/detail unused");
            Assert.AreEqual("빛이 꺼짐", Texts.DeathCause(w, HpCause.Light, null, null));
            Assert.AreEqual("가시 함정", Texts.DeathCause(w, HpCause.Trap, null, "trap_spike"));
            Assert.AreEqual(Texts.Unknown, Texts.DeathCause(w, HpCause.Trap, null, null));
            Assert.AreEqual(Texts.Unknown, Texts.DeathCause(w, HpCause.Trap, null, "no_such_trap"));
            Assert.AreEqual("흙강아지", Texts.DeathCause(w, HpCause.Heal, "clodpup", "bump"), "other causes: the species name");
            Assert.AreEqual(Texts.Unknown, Texts.DeathCause(w, HpCause.Heal, null, null));
            Assert.AreEqual(Texts.Unknown, Texts.DeathCause(w, HpCause.Heal, "nobody", null));
            Assert.Throws<ArgumentNullException>(() => Texts.DeathCause(null, HpCause.Light, null, null));
        }

        [Test]
        public void F024_AC03_EveryRejectReasonHasAKoreanLine()
        {
            foreach (RejectReason r in (RejectReason[])Enum.GetValues(typeof(RejectReason)))
            {
                if (r == RejectReason.None)
                {
                    Assert.AreEqual(string.Empty, Texts.Reject(r));
                    continue;
                }
                Assert.IsTrue(HasHangul(Texts.Reject(r)), r.ToString());
            }
        }

        [Test]
        public void IP_EffectivenessPhrasesAreOurOwn()
        {
            Assert.AreEqual("상성 유리!", Texts.Strong);
            Assert.AreEqual("상성 불리…", Texts.Weak);
        }

        [TestCase("불씨톨", "불씨톨이", "불씨톨을", "불씨톨은", "불씨톨로")]
        [TestCase("서리토", "서리토가", "서리토를", "서리토는", "서리토로")]
        [TestCase("화롯다람쥐", "화롯다람쥐가", "화롯다람쥐를", "화롯다람쥐는", "화롯다람쥐로")]
        [TestCase("샘사슴", "샘사슴이", "샘사슴을", "샘사슴은", "샘사슴으로")]
        [TestCase("Lv 3", "Lv 3이", "Lv 3을", "Lv 3은", "Lv 3으로")]
        [TestCase("Lv 7", "Lv 7이", "Lv 7을", "Lv 7은", "Lv 7로")]
        [TestCase("Lv 2", "Lv 2가", "Lv 2를", "Lv 2는", "Lv 2로")]
        public void R030_KoreanParticles(string word, string iGa, string eulReul, string eunNeun, string euroRo)
        {
            Assert.AreEqual(iGa, Texts.IGa(word));
            Assert.AreEqual(eulReul, Texts.EulReul(word));
            Assert.AreEqual(eunNeun, Texts.EunNeun(word));
            Assert.AreEqual(euroRo, Texts.EuroRo(word));
        }

        [Test]
        public void F024_AC05_TheLogKeepsTheLatest100Lines()
        {
            // A fake phase reveals a trap at every whole turn: one line per turn.
            var b = SessionFixtures.SessionOnly(r => r.TimePhases.Add(new RecordingPhase("reveal", 100, null, (w, t) =>
                w.Emit(new TrapRevealedEvent(t, new Pos(2, 2), "trap_spike", RevealReason.Manual)))));
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            s.Testing.WaitUntil(120);

            IReadOnlyList<LogLine> lines = s.World.Log.Lines;
            Assert.AreEqual(100, lines.Count, "F-024 AC-05: 100 lines");
            Assert.AreEqual(GameTime.FromTurns(21), lines[0].Time, "oldest kept");
            Assert.AreEqual(GameTime.FromTurns(120), lines[lines.Count - 1].Time, "newest last");
            Assert.AreEqual(LogCategory.Trap, lines[0].Category);
            Assert.AreEqual("가시 함정을 찾아냈다.", lines[0].Text);
        }

        [Test]
        public void F024_AC05_AcceptedStepLinesGoToTheResultAndTheLog()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3).Stairs(2, 2);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Descend());

            List<LogLineEvent> inResult = SessionFixtures.Events<LogLineEvent>(r.Events);
            Assert.AreEqual(1, inResult.Count);
            Assert.AreEqual(inResult[0].Text, s.World.Log.Lines[s.World.Log.Lines.Count - 1].Text);
            Assert.AreEqual(LogCategory.Floor, inResult[0].Category);
        }

        private static string Line(World w, GameEvent e)
        {
            IReadOnlyList<LogLineEvent> lines = LogWriter.Describe(w, new[] { e });
            return lines.Count == 0 ? null : lines[0].Text;
        }

        private static bool HasHangul(string s)
        {
            foreach (char c in s)
            {
                if (c >= '가' && c <= '힣') return true;
            }
            return false;
        }
    }
}
