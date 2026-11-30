using System.Text;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Room;
using Origami.Core.Screens;
using Origami.Runtime.Audio;
using Origami.Runtime.Book;
using Origami.Runtime.Folding;
using UnityEngine;

namespace Origami.Runtime.Gameplay
{
    /// <summary>
    /// Root of the game (C-193, v3 C-393, ARCHITECTURE §4): sole owner of the <see cref="ScreenFlow"/> and the only <c>Update</c>.
    /// Children (created in <c>Awake</c>): <see cref="WorkshopView"/>, <see cref="FoldTable"/>, <see cref="BookPanel"/>,
    /// <see cref="CameraRig"/>; <see cref="SoundBoard"/> (ORIGAMI-031) is a component on this GameObject.
    /// First person since ORIGAMI-027: there is no character model — the player is an invisible body at
    /// <see cref="CharacterPosition"/> (Core radius 0.3) whose eyes are the camera. The GUI (<c>OrigamiGui</c>, the only
    /// <c>OnGUI</c>) sits on the same GameObject and registers itself with <c>OrigamiGui.Bind</c>.
    /// <para>
    /// <see cref="ProcessFrame"/> order (C-193): (0) no focus → move/look 0 and the cursor unlocked this frame; (1) keys →
    /// <c>Flow.ProcessKeys</c> unless a drag is in progress without an overlay; (2) mode changes move the body (seat → chair and the
    /// 0.6 s sit blend, stand up → (2.5, 0.2) facing south and the stand blend, new day / new run → start position facing east, camera
    /// at once), then <see cref="CursorLocked"/> = !Unfocused ∧ <see cref="CursorPolicy.Locked"/> of the mode/overlay <b>after</b> the
    /// keys and the mode sync (same-frame lock/unlock, review ORIGAMI-023 W-3); (3) walking without overlay, blend or focus loss:
    /// look (only while locked) then the view-relative move → <c>RoomMotion.Step</c>; (4) <c>Table.ProcessFrame</c> (the pointer only
    /// while seated); (5) <c>CameraRig.Tick</c>; (6) aim: highlight of <see cref="InteractCandidate"/> and
    /// <see cref="CrosshairOnTarget"/> (<c>Bounds.IntersectRay</c>, no physics); (7) <c>Workshop.Refresh</c> when the snapshot
    /// reference changed; (8) <c>Sound.Observe(WalkedLastFrame)</c> + <c>Sound.Tick(dt)</c> (C-197, ORIGAMI-031);
    /// (9) <see cref="CursorPolicy.Apply"/> when the lock changed, then the GUI refresh.
    /// ORIGAMI-022 internal debug/CI hooks for <c>Systems/ShotTour</c>: <see cref="CameraRigSuspended"/> (skip step 5) and
    /// <see cref="DebugApplyState"/> (reach a given state through the public <c>ScreenFlow</c> commands).
    /// Tests call ProcessFrame directly with a fixed dt (A2-5) and never use <see cref="InputReader"/>.
    /// </para>
    /// <para>
    /// v3 T12 (C-393, ORIGAMI-054): the boss night (mode Boss, entered by the day-13 table E through <c>ProcessKeys</c>) is handled
    /// like Seated (<see cref="SitsAtTable"/>): body at the chair, the same 0.6 s blend to the fold view, the table gets the pointer,
    /// the cursor is free; there is no stand-up. Leaving it for the result moves the body to the stand-up point — facing the opened
    /// door (<see cref="DoorPoint"/>, the dawn light) after a won night. The book's BOSS spine follows <c>Snapshot.BossPageAvailable</c>.
    /// </para>
    /// </summary>
    /// <remarks>
    /// The runtime instance lives on <see cref="ObjectName"/> (DontDestroyOnLoad), created by <see cref="EnsureInstance"/> from
    /// this class' AfterSceneLoad hook (Bootstrap is not changed). Apps added by tests are independent and never become
    /// <see cref="Instance"/>. Main thread only.
    /// </remarks>
    public sealed class OrigamiApp : MonoBehaviour
    {
        public const string ObjectName = "[Origami]";

