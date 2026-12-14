using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// The run / save / record window used by Runtime (IC-14a). Decides when to save (after floor arrival, SaveNow), deletes
    /// the save and records the result when a run ends, records an abandon when a new run replaces a resumable save.
    /// The codec is <see cref="Persistence"/> (default <see cref="NullRunPersistence"/>, P10 installs the real one).
    /// Construction order (W2-06, AD-33): rules → Persistence = Null, Observers empty → <see cref="HostWiring"/> installs →
    /// Profile = Persistence.DecodeProfile(store.ReadProfile()) → SaveStatus = Persistence.Probe(store.ReadRun()).
    /// </summary>
    public sealed partial class GameHost
    {
        /// <summary>
        /// Review 012 W-6: the latest the hero's next action may lie after the saved <c>now</c> for <see cref="ContinueRun"/>
        /// (64 turns). <see cref="GameSession.Start"/> plays every creature and time event up to the hero's first free turn
        /// and TurnEngine has no step budget, so an edited far <c>next</c> (with an HP that never runs out) would make the
        /// title spin for minutes or hours. A save the engine writes has the hero due at <c>now</c> (it is made at the hero's
        /// turn), or at most one action ahead (≤ 4 turns: search 2.0 × slowed 200 %) when a learn / item choice stopped the
        /// step — so 64 turns is 16× the largest legal value.
        /// </summary>
        internal const int MaxResumeDelayTurns = 64;

        /// <summary>
        /// Review 012 W-6: the most forced waits (the remaining actions of an actions-timed status — dazed, asleep, R-009) the
        /// hero may still have to sit out for <see cref="ContinueRun"/>. A save the engine writes has at most the largest
        /// content amount (asleep 4; the save range fuzz sees exactly 4), so 64 is 16× the largest legal value.
        /// Together with <see cref="MaxResumeDelayTurns"/> the catch-up of Start is at most 64 turns + 64 waits (each ≤ 2 turns
        /// with slowed) of play, unless the catch-up itself applies new forced waits.
        /// </summary>
        internal const int MaxResumeForcedWaits = 64;

        private readonly List<IStepObserver> _observers = new List<IStepObserver>();
        private readonly List<string> _installed = new List<string>();
        private IRunPersistence _persistence = new NullRunPersistence();

        /// <summary>rules null → <see cref="RuleSetFactory.CreateDefault"/>.</summary>
        public GameHost(ContentDb content, ISaveStore store, RuleSet rules = null)
            : this(content, store, rules ?? RuleSetFactory.CreateDefault(), null, null)
        {
        }

        private GameHost(ContentDb content, ISaveStore store, RuleSet rules, Profile profile, GameSession session)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Store = store ?? throw new ArgumentNullException(nameof(store));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            Observers = _observers;
            InstalledModules = _installed.AsReadOnly();
            HostWiring.Install(this);
            Profile = profile ?? Persistence.DecodeProfile(store.ReadProfile()) ?? new Profile();
            Session = session;
            RefreshSaveStatus();
        }

        /// <summary>
        /// Tests / ShotTour: a host around an existing session (Content and Rules from its world). Same install order as the
        /// constructor; profile null → read from <paramref name="store"/>; the save status is probed from the store.
        /// </summary>
        public static GameHost Attach(GameSession s, ISaveStore store, Profile profile = null)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return new GameHost(s.World.Content, store, s.World.Rules, profile, s);
        }

        public ContentDb Content { get; }

        public RuleSet Rules { get; }

        public ISaveStore Store { get; }

        public Profile Profile { get; private set; }

        /// <summary>Null assignment → <see cref="ArgumentNullException"/>.</summary>
        public IRunPersistence Persistence
        {
            get => _persistence;
            set => _persistence = value ?? throw new ArgumentNullException(nameof(value));
        }

        public IList<IStepObserver> Observers { get; }

        public SaveSlotStatus SaveStatus { get; private set; }

        /// <summary>The run in progress; none → null.</summary>
        public GameSession Session { get; private set; }

        /// <summary>Host install markers in install order (AD-33).</summary>
        public IReadOnlyList<string> InstalledModules { get; }

        /// <summary>Same name twice → <see cref="InvalidOperationException"/>.</summary>
        public void MarkInstalled(string module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            for (int i = 0; i < _installed.Count; i++)
            {
                if (string.Equals(_installed[i], module, StringComparison.Ordinal))
                    throw new InvalidOperationException("host module '" + module + "' is already installed");
            }
            _installed.Add(module);
        }

        /// <summary>
        /// R-028: a Resumable save that <see cref="ContinueRun"/> would resume (the same check, <see cref="TryResume"/>: it
        /// decodes, passes <see cref="ResumeProblem"/>, starts without an exception and its run does not end while it starts)
        /// is recorded as abandoned (RecordAbandon of the resumed world — a save the engine writes is unchanged by Start, which
        /// returns at once — profile saved) and deleted; any other save is only deleted (an Incompatible one, one that cannot
        /// be decoded or resumed — no record, AD-54/AD-55, review 040 W-2). Then the new run starts and is saved after arrival.
        /// </summary>
        public StepResult NewRun(uint seed, string starterId)
        {
            if (SaveStatus == SaveSlotStatus.Resumable)
            {
                LoadResult saved = DecodeSafely(Store.ReadRun());
                if (saved.Ok && TryResume(saved.World, out GameSession resumed) == null)
                {
                    Persistence.RecordAbandon(Profile, resumed.World);
                    WriteProfile();
                }
            }
            if (Store.HasRun) Store.DeleteRun();
            RefreshSaveStatus();
            Session = GameSession.NewRun(Content, seed, starterId, Rules);
            return AfterStep(Session.LastResult);
        }

        /// <summary>
        /// Loads the save (it is not deleted, R-028) and starts the session. No save → Failure(Corrupt). Failure(Corrupt) with
        /// <see cref="Session"/> unchanged (review 012 W-3: a bad file must never make the title throw or spin — the player can
        /// still delete it) when the save cannot be decoded, when <see cref="ResumeProblem"/> refuses the decoded world (a run
        /// already over — W-9; a hero turn too far ahead — W-6), when its world fails to start, or when the run ends while it
        /// is started (W-9: a save the engine writes never does — its Start returns at once; nothing is recorded).
        /// </summary>
        public LoadResult ContinueRun()
        {
            if (!Store.HasRun) return LoadResult.Failure(LoadError.Corrupt, 0, "no saved run");
            LoadResult r = DecodeSafely(Store.ReadRun());
            if (!r.Ok) return r;
            string refused = TryResume(r.World, out GameSession loaded);
            if (refused != null) return LoadResult.Failure(LoadError.Corrupt, r.FoundVersion, refused);
            Session = loaded;
            return r;
        }

        /// <summary>
        /// The one resume check of <see cref="ContinueRun"/> and <see cref="NewRun"/> (review 040 W-2): <see cref="ResumeProblem"/>,
        /// then <see cref="GameSession.FromWorld"/> + <see cref="GameSession.Start"/> (any exception → refused), then the run must
        /// not have ended while it started (W-9). Returns null and the started session, or the refusal message (session null).
        /// <paramref name="w"/> is started (mutated) when the check gets that far.
        /// </summary>
        private static string TryResume(World w, out GameSession session)
        {
            session = null;
            GameSession loaded;
            try
            {
                string refused = ResumeProblem(w);
                if (refused != null) return "saved run cannot be resumed: " + refused;
                loaded = GameSession.FromWorld(w);
                loaded.Start();
            }
            catch (Exception e)
            {
                return "saved world cannot start: " + e.Message;
            }
            if (loaded.World.Run.Ended)
                return "saved run cannot be resumed: it ends (" + loaded.World.Run.Result + ") while it is resumed";
            session = loaded;
            return null;
        }

        /// <summary>
        /// Why a decoded save cannot be resumed, or null (SPIRITDEPTHS-040, review 012 W-6/W-9). Query only.
        /// <list type="bullet">
        /// <item>W-9: the run is already over (<c>run.result</c> victory/defeat). The engine never saves a finished run (R-028:
        /// the save is deleted at the end), so such a file is edited — refusing it also keeps an edited "victory" out of the
        /// records.</item>
        /// <item>W-6: the hero's next action lies more than <see cref="MaxResumeDelayTurns"/> after now, or the hero has an
        /// actions-timed status (dazed, asleep — the forced waits of R-009) with more than <see cref="MaxResumeForcedWaits"/>
        /// actions left. Either would make Start play that long before the player gets a turn.</item>
        /// </list>
        /// A world without a hero is left to Start (it throws there → Corrupt). <paramref name="w"/> null →
        /// <see cref="ArgumentNullException"/>.
        /// </summary>
        internal static string ResumeProblem(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (w.Run.Result != RunResult.None) return "the run is already over (" + w.Run.Result + ")";
            Creature hero = w.Hero;
            if (hero == null) return null;
            long delay = (long)hero.NextTime.Quarters - w.Now.Quarters;
            if (delay > (long)MaxResumeDelayTurns * GameTime.QuartersPerTurn)
                return "the hero acts at " + hero.NextTime + ", more than " + MaxResumeDelayTurns + " turns after now " + w.Now;
            int forced = 0;
            for (int i = 0; i < hero.Statuses.Count; i++)
            {
                StatusInstance s = hero.Statuses[i];
                if (!w.Content.TryGetStatus(s.StatusId, out StatusDef def) || def.Timing != StatusTiming.Actions) continue;
                forced = Math.Max(forced, Math.Max(1, s.ActionsLeft)); // ConsumeForcedWait: one action per wait, 0 → one wait
            }
            if (forced > MaxResumeForcedWaits)
                return "the hero still has " + forced + " forced waits (more than " + MaxResumeForcedWaits + ")";
            return null;
        }

        /// <summary>The load path only (W-3): any exception of the codec on an untrusted file — including
        /// OutOfMemoryException from a huge declared size — becomes Failure(Corrupt).</summary>
        private LoadResult DecodeSafely(string json)
        {
            try
            {
                return Persistence.DecodeRun(json, Content, Rules)
                       ?? LoadResult.Failure(LoadError.Corrupt, 0, "the codec returned no result");
            }
            catch (Exception e)
            {
                return LoadResult.Failure(LoadError.Corrupt, 0, "save cannot be read: " + e.GetType().Name + ": " + e.Message);
            }
        }

        /// <summary>Deletes a save that cannot be continued (no record, F-019 AC-07).</summary>
        public void DeleteSave()
        {
            Store.DeleteRun();
            RefreshSaveStatus();
        }

        /// <summary>Stops Travel/Rest, then saves (only while a run is in progress).</summary>
        public void SaveNow()
        {
            if (Session == null || Session.World.Run.Ended) return;
            Session.StopAuto();
            SaveRun();
        }

        /// <summary>Back to the title: drops the session.</summary>
        public void CloseRun() => Session = null;

        /// <summary>Session.Submit → observers → save after FloorEntered / delete + record + profile save when the run ended.</summary>
        public StepResult Submit(Command c) => AfterStep(RequireSession().Submit(c));

        public StepResult Continue() => AfterStep(RequireSession().Continue());

        public void StopAuto() => Session?.StopAuto();

        /// <summary>Null → <see cref="ArgumentNullException"/>. Saves the profile.</summary>
        public void UpdateSettings(Settings s)
        {
            Profile.Settings = s ?? throw new ArgumentNullException(nameof(s));
            WriteProfile();
        }

        public void SetGuidesEnabled(bool on)
        {
            Profile.GuidesEnabled = on;
            WriteProfile();
        }

        /// <summary>Forget the seen guides (F-021) and the seen region stories (055 "가이드 초기화", IC-19d), then save the profile.</summary>
        public void ResetGuides()
        {
            Profile.ClearGuidesSeen();
            Profile.ClearRegionStoriesSeen();
            WriteProfile();
        }

        /// <summary>
        /// The region story card of <paramref name="regionId"/> was shown (F-029 4, IC-19d): the first time it is recorded and the
        /// profile is saved → true. null or already recorded → false (nothing saved).
        /// </summary>
        public bool MarkRegionStorySeen(string regionId)
        {
            if (regionId == null || !Profile.MarkRegionStorySeen(regionId)) return false;
            WriteProfile();
            return true;
        }

        // ---- private ----

        private GameSession RequireSession() => Session ?? throw new InvalidOperationException("no run in progress");

        private StepResult AfterStep(StepResult r)
        {
            for (int i = 0; i < _observers.Count; i++) _observers[i].OnStep(this, Session, r);
            bool entered = false;
            bool ended = false;
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i].Kind == EventKind.FloorEntered) entered = true;
                else if (r.Events[i].Kind == EventKind.RunEnded) ended = true;
            }
            if (ended)
            {
                Store.DeleteRun();
                Persistence.RecordRunEnd(Profile, Session.World);
                WriteProfile();
                RefreshSaveStatus();
            }
            else if (entered && !Session.World.Run.Ended)
            {
                SaveRun(); // R-028: right after arriving on a floor
            }
            return r;
        }

        private void SaveRun()
        {
            string json = Persistence.EncodeRun(Session.World);
            if (json != null) Store.WriteRun(json);
            RefreshSaveStatus();
        }

        private void WriteProfile()
        {
            string json = Persistence.EncodeProfile(Profile);
            if (json != null) Store.WriteProfile(json);
        }

        /// <summary>Re-reads the slot status with the current <see cref="Persistence"/> (tests that set a fake codec after
        /// construction; the constructor, NewRun, DeleteSave, saves and run ends call it).</summary>
        internal void RefreshSaveStatus() => SaveStatus = Persistence.Probe(Store.ReadRun());
    }
}
