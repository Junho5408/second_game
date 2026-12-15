using NUnit.Framework;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// F-024 AC-08 (AD-52 set-up): a run with light 1, Space six times. From time 1 the light gauge is 0 and red and stays so up
    /// to time 6 (no flicker back to an old value); at time 5 the HP bar drops by 1 and the log has the light-out line
    /// (F-016 AC-13). 067 (P-52, P-54): the HP value is the card's pixel number "hud-hp-0" ("24/24"), the light row is a clear holder
    /// (Text / Fill = the rule values) with a red track sprite at 0 and no fill.
    /// </summary>
    public class HudLightOutTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => app.Services.Ui.Find(name);

        private static bool Inside(Rect inner, Rect outer) =>
            inner.xMin >= outer.xMin && inner.yMin >= outer.yMin && inner.xMax <= outer.xMax && inner.yMax <= outer.yMax;

        private static UiItem FindInside(GameApp app, Rect area, System.Predicate<UiItem> match)
        {
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it != null && it.Visible && Inside(it.Rect, area) && match(it)) return it;
            }
            return null;
        }

        [Test]
        public void F024_AC08_LightZeroStaysRedAndTheHpDropsAtTimeFive()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 4);
            b.Light(1);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            Assert.AreEqual("24/24", Find(app, UiNames.HudHp(0)).Text, "불씨톨 Lv 1 HP 24 (R-005)");
            Sprite red = app.Services.Swatches.Solid(UiPalette.TrackDanger);

            for (int turn = 1; turn <= 6; turn++)
            {
                app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
                app.Services.Player.FinishAll();
                app.Services.Ui.Refresh();
                Assert.AreEqual(GameTime.FromTurns(turn), w.Now, "premise: one wait = one turn");
                Assert.AreEqual(0, w.Light, "time " + turn);
                UiItem light = Find(app, "hud-light");
                Assert.AreEqual(0f, light.Fill, "time " + turn + ": the gauge is 0");
                Assert.IsNotNull(FindInside(app, light.Rect, it => it.Kind == UiItemKind.Icon && it.Sprite == red), "time " + turn + ": red");
                Assert.AreEqual("빛 0/500 · 꺼져감", light.Text, "time " + turn + ": the text stays");
                Assert.AreEqual("  0", Find(app, UiNames.HudLightNumber).Text, "time " + turn + ": the pixel number");
                string hp = turn < 5 ? "24/24" : "23/24";
                Assert.AreEqual(hp, Find(app, UiNames.HudHp(0)).Text, "time " + turn + ": HP " + hp);
                if (turn == 5)
                {
                    bool line = false;
                    foreach (LogLine l in w.Log.Lines) line |= l.Time == GameTime.FromTurns(5) && l.Text.Contains("어둠 속에서");
                    Assert.IsTrue(line, "the light-out log line at time 5");
                }
            }
            Assert.AreEqual(23, w.Hero.Hp);
        }
    }
}