        /// <summary>Pitch range [−80, 80] degrees (F-002).</summary>
        public const float PitchLimit = 80f;

        /// <summary>Largest distance (m) at which the centre ray still turns the dot gold (F-003 AC-05).</summary>
        public const float AimDistance = 3.0f;

        /// <summary>Yaw (degrees) for east / south / north (0 = north +z, 90 = east +x).</summary>
        internal const float YawEast = 90f, YawSouth = 180f, YawNorth = 0f;

        private static OrigamiApp s_instance;

        private ScreenFlow _flow;
        private FoldTable _table;
        private BookPanel _book;
        private CameraRig _rig;
        private WorkshopView _workshop;
        private SoundBoard _sound;
        private Vector2 _position;
        private float _yaw = YawEast;
        private float _pitch;
        private WorkshopMode _lastMode;
        private int _lastDay;
        private int _lastChangeSerial;
        private GameSnapshot _shownSnapshot;
        private bool? _appliedLock;
        private bool _built;

        /// <summary>The runtime instance created by <see cref="EnsureInstance"/>; null (real null) if none or destroyed.</summary>
        public static OrigamiApp Instance => s_instance != null ? s_instance : null;

        /// <summary>The screen flow (created in Awake, never replaced).</summary>
        public ScreenFlow Flow
        {
            get
            {
                Build();
                return _flow;
            }
        }

        public FoldTable Table => Built(() => _table);
        public BookPanel Book => Built(() => _book);
        public CameraRig CameraRig => Built(() => _rig);
        public WorkshopView Workshop => Built(() => _workshop);

        /// <summary>Sound effects (C-197): a component on this GameObject (fire loop under the room), driven from step 8.</summary>
        public SoundBoard Sound => Built(() => _sound);

        /// <summary>World floor (x, z) of the invisible body (the name is kept for test compatibility).</summary>
        public Vector2 CharacterPosition => _position;

        /// <summary>Look yaw in degrees [0, 360), 0 = north (+z), 90 = east (+x).</summary>
        public float CharacterYaw => _yaw;

        /// <summary>Look pitch in degrees [−80, 80], + = up.</summary>
        public float CharacterPitch => _pitch;

        /// <summary>The cursor lock of the last <see cref="ProcessFrame"/>: !frame.Unfocused ∧ <see cref="CursorPolicy.Locked"/>(mode, overlay).</summary>
        public bool CursorLocked { get; private set; }

        /// <summary>
        /// While walking (no overlay): <c>Interaction.Nearest(position, Snapshot.Day)</c> of the body (R-004 v3, C-393: the door is a
        /// candidate, the bed is not on day 13; any look direction); otherwise null.
        /// </summary>
        public string InteractCandidate
        {
            get
            {
                var flow = Flow;
                if (flow.Overlay != Overlay.None || flow.Snapshot.Mode != WorkshopMode.Walking) return null;
                return Interaction.Nearest(WorldConvert.ToVec2(_position), flow.Snapshot.Day);
            }
        }

        /// <summary>The centre dot is shown: walking with no overlay (F-003 AC-05).</summary>
        public bool CrosshairVisible
        {
            get
            {
                var flow = Flow;
                return flow.Overlay == Overlay.None && flow.Snapshot.Mode == WorkshopMode.Walking;
            }
        }

        /// <summary>
        /// After the last <see cref="ProcessFrame"/>: there is a candidate and the centre ray meets its box
        /// (<see cref="WorkshopView.TryGetTargetBounds"/>) within <see cref="AimDistance"/> (or starts inside it).
        /// </summary>
        public bool CrosshairOnTarget { get; private set; }

        /// <summary>Metres the body really moved in step 3 of the last frame (footsteps, C-197).</summary>
        internal float WalkedLastFrame { get; private set; }

        /// <summary>The registered screen layer (OrigamiGui), null if none.</summary>
        internal IAppView View { get; set; }

        /// <summary>Mouse position of the previous <see cref="InputReader.Read"/> (right-drag delta).</summary>
        internal Vector2? LastMouse { get; set; }

