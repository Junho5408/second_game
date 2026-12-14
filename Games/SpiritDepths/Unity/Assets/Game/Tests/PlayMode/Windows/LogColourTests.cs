using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>
    /// SPIRITDEPTHS-060 P-19: HUD log lines in their category colour, and consecutive identical lines merged into "text ×n" on the
    /// HUD only (the stored log keeps every line).
    /// </summary>
    public class LogColourTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static readonly (LogCategory Cat, uint Rgb)[] Table =
        {
            (LogCategory.Combat, 0xF2E6D8), (LogCategory.Status, 0xFFB060), (LogCategory.Growth, 0xB6F27A), (LogCategory.Party, 0x7FE0C8),
            (LogCategory.Item, 0xFFE27A), (LogCategory.Trap, 0xFF9A3C), (LogCategory.Floor, 0xC9B8FF), (LogCategory.Boss, 0xFF6B5A),
            (LogCategory.System, 0xC8D0E0), (LogCategory.Reject, 0xFF8A7A),
        };

        /// <summary>P-19 AC-01 (the table): one line of each category → each HUD line has the table colour.</summary>
        [Test]
        public void P19_AC01_EachCategoryHasItsColour()
        {
            var texts = new List<string>();
            var cats = new List<LogCategory>();
            foreach ((LogCategory cat, uint _) in Table)
            {
                texts.Add("line " + cat);
                cats.Add(cat);
            }
            IReadOnlyList<HudLogLine> lines = HudTexts.MergeLines(texts, cats, Table.Length);
            Assert.AreEqual(Table.Length, lines.Count);
            for (int i = 0; i < Table.Length; i++)
            {
                Assert.AreEqual("line " + Table[i].Cat, lines[i].Text);
                Assert.AreEqual(Table[i].Cat, lines[i].Category);
                Assert.AreEqual((Color32)FxColors.Hex(Table[i].Rgb), lines[i].Colour, Table[i].Cat + " colour");
                Assert.AreEqual((Color32)FxColors.Hex(Table[i].Rgb), HudTexts.LogColour(Table[i].Cat));
            }
            Assert.AreEqual(Enum.GetValues(typeof(LogCategory)).Length, Table.Length, "every category is in the table");
            IReadOnlyList<HudLogLine> withNotice = HudTexts.MergeLines(texts, cats, 2, "거부", true);
            Assert.AreEqual((Color32)FxColors.Hex(0xFF8A7A), withNotice[withNotice.Count - 1].Colour, "a reject notice: Reject colour");
        }

        /// <summary>P-19 AC-01 (drawn): after a hit the HUD log's line labels carry the colour of their stored line's category.</summary>
        [Test]
        public void P19_AC01_TheHudDrawsTheColours()
        {
            GameApp app = AppRig.Boot();
            if (!AppRig.ScreensInstalled(app)) Assert.Ignore("screens not installed");
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 4, 2);
            b.Put("clodpup", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            GameSession s = AppRig.Attach(app, b);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            AppRig.Settle(app);
            IReadOnlyList<HudLogLine> lines = HudTexts.LogLines(s, UiLayout.HudLogLines, app.Services.Notices);
            Assert.Greater(lines.Count, 0, "premise: log lines");
            bool combat = false;
            for (int i = 0; i < lines.Count; i++)
            {
                UiItem label = app.Services.Ui.Find(HudLayer.LogLineName(i));
                Assert.IsNotNull(label, "line label " + i);
                Assert.AreEqual(lines[i].Text, label.Text);
                Assert.AreEqual(lines[i].Colour, label.TextColor.Value, "line " + i + " colour");
                if (lines[i].Category == LogCategory.Combat)
                {
                    combat = true;
                    Assert.AreEqual((Color32)FxColors.Hex(0xF2E6D8), label.TextColor.Value);
                }
            }
            Assert.IsTrue(combat, "premise: a combat line is shown");
        }

        /// <summary>P-19 AC-02: the same line three times in a row (F2 three times: "파티 명령: 싸워") → one HUD line "<text> ×3", and
        /// the stored log grew by 3.</summary>
        [Test]
        public void P19_AC02_RepeatsMergeOnTheHudOnly()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 2, 2);
            b.Put("clodpup", 3, Side.Ally, 3, 2);
            GameSession s = AppRig.Attach(app, b);
            int stored = s.World.Log.Lines.Count;
            for (int i = 0; i < 3; i++)
            {
                app.ProcessFrame(InputFrame.Key(GameKey.F2), 0f);
                AppRig.Settle(app);
            }
            Assert.AreEqual(stored + 3, s.World.Log.Lines.Count, "three stored lines");
            string text = s.World.Log.Lines[s.World.Log.Lines.Count - 1].Text;
            Assert.AreEqual(text, s.World.Log.Lines[s.World.Log.Lines.Count - 3].Text, "premise: the same text three times");
            IReadOnlyList<HudLogLine> lines = HudTexts.LogLines(s, UiLayout.HudLogLines, app.Services.Notices);
            Assert.AreEqual(text + " ×3", lines[lines.Count - 1].Text, "one merged line");
            int count = 0;
            foreach (HudLogLine l in lines)
            {
                if (l.Text.StartsWith(text, StringComparison.Ordinal)) count++;
            }
            Assert.AreEqual(1, count, "only one line of it");
            if (AppRig.ScreensInstalled(app))
            {
                UiItem label = app.Services.Ui.Find(HudLayer.LogLineName(lines.Count - 1));
                Assert.AreEqual(text + " ×3", label.Text, "the HUD shows the merged line");
            }
        }
    }
}
