using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-060 P-13 floating texts (the model of IC-21b <c>FloatingTextLayer</c>, the word table <see cref="FloatTexts"/>):
    /// life and alpha, rise, stacking, sizes, the table, the 4-per-creature cap (also IC-21l ②) and the silent weaker re-application.
    /// 058's placeholder <c>BoardView.NumberSeconds = 1.0</c> is replaced by this model.
    /// </summary>
    public class FloatingTextTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>IC-21h <c>Width(string)</c> as <see cref="PixelFont.TextWidth"/> (review 060 open point 1): 3 up a character, 1 up
        /// between characters (P-52), none after the last — "7" 3, "12" 7, "..." 11, "+150" 15; empty / null 0.</summary>
        [TestCase("7", 3)]
        [TestCase("12", 7)]
        [TestCase("...", 11)]
        [TestCase("+150", 15)]
        [TestCase("", 0)]
        [TestCase(null, 0)]
        public void IC21h_PixelFontTextWidth(string text, int up)
        {
            Assert.AreEqual(up, PixelFont.TextWidth(text));
        }

        private static ScenarioBuilder Duel(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 4, 2);
            b.Put("clodpup", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100, 1, 100);
            return b;
        }

        /// <summary>The damage number of a played hit on its impact frame (age 0).</summary>
        private static FloatingText HitNumber(FxRig rig)
        {
            rig.Press(GameKey.D);
            AttackResolvedEvent a = FxRig.First<AttackResolvedEvent>(rig.Session.LastResult);
            rig.Frame(0.10f);
            FloatingText t = rig.TextOf(a.TargetId, a.Damage.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.IsNotNull(t, "premise: the number at the impact");
            Assert.AreEqual(0f, t.Age, 1e-5f, "premise: it appeared on this frame");
            return t;
        }

        /// <summary>P-13 AC-01: a damage number's alpha is 1.0 at 0.5 s, 0.5 (±0.02) at 0.75 s and it is gone (no object) at 1.0 s.</summary>
        [Test]
        public void P13_AC01_LifeAndAlpha()
        {
            FxRig rig = FxRig.Start(Duel);
            FloatingText t = HitNumber(rig);
            Assert.AreEqual(1f, t.End, 1e-5f, "E = appear + 1.00");
            rig.Frame(0.5f);
            Assert.AreEqual(1f, t.Alpha, 1e-4f, "0.5 s: 1.0");
            rig.Frame(0.25f);
            Assert.AreEqual(0.5f, t.Alpha, 0.02f, "0.75 s: 0.5");
            rig.Frame(0.25f);
            Assert.IsFalse(new List<FloatingText>(rig.Board.Text.Items).Contains(t), "1.0 s: gone");
            Assert.AreEqual(0, rig.Board.Text.Count);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-13 AC-02: 0.5 s after appearing the number is 12 ap (±1) above where it appeared, just before 1.0 s 16 ap (±1);
        /// it appeared 2 ap above the top of the creature's picture.</summary>
        [Test]
        public void P13_AC02_TheRise()
        {
            FxRig rig = FxRig.Start(Duel);
            FloatingText t = HitNumber(rig);
            Vector2 top = rig.Board.SpriteTop(t.CreatureId).Value;
            Assert.AreEqual(top.y + 2f * FxRig.Ap, t.Base.y, 1e-4f, "starts 2 ap above the picture");
            Assert.AreEqual(top.x, t.Base.x, 1e-4f, "horizontally centred");
            rig.Frame(0.5f);
            Assert.AreEqual(12f, (t.World.y - t.Base.y) / FxRig.Ap, 1f, "0.5 s: 12 ap");
            rig.Frame(0.49f);
            Assert.AreEqual(16f, (t.World.y - t.Base.y) / FxRig.Ap, 1f, "0.99 s: 16 ap");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-13 AC-03: two numbers on one creature 0.2 s apart → at 0.2 s the first one's bottom is ≥ 2 ap above the new one's top and
        /// its E becomes 0.90: alpha 1 until 0.40 s, 0.5 (±0.02) at 0.65 s, gone at 0.90 s.
        /// </summary>
        [Test]
        public void P13_AC03_StackingPushesAndShortens()
        {
            FxRig rig = FxRig.Start(Duel);
            string before = rig.Session.Fingerprint();
            int hero = rig.Session.World.Hero.Id;
            Pos cell = rig.Session.World.Hero.Pos;
            FloatingText first = rig.Board.ShowText(hero, cell, "5", FxColors.Damage, FloatSize.Normal);
            rig.Frame(0f);   // shown outside a playback: let one frame pass without time (fresh texts are not aged on their frame)
            rig.Frame(0.2f);
            FloatingText second = rig.Board.ShowText(hero, cell, "7", FxColors.Damage, FloatSize.Normal);
            float secondTop = second.World.y + rig.Board.Text.HeightAp(second.Size) * FxRig.Ap;
            Assert.GreaterOrEqual(first.World.y, secondTop + 2f * FxRig.Ap - 1e-4f, "pushed ≥ 2 ap above the new one");
            Assert.AreEqual(0.90f, first.End, 1e-4f, "E = min(1.0, 0.2 + 0.70)");
            rig.Frame(0f);
            rig.Frame(0.2f);
            Assert.AreEqual(1f, first.Alpha, 1e-4f, "0.40 s: 1");
            rig.Frame(0.25f);
            Assert.AreEqual(0.5f, first.Alpha, 0.02f, "0.65 s: 0.5");
            rig.Frame(0.25f);
            Assert.IsFalse(new List<FloatingText>(rig.Board.Text.Items).Contains(first), "0.90 s: gone");
            Assert.IsTrue(new List<FloatingText>(rig.Board.Text.Items).Contains(second), "the newer one lives on");
            Assert.AreEqual(before, rig.Session.Fingerprint());
        }

        /// <summary>P-13 AC-04: at Z = 2 a Normal number is 15 screen pixels high, Big 20, Small 10 (5 glyph cells of Z / floor(1.5Z)
        /// / 2Z); words are 7Z, at least 8.</summary>
        [Test]
        public void P13_AC04_Sizes()
        {
            Assert.AreEqual(15, FloatingTextLayer.HeightPixels(FloatSize.Normal, 2));
            Assert.AreEqual(20, FloatingTextLayer.HeightPixels(FloatSize.Big, 2));
            Assert.AreEqual(10, FloatingTextLayer.HeightPixels(FloatSize.Small, 2));
            Assert.AreEqual(3, FloatingTextLayer.GlyphCellPixels(FloatSize.Normal, 2));
            Assert.AreEqual(4, FloatingTextLayer.GlyphCellPixels(FloatSize.Normal, 3));
            Assert.AreEqual(14, FloatingTextLayer.WordFontPixels(2));
            Assert.AreEqual(8, FloatingTextLayer.WordFontPixels(1));
        }

        private static void AssertRow(GameEvent e, World w, int id, string text, uint rgb, FloatSize size)
        {
            Assert.IsTrue(FloatTexts.TryFor(e, w, out FloatSpec f), e.Kind + " shows a text");
            Assert.AreEqual(id, f.CreatureId, e.Kind + " over its creature");
            Assert.AreEqual(text, f.Text, e.Kind + " text");
            Assert.AreEqual((Color32)FxColors.Hex(rgb), f.Colour, e.Kind + " \"" + text + "\" colour");
            Assert.AreEqual(size, f.Size, e.Kind + " \"" + text + "\" size");
        }

        /// <summary>P-13 AC-05 (the closed table, one event per row): each event gives the table's text, colour and size; events
        /// the table excludes (Weaker, attack HP changes, experience, pick-ups) give none.</summary>
        [Test]
        public void P13_AC05_TheWordTable()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Duel(AppRig.Db(app)));
            World w = s.World;
            var t = GameTime.Zero;
            AssertRow(new AttackResolvedEvent(t, 1, 2, "bump", true, false, 6, 100, 10), w, 2, "6", 0xFF6B5A, FloatSize.Normal);
            AssertRow(new AttackResolvedEvent(t, 1, 2, "cinder_nip", true, false, 9, 150, 10), w, 2, "9", 0xFFD84A, FloatSize.Big);
            AssertRow(new AttackResolvedEvent(t, 1, 2, "cinder_nip", true, false, 3, 67, 10), w, 2, "3", 0xA9A9B3, FloatSize.Small);
            AssertRow(new AttackResolvedEvent(t, 1, 2, "snow_lull", true, false, 0, 100, 10), w, 2, "0", 0xA9A9B3, FloatSize.Small);
            AssertRow(new AttackResolvedEvent(t, 1, 2, "bump", false, false, 0, 100, 10), w, 2, "빗나감", 0xBFE3FF, FloatSize.Word);
            AssertRow(new HpChangedEvent(t, 2, -3, 7, 10, HpCause.Burn), w, 2, "3", 0xFF9A3C, FloatSize.Normal);
            AssertRow(new HpChangedEvent(t, 2, -4, 6, 10, HpCause.Trap), w, 2, "4", 0xFF6B5A, FloatSize.Normal);
            AssertRow(new HpChangedEvent(t, 2, -1, 6, 10, HpCause.Light), w, 2, "1", 0xFF6B5A, FloatSize.Normal);
            AssertRow(new HpChangedEvent(t, 2, 5, 10, 10, HpCause.Heal), w, 2, "+5", 0x7CE68A, FloatSize.Normal);
            AssertRow(new HpChangedEvent(t, 2, 1, 10, 10, HpCause.NaturalRegen), w, 2, "+1", 0x7CE68A, FloatSize.Small);
            int bad = 0, good = 0;
            foreach (StatusDef d in w.Content.StatusList)
            {
                AssertRow(new StatusAppliedEvent(t, 2, d.Id, 3, false), w, 2, d.Name, d.IsBad ? 0xFFA04Au : 0x8FE3FFu, FloatSize.Word);
                AssertRow(new StatusAppliedEvent(t, 2, d.Id, 3, true), w, 2, d.Name, d.IsBad ? 0xFFA04Au : 0x8FE3FFu, FloatSize.Word);
                if (d.IsBad) bad++;
                else good++;
            }
            Assert.AreEqual(7, bad, "CONTENT §4: 7 bad statuses");
            Assert.AreEqual(4, good, "4 good statuses");
            AssertRow(new StatusResistedEvent(t, 2, "burn", ResistReason.Immune), w, 2, "면역", 0xC8C8D0, FloatSize.Word);
            AssertRow(new StatusResistedEvent(t, 2, "dazed", ResistReason.DazeImmune), w, 2, "면역", 0xC8C8D0, FloatSize.Word);
            Assert.IsFalse(FloatTexts.TryFor(new StatusResistedEvent(t, 2, "asleep", ResistReason.Weaker), w, out _), "Weaker: none");
            AssertRow(new LeveledUpEvent(t, 1, 6, 2), w, 1, "레벨 업!", 0xB6F27A, FloatSize.Word);
            AssertRow(new EvolvedEvent(t, 1, "sparknut", "hearthtail"), w, 1, "진화!", 0xFFE08A, FloatSize.Word);
            AssertRow(new RecruitAttemptedEvent(t, 2, 50, true, 1), w, 2, "영입!", 0xFF9EC8, FloatSize.Word);
            AssertRow(new RecruitAttemptedEvent(t, 2, 50, false, 1), w, 2, "실패", 0xC8C8D0, FloatSize.Word);
            AssertRow(new MoveLearnedEvent(t, 1, "cinder_nip", 1, null), w, 1, "새 기술!", 0x8FE3FF, FloatSize.Word);
            Assert.IsFalse(FloatTexts.TryFor(new HpChangedEvent(t, 2, -6, 10, 16, HpCause.Attack), w, out _), "an attack's HpChanged: the AttackResolved shows it");
            Assert.IsFalse(FloatTexts.TryFor(new ExpGainedEvent(t, 1, 5, 10), w, out _), "experience: no text");
            Assert.AreEqual((Color32)FxColors.Hex(0xF4F1E8), (Color32)FxColors.WaitDots, "the wait dots colour");
            Assert.AreEqual("...", InputRouter.WaitDots);
        }

        /// <summary>P-13 AC-05 (played rows): the hero's wait shows "..." (Normal, #F4F1E8) over the hero; a level-up from
        /// experience shows "레벨 업!" over the member.</summary>
        [Test]
        public void P13_AC05_PlayedWaitDotsAndLevelUp()
        {
            FxRig rig = FxRig.Start(Duel);
            int hero = rig.Session.World.Hero.Id;
            rig.Press(GameKey.Space);
            FloatingText dots = rig.TextOf(hero, "...");
            Assert.IsNotNull(dots, "the wait dots over the hero");
            Assert.AreEqual(FloatSize.Normal, dots.Size);
            Assert.AreEqual((Color32)FxColors.WaitDots, dots.Color);
            rig.Settle();
            rig.Frame(1f);
            rig.Player.Enqueue(rig.Session.Testing.GiveExp(hero, 5000));
            for (int i = 0; i < 10 && rig.TextOf(hero, FloatTexts.LevelUpWord) == null; i++) rig.Frame(0.05f);
            FloatingText up = rig.TextOf(hero, FloatTexts.LevelUpWord);
            Assert.IsNotNull(up, "레벨 업! over the hero");
            Assert.AreEqual((Color32)FxColors.Growth, up.Color);
            Assert.AreEqual(FloatSize.Word, up.Size);
            Assert.IsNotNull(rig.App.Services.Words, "premise: the word layer draws words");
        }

        /// <summary>P-13 AC-06 + IC-21l ②: five texts on one creature 0.05 s apart → four live (the oldest went).</summary>
        [Test]
        public void P13_AC06_AtMostFourPerCreature()
        {
            FxRig rig = FxRig.Start(Duel);
            string before = rig.Session.Fingerprint();
            int hero = rig.Session.World.Hero.Id;
            Pos cell = rig.Session.World.Hero.Pos;
            var shown = new List<FloatingText>();
            for (int i = 0; i < 5; i++)
            {
                shown.Add(rig.Board.ShowText(hero, cell, (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), FxColors.Damage,
                    FloatSize.Normal));
                rig.Frame(0f);
                rig.Frame(0.05f);
            }
            Assert.AreEqual(FloatingTextLayer.MaxPerCreature, rig.Board.Text.CountFor(hero), "four live");
            Assert.AreEqual(4, rig.Board.Text.CountFor(hero));
            Assert.IsFalse(new List<FloatingText>(rig.Board.Text.Items).Contains(shown[0]), "the oldest was removed");
            Assert.AreEqual(before, rig.Session.Fingerprint());
        }

        /// <summary>
        /// P-13 AC-07: a sleeping wild gets a weaker asleep (StatusResisted Weaker) → no text, no effect request, no particle; a fire
        /// wild given burn (Immune) → "면역" and one sfx_resist.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void P13_AC07_WeakerIsSilentImmuneShowsTheWord(bool immune)
        {
            PutSpec target = null;
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Hero("sparknut", 5, 1, 2);
                target = immune
                    ? b.Put("foxfire", 1, Side.Wild, 4, 2).Ai(WildAiState.Sleeping).Next(100)
                    : b.Put("clodpup", 1, Side.Wild, 4, 2).Status("asleep", 8).Ai(WildAiState.Sleeping).Next(100);
                b.ApplyAt(0.5, target, immune ? "burn" : "asleep", 1);   // during the hero's wait
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int id = target.Id;
            Assert.IsTrue(rig.Board.IsCreatureShown(id), "premise: shown");
            int req0 = rig.Sound.Requests.Count, particles0 = rig.Board.Particles.CombatSpawned + rig.Board.Particles.AmbientSpawned;
            rig.Press(GameKey.Space);
            StatusResistedEvent r = FxRig.First<StatusResistedEvent>(rig.Session.LastResult, e => e.Id == id);
            Assert.IsNotNull(r, "premise: resisted");
            Assert.AreEqual(immune ? ResistReason.Immune : ResistReason.Weaker, r.Reason, "premise: the reason");
            for (int i = 0; i < 10; i++) rig.Frame(0.05f);
            int texts = 0;
            foreach (FloatingText t in rig.Board.Text.Items)
            {
                if (t.CreatureId == id) texts++;
            }
            if (immune)
            {
                Assert.IsNotNull(rig.TextOf(id, FloatTexts.ImmuneWord), "면역");
                Assert.AreEqual(1, rig.RequestsOf("sfx_resist", req0), "one sfx_resist");
            }
            else
            {
                Assert.AreEqual(0, texts, "no text");
                int other = 0;
                string others = "";
                for (int i = req0; i < rig.Sound.Requests.Count; i++)
                {
                    // 064: a guide toast (row 48, sfx_ui_*) is not the status's sound.
                    string rid = rig.Sound.Requests[i].Id;
                    if (rid == "sfx_step" || rid == "sfx_wait" || rid.StartsWith("sfx_ui_", System.StringComparison.Ordinal)) continue;
                    other++;
                    others += " " + rig.Sound.Requests[i].Id;
                }
                Assert.AreEqual(0, rig.RequestsOf("sfx_resist", req0), "no resist sound");
                Assert.AreEqual(0, other, "no effect request for the resisted status:" + others);
                Assert.AreEqual(particles0, rig.Board.Particles.CombatSpawned + rig.Board.Particles.AmbientSpawned, "no particle");
            }
            rig.Settle();
            rig.AssertRulesUnchanged();
        }
    }
}