        /// <summary>
        /// Debug/CI hook (ORIGAMI-022 <c>ShotTour</c>, critique B1): while true, <see cref="ProcessFrame"/> skips
        /// <c>CameraRig.Tick</c> (step 5) so a tool can own the camera pose; the aim ray then uses the camera's real pose.
        /// Default false. Not used by gameplay.
        /// </summary>
        internal bool CameraRigSuspended { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            EnsureInstance();
        }

        /// <summary>
        /// Returns the runtime app. Idempotent: <see cref="Instance"/> if alive, else the app on an existing
        /// <see cref="ObjectName"/> GameObject (added if missing), else a new persistent <see cref="ObjectName"/> GameObject.
        /// </summary>
        public static OrigamiApp EnsureInstance()
        {
            if (s_instance != null) return s_instance;
            var existing = GameObject.Find(ObjectName);
            if (existing != null)
            {
                var found = existing.GetComponent<OrigamiApp>();
                if (found == null) found = existing.AddComponent<OrigamiApp>();
                s_instance = found;
                return found;
            }
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            s_instance = go.AddComponent<OrigamiApp>();
            return s_instance;
        }

        /// <summary>One frame (see the class remarks). Negative/NaN dt counts as 0; NaN/infinite move or look components count as 0.</summary>
        public void ProcessFrame(InputFrame frame, float dt)
        {
            Build();
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            var flow = _flow;

            // (0) focus.
            bool unfocused = frame.Unfocused;
            var move = unfocused ? Vector2.zero : Finite(frame.Move);
            var look = unfocused ? Vector2.zero : Finite(frame.Look);

            // (1) keys (Esc while dragging cancels the drag in the table instead).
            if (!(flow.Overlay == Overlay.None && _table.IsDragging)) flow.ProcessKeys(frame.Keys, InteractCandidate);

            // (2) mode changes, then the lock of this frame's mode/overlay.
            SyncMode();
            CursorLocked = !unfocused && CursorPolicy.Locked(flow.Snapshot.Mode, flow.Overlay);

            // (3) walking: look, then the view-relative move.
            WalkedLastFrame = 0f;
            if (flow.Snapshot.Mode == WorkshopMode.Walking && flow.Overlay == Overlay.None && !_rig.Blending && !unfocused)
            {
                if (CursorLocked)
                {
                    _yaw = WrapYaw(_yaw + look.x);
                    _pitch = Mathf.Clamp(_pitch + look.y, -PitchLimit, PitchLimit);
                }
                var world = ViewToWorld(move, _yaw);
                var before = _position;
                _position = WorldConvert.ToVector2(RoomMotion.Step(WorldConvert.ToVec2(_position), WorldConvert.ToVec2(world), dt));
                WalkedLastFrame = (_position - before).magnitude;
            }

            // (4) table, (5) camera.
            // Outside the seated mode the pointer is not passed on (no orbit/zoom of the seated view while walking).
            _table.ProcessFrame(SitsAtTable(flow.Snapshot.Mode) ? frame.Pointer : new PointerFrame(), dt);
            if (!CameraRigSuspended) _rig.Tick(dt);

            // (6) aim and highlight, (7) room.
            UpdateAim();
            RefreshWorkshop();
            _workshop.Tick(dt);

            // (8) sounds (C-197): listener on the rig camera, state changes → one-shots, coin schedule / pause volume.
            _sound.UseListener(_rig.Camera);
            _sound.Observe(WalkedLastFrame);
            _sound.Tick(dt);

            // (9) cursor, GUI.
            ApplyCursor();
            View?.Refresh(dt);
        }

        /// <summary>
        /// The body sits at the table: Seated, or the boss night (v3 C-393, T12 — the boss mode is the seated fold view, the same
        /// 0.6 s blend, the same table pointer; there is no stand-up).
        /// </summary>
        public static bool SitsAtTable(WorkshopMode mode) => mode == WorkshopMode.Seated || mode == WorkshopMode.Boss;

