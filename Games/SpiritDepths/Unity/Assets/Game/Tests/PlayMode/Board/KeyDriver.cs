using SpiritDepths.Core.Session;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// Drives <c>GameApp.ProcessFrame</c> with real key timing (SPIRITDEPTHS-058, F-027 "버퍼 시험 키 타이밍"): keys go down and up on
    /// separate frames, held keys stay in <see cref="InputFrame.Held"/>, every frame advances presentation time by <see cref="Dt"/>.
    /// </summary>
    internal sealed class KeyDriver
    {
        private readonly GameApp _app;
        private KeySet _held = KeySet.Empty;

        public KeyDriver(GameApp app, bool holdToWalk, float dt = 0.01f)
        {
            _app = app;
            Dt = dt;
            app.Services.Router.HoldToWalk = holdToWalk;
        }

        /// <summary>Seconds per frame.</summary>
        public float Dt { get; set; }

        /// <summary>Presentation seconds driven so far.</summary>
        public float Time { get; private set; }

        public KeySet HeldKeys => _held;

        public void Down(params GameKey[] keys) => Frame(Set(keys), KeySet.Empty);

        public void Up(params GameKey[] keys) => Frame(KeySet.Empty, Set(keys));

        /// <summary>Down on one frame, up on the next (≤ 0.03 s at the default 0.01 s frames).</summary>
        public void Tap(GameKey key)
        {
            Down(key);
            Up(key);
        }

        /// <summary>Empty frames (held keys stay held) for about <paramref name="seconds"/>.</summary>
        public void Idle(float seconds)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
            for (int i = 0; i < n; i++) Frame(KeySet.Empty, KeySet.Empty);
        }

        /// <summary>Empty frames until the playback is over and the session waits for a command (at most <paramref name="maxSeconds"/>).</summary>
        public void Settle(float maxSeconds = 30f)
        {
            GameSession s = _app.Services.Host?.Session;
            float end = Time + maxSeconds;
            do Frame(KeySet.Empty, KeySet.Empty);
            while (Time < end && (_app.IsPlaying || _app.Services.Router.Buffer.HasValue || _app.Services.Router.AutoPhase ||
                                  _app.Services.Router.Walker.Repeating || (s != null && s.State == SessionState.AutoActive)));
        }

        /// <summary>A left click on a cell in the real input order (review 058 R-1 / W-4): the button goes down on one frame
        /// (<see cref="LeftDown"/>) and up on the next (<see cref="LeftUp"/>, which carries the click cell). Held keys stay held.</summary>
        public void Click(Pos cell)
        {
            LeftDown(cell);
            LeftUp(cell);
        }

        /// <summary>The left button goes down over <paramref name="cell"/> (a press, no click cell).</summary>
        public void LeftDown(Pos cell) =>
            Run(new InputFrame(KeySet.Empty, _held, KeySet.Empty, Vector2.zero, cell, true, true, false, null, null, false, 0f, true));

        /// <summary>The left button goes up over <paramref name="cell"/> (the click cell; not a press).</summary>
        public void LeftUp(Pos cell) =>
            Run(new InputFrame(KeySet.Empty, _held, KeySet.Empty, Vector2.zero, cell, false, false, true, cell, null, false, 0f, false));

        public void Frame(KeySet pressed, KeySet released)
        {
            _held = _held.Union(pressed).Except(released);
            Run(new InputFrame(pressed, _held, released, Vector2.zero, null, false, false, false, null, null, false, 0f, !pressed.IsEmpty));
        }

        private void Run(InputFrame f)
        {
            _app.ProcessFrame(f, Dt);
            Time += Dt;
        }

        private static KeySet Set(GameKey[] keys)
        {
            KeySet s = KeySet.Empty;
            foreach (GameKey k in keys) s = s.With(k);
            return s;
        }
    }
}
