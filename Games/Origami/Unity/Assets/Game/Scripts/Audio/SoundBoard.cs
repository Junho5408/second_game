using System.Collections.Generic;
using Origami.Core.Game;
using Origami.Core.Screens;
using Origami.Runtime.Folding;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Runtime.Audio
{
    /// <summary>
    /// Sound effects of the workshop (C-197, F-014, CONTENT_SPECS §6.9). A presentation layer only (R-001): it reads the Core
    /// state and never changes it. A component on the <c>OrigamiApp</c> GameObject (like the GUI; the app's child list stays
    /// room/table/book/rig), driven from <c>OrigamiApp.ProcessFrame</c> step 8 — it has no <c>Update</c> of its own. The one-shot
    /// source and the 2D room loop sit on this GameObject; the 3D fire loop is a child <see cref="FireObjectName"/> of the
    /// <c>loopParent</c> given to <see cref="Bind"/> (the app passes the room, <c>Workshop</c>) at <see cref="FirePosition"/>.
    /// <para>
    /// One-shots come only from changes between two <see cref="Observe"/> calls (snapshot, <c>LastSheetChange</c>,
    /// <c>PendingSettlement</c>, the fold table's animation), so a command Core rejects (state unchanged, R-019), a cancelled drag and a
    /// blocked move make no sound. Every one-shot request is logged in <see cref="Requests"/> (the test evidence, no audio device
    /// needed). The first observation after <see cref="Bind"/>, a new run (sheet change Reset) or <see cref="Rebaseline"/> only takes
    /// the base values — except the story card a new run opens (see below).
    /// </para>
    /// <para>
    /// Fold / crease sounds play at the end of the fold-table animation. <see cref="FoldTable"/> has no animation-end serial
    /// (C-191 marked it pending), so the end is derived from public state: an accepted Folded/Creased change arms the sound, and it
    /// is requested at the first observation where <see cref="FoldTable.IsAnimating"/> is false (a fold through the table plays
    /// after its 0.4 s / 0.6 s animation; a fold made directly on the flow has no animation and plays at once; a new change that cuts
    /// a running animation plays the armed sound first).
    /// </para>
    /// <para>
    /// v3 (C-397): <c>coin</c> once per accepted BuyBook (<c>TotalBookCost</c> grew, T10) and BuyLampOil (<c>TotalOilCost</c> grew, T11),
    /// and once at once for a paid quota (<c>PendingSettlement.Quota.Status == Paid</c>, T11 — apart from the scheduled sale coins);
    /// <c>paper_unfold</c> once when a story card opens (overlay Story with a new <c>CurrentBeatId</c>) or another letter is picked in
    /// the door's list (<c>SelectedLetterId</c>, T11). The S1 letter a new run opens (at the first observation after <see cref="Bind"/>
    /// and after a sheet-change Reset, e.g.「처음부터」) is such a story card too: one <c>paper_unfold</c> on top of the base values
    /// (review 052 W-1, F-014 "이야기 덮개가 열릴 때"). A debug jump (<see cref="Rebaseline"/>) stays silent.
    /// </para>
    /// <para>
    /// v3 T12 (C-397, F-014 AC-04b, ORIGAMI-054): the boss night. <c>chair</c> also for Walking → Boss (the day-13 table E sits
    /// down). <c>hit</c> once when <c>Boss.Hp</c> fell (a demand hit, whatever its ★); <c>lamp_out</c> once per lamp lost
    /// (<c>Boss.Lamps</c> fell) on the 3D source of that lamp (<see cref="LampOutSource"/>: 0 fireplace, 1 counter lantern, 2 bedside
    /// candle at <c>NightLights.LampPosition</c>, Linear 1–8 m). A sheet removed in the boss night has no display / failure count to
    /// compare (Core keeps them, R-025), so the flow's new message tells: a recognition line of a piece (or the dragon ★1 info) →
    /// <c>finish_chime</c>, a crumpled sheet's line → <c>paper_crumple</c>, no new message (Discard) → <c>paper_crumple</c>.
    /// </para>
    /// </summary>
    /// <remarks>
    /// If several commands are applied between two observations, only the last sheet change is seen (one sound) — the game issues at
    /// most one command per kind per frame. Main thread only.
    /// </remarks>
    public sealed class SoundBoard : MonoBehaviour
    {
        /// <summary>Name of the GameObject carrying the 3D fire loop.</summary>
        public const string FireObjectName = "FireSound";

        /// <summary>Resources key prefix: one-shots "Audio/&lt;id&gt;_&lt;variant&gt;" (e.g. "Audio/step_3"), loops "Audio/&lt;id&gt;".</summary>
        public const string ResourcesFolder = "Audio/";

        public const float StepDistance = 0.7f, CoinInterval = 0.12f, PauseVolumeScale = 0.3f;

        /// <summary>The fireplace point light position (= <c>NightLights.FirePosition</c>, CONTENT §6.9).</summary>
        public static readonly Vector3 FirePosition = new Vector3(-3.85f, 0.45f, -1.4f);

        public const float FireMinDistance = 1f, FireMaxDistance = 8f;

        /// <summary>Most requests kept in <see cref="Requests"/>; older ones are dropped (review 031 W-1: bounded log in play).</summary>
        public const int MaxRequests = 4096;

        private readonly List<SoundRequest> _requests = new List<SoundRequest>();
        private readonly Dictionary<string, int> _nextVariant = new Dictionary<string, int>();
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly List<double> _coinDue = new List<double>();

        private ScreenFlow _flow;
        private FoldTable _table;
        private Camera _listenerCamera;
        private AudioSource _oneShot, _room, _fire;
        private bool _built;

        private int _frame;
        private double _time;
        private float _stepAccum;
        private string _armedSheetSound;

        private bool _hasBase;
        /// <summary>Set by <see cref="Bind"/>: the next base-taking observation announces an open story card (the boot S1 letter).</summary>
        private bool _announceCard;
        private WorkshopMode _mode;
        private int _day;
        private int _serial;
        private bool _bookVisible;
        private int _bookPage;
        private string _bookId;
        private int _bookCost;
        private int _oilCost;
        private string _storyCard;
        private string _letter;
        private int _display;
        private int _failures;
        private int _bossHp = -1, _bossLamps = -1;
        private int _messageSerial;
        private readonly AudioSource[] _lampOut = new AudioSource[NightLights.LampCount];
        private Transform _loopParent;
        private SettlementResult _settlement;

        /// <summary>The last (up to <see cref="MaxRequests"/>) one-shot requests since <see cref="ClearRequests"/> (loops not logged), oldest first.</summary>
        public IReadOnlyList<SoundRequest> Requests => _requests;

        /// <summary>All one-shot requests since the last <see cref="ClearRequests"/>, including those dropped beyond <see cref="MaxRequests"/>.</summary>
        public int TotalRequests { get; private set; }

        /// <summary>1, or <see cref="PauseVolumeScale"/> while the pause menu / new-run confirmation is open (updated by Tick/Observe).</summary>
        public float MasterVolume { get; private set; } = 1f;

        /// <summary>Camera carrying the <see cref="AudioListener"/> (null until one is given).</summary>
        public Camera ListenerCamera => _listenerCamera != null ? _listenerCamera : null;

        /// <summary>
        /// Connects the flow and the fold table (either may be null = nothing observed) and the listener camera (null = later via
        /// <see cref="UseListener"/>). Creates the loops once and starts them — the fire loop under <paramref name="loopParent"/>
        /// (null = this GameObject; only used the first time); the next <see cref="Observe"/> only takes base values.
        /// </summary>
        public void Bind(ScreenFlow flow, FoldTable table, Camera listenerCamera, Transform loopParent = null)
        {
            EnsureBuilt();
            EnsureFire(loopParent);
            _flow = flow;
            _table = table;
            UseListener(listenerCamera);
            Rebaseline();
            _announceCard = true;
            ApplyVolumes();
        }

        /// <summary>Puts exactly one <see cref="AudioListener"/> on <paramref name="camera"/> (adds one if it has none). Null → nothing.</summary>
        public void UseListener(Camera camera)
        {
            if (camera == null || camera == _listenerCamera) return;
            _listenerCamera = camera;
            if (camera.GetComponent<AudioListener>() == null) camera.gameObject.AddComponent<AudioListener>();
        }

        /// <summary>
        /// Forgets the observed base values (and any armed fold sound, scheduled coins and walked distance): the next
        /// <see cref="Observe"/> takes new base values without requests. Used after debug state jumps (<c>DebugApplyState</c>).
        /// </summary>
        public void Rebaseline()
        {
            _hasBase = false;
            _announceCard = false;
            _armedSheetSound = null;
            _coinDue.Clear();
            _stepAccum = 0f;
        }

        /// <summary>
        /// ProcessFrame step 8: compares the flow / table with the previous observation and requests the one-shots of the C-197 table.
        /// <paramref name="walkedMetres"/> = metres really moved in step 3 (NaN/negative/infinite → 0): one <c>step</c> per
        /// <see cref="StepDistance"/> walked, the rest carried over; reset when not walking, on a mode or day change (teleports).
        /// </summary>
        public void Observe(float walkedMetres)
        {
            EnsureBuilt();
            _frame++;
            if (_flow == null) return;
            var s = _flow.Snapshot;
            var change = _flow.LastSheetChange;
            var settlement = _flow.PendingSettlement;

            bool newChange = change.Serial != _serial;
            if (!_hasBase || (newChange && change.Kind == SheetChangeKind.Reset) || s.Day < _day)
            {
                // A new run (Reset) or the first observation after Bind announces the story card it opens (S1 letter, W-1).
                bool announce = _announceCard || (_hasBase && newChange && change.Kind == SheetChangeKind.Reset);
                Rebaseline();
                TakeBase(s, change, settlement);
                if (announce && _storyCard != null) Play(SoundIds.PaperUnfold);
                UpdateMaster();
                return;
            }

            // Footsteps (only real movement; mode/day changes move the body without walking).
            if (s.Mode != WorkshopMode.Walking || s.Mode != _mode || s.Day != _day) _stepAccum = 0f;
            if (s.Mode == WorkshopMode.Walking && !float.IsNaN(walkedMetres) && !float.IsInfinity(walkedMetres) && walkedMetres > 0f)
            {
                _stepAccum += walkedMetres;
                while (_stepAccum >= StepDistance)
                {
                    _stepAccum -= StepDistance;
                    Play(SoundIds.Step);
                }
            }

            // Chair: Walking ↔ Seated, and Walking → Boss (T12: the day-13 table E sits down; the boss night has no stand-up).
            if ((_mode == WorkshopMode.Walking && (s.Mode == WorkshopMode.Seated || s.Mode == WorkshopMode.Boss)) ||
                (_mode == WorkshopMode.Seated && s.Mode == WorkshopMode.Walking))
                Play(SoundIds.Chair);

            // Sheet changes.
            if (newChange)
            {
                FlushArmed();
                switch (change.Kind)
                {
                    case SheetChangeKind.Taken: Play(SoundIds.PaperTake); break;
                    case SheetChangeKind.Folded: _armedSheetSound = SoundIds.PaperFold; break;
                    case SheetChangeKind.Creased: _armedSheetSound = SoundIds.PaperCrease; break;
                    case SheetChangeKind.Flipped: Play(SoundIds.PaperFlip); break;
                    case SheetChangeKind.Undone:
                    case SheetChangeKind.Unfolded: Play(SoundIds.PaperUnfold); break;
                    case SheetChangeKind.Removed:
                        if (_mode == WorkshopMode.Boss) Play(BossRemovedSound());
                        else if (Len(s.Display) > _display) Play(SoundIds.FinishChime);
                        else if (s.FailureCount > _failures) Play(SoundIds.PaperCrumple);
                        break;
                }
            }
            if (_armedSheetSound != null && (_table == null || !_table.IsAnimating)) FlushArmed();

            // Book: open/close (variant 1 = open, 2 = close, matching the files), page turns while it stays open; another book
            // picked on the spine row (v3, C-392) opens like a book.
            bool bookVisible = s.BookVisible;
            if (bookVisible != _bookVisible) PlayVariant(SoundIds.Book, bookVisible ? 1 : 2);
            else if (bookVisible && !string.Equals(s.CurrentBookId, _bookId, System.StringComparison.Ordinal)) PlayVariant(SoundIds.Book, 1);
            else if (bookVisible && s.BookPage != _bookPage) Play(SoundIds.PageTurn);

            // Boss night (C-397 T12): one hit when the guest's HP fell, one lamp_out (3D, at that lamp) per lamp lost.
            var boss = s.Boss;
            if (boss != null && _bossHp >= 0)
            {
                if (boss.Hp < _bossHp) Play(SoundIds.Hit);
                for (int lost = _bossLamps; lost > boss.Lamps && lost > 0; lost--)
                    PlayLampOut(NightLights.LampCount - lost);   // lamps 3 → 2 puts out lamp 0 (the fireplace), 2 → 1 lamp 1, 1 → 0 lamp 2
            }

            // Coins (C-397 v3): one per accepted BuyBook — the total book cost grew (a whole book per purchase) — and (T11) one per
            // accepted BuyLampOil (the total oil cost grew).
            if (s.TotalBookCost > _bookCost) Play(SoundIds.Coin);
            if (s.TotalOilCost > _oilCost) Play(SoundIds.Coin);

            // Story cards (C-397 T11, CONTENT §6.9): paper_unfold once when a story card opens (the overlay becomes Story, or the
            // next queued card replaces it) and when another letter is picked in the door's letter list.
            string card = StoryCard();
            if (card != null && !string.Equals(card, _storyCard, System.StringComparison.Ordinal)) Play(SoundIds.PaperUnfold);
            string letter = Letter();
            if (letter != null && !string.Equals(letter, _letter, System.StringComparison.Ordinal)) Play(SoundIds.PaperUnfold);

            // Sleep(yes) accepted: a new settlement object → sleep now, one coin per sold piece every CoinInterval (Tick).
            if (settlement != null && !ReferenceEquals(settlement, _settlement))
            {
                Play(SoundIds.Sleep);
                // T11 (C-397, F-014 AC-04): a paid quota is one coin of its own, at once (the sale coins follow on the schedule).
                if (settlement.Quota != null && settlement.Quota.Status == Origami.Core.Run.QuotaStatus.Paid) Play(SoundIds.Coin);
                int lines = settlement.Lines != null ? settlement.Lines.Count : 0;
                for (int i = 0; i < lines; i++) _coinDue.Add(_time + i * (double)CoinInterval);
            }

            TakeBase(s, change, settlement);
            UpdateMaster();
        }

        /// <summary>Advances the sound clock by <paramref name="dt"/> (NaN/negative/infinite → 0), requests due settlement coins, applies the pause volume.</summary>
        public void Tick(float dt)
        {
            EnsureBuilt();
            if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f) dt = 0f;
            _time += dt;
            int due = 0;
            while (due < _coinDue.Count && _coinDue[due] <= _time + 1e-6) due++;
            if (due > 0)
            {
                _coinDue.RemoveRange(0, due);
                for (int i = 0; i < due; i++) Play(SoundIds.Coin);
            }
            UpdateMaster();
        }

        /// <summary>
        /// One one-shot request: logged, then played if its clip loaded. The variant is the next in turn for the id. Null/empty ids and
        /// the loop ids are ignored (no request); an unknown id is logged with variant 0 and not played.
        /// </summary>
        public void Play(string id)
        {
            if (string.IsNullOrEmpty(id) || SoundIds.IsLoop(id)) return;
            int n = SoundIds.Variants(id);
            int v = 0;
            if (n > 0)
            {
                _nextVariant.TryGetValue(id, out int next);
                v = next % n + 1;
                _nextVariant[id] = v;
            }
            PlayVariant(id, v);
        }

        /// <summary>Clears <see cref="Requests"/> (variant turns, scheduled coins and the clock continue).</summary>
        public void ClearRequests()
        {
            _requests.Clear();
            TotalRequests = 0;
        }

        /// <summary>Number of <see cref="Requests"/> with <paramref name="id"/>.</summary>
        public int Count(string id)
        {
            int c = 0;
            foreach (var r in _requests)
                if (r.Id == id) c++;
            return c;
        }

        /// <summary>The loop source of <see cref="SoundIds.AmbRoom"/> / <see cref="SoundIds.AmbFire"/>; any other id → null.</summary>
        public AudioSource LoopSource(string id)
        {
            EnsureBuilt();
            if (id == SoundIds.AmbRoom) return _room;
            if (id == SoundIds.AmbFire) return EnsureFire(null);
            return null;
        }

        /// <summary>
        /// The 3D source of the <c>lamp_out</c> of boss lamp <paramref name="lampIndex"/> (0 fireplace, 1 counter lantern, 2 bedside
        /// candle; C-397): at <c>NightLights.LampPosition</c>, spatial blend 1, Linear, <see cref="SoundIds.LampOutMinDistance"/>–
        /// <see cref="SoundIds.LampOutMaxDistance"/> m, under the loop parent of <see cref="Bind"/> (created on first use).
        /// </summary>
        /// <exception cref="System.ArgumentOutOfRangeException">lampIndex ∉ 0..2.</exception>
        public AudioSource LampOutSource(int lampIndex)
        {
            EnsureBuilt();
            var at = NightLights.LampPosition(lampIndex);   // validates the index
            if (_lampOut[lampIndex] != null) return _lampOut[lampIndex];
            var go = new GameObject("LampOutSound" + lampIndex);
            go.transform.SetParent(_loopParent != null ? _loopParent : transform, false);
            go.transform.position = at;
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = SoundIds.LampOutMinDistance;
            src.maxDistance = SoundIds.LampOutMaxDistance;
            src.dopplerLevel = 0f;
            src.volume = MasterVolume;
            _lampOut[lampIndex] = src;
            return src;
        }

        /// <summary>The 2D source all one-shots are played on (volume = <see cref="MasterVolume"/>).</summary>
        internal AudioSource OneShotSource
        {
            get
            {
                EnsureBuilt();
                return _oneShot;
            }
        }

        /// <summary>
        /// Distance attenuation 0..1 of <paramref name="source"/> at <paramref name="distance"/> metres, from its settings (C-197):
        /// Linear = 1 (d ≤ min), 1 − (d − min)/(max − min), 0 (d ≥ max); Logarithmic = min / clamp(d, min, max); Custom = the rolloff
        /// curve at d / max. A 2D source (spatialBlend 0) → 1. Null source → 0; NaN/negative distance counts as 0.
        /// </summary>
        public static float Attenuation(AudioSource source, float distance)
        {
            if (source == null) return 0f;
            if (float.IsNaN(distance) || distance < 0f) distance = 0f;
            float min = Mathf.Max(0f, source.minDistance), max = Mathf.Max(min, source.maxDistance);
            float a;
            switch (source.rolloffMode)
            {
                case AudioRolloffMode.Linear:
                    if (distance <= min) a = 1f;
                    else if (distance >= max || max <= min) a = 0f;
                    else a = 1f - (distance - min) / (max - min);
                    break;
                case AudioRolloffMode.Logarithmic:
                    a = min <= 0f ? 0f : min / Mathf.Clamp(distance, min, Mathf.Max(min, max));
                    break;
                default:
                    var curve = source.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
                    a = curve == null || max <= 0f ? 1f : Mathf.Clamp01(curve.Evaluate(distance / max));
                    break;
            }
            return Mathf.Lerp(1f, a, Mathf.Clamp01(source.spatialBlend));
        }

        /// <summary>Resources key of a one-shot variant ("Audio/step_3") or, for a loop id, the loop ("Audio/amb_fire").</summary>
        public static string ClipKey(string id, int variant) =>
            SoundIds.IsLoop(id) ? ResourcesFolder + id : ResourcesFolder + id + "_" + variant;

        // ------------------------------------------------------------------ internals

        private void Awake() => EnsureBuilt();

        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            _oneShot = gameObject.AddComponent<AudioSource>();
            _oneShot.playOnAwake = false;
            _oneShot.loop = false;
            _oneShot.spatialBlend = 0f;

            _room = MakeLoop(gameObject, SoundIds.AmbRoom, false);
            ApplyVolumes();
            if (_room.clip != null) _room.Play();
        }

        private AudioSource EnsureFire(Transform parent)
        {
            EnsureBuilt();
            if (_fire != null) return _fire;
            _loopParent = parent;
            var go = new GameObject(FireObjectName);
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.position = FirePosition;
            _fire = MakeLoop(go, SoundIds.AmbFire, true);
            ApplyVolumes();
            if (_fire.clip != null) _fire.Play();
            return _fire;
        }

        private void OnDestroy()
        {
            if (_fire != null && _fire.gameObject != gameObject) Destroy(_fire.gameObject);
            foreach (var src in _lampOut)
                if (src != null && src.gameObject != gameObject) Destroy(src.gameObject);
        }

        private AudioSource MakeLoop(GameObject go, string id, bool spatial)
        {
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.clip = Load(ClipKey(id, 0));
            if (spatial)
            {
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = FireMinDistance;
                src.maxDistance = FireMaxDistance;
                src.dopplerLevel = 0f;
            }
            else
            {
                src.spatialBlend = 0f;
            }
            return src;
        }

        private AudioClip Load(string key)
        {
            if (_clips.TryGetValue(key, out var clip)) return clip;
            clip = Resources.Load<AudioClip>(key);
            _clips[key] = clip;
            return clip;
        }

        private void PlayVariant(string id, int variant) => PlayOn(_oneShot, id, variant);

        /// <summary>One <c>lamp_out</c> on the 3D source of <paramref name="lampIndex"/> (logged like every one-shot).</summary>
        private void PlayLampOut(int lampIndex)
        {
            if (lampIndex < 0 || lampIndex >= NightLights.LampCount) return;
            int n = SoundIds.Variants(SoundIds.LampOut);
            _nextVariant.TryGetValue(SoundIds.LampOut, out int next);
            int v = next % n + 1;
            _nextVariant[SoundIds.LampOut] = v;
            PlayOn(LampOutSource(lampIndex), SoundIds.LampOut, v);
        }

        /// <summary>
        /// A sheet removed in the boss night: the flow's new message says what it was (see the class remarks) — a piece (recognition
        /// line not starting with <see cref="CrumpledLinePrefix"/>, or the dragon ★1 info) chimes, anything else crumples.
        /// </summary>
        private string BossRemovedSound()
        {
            var m = _flow.Message;
            if (m.Serial == _messageSerial) return SoundIds.PaperCrumple;   // Discard: no recognition line
            if (m.Kind == MessageKind.Info) return SoundIds.FinishChime;   // dragon ★1 "아직 모자라" (still a piece)
            if (m.Kind == MessageKind.Recognition && !m.Text.StartsWith(CrumpledLinePrefix, System.StringComparison.Ordinal))
                return SoundIds.FinishChime;
            return SoundIds.PaperCrumple;
        }

        /// <summary>Start of Core <c>GameTexts.RecognitionLine</c> for a crumpled sheet (C-370 "구겨진 종이 …").</summary>
        private const string CrumpledLinePrefix = "구겨진 종이";

        private void PlayOn(AudioSource source, string id, int variant)
        {
            bool played = false;
            if (variant > 0)
            {
                var clip = Load(ClipKey(id, variant));
                if (clip != null && source != null)
                {
                    source.PlayOneShot(clip, SoundIds.PlayVolume(id));
                    played = true;
                }
            }
            if (_requests.Count >= MaxRequests) _requests.RemoveRange(0, _requests.Count - MaxRequests + 1);
            _requests.Add(new SoundRequest(id, variant, _frame, _time, played));
            TotalRequests++;
        }

        private void FlushArmed()
        {
            if (_armedSheetSound == null) return;
            var id = _armedSheetSound;
            _armedSheetSound = null;
            Play(id);
        }

        private void TakeBase(GameSnapshot s, SheetChange change, SettlementResult settlement)
        {
            _hasBase = true;
            _mode = s.Mode;
            _day = s.Day;
            _serial = change.Serial;
            _bookVisible = s.BookVisible;
            _bookPage = s.BookPage;
            _bookId = s.CurrentBookId;
            _bookCost = s.TotalBookCost;
            _oilCost = s.TotalOilCost;
            _storyCard = StoryCard();
            _letter = Letter();
            _display = Len(s.Display);
            _failures = s.FailureCount;
            _settlement = settlement;
            _bossHp = s.Boss != null ? s.Boss.Hp : -1;
            _bossLamps = s.Boss != null ? s.Boss.Lamps : -1;
            _messageSerial = _flow != null ? _flow.Message.Serial : 0;
        }

        private static int Len<T>(IReadOnlyList<T> list) => list != null ? list.Count : 0;

        /// <summary>The story card on screen (overlay Story: <c>CurrentBeatId</c>), else null.</summary>
        private string StoryCard() => _flow != null && _flow.Overlay == Overlay.Story ? _flow.CurrentBeatId : null;

        /// <summary>The letter read in the door's list (overlay Letters: <c>SelectedLetterId</c>), else null.</summary>
        private string Letter() => _flow != null && _flow.Overlay == Overlay.Letters ? _flow.SelectedLetterId : null;

        private void UpdateMaster()
        {
            var overlay = _flow != null ? _flow.Overlay : Overlay.None;
            float m = overlay == Overlay.PauseMenu || overlay == Overlay.ConfirmNewRun ? PauseVolumeScale : 1f;
            if (m == MasterVolume) return;
            MasterVolume = m;
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (_oneShot != null) _oneShot.volume = MasterVolume;
            if (_room != null) _room.volume = SoundIds.PlayVolume(SoundIds.AmbRoom) * MasterVolume;
            if (_fire != null) _fire.volume = SoundIds.PlayVolume(SoundIds.AmbFire) * MasterVolume;
            foreach (var src in _lampOut)
                if (src != null) src.volume = MasterVolume;
        }
    }
}