        /// <summary>
        /// View-relative move (x = right, y = forward) → world (x, z) for <paramref name="yawDegrees"/>:
        /// forward = (sin ψ, cos ψ), right = (cos ψ, −sin ψ). Length is kept (Core normalises lengths above 1).
        /// </summary>
        internal static Vector2 ViewToWorld(Vector2 move, float yawDegrees)
        {
            float r = yawDegrees * Mathf.Deg2Rad;
            float s = Mathf.Sin(r), c = Mathf.Cos(r);
            return new Vector2(move.x * c + move.y * s, -move.x * s + move.y * c);
        }

        /// <summary>Degrees wrapped to [0, 360); NaN/infinity → 0.</summary>
        internal static float WrapYaw(float yaw)
        {
            if (float.IsNaN(yaw) || float.IsInfinity(yaw)) return 0f;
            yaw %= 360f;
            if (yaw < 0f) yaw += 360f;
            return yaw >= 360f ? 0f : yaw;
        }

        private static Vector2 Finite(Vector2 v)
        {
            if (float.IsNaN(v.x) || float.IsInfinity(v.x)) v.x = 0f;
            if (float.IsNaN(v.y) || float.IsInfinity(v.y)) v.y = 0f;
            return v;
        }

        private void UpdateAim()
        {
            string candidate = InteractCandidate;
            _workshop.SetHighlight(candidate);
            bool on = false;
            if (candidate != null && _workshop.TryGetTargetBounds(candidate, out var bounds))
            {
                var cam = _rig.Camera;
                var ray = CameraRigSuspended && cam != null ? new Ray(cam.transform.position, cam.transform.forward) : _rig.CentreRay;
                on = bounds.Contains(ray.origin) || (bounds.IntersectRay(ray, out float distance) && distance <= AimDistance);
            }
            CrosshairOnTarget = on;
        }

        private void ApplyCursor()
        {
            if (_appliedLock == CursorLocked) return;
            _appliedLock = CursorLocked;
            CursorPolicy.Apply(CursorLocked);
        }

        /// <summary>
        /// Debug/CI hook (ORIGAMI-022 <c>ShotTour</c>, critique B1): drives the flow <b>only through its public commands</b> to
        /// "overlays closed, day <paramref name="day"/>, seated or walking, a sheet on the table or not, book closed", then applies the
        /// mode change to the view at once (body position, camera without a blend, room, table without animation). Never throws; a
        /// step Core rejects is skipped (e.g. no money for a sheet). Lower day than the current one, or an ended run → new run first.
        /// Day is clamped to 1..<see cref="RuleConstants.BossDay"/> (v3: a quota night the run cannot pay ends it — the trace says so).
        /// Returns a one-line trace of the commands (for the CI log).
        /// ORIGAMI-029 (review W-2): <paramref name="displayPieces"/> (0..6, default 0) finished pieces on today's counter display —
        /// while fewer are shown: sit, clear the table, take a sheet and fold an owned model by its catalogue steps (★3), finish —
        /// so the price tags and the counter appear in the CI shots. More pieces than asked → new run first. Stops when Core refuses.
        /// v3 T12 (C-198 boss rows): <paramref name="day"/> 13 goes through <see cref="DebugBossState"/> — the scripted 12-day run to
        /// the boss eve, and when <paramref name="seated"/> the boss night with <paramref name="displayPieces"/> (0..4) ★3 demand hits.
        /// Not used by gameplay.
        /// </summary>
        internal string DebugApplyState(bool seated, bool sheet, int day, int displayPieces = 0)
        {
            Build();
            var f = _flow;
            var log = new StringBuilder();
            day = Mathf.Clamp(day, 1, RuleConstants.BossDay);
            displayPieces = Mathf.Clamp(displayPieces, 0, RuleConstants.DailySheets);

            DebugCloseOverlays(log);
            if (day == RuleConstants.BossDay)
            {
                DebugBossState(log, seated, sheet, displayPieces);
                return DebugFinish(log);
            }
            bool tooMany = displayPieces > 0 && f.Snapshot.Day == day && f.Snapshot.Display.Count > displayPieces;
            if (f.Snapshot.IsEnded || day < f.Snapshot.Day || tooMany)
            {
                DebugToWalking(log);
                if (!f.Snapshot.IsEnded)
                {
                    f.OpenPause();
                    f.RequestNewRun();
                }
                f.ConfirmNewRun();
                log.Append("newRun ");
                DebugCloseOverlays(log);   // the S1 letter of the new run
            }
            for (int guard = 0; f.Snapshot.Day < day && !f.Snapshot.IsEnded && guard < RuleConstants.BossDay * 2; guard++)
            {
                if (f.Snapshot.Sheet != null)
                {
                    // The bed is refused while a sheet lies on the table.
                    DebugToWalking(log);
                    DebugNote(log, "sit", f.Interact(InteractTargets.Table));
                    DebugNote(log, "discard", f.Discard());
                }
                DebugToWalking(log);
                DebugNote(log, "bed", f.Interact(InteractTargets.Bed));
                DebugNote(log, "sleep", f.Sleep(true));
                DebugCloseOverlays(log);
            }
            SyncMode();   // day / run change first (morning position), then the mode change below (chair)
            DebugFillDisplay(log, displayPieces);

            if (seated)
            {
                if (f.Snapshot.Mode != WorkshopMode.Seated)
                {
                    DebugToWalking(log);
                    DebugNote(log, "sit", f.Interact(InteractTargets.Table));
                }
                if (f.Snapshot.Mode == WorkshopMode.Seated)
                {
                    if (f.Snapshot.BookOpen) DebugNote(log, "closeBook", f.CloseBook());
                    if (sheet && f.Snapshot.Sheet == null) DebugNote(log, "take", f.TakeSheet());
                    else if (!sheet && f.Snapshot.Sheet != null) DebugNote(log, "discard", f.Discard());
                }
            }
            else
            {
                DebugToWalking(log);
            }
            DebugCloseOverlays(log);
            return DebugFinish(log);
        }

