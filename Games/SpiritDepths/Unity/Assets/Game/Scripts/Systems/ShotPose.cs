using System;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>One ShotTour scene (IC-18, AD-25): <see cref="Prepare"/> builds the state (AttachHost, screen changes), then the
    /// tour waits a few rendered frames and saves "&lt;Name&gt;.png".</summary>
    public sealed class ShotPose
    {
        public string Name;

        public Action<GameApp> Prepare;

        /// <summary>062: the scene shows a stage in progress (a floor card) — the tour then neither settles the fader nor finishes the
        /// playback after <see cref="Prepare"/>, and holds the app clock (<c>AppOptions.AutoUpdate</c> off) until the shot is taken
        /// (P-20 AC-07 shots card_floor / card_story).</summary>
        public bool KeepsStage;

        public ShotPose()
        {
        }

        public ShotPose(string name, Action<GameApp> prepare)
        {
            Name = name;
            Prepare = prepare;
        }
    }
}
