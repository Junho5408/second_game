using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace Origami.Runtime.Systems
{
    /// <summary>
    /// The CI screenshot tour as data (ORIGAMI-022, critique B1/E3): one row per shot, in tour order. <see cref="ShotTour"/> reads
    /// only this table, so later tasks (025 first person, 026 room, 027 calendar wall) change poses here and nowhere else — serially,
    /// one task at a time. World metres: x east, z north, y up (room x −4..4, z −3..3, walls 2.5 m; Core <c>RoomLayout</c>).
    /// <para>
    /// Base tour (critique "문·책상·앉은 접기·판매대·침대"): door, desk, seated fold view (pose from
    /// <c>FoldTable.GetSeatedCameraPose</c>), counter, bed (day 2: proves the date hook). Spike variants: the desk without
    /// post-processing (proves PPv2 changes the image), and desk + seated in the Deferred path (critique A6 comparison).
    /// ORIGAMI-027 (first person): <c>walk_start</c> = the eye at the start position (−1.6, 1.55, 0.0) looking east, level — what
    /// the player sees first. Standing shots also place the invisible body under the eye (see <see cref="ShotTour"/>).
    /// ORIGAMI-028: <c>fireplace</c> (west wall, flames and hearth) and <c>door_inside</c> (the pine door and its frame from the room).
    /// ORIGAMI-029: <c>calendar</c> — the start eye (−1.6, 1.55, 0.0) looking at the wall calendar (3.99, 1.5, 0.0) on day 4.
    /// v3 T12 (ORIGAMI-054, C-399 "ShotPoses: boss_window, boss_dragon"): day 13 seated = the boss night (the debug hook plays the
    /// scripted 12 days, starts the boss and lands <see cref="Pose.Display"/> ★3 demand hits): <c>boss_window</c> (phase 1, the demand
    /// shadow on the window plate, 12 scraps, 3 lamps) and <c>boss_dragon</c> (4 hits → phase 2, the shadow gone, the dragon body in
    /// the open window), both from a standing eye in the room looking at the window (−1.8, 1.5, 3.08).
    /// </para>
    /// Names are file names (<c>&lt;name&gt;.png</c>); <c>studio/scripts/check_shots.py</c> treats a name containing "seated" as the
    /// paper view and pairs <c>X</c> with <c>X_nopost</c>.
    /// </summary>
    public static class ShotPoses
    {
        /// <summary>Standing eye height (first person, design 021: 1.55 m).</summary>
        public const float EyeHeight = 1.55f;

        /// <summary>
        /// Vertical field of view of the standing shots (critique C4: 60° = the first-person walking FOV). The fold-view shots
        /// (<see cref="Pose.SeatedCamera"/>) use the rig's seated FOV (50°) since ORIGAMI-027.
        /// </summary>
        public const float FieldOfView = 60f;

        /// <summary>One shot of the tour.</summary>
        public sealed class Pose
        {
            public Pose(string name, Vector3 position, Vector3 lookAt, bool seated = false, bool sheet = false, int day = 1,
                bool seatedCamera = false, bool post = true, bool deferred = false, int display = 0)
            {
                Display = display;
                Name = name;
                Position = position;
                LookAt = lookAt;
                Seated = seated;
                Sheet = sheet;
                Day = day;
                SeatedCamera = seatedCamera;
                Post = post;
                Deferred = deferred;
            }

            /// <summary>File-safe name ([a-z0-9_]).</summary>
            public string Name { get; }

            /// <summary>Camera position (ignored when <see cref="SeatedCamera"/>).</summary>
            public Vector3 Position { get; }

            /// <summary>Point the camera looks at (ignored when <see cref="SeatedCamera"/>).</summary>
            public Vector3 LookAt { get; }

            /// <summary>Game state: seated at the table (else walking).</summary>
            public bool Seated { get; }

            /// <summary>Game state: a sheet on the table (only when seated).</summary>
            public bool Sheet { get; }

            /// <summary>Game state: day of the run (1..13; 13 = the boss eve, or the boss night when <see cref="Seated"/>).</summary>
            public int Day { get; }

            /// <summary>Camera pose from <c>FoldTable.GetSeatedCameraPose</c> (the fold view) instead of Position/LookAt.</summary>
            public bool SeatedCamera { get; }

            /// <summary>Post-processing on (false = the camera's PostProcessLayer is disabled for this shot).</summary>
            public bool Post { get; }

            /// <summary>Render with <c>RenderingPath.DeferredShading</c> (else Forward).</summary>
            public bool Deferred { get; }

            /// <summary>
            /// Finished pieces on the counter display (0..6, ORIGAMI-029 review W-2: price tags in the shots). Day 13 seated (T12): the
            /// ★3 demand hits landed in the boss night (0..4; 4 = phase 2).
            /// </summary>
            public int Display { get; }
        }

        private static readonly Vector3 TableTop = new Vector3(2.5f, 0.8f, 1.6f);

        /// <summary>Boss shots (T12): a standing eye south-east of the window looking at the silhouette plate; day 13.</summary>
        private static readonly Vector3 BossEye = new Vector3(-0.9f, EyeHeight, 1.0f), BossWindow = new Vector3(-1.8f, 1.5f, 3.08f);

        private const int BossDay = 13;

        private static readonly IReadOnlyList<Pose> AllPoses = new ReadOnlyCollection<Pose>(new[]
        {
            new Pose("door", new Vector3(-2.9f, EyeHeight, -2.5f), new Vector3(1.0f, 0.9f, 1.2f)),
            new Pose("desk", new Vector3(2.5f, EyeHeight, 0.15f), TableTop),
            new Pose("seated", Vector3.zero, Vector3.zero, seated: true, sheet: true, seatedCamera: true),
            new Pose("counter", new Vector3(2.5f, EyeHeight, -0.8f), new Vector3(2.5f, 1.0f, -2.3f), display: 3),   // 029 W-2: tags
            new Pose("bed", new Vector3(-1.4f, EyeHeight, 0.4f), new Vector3(-3.0f, 0.5f, 2.0f), day: 2),
            new Pose("desk_nopost", new Vector3(2.5f, EyeHeight, 0.15f), TableTop, post: false),
            new Pose("desk_deferred", new Vector3(2.5f, EyeHeight, 0.15f), TableTop, deferred: true),
            new Pose("seated_deferred", Vector3.zero, Vector3.zero, seated: true, sheet: true, seatedCamera: true, deferred: true),
            new Pose("walk_start", new Vector3(-1.6f, EyeHeight, 0.0f), new Vector3(-0.6f, EyeHeight, 0.0f)),
            // ORIGAMI-028 (review W-1): the west-wall fireplace and the door from inside the room.
            new Pose("fireplace", new Vector3(-1.6f, EyeHeight, -1.4f), new Vector3(-4.0f, 0.7f, -1.4f)),
            new Pose("door_inside", new Vector3(-2.0f, EyeHeight, -0.8f), new Vector3(-3.0f, 1.0f, -3.0f)),
            // ORIGAMI-029 (C-198 "calendar wall"): the start eye looking at the east-wall calendar on day 4 (X on 1–3, circle on 4).
            new Pose("calendar", new Vector3(-1.6f, EyeHeight, 0.0f), new Vector3(3.99f, 1.5f, 0.0f), day: 4),
            // ORIGAMI-054 (C-399): the boss night's window — phase 1 (demand shadow, scraps, lamps) and phase 2 (dragon body).
            new Pose("boss_window", BossEye, BossWindow, seated: true, day: BossDay),
            new Pose("boss_dragon", BossEye, BossWindow, seated: true, day: BossDay, display: 4),
        });

        /// <summary>The tour in order (read-only).</summary>
        public static IReadOnlyList<Pose> All => AllPoses;
    }
}
