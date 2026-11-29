using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Origami.EditorTools
{
    /// <summary>
    /// Import rule of the sound files (ARCHITECTURE §14.10, C-197, ORIGAMI-033 — QA ORIGAMI-030 O-1).
    /// <para>
    /// The two ambience loops (<see cref="LoopFolder"/><c>amb_*.ogg</c>: <c>amb_room</c> 24 s, <c>amb_fire</c> 12 s) are imported
    /// with <see cref="AudioClipLoadType.DecompressOnLoad"/>: Unity's default picks <c>CompressedInMemory</c> for long clips, and
    /// then <c>AudioClip.GetData</c> returns no samples, so the PlayMode seam test (<c>Tests/PlayMode/AudioSet</c>
    /// <c>LoopsAreSeamless</c>) was Inconclusive everywhere. Decompressed PCM16 of both loops is ≈ 3.2 MB in memory — acceptable,
    /// and the loops play from the start of the game anyway. Everything else of the importer (Vorbis, quality, sample rate, mono
    /// files) stays at Unity's default; <b>one-shots</b> (<c>&lt;id&gt;_&lt;n&gt;.ogg</c>) are not touched at all.
    /// </para>
    /// A separate postprocessor (not <see cref="ArtImportRules"/>) so that adding the rule re-imports only audio files —
    /// <see cref="ArtImportRules.Version"/> and with it every model and texture stay as they are.
    /// Bump <see cref="Version"/> whenever the rule changes so Unity re-imports the affected clips.
    /// </summary>
    public sealed class AudioImportRules : AssetPostprocessor
    {
        /// <summary>Postprocessor version. 1 = ORIGAMI-033.</summary>
        public const uint Version = 1;

        /// <summary>Folder of the sound files (= Resources key prefix "Audio/" of <c>SoundBoard.ResourcesFolder</c>, §14.10).</summary>
        public const string LoopFolder = "Assets/Game/Audio/Resources/Audio/";

        /// <summary>File-name prefix of the looping ambience ids (<c>SoundIds.AmbRoom</c>, <c>SoundIds.AmbFire</c>).</summary>
        public const string LoopPrefix = "amb_";

        /// <summary>Load type given to the loops.</summary>
        public const AudioClipLoadType LoopLoadType = AudioClipLoadType.DecompressOnLoad;

        public override uint GetVersion() => Version;

        /// <summary>
        /// True for a looping ambience file: directly in <see cref="LoopFolder"/> and the file name starts with
        /// <see cref="LoopPrefix"/> (ordinal, case-sensitive like the Resources keys). Backslashes count as '/'. Null/empty → false.
        /// </summary>
        public static bool IsLoopPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            path = path.Replace('\\', '/');
            if (!path.StartsWith(LoopFolder, StringComparison.Ordinal)) return false;
            var rest = path.Substring(LoopFolder.Length);
            if (rest.IndexOf('/') >= 0) return false;
            return Path.GetFileName(rest).StartsWith(LoopPrefix, StringComparison.Ordinal);
        }

        private void OnPreprocessAudio()
        {
            if (!IsLoopPath(assetPath)) return;
            var importer = assetImporter as AudioImporter;
            if (importer == null) return;
            var settings = importer.defaultSampleSettings;
            if (settings.loadType == LoopLoadType) return;
            settings.loadType = LoopLoadType;
            importer.defaultSampleSettings = settings;
        }
    }
}
