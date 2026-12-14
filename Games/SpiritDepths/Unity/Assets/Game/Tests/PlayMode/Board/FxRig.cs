using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// 060 presentation test helpers: frame driving, the commands the router issued, the CODING_CONVENTION §4 "연출이 규칙을 바꾸지
    /// 않음" check (the same scenario and commands straight to Core → the same fingerprint) and event lookups.
    /// </summary>
    internal sealed class FxRig
    {
        public const float Ap = 1f / 16f;

        public readonly GameApp App;
        public readonly GameSession Session;
        public readonly List<Command> Issued = new List<Command>();
        private readonly Func<ContentDb, ScenarioBuilder> _scenario;
        private readonly List<Action<GameSession>> _replay = new List<Action<GameSession>>();

        private FxRig(GameApp app, GameSession s, Func<ContentDb, ScenarioBuilder> scenario)
        {
            App = app;
            Session = s;
            _scenario = scenario;
        }

        /// <summary>Boots the app and attaches the scenario (built once for the app, again for the rules check).
        /// <paramref name="clipLessArt"/>: the shipped art without the DS-33 creature clips (<see cref="ShippedArt.ClipLess"/> — tests
        /// of the clip fallbacks, 062 from 063). <paramref name="art"/> (073): an art library made from the content (e.g.
        /// <see cref="ShippedArt.ClipLess"/> with an edit); it wins over <paramref name="clipLessArt"/>.</summary>
        public static FxRig Start(Func<ContentDb, ScenarioBuilder> scenario, Action<FxSettings> fx = null, bool clipLessArt = false,
            Func<ContentDb, PixelArtLibrary> art = null)
        {
            GameApp app = art != null ? ShippedArt.BootWith(art) : clipLessArt ? ShippedArt.BootClipLess() : AppRig.Boot();
            GameSession s = AppRig.Attach(app, scenario(AppRig.Db(app)));
            fx?.Invoke(app.Services.Fx);   // after the attach (the profile settings are applied there)
            return new FxRig(app, s, scenario);
        }

        public ContentDb Db => AppRig.Db(App);
        public BoardView Board => App.Services.Board;
        public EventPlayer Player => App.Services.Player;
        public SoundBoard Sound => App.Services.Sound;

        /// <summary>One frame with a key; records the command the router issued (if a new one).</summary>
        public void Press(GameKey key, float dt = 0f)
        {
            Command before = App.Services.Router.LastIssued;
            App.ProcessFrame(InputFrame.Key(key), dt);
            Command after = App.Services.Router.LastIssued;
            if (after != null && !ReferenceEquals(before, after))
            {
                Issued.Add(after);
                _replay.Add(bare => bare.Submit(after));
            }
        }

        /// <summary>
        /// 064 (review F-9): clicks the UI button <paramref name="name"/> (<see cref="UiRoot.Click"/>) and records the command the router
        /// issued (if a new one) like <see cref="Press"/>; its replay also runs the automation's Continue steps (auto rest / travel) to
        /// their end, as the router does when nothing interrupts it. Returns whether the button ran.
        /// </summary>
        public bool Click(string name)
        {
            Command before = App.Services.Router.LastIssued;
            bool ran = App.Services.Ui.Click(name);
            Command after = App.Services.Router.LastIssued;
            if (after != null && !ReferenceEquals(before, after))
            {
                Issued.Add(after);
                _replay.Add(bare =>
                {
                    bare.Submit(after);
                    for (int i = 0; i < 10000 && bare.State == SessionState.AutoActive; i++) bare.Continue();
                });
            }
            return ran;
        }

        /// <summary>064: a step made outside a command (the session's test hooks — GiveExp, …): played now and replayed in the same
        /// order by <see cref="AssertRulesUnchanged"/>.</summary>
        public StepResult Outside(Func<GameSession, StepResult> step)
        {
            StepResult r = step(Session);
            _replay.Add(bare => step(bare));
            Player.Enqueue(r);
            return r;
        }

        /// <summary>064: a command sent straight to the session (bypassing the router — e.g. the hooks' commands), played and replayed.</summary>
        public StepResult Submit(Command c)
        {
            StepResult r = Session.Submit(c);
            Issued.Add(c);
            _replay.Add(bare => bare.Submit(c));
            App.Services.Router.OnSubmitted(c, r);
            Player.Enqueue(r);
            return r;
        }

        public void Frame(float dt) => App.ProcessFrame(InputFrame.None, dt);

        /// <summary>Frames of <paramref name="dt"/> until nothing plays and nothing is buffered.</summary>
        public void Settle(float dt = 0.05f, int max = 400)
        {
            for (int i = 0; i < max; i++)
            {
                if (!App.IsPlaying && !App.Services.Router.Buffer.HasValue && !App.Services.Router.AutoPhase &&
                    Session.State != SessionState.AutoActive) return;
                Frame(dt);
            }
        }

        /// <summary>CODING_CONVENTION §4: the played session equals a bare session given the same commands.</summary>
        public void AssertRulesUnchanged()
        {
            GameSession bare = _scenario(Db).Build();
            foreach (Action<GameSession> step in _replay) step(bare);
            Assert.AreEqual(bare.Fingerprint(), Session.Fingerprint(), "the presentation did not change the rules");
        }

        public static T First<T>(StepResult r, Func<T, bool> match = null) where T : GameEvent
        {
            foreach (GameEvent e in r.Events)
            {
                if (e is T t && (match == null || match(t))) return t;
            }
            return null;
        }

        public static int Count<T>(StepResult r, Func<T, bool> match = null) where T : GameEvent
        {
            int n = 0;
            foreach (GameEvent e in r.Events)
            {
                if (e is T t && (match == null || match(t))) n++;
            }
            return n;
        }

        /// <summary>Live texts of a creature with that text.</summary>
        public FloatingText TextOf(int creatureId, string text)
        {
            foreach (FloatingText t in Board.Text.Items)
            {
                if (t.CreatureId == creatureId && t.Text == text) return t;
            }
            return null;
        }

        /// <summary>Effect requests of an id since <paramref name="from"/> (an index into <see cref="SoundBoard.Requests"/>).</summary>
        public int RequestsOf(string id, int from)
        {
            int n = 0;
            IReadOnlyList<SfxRequest> list = Sound.Requests;
            for (int i = Math.Max(0, from); i < list.Count; i++)
            {
                if (list[i].Id == id) n++;
            }
            return n;
        }

        public SfxRequest? LastRequest(string id)
        {
            IReadOnlyList<SfxRequest> list = Sound.Requests;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].Id == id) return list[i];
            }
            return null;
        }
    }
}