        /// <summary>Applies the reached state to the view at once and ends the trace ("=> day … overlay …" + the boss state if any).</summary>
        private string DebugFinish(StringBuilder log)
        {
            var f = _flow;
            SyncMode();
            _rig.Snap();   // a debug state never blends
            RefreshWorkshop();
            _workshop.Boss.SettleNow();   // T12: lamps at their level, no scrap still falling in a shot
            _table.FinishAnimationNow();
            _sound.Rebaseline();   // a debug jump makes no sounds
            var s = f.Snapshot;
            log.Append($"=> day {s.Day} mode {s.Mode} sheet {(s.Sheet != null)} display {s.Display.Count} overlay {f.Overlay}");
            if (s.Boss != null) log.Append($" boss {s.Boss.Phase} hp {s.Boss.Hp} lamps {s.Boss.Lamps} sheets {s.Boss.SheetsLeft}");
            return log.ToString();
        }

        /// <summary>Work days of the day-13 debug run: B1 days 1–5, then (after buying B6 on the morning of day 6) B6 days 6–12.</summary>
        private static readonly string[] DebugB1Day =
            { ModelIds.House, ModelIds.Plane, ModelIds.Envelope, ModelIds.Hat, ModelIds.House, ModelIds.Plane };

        private static readonly string[] DebugB6Day =
            { ModelIds.Cicada, ModelIds.Tulip, ModelIds.Cicada, ModelIds.Tulip, ModelIds.House, ModelIds.Plane };

