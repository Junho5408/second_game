using NUnit.Framework;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>F-026 item target choice (AC-04) and learn choice (AC-05): opened by the run's state, Esc never closes them.</summary>
    public class ChoiceWindowTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => WinRig.Find(app, name);

        [Test]
        public void F026_AC04_UnidentifiedTemperCharmAsksWhoEscKeepsItTwoPicksTheAlly()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            PutSpec hero = b.Hero("sparknut", 1, 2, 2);
            PutSpec allySpec = b.Put("clodpup", 1, Side.Ally, 3, 2);
            b.Bag("charm_temper", 1);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            Creature ally = w.Get(allySpec.Id);
            int atkBefore = ally.PermAtk;

            WinRig.OpenItemMenu(app, WinRig.SlotOf(w, "charm_temper"));
            CollectionAssert.AreEqual(new[] { "읽기", "던지기", "버리기" }, WinRig.Ctx(app).ItemMenu.Labels);
            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(SessionState.AwaitingItemChoice, s.State, "premise: reading asks for a target");
            UiItem modal = Find(app, ItemChoiceWindow.PanelName);
            Assert.IsNotNull(modal, "the choice window opens by itself");
            StringAssert.Contains(WindowTexts.ChoiceWho, ItemChoiceWindow.TitleOf(w, w.Pending.Item));
            StringAssert.Contains(ItemChoiceWindow.TitleOf(w, w.Pending.Item), AllText(app), "title shown");
            StringAssert.Contains(WindowTexts.CreatureName(w.Get(hero.Id)), Find(app, ItemChoiceWindow.RowName(1)).Text);
            StringAssert.Contains(WindowTexts.CreatureName(ally), Find(app, ItemChoiceWindow.RowName(2)).Text);
            Assert.IsNull(Find(app, ItemChoiceWindow.RowName(3)));
            StringAssert.StartsWith("단련 부적", ItemChoiceWindow.TitleOf(w, w.Pending.Item), "reading identified it (R-023)");

            WinRig.Key(app, GameKey.Escape);
            Assert.IsNotNull(Find(app, ItemChoiceWindow.PanelName), "Esc does not close it");
            Assert.IsNull(Find(app, EscMenuWindow.PanelName), "and opens no menu");
            StringAssert.Contains(WindowTexts.MustChoose, Find(app, ItemChoiceWindow.HintName).Text);
            Assert.AreEqual(SessionState.AwaitingItemChoice, s.State);
            WinRig.Key(app, GameKey.D);
            Assert.AreEqual(SessionState.AwaitingItemChoice, s.State, "other keys reach nothing (F-024 엣지)");

            WinRig.Key(app, GameKey.Alpha2);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.IsNull(Find(app, ItemChoiceWindow.PanelName), "closes after the choice");
            Assert.Greater(ally.PermAtk, atkBefore, "applied to the ally");
        }

        [Test]
        public void F026_AC05_LearnChoiceOpensByItselfEscKeepsItFourSkips()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            PutSpec hero = b.Hero("hearthtail", 8, 2, 2).Moves("spark_flick", "cinder_nip", "hearth_glow");
            GameSession s = AppRig.Attach(app, b);
            StepResult r = s.Testing.GiveExp(hero.Id, 45);
            app.Services.Player.Enqueue(r);
            WinRig.Idle(app);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.State, "premise: Lv 9 learns ash_wave with three moves");
            Assert.IsNotNull(Find(app, LearnChoiceWindow.PanelName), "opens by itself");
            StringAssert.Contains(AppRig.Db(app).Move("ash_wave").Name, AllText(app), "the new move is shown");
            for (int i = 1; i <= 3; i++) Assert.IsNotNull(Find(app, LearnChoiceWindow.RowName(i)), "slot " + i);
            Assert.IsNotNull(Find(app, LearnChoiceWindow.BtnSkip));

            WinRig.Key(app, GameKey.Escape);
            Assert.IsNotNull(Find(app, LearnChoiceWindow.PanelName), "Esc keeps it");
            Assert.IsNull(Find(app, EscMenuWindow.PanelName));
            StringAssert.Contains(WindowTexts.LearnMustChoose, Find(app, LearnChoiceWindow.HintName).Text);

            WinRig.Key(app, GameKey.Alpha4);
            Assert.IsNull(Find(app, LearnChoiceWindow.PanelName), "4 = do not learn, the window closes");
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            CollectionAssert.AreEqual(new[] { "spark_flick", "cinder_nip", "hearth_glow" }, s.World.Get(hero.Id).MoveSlots);
        }

        [Test]
        public void F026_AC05_OneForgetsSlotOne()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            PutSpec hero = b.Hero("hearthtail", 8, 2, 2).Moves("spark_flick", "cinder_nip", "hearth_glow");
            GameSession s = AppRig.Attach(app, b);
            s.Testing.GiveExp(hero.Id, 45);
            WinRig.Idle(app);
            Assert.IsTrue(WinRig.Click(app, LearnChoiceWindow.RowName(1)));
            Assert.AreEqual("ash_wave", s.World.Get(hero.Id).MoveSlots[0]);
            Assert.IsNull(Find(app, LearnChoiceWindow.PanelName));
        }

        private static string AllText(GameApp app)
        {
            var sb = new System.Text.StringBuilder();
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it != null && it.Visible && it.Text != null) sb.Append(it.Text).Append('\n');
            }
            return sb.ToString();
        }
    }
}
