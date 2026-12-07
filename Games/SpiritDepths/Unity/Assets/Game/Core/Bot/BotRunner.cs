using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Bot
{
    /// <summary>
    /// Runs the <see cref="ReferenceBot"/> on a new run with Core only (F-025, IC-16). Single-threaded and deterministic: the same
    /// (content, rules, seed, starter, limits) always gives the same result. A Travel/Rest is continued step by step until it
    /// stops (each continuation is a hero turn, not a command). A command the session rejects is followed by a Wait, so a bad
    /// decision can never loop without time passing.
    /// </summary>
    public static class BotRunner
    {
        private const ulong FnvOffset = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        /// <summary>
        /// Plays seed <paramref name="seed"/> with <paramref name="starterId"/> until the run ends, the world time reaches
        /// <paramref name="maxTime"/> turns, or <paramref name="maxCommands"/> commands were submitted (then Result = None).
        /// rules null → <see cref="RuleSetFactory.CreateDefault"/>. Negative limits → <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public static BotRunResult Run(ContentDb db, RuleSet rules, uint seed, string starterId, int maxTime = 15000, int maxCommands = 60000)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (maxTime < 0) throw new ArgumentOutOfRangeException(nameof(maxTime));
            if (maxCommands < 0) throw new ArgumentOutOfRangeException(nameof(maxCommands));
            GameSession s = GameSession.NewRun(db, seed, starterId, rules);
            World w = s.World;
            var rec = new Recorder(w);
            rec.Observe(s.LastResult);
            var bot = new ReferenceBot();
            GameTime limit = GameTime.FromTurns(maxTime);
            int commands = 0, rejected = 0;
            while (!w.Run.Ended && w.Now < limit && commands < maxCommands)
            {
                rec.HeroTurn();
                StepResult r = s.Submit(bot.Decide(s));
                commands++;
                rec.Observe(r);
                if (!r.Accepted)
                {
                    rejected++;
                    rec.Observe(s.Submit(Command.Wait()));
                    commands++;
                }
                while (s.State == SessionState.AutoActive && !w.Run.Ended && w.Now < limit)
                {
                    rec.HeroTurn();
                    rec.Observe(s.Continue());
                }
            }
            return rec.Finish(seed, starterId, commands, rejected, Digest(s.Fingerprint()));
        }

        /// <summary>
        /// F-001 AC-03: the first <paramref name="count"/> commands the bot submits on a new run (a rejected command is followed
        /// by the Wait the runner submits; Travel/Rest are continued to their stop with <c>RunAuto</c> before the next
        /// decision). Replaying them the same way on a new run of the same seed and starter reproduces the run. Fewer when the
        /// run ends first.
        /// </summary>
        public static IReadOnlyList<Command> RecordCommands(ContentDb db, RuleSet rules, uint seed, string starterId, int count)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            GameSession s = GameSession.NewRun(db, seed, starterId, rules);
            var bot = new ReferenceBot();
            var list = new List<Command>(count);
            while (list.Count < count && !s.World.Run.Ended)
            {
                Command c = bot.Decide(s);
                list.Add(c);
                if (!s.Submit(c).Accepted && list.Count < count)
                {
                    s.Submit(Command.Wait());
                    list.Add(Command.Wait());
                }
                if (s.State == SessionState.AutoActive) s.RunAuto();
            }
            return list.AsReadOnly();
        }

        /// <summary>Replays <paramref name="commands"/> the way <see cref="RecordCommands"/> submitted them (Travel/Rest run to
        /// their stop after each command). Stops early when the run ends.</summary>
        internal static void Replay(GameSession s, IReadOnlyList<Command> commands)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (commands == null) throw new ArgumentNullException(nameof(commands));
            for (int i = 0; i < commands.Count && !s.World.Run.Ended; i++)
            {
                s.Submit(commands[i]);
                if (s.State == SessionState.AutoActive) s.RunAuto();
            }
        }

        /// <summary>FNV-1a 64 of the UTF-16 code units, 16 lowercase hex digits.</summary>
        internal static string Digest(string text)
        {
            ulong h = FnvOffset;
            unchecked
            {
                for (int i = 0; i < text.Length; i++)
                {
                    h ^= text[i];
                    h *= FnvPrime;
                }
            }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }

        /// <summary>Collects the §13.1 metric material while the run is played.</summary>
        private sealed class Recorder
        {
            private const string Fruit = "glow_fruit";
            private const string SmallFruit = "small_glow_fruit";

            private readonly World _w;
            private readonly int _dim;
            private readonly List<GameTime> _durations = new List<GameTime>();
            private int _bossFloorsEntered;
            private int? _boss1Level, _boss2Level, _boss2Light;
            private int _boss1Allies, _boss2Allies;
            private bool _boss1Won, _lightZero, _dimNoFruit;
            private bool _havePrev;
            private bool _prevBoss;
            private GameTime _prevArrival;

            internal Recorder(World w)
            {
                _w = w;
                _dim = w.Content.Balance.Get("lightDim");
            }

            /// <summary>A hero turn is about to be played: §13.1 "빛 ≤ 희미함 기준(balance.lightDim)이면서 가방에 열매가 하나도
            /// 없는 주인공 차례".</summary>
            internal void HeroTurn()
            {
                Creature hero = _w.Hero;
                if (hero == null || hero.Hp <= 0 || _w.Light > _dim) return;
                if (_w.Bag.Count(Fruit) == 0 && _w.Bag.Count(SmallFruit) == 0) _dimNoFruit = true;
            }

            internal void Observe(StepResult r)
            {
                for (int i = 0; i < r.Events.Count; i++)
                {
                    GameEvent e = r.Events[i];
                    switch (e.Kind)
                    {
                        case EventKind.FloorEntered:
                            Entered((FloorEnteredEvent)e);
                            break;
                        case EventKind.LightChanged:
                            if (((LightChangedEvent)e).Value == 0) _lightZero = true;
                            break;
                        case EventKind.BossDefeated:
                            if (_bossFloorsEntered == 1) _boss1Won = true;
                            break;
                    }
                }
            }

            /// <summary>FloorEntered is the step's last rule event, so the world after the step is the arrival state.</summary>
            private void Entered(FloorEnteredEvent e)
            {
                if (_havePrev && !_prevBoss) _durations.Add(e.Time - _prevArrival);
                _havePrev = true;
                _prevBoss = e.IsBoss;
                _prevArrival = e.Time;
                if (!e.IsBoss) return;
                _bossFloorsEntered++;
                Creature hero = _w.Hero;
                int level = hero != null ? hero.Level : 0;
                if (_bossFloorsEntered == 1)
                {
                    _boss1Level = level;
                    _boss1Allies = _w.Allies.Count;
                }
                else if (_bossFloorsEntered == 2)
                {
                    _boss2Level = level;
                    _boss2Allies = _w.Allies.Count;
                    _boss2Light = _w.Light;
                }
            }

            internal BotRunResult Finish(uint seed, string starterId, int commands, int rejected, string digest)
            {
                RunInfo run = _w.Run;
                int? deathFloor = run.Result == RunResult.Defeat && _w.Floor != null ? _w.Floor.Number : (int?)null;
                return new BotRunResult(seed, starterId, run.Result, run.MaxFloorReached, _w.Now, commands,
                    _boss1Level, _boss2Level, _boss1Allies, _boss2Allies, _bossFloorsEntered >= 1, _boss1Won,
                    _lightZero, _dimNoFruit, _boss2Light, _durations.AsReadOnly(), deathFloor,
                    new List<string> { digest }.AsReadOnly(), rejected, _dim);
            }
        }
    }
}