        /// <summary>
        /// Debug/CI (T12 boss shots, C-198 <c>boss_window</c>/<c>boss_dragon</c>): day 13. A run that is not on its boss eve (or whose
        /// boss night cannot reach the asked state) starts again and plays the 12 work days by script (six ★3 pieces a day, every quota
        /// paid — the same script as the PlayMode boss tests). Walking = the boss eve. Seated = the boss night (<c>StartBoss</c>, S9
        /// closed) after <paramref name="hits"/> (0..4) ★3 hits on the demands (4 = HP 0 → phase 2, S10 closed), then a boss sheet on
        /// the table or not. Stops where Core refuses.
        /// </summary>
        private void DebugBossState(StringBuilder log, bool seated, bool sheet, int hits)
        {
            var f = _flow;
            hits = Mathf.Clamp(hits, 0, 4);
            var s = f.Snapshot;
            bool eve = !s.IsEnded && s.Day == RuleConstants.BossDay && s.Boss == null;
            bool night = !s.IsEnded && s.Boss != null && !s.Boss.IsOver && seated && s.Boss.Hits <= hits;
            if (!eve && !night)
            {
                DebugToWalking(log);
                if (!f.Snapshot.IsEnded)
                {
                    f.OpenPause();
                    f.RequestNewRun();
                }
                f.ConfirmNewRun();
                log.Append("newRun ");
                DebugCloseOverlays(log);
                for (int d = 1; d < RuleConstants.BossDay && !f.Snapshot.IsEnded; d++)
                {
                    if (d == 6)
                    {
                        DebugNote(log, "shelf", f.Interact(InteractTargets.Bookshelf));
                        DebugNote(log, "buyB6", f.BuyBook(BookIds.B6));
                        DebugNote(log, "closeShelf", f.CloseBook());
                    }
                    DebugNote(log, "sit", f.Interact(InteractTargets.Table));
                    foreach (var id in d <= 5 ? DebugB1Day : DebugB6Day) DebugFoldAndFinish(log, id);
                    DebugToWalking(log);
                    DebugNote(log, "bed", f.Interact(InteractTargets.Bed));
                    DebugNote(log, "sleep", f.Sleep(true));
                    DebugCloseOverlays(log);
                }
            }
            SyncMode();   // the run / day change first (morning position), then the boss mode below (chair)
            if (!seated)
            {
                DebugToWalking(log);
                return;
            }
            if (f.Snapshot.Boss == null) DebugNote(log, "startBoss", f.StartBoss());
            DebugCloseOverlays(log);
            for (int guard = 0; guard < 8; guard++)
            {
                var boss = f.Snapshot.Boss;
                if (boss == null || boss.IsOver || boss.Phase != BossPhase.Demands || boss.Hits >= hits) break;
                if (f.Snapshot.Sheet != null) DebugNote(log, "discard", f.Discard());
                if (!DebugFoldAndFinish(log, boss.CurrentDemandId)) break;
                DebugCloseOverlays(log);   // S10 after the last hit
            }
            var b = f.Snapshot.Boss;
            if (b == null || b.IsOver) return;
            if (sheet && f.Snapshot.Sheet == null) DebugNote(log, "take", f.TakeSheet());
            else if (!sheet && f.Snapshot.Sheet != null) DebugNote(log, "discard", f.Discard());
        }

        /// <summary>Debug: takes a sheet, folds <paramref name="id"/> by its catalogue steps (★3) and finishes it. False when Core refused a step.</summary>
        private bool DebugFoldAndFinish(StringBuilder log, string id)
        {
            var f = _flow;
            var model = ModelCatalog.Find(id);
            if (model == null) return false;
            if (f.Snapshot.BookOpen) DebugNote(log, "closeBook", f.CloseBook());
            var take = f.TakeSheet();
            if (!take.Accepted)
            {
                DebugNote(log, "take", take);
                return false;
            }
            foreach (var step in model.Steps)
            {
                CommandResult r;
                switch (step.Kind)
                {
                    case FoldStepKind.Crease: r = f.Crease(step.Grab, step.Drop, step.Layers); break;
                    case FoldStepKind.Flip: r = f.Flip(); break;
                    default: r = f.Fold(step.Grab, step.Drop, step.Mountain, step.Layers); break;
                }
                if (!r.Accepted)
                {
                    DebugNote(log, "fold:" + id, r);
                    return false;
                }
            }
            var finish = f.Finish();
            if (!finish.Accepted) DebugNote(log, "finish:" + id, finish);
            return finish.Accepted;
        }

