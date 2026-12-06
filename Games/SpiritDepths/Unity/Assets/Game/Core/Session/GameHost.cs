using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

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
        /// R-028: a Resumable save is recorded as abandoned (decoded world → RecordAbandon, profile saved) and deleted; an
        /// Incompatible one is only deleted. Then the new run starts and is saved after arrival.
        /// </summary>
        public StepResult NewRun(uint seed, string starterId)
        {
            if (SaveStatus == SaveSlotStatus.Resumable)
            {
                LoadResult saved = DecodeSafely(Store.ReadRun());
                if (saved.Ok)
                {
                    Persistence.RecordAbandon(Profile, saved.World);
                    WriteProfile();
                }
            }
            if (Store.HasRun) Store.DeleteRun();
            RefreshSaveStatus();
            Session = GameSession.NewRun(Content, seed, starterId, Rules);
            return AfterStep(Session.LastResult);
        }

        /// <summary>
        /// Loads the save (it is not deleted, R-028) and starts the session. No save → Failure(Corrupt). A save that cannot be
        /// decoded or whose world fails to start is Failure(Corrupt) and leaves <see cref="Session"/> unchanged (review 012
        /// W-3: a bad file must never make the title throw — the player can still delete it).
        /// </summary>
        public LoadResult ContinueRun()
        {
            if (!Store.HasRun) return LoadResult.Failure(LoadError.Corrupt, 0, "no saved run");
            LoadResult r = DecodeSafely(Store.ReadRun());
            if (!r.Ok) return r;
            GameSession loaded;
            try
            {
                loaded = GameSession.FromWorld(r.World);
                loaded.Start();
            }
            catch (Exception e)
            {
                return LoadResult.Failure(LoadError.Corrupt, r.FoundVersion, "saved world cannot start: " + e.Message);
            }
            Session = loaded;
            return r;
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

        /// <summary>Forget the seen guides (F-021) and save the profile.</summary>
        public void ResetGuides()
        {
            Profile.ClearGuidesSeen();
            WriteProfile();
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
