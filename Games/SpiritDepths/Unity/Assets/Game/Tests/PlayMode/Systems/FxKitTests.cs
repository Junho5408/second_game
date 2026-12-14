using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// SPIRITDEPTHS-058 presentation kit (IC-21b, IC-21e): <see cref="Ease"/> curves of PRESENTATION §1.2, <see cref="Tween"/>,
    /// <see cref="ScreenFader"/> (P-01 timing, busy requests ignored), <see cref="KeyMap"/> (F-027 5: default table, swap rule, profile
    /// round trip, invalid table → default, <c>{키:…}</c>) and <see cref="AppSettings.Apply"/>.
    /// </summary>
    public class FxKitTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        [Test]
        public void IC21b_EaseCurvesOfSection1_2()
        {
            Assert.AreEqual(0.5f, Ease.Apply(EaseKind.Linear, 0.5f), 1e-5f);
            Assert.AreEqual(0.25f, Ease.Apply(EaseKind.InQuad, 0.5f), 1e-5f);
            Assert.AreEqual(0.75f, Ease.Apply(EaseKind.OutQuad, 0.5f), 1e-5f);
            Assert.AreEqual(0.875f, Ease.Apply(EaseKind.OutCubic, 0.5f), 1e-5f);
            Assert.AreEqual(0.5f, Ease.Apply(EaseKind.InOutSine, 0.5f), 1e-5f);
            float peak = 0f;
            for (int i = 0; i <= 100; i++) peak = System.Math.Max(peak, Ease.Apply(EaseKind.OutBack, i / 100f));
            Assert.AreEqual(1.10f, peak, 0.01f, "OutBack peaks about 1.10");
            foreach (EaseKind k in new[] { EaseKind.Linear, EaseKind.InQuad, EaseKind.OutQuad, EaseKind.OutCubic, EaseKind.InOutSine, EaseKind.OutBack })
            {
                Assert.AreEqual(0f, Ease.Apply(k, 0f), 1e-5f, k + " starts at 0");
                Assert.AreEqual(1f, Ease.Apply(k, 1f), 1e-5f, k + " ends at 1");
                Assert.AreEqual(1f, Ease.Apply(k, 7f), 1e-5f, k + " clamps t");
                Assert.AreEqual(0f, Ease.Apply(k, float.NaN), 1e-5f, k + " NaN → 0");
            }
            Assert.AreEqual(0f, Ease.Pulse(0f, 2f), 1e-5f);
            Assert.AreEqual(1f, Ease.Pulse(1f, 2f), 1e-5f);
            Assert.AreEqual(0f, Ease.Pulse(1f, 0f), "period ≤ 0 → 0");
        }

        /// <summary>P-07 Exp(k): k = 18 → 83.5 % after 0.10 s, never past the target.</summary>
        [Test]
        public void IC21b_ExpFollowNeverOvershoots()
        {
            Assert.AreEqual(0.835f, Ease.Exp(0f, 1f, 18f, 0.10f), 0.001f);
            Assert.AreEqual(0.451f, Ease.Exp(0f, 1f, 6f, 0.10f), 0.001f);
            Assert.AreEqual(0.3f, Ease.Exp(0.3f, 1f, 18f, 0f), "dt 0 → unchanged");
            Assert.LessOrEqual(Ease.Exp(0f, 1f, 18f, 100f), 1f);
        }

        [Test]
        public void IC21b_TweenUsesOnlyTickedTime()
        {
            var t = new Tween(10f, 20f, 0.2f, EaseKind.Linear, 0.1f);
            Assert.AreEqual(10f, t.Value);
            t.Tick(0.1f);
            Assert.AreEqual(10f, t.Value, 1e-4f, "still in the delay");
            t.Tick(0.1f);
            Assert.AreEqual(15f, t.Value, 1e-3f, "half way");
            Assert.IsFalse(t.Done);
            t.Tick(0.2f);
            Assert.IsTrue(t.Done);
            Assert.AreEqual(20f, t.Value);
            Assert.AreEqual(0.3f, t.Elapsed, 1e-5f, "capped at delay + seconds");
            var zero = new Tween(1f, 2f, 0f, EaseKind.OutQuad);
            Assert.IsTrue(zero.Done, "seconds 0 → done at once");
            Assert.AreEqual(2f, zero.Value);
        }

        /// <summary>P-01 AC-01/02 on the fader alone: out 0.20 s (alpha (t/0.20)²), atBlack once on the black frame, in 0.30 s
        /// ((1 − t/0.30)²). A request while busy is ignored (P-01 AC-06).</summary>
        [Test]
        public void P01_FaderTimingAndBusyRequestsAreIgnored()
        {
            var f = new ScreenFader();
            int black = 0, second = 0;
            Assert.IsTrue(f.Transition(0.20f, () => black++, 0.30f));
            Assert.IsFalse(f.Transition(0.20f, () => second++, 0.30f), "busy → ignored");
            f.Tick(0.10f);
            Assert.AreEqual(0.25f, f.Alpha, 0.02f, "(0.10/0.20)²");
            Assert.AreEqual(0, black);
            f.Tick(0.10f);
            Assert.AreEqual(1f, f.Alpha);
            Assert.AreEqual(1, black, "atBlack ran on the black frame");
            f.Tick(0.15f);
            Assert.AreEqual(0.25f, f.Alpha, 0.02f, "(1 − 0.5)²");
            Assert.IsFalse(f.Busy, "fading in is not busy");
            f.Tick(0.15f);
            Assert.AreEqual(0f, f.Alpha);
            Assert.AreEqual(1, black);
            Assert.AreEqual(0, second, "the ignored request never runs");
        }

        /// <summary>P-01 hold column: the cover stays black for the hold, then fades in.</summary>
        [Test]
        public void P01_HoldKeepsTheCoverBlack()
        {
            var f = new ScreenFader();
            f.Transition(0.30f, null, 0.80f, 0.10f);
            f.Tick(0.30f);
            Assert.AreEqual(1f, f.Alpha);
            f.Tick(0.05f);
            Assert.AreEqual(1f, f.Alpha, "held");
            Assert.IsTrue(f.Busy, "the hold is busy");
            f.Tick(0.05f);
            f.Tick(0.40f);
            Assert.AreEqual(0.25f, f.Alpha, 0.02f, "(1 − 0.40/0.80)²");
        }

        [Test]
        public void P01_ZeroOutRunsAtBlackInTheCall()
        {
            var f = new ScreenFader();
            int black = 0;
            f.Transition(0f, () => black++, 0.5f);
            Assert.AreEqual(1, black);
            Assert.AreEqual(1f, f.Alpha);
        }

        [Test]
        public void F027_5_DefaultKeyTable()
        {
            KeyMap k = KeyMap.Default();
            void Has(GameKey key, KeyAction a)
            {
                Assert.IsTrue(k.TryAction(key, out KeyAction got), key + " is bound");
                Assert.AreEqual(a, got, key.ToString());
            }
            Has(GameKey.W, KeyAction.MoveN);
            Has(GameKey.Up, KeyAction.MoveN);
            Has(GameKey.D, KeyAction.MoveE);
            Has(GameKey.Space, KeyAction.WaitOrPickUp);
            Has(GameKey.Z, KeyAction.Rest);
            Has(GameKey.G, KeyAction.PickUp);
            Has(GameKey.Q, KeyAction.Approach);
            Has(GameKey.Tab, KeyAction.NextTarget);
            Has(GameKey.R, KeyAction.Resume);
            Has(GameKey.E, KeyAction.Examine);
            Has(GameKey.X, KeyAction.Examine);
            Has(GameKey.Enter, KeyAction.Descend);
            Has(GameKey.Period, KeyAction.Descend);
            Has(GameKey.F4, KeyAction.Focus);
            Assert.IsFalse(k.TryAction(GameKey.C, out _), "C is unbound by default");
            Assert.IsFalse(k.TryAction(GameKey.Num7, out _), "keypad keys are fixed, not in the table");
        }

        /// <summary>F-027 5 swap: a key already used moves its old slot to this slot's previous key.</summary>
        [Test]
        public void F027_5_AssignSwapsTheOtherSlot()
        {
            KeyMap k = KeyMap.Default().Assign(KeyAction.MoveE, 0, GameKey.L);
            Assert.AreEqual(GameKey.L, k.Get(KeyAction.MoveE, 0));
            Assert.AreEqual(GameKey.D, k.Get(KeyAction.Log, 0), "Log slot 1 got D (swap)");
            k = k.Assign(KeyAction.Log, 0, null);
            Assert.IsNull(k.Get(KeyAction.Log, 0), "null empties the slot");
            Assert.Throws<System.ArgumentException>(() => k.Assign(KeyAction.Log, 0, GameKey.Escape), "Esc is fixed");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => k.Assign(KeyAction.Log, 2, GameKey.K));
            Assert.AreEqual(GameKey.L, KeyMap.Default().Get(KeyAction.Log, 0), "Assign returns a new map");
        }

        [Test]
        public void DS21_KeysRoundTripThroughTheProfileShape()
        {
            KeyMap k = KeyMap.Default().Assign(KeyAction.Log, 0, GameKey.K).Assign(KeyAction.NextTarget, 0, GameKey.V);
            IReadOnlyDictionary<string, IReadOnlyList<string>> saved = k.ToSettings();
            Assert.AreEqual(KeyMap.ActionCount, saved.Count);
            KeyMap back = KeyMap.FromSettings(saved);
            Assert.AreEqual(GameKey.K, back.Get(KeyAction.Log, 0));
            Assert.AreEqual(GameKey.V, back.Get(KeyAction.NextTarget, 0));
            Assert.AreEqual(k.ToString(), back.ToString());
        }

        /// <summary>F-027 5: an invalid table (unknown key, fixed key, one key twice, wrong slot count, unknown action) → the whole default.</summary>
        [Test]
        public void F027_5_InvalidTableIsTheDefault()
        {
            string def = KeyMap.Default().ToString();
            var bad = new List<Dictionary<string, IReadOnlyList<string>>>
            {
                new Dictionary<string, IReadOnlyList<string>> { ["log"] = new[] { "NoSuchKey", null } },
                new Dictionary<string, IReadOnlyList<string>> { ["log"] = new[] { "Escape", null } },
                new Dictionary<string, IReadOnlyList<string>> { ["log"] = new[] { "K", null }, ["bag"] = new[] { "K", null } },
                new Dictionary<string, IReadOnlyList<string>> { ["log"] = new[] { "K" } },
                new Dictionary<string, IReadOnlyList<string>> { ["no_such_action"] = new[] { "K", null } },
            };
            foreach (Dictionary<string, IReadOnlyList<string>> t in bad)
                Assert.AreEqual(def, KeyMap.FromSettings(t).ToString());
            Assert.AreEqual(def, KeyMap.FromSettings(null).ToString());
            // A partial valid table: the missing actions get their defaults unless the key is taken.
            KeyMap partial = KeyMap.FromSettings(new Dictionary<string, IReadOnlyList<string>> { ["log"] = new[] { "I", null } });
            Assert.AreEqual(GameKey.I, partial.Get(KeyAction.Log, 0));
            Assert.IsNull(partial.Get(KeyAction.Bag, 0), "I already used by log → bag slot stays empty");
        }

        [Test]
        public void F027_5_FormatReplacesKeyPlaceholders()
        {
            KeyMap k = KeyMap.Default();
            string name = KeyMap.DisplayName(KeyAction.Bag);
            Assert.AreEqual("가방: " + KeyMap.KeyName(GameKey.I), k.Format("가방: {키:" + name + "}"));
            Assert.AreEqual("x {키:없는 동작} y", k.Format("x {키:없는 동작} y"), "unknown name kept");
            Assert.IsNull(k.Format(null));
            KeyMap empty = k.Assign(KeyAction.Bag, 0, null);
            Assert.AreEqual(KeyMap.NoKeyLabel, empty.KeyLabel(KeyAction.Bag));
        }

        /// <summary>AppSettings.Apply sends one profile's settings to every service (IC-19d → IC-21e).</summary>
        [Test]
        public void IC21e_AppSettingsApplyReachesEveryService()
        {
            GameApp app = AppRig.Boot();
            AppServices s = app.Services;
            // review 058 W-1r / QA 059 (review 059 W-7): a running session keeps its state. The boot ends on the title with no
            // session, so a run is attached first and the rules-unchanged check always runs.
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession running = AppRig.Attach(app, b);
            Assert.IsNotNull(s.Host?.Session, "premise: a session runs");
            string before = running.Fingerprint();
            KeyMap keys = KeyMap.Default().Assign(KeyAction.Log, 0, GameKey.K);
            Settings x = Settings.Default
                .WithBasics(30, 40, true, false)
                .WithScreenFx(ScreenFxLevel.Weak)
                .WithHoldToWalk(false)
                .WithZoomOffset(1)
                .WithKeys(keys.ToSettings());
            AppSettings.Apply(s, x);
            Assert.IsTrue(s.Fx.Fast);
            Assert.AreEqual(ScreenFxLevel.Weak, s.Fx.ScreenFx);
            Assert.IsFalse(s.Router.HoldToWalk);
            Assert.AreEqual(1, s.Camera.ZoomOffset);
            Assert.AreEqual(GameKey.K, s.Keys.Get(KeyAction.Log, 0));
            Assert.AreEqual(before, running.Fingerprint(), "applying settings changed no rule state");
        }

        /// <summary>064 (IC-21g / IC-21k, P-40): the profile's grid switch reaches <c>Board.ShowGrid</c> on attach and through
        /// <see cref="AppSettings.Apply"/>; 066 draws the grid from it.</summary>
        [Test]
        public void IC21k_GridSettingReachesTheBoard()
        {
            GameApp app = AppRig.Boot();
            AppServices s = app.Services;
            Assert.IsFalse(s.Board.ShowGrid, "premise: off before any profile");
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession running = b.Build();
            GameHost host = GameHost.Attach(running, new MemorySaveStore());
            host.UpdateSettings(Settings.Default.WithGrid(true));
            string before = running.Fingerprint();
            app.AttachHost(host);
            Assert.IsTrue(s.Board.ShowGrid, "a profile with the grid on turns it on at attach");
            AppSettings.Apply(s, Settings.Default.WithGrid(false));
            Assert.IsFalse(s.Board.ShowGrid, "Apply with the grid off turns it off");
            AppSettings.Apply(s, Settings.Default.WithGrid(true));
            Assert.IsTrue(s.Board.ShowGrid, "and on again");
            Assert.AreEqual(before, running.Fingerprint(), "applying settings changed no rule state");
        }
    }
}