        /// <summary>Debug/CI (review 029 W-2): folds owned models (catalogue steps) and finishes them until the display shows <paramref name="pieces"/>.</summary>
        private void DebugFillDisplay(StringBuilder log, int pieces)
        {
            var f = _flow;
            for (int guard = 0; f.Snapshot.Display.Count < pieces && guard < RuleConstants.DailySheets * 2; guard++)
            {
                if (f.Snapshot.Mode != WorkshopMode.Seated)
                {
                    DebugToWalking(log);
                    DebugNote(log, "sit", f.Interact(InteractTargets.Table));
                    if (f.Snapshot.Mode != WorkshopMode.Seated) return;
                }
                if (f.Snapshot.BookOpen) DebugNote(log, "closeBook", f.CloseBook());
                if (f.Snapshot.Sheet != null) DebugNote(log, "discard", f.Discard());
                var take = f.TakeSheet();
                DebugNote(log, "take", take);
                if (!take.Accepted) return;
                var owned = f.Snapshot.OwnedModelIds;
                string id = owned != null && owned.Count > 0 ? owned[f.Snapshot.Display.Count % owned.Count] : ModelIds.Plane;
                var model = ModelCatalog.Find(id);
                if (model == null) return;
                bool ok = true;
                foreach (var step in model.Steps)
                {
                    CommandResult r;
                    switch (step.Kind)
                    {
                        case FoldStepKind.Crease: r = f.Crease(step.Grab, step.Drop, step.Layers); break;
                        case FoldStepKind.Flip: r = f.Flip(); break;
                        default: r = f.Fold(step.Grab, step.Drop, step.Mountain, step.Layers); break;
                    }
                    if (!r.Accepted)
                    {
                        DebugNote(log, "fold:" + id, r);
                        ok = false;
                        break;
                    }
                }
                if (!ok) return;
                DebugNote(log, "finish:" + id, f.Finish());
            }
        }

        private void DebugCloseOverlays(StringBuilder log)
        {
            var f = _flow;
            // v3: settlement → receipts (story) → result; a new run opens the S1 letter again — up to 8 steps.
            for (int i = 0; i < 8 && f.Overlay != Overlay.None; i++)
            {
                log.Append("close:").Append(f.Overlay).Append(' ');
                switch (f.Overlay)
                {
                    case Overlay.Settlement: f.AcknowledgeSettlement(); break;
                    case Overlay.Result: f.ConfirmNewRun(); break;
                    case Overlay.Story: f.AcknowledgeStory(); break;
                    case Overlay.Letters: f.CloseLetters(); break;
                    default: f.ClosePause(); break;
                }
            }
        }

        private void DebugToWalking(StringBuilder log)
        {
            var f = _flow;
            switch (f.Snapshot.Mode)
            {
                case WorkshopMode.Seated: DebugNote(log, "stand", f.StandUp()); break;
                case WorkshopMode.Bookshelf: DebugNote(log, "closeShelf", f.CloseBook()); break;
                case WorkshopMode.Counter: DebugNote(log, "closeCounter", f.CloseCounter()); break;
                case WorkshopMode.SleepConfirm: DebugNote(log, "noSleep", f.Sleep(false)); break;
            }
        }

        private static void DebugNote(StringBuilder log, string step, CommandResult r)
        {
            log.Append(step).Append('=').Append(r.Accepted ? "ok" : r.Reason.ToString()).Append(' ');
        }

        /// <summary>Places the body (tests, layout) with pitch 0. Yaw in degrees (wrapped to [0, 360)).</summary>
        public void SetCharacterPosition(Vector2 xz, float yaw) => SetCharacterPose(xz, yaw, 0f);

        /// <summary>Places the body and the look (tests, layout, ShotTour). Yaw wrapped to [0, 360), pitch clamped to ±80 (NaN → 0).</summary>
        public void SetCharacterPose(Vector2 xz, float yaw, float pitch)
        {
            Build();
            _position = Finite(xz);
            _yaw = WrapYaw(yaw);
            _pitch = float.IsNaN(pitch) ? 0f : Mathf.Clamp(pitch, -PitchLimit, PitchLimit);
        }

        private void Update()
        {
            ProcessFrame(InputReader.Read(this), Time.deltaTime);
        }

        private void Awake()
        {
            Build();
        }

        private void OnDestroy()
        {
            if (s_instance == this) s_instance = null;
            if (_appliedLock == true) CursorPolicy.Apply(false);   // never leave the editor/player cursor locked behind
        }

