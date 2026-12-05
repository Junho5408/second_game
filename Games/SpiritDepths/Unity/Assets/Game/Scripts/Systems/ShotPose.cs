using System;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>One ShotTour scene (IC-18, AD-25): <see cref="Prepare"/> builds the state (AttachHost, screen changes), then the
    /// tour waits a few rendered frames and saves "&lt;Name&gt;.png".</summary>
    public sealed class ShotPose
    {
        public string Name;

        public Action<GameApp> Prepare;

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
