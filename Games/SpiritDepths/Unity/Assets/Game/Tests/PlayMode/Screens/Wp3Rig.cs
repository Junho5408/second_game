using System;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// 062 (WP3) helpers: an app with short injected music (every P-66 id, 2 s tracks, the DS-34 playlists <c>bgm_moss</c> /
    /// <c>bgm_kiln</c>) so the logical music (§1.10) does not depend on the shipped music.json; frame driving with a fixed dt; the
    /// CODING_CONVENTION §4 fingerprint check against a bare session given the same commands.
    /// </summary>
    internal sealed class Wp3Rig
    {
        public const float Dt = 0.01f;

        /// <summary>2 s tracks (120 bpm, 1 bar of 4): bgm_title, the four region tracks, bgm_boss, bgm_boss_finale, bgm_victory.</summary>
        public static readonly string[] ShortTracks =
        {
            "bgm_title", "bgm_moss_a", "bgm_moss_b", "bgm_kiln_a", "bgm_kiln_b", "bgm_boss", "bgm_boss_finale", "bgm_victory",
        };

        public const double ShortLength = 2.0;

        public readonly GameApp App;
        public GameSession Session { get; private set; }
        public readonly System.Collections.Generic.List<Command> Issued = new System.Collections.Generic.List<Command>();
        private Func<ContentDb, ScenarioBuilder> _scenario;

        private Wp3Rig(GameApp app)
        {
            App = app;
        }

        /// <summary>The music.json of <see cref="ShortTracks"/> + the two playlists.</summary>
        public static string ShortMusicJson()
        {
            var sb = new System.Text.StringBuilder("{\"version\": 1, \"tracks\": [");
            for (int i = 0; i < ShortTracks.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append("{\"id\": \"").Append(ShortTracks[i]).Append("\", \"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.3, ")
                  .Append("\"voices\": [{\"wave\": \"sine\", \"gain\": 0.3, \"notes\": \"C4/4\"}]}");
            }
            sb.Append("], \"playlists\": [{\"id\": \"bgm_moss\", \"tracks\": [\"bgm_moss_a\", \"bgm_moss_b\"]}, ")
              .Append("{\"id\": \"bgm_kiln\", \"tracks\": [\"bgm_kiln_a\", \"bgm_kiln_b\"]}]}");
            return sb.ToString();
        }

        /// <summary>The shipped sfx.json with <see cref="ShortMusicJson"/>.</summary>
        public static AudioLibrary ShortLibrary()
        {
            var sfx = Resources.Load<TextAsset>(SoundBoard.ResourcesFolder + "sfx");
            return AudioLibrary.Parse(sfx != null ? sfx.text : null, ShortMusicJson());
        }

        /// <summary>Boot with the short music (synthesis as asked) and let the boot fade finish.</summary>
        public static Wp3Rig Boot(ISaveStore store = null, bool synthesize = false)
        {
            AppOptions o = AppOptions.ForTests(store);
            o.Audio = ShortLibrary();
            o.MusicSynthesis = synthesize;
            GameApp app = GameApp.Boot(o);
            AppRig.Settle(app);
            return new Wp3Rig(app);
        }

        /// <summary>Boot + attach a scenario (the run's screen is shown at once).</summary>
        public static Wp3Rig Start(Func<ContentDb, ScenarioBuilder> scenario, ISaveStore store = null, bool synthesize = false)
        {
            Wp3Rig rig = Boot(store, synthesize);
            rig.Attach(scenario);
            return rig;
        }

        public void Attach(Func<ContentDb, ScenarioBuilder> scenario)
        {
            _scenario = scenario;
            Session = AppRig.Attach(App, scenario(Db));
            Issued.Clear();
        }

        public ContentDb Db => AppRig.Db(App);
        public AppServices S => App.Services;
        public TransitionDirector Director => App.Services.Transitions;
        public Runtime.Systems.MusicDirector Music => App.Services.Sound.Music;

        /// <summary>One frame with a key (records the command the router issued).</summary>
        public void Press(GameKey key, float dt = 0f) => Input(InputFrame.Key(key), dt);

        public void Input(InputFrame f, float dt = 0f)
        {
            Command before = S.Router.LastIssued;
            App.ProcessFrame(f, dt);
            Command after = S.Router.LastIssued;
            if (after != null && !ReferenceEquals(before, after)) Issued.Add(after);
        }

        public void Frame(float dt = Dt) => App.ProcessFrame(InputFrame.None, dt);

        /// <summary>Frames of <see cref="Dt"/> for <paramref name="seconds"/> (rounded to frames).</summary>
        public void Run(float seconds)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++) Frame();
        }

        /// <summary>Frames of <see cref="Dt"/> until <paramref name="until"/> (at most <paramref name="max"/>); returns the frames run.</summary>
        public int RunUntil(Func<bool> until, int max = 2000)
        {
            int n = 0;
            while (n < max && !until())
            {
                Frame();
                n++;
            }
            Assert.IsTrue(until(), "the awaited state came within " + max + " frames");
            return n;
        }

        /// <summary>A key on a 0 s frame, then <see cref="Dt"/> frames until a floor card runs: that frame's step 4 began it, so the
        /// next frame is card time Dt.</summary>
        public void PressUntilCard(GameKey key)
        {
            Press(key);
            RunUntil(() => Director.CardActive, 300);
        }

        /// <summary>CODING_CONVENTION §4: the played session equals a bare session given the same commands.</summary>
        public void AssertRulesUnchanged()
        {
            GameSession bare = _scenario(Db).Build();
            foreach (Command c in Issued) bare.Submit(c);
            Assert.AreEqual(bare.Fingerprint(), Session.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>CODING_CONVENTION §4 for a run started from the title (no scenario): the host's session equals
        /// <c>ScenarioBuilder.FromNewRun</c>(the options' seed, starter <paramref name="starter"/>) given the same commands (review 062 W-1).</summary>
        public void AssertNewRunUnchanged(int starter = 0)
        {
            Assert.IsTrue(S.Options.Seed.HasValue, "premise: a fixed seed");
            GameSession bare = ScenarioBuilder.FromNewRun(Db, S.Options.Seed.Value, Db.Starters[starter].Id).Build();
            foreach (Command c in Issued) bare.Submit(c);
            Assert.AreEqual(bare.Fingerprint(), S.Host.Session.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>Stairs under the hero on floor <paramref name="floor"/> (Enter = Descend).</summary>
        public static Func<ContentDb, ScenarioBuilder> OnStairs(int floor, uint seed = 3)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(7, 5).Floor(floor);
                b.Seed(seed);
                b.Stairs(3, 2);
                b.Hero("hearthtail", 12, 3, 2);
                return b;
            };
        }

        public int Commands => S.Router.CommandsIssued;
    }
}