        /// <summary>Builds if needed, then the child component normalised to a real null.</summary>
        private T Built<T>(System.Func<T> get) where T : Object
        {
            Build();
            var c = get();
            return c != null ? c : null;
        }

        private void Build()
        {
            if (_built) return;
            _built = true;
            _flow = new ScreenFlow();

            // Review ORIGAMI-009 I-1: the recognition catalogue costs ~0.35 s on first use — pay it at load, not at the first Finish.
            _ = ModelCatalog.Recognition;

            _workshop = Child<WorkshopView>("Workshop");
            _table = Child<FoldTable>(FoldTable.ObjectName);
            _table.Bind(new FoldHostAdapter(_flow));
            _book = Child<BookPanel>("BookPanel");
            _book.Bind(new BookHostAdapter(_flow));
            _rig = Child<CameraRig>("CameraRig");
            _rig.Bind(this);
            _sound = GetComponent<SoundBoard>();   // on this GameObject (like the GUI): the child list stays room/table/book/rig
            if (_sound == null) _sound = gameObject.AddComponent<SoundBoard>();
            _sound.Bind(_flow, _table, _rig.Camera, _workshop.transform);

            var s = _flow.Snapshot;
            _position = WorldConvert.ToVector2(RoomLayout.StartPosition);
            _yaw = YawEast;
            _pitch = 0f;
            _lastMode = s.Mode;
            _lastDay = s.Day;
            _lastChangeSerial = _flow.LastSheetChange.Serial;
            CursorLocked = CursorPolicy.Locked(s.Mode, _flow.Overlay);
            RefreshWorkshop();
        }

        private T Child<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        private void SyncMode()
        {
            var flow = _flow;
            var s = flow.Snapshot;
            var change = flow.LastSheetChange;
            bool reset = change.Serial != _lastChangeSerial && change.Kind == SheetChangeKind.Reset;
            _lastChangeSerial = change.Serial;

            if (reset || s.Day != _lastDay)
            {
                // New day (settlement) or new run: morning position, eyes level, camera at once (F-003 AC-07, D-130).
                _position = WorldConvert.ToVector2(RoomLayout.StartPosition);
                _yaw = YawEast;
                _pitch = 0f;
                _rig.Snap();
            }
            else if (s.Mode != _lastMode)
            {
                if (SitsAtTable(s.Mode) && !SitsAtTable(_lastMode))
                {
                    _position = WorldConvert.ToVector2(RoomLayout.ChairPosition);
                    _yaw = YawNorth;   // facing the table (north of the chair); the camera blends to the fold view
                    _pitch = 0f;
                }
                else if (SitsAtTable(_lastMode) && !SitsAtTable(s.Mode))
                {
                    _position = WorldConvert.ToVector2(RoomLayout.StandUpPosition);
                    // T12: after a won boss night the body turns to the opened door and its dawn light (C-393, CONTENT §6.10).
                    _yaw = s.EndReason == RunEndReason.BossWon ? YawTowards(_position, DoorPoint) : YawSouth;
                    _pitch = 0f;
                }
            }
            _rig.SetSeated(SitsAtTable(s.Mode));
            _lastMode = s.Mode;
            _lastDay = s.Day;
        }

        /// <summary>Floor point in front of the door the won body looks at (the dawn light, CONTENT §6.10 (−3.0, −3.0)).</summary>
        internal static readonly Vector2 DoorPoint = new Vector2(-3.0f, -2.9f);

        /// <summary>Yaw (degrees, 0 = north, 90 = east) from <paramref name="from"/> to <paramref name="to"/> (x, z).</summary>
        internal static float YawTowards(Vector2 from, Vector2 to)
        {
            var d = to - from;
            return d.sqrMagnitude < 1e-12f ? 0f : WrapYaw(Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
        }

        private void RefreshWorkshop()

        {
            var s = _flow.Snapshot;
            if (ReferenceEquals(s, _shownSnapshot)) return;
            _shownSnapshot = s;
            _workshop.Refresh(s);
        }
    }
}
