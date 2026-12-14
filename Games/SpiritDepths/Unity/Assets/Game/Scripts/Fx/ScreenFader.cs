using System;
using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// The black cover of P-01 (IC-21b, <c>AppServices.Fader</c>): one full-screen black item above every screen, window, toast and
    /// banner (Order 890, below the error screen 900). Screen states change only while it is fully black (<see cref="Transition"/>,
    /// the one path of ScreenFlow).
    /// <para>Curves (P-01): fading out alpha = t² (InQuad), fading in alpha = (1 − t)². A fade that starts from a partial alpha
    /// continues the curve from there (no jump). The frame whose Tick reaches black has alpha 1 and runs <c>atBlack</c> once; the
    /// hold and the fade-in start on the next Tick, so the frame where the screen changes is fully black (P-01 AC-03).</para>
    /// <para><see cref="Busy"/> = a fade-out is running or the cover is holding black before its fade-in. Requests while busy are
    /// ignored and return false (P-01 AC-06: "타이틀로" twice → one transition). During a fade-in a new request is taken: it fades
    /// out again from the current alpha. Input is dropped while <see cref="Alpha"/> ≥ 0.5 (InputRouter.UiBlocked).</para>
    /// <para>The item is <see cref="UiItem.ClickThrough"/> (the router blocks input by alpha, not by hit test) and is not built at
    /// alpha 0. Time comes only from <see cref="Tick"/> (GameApp frame step 2).</para>
    /// </summary>
    public sealed class ScreenFader : IUiLayer
    {
        public const string ItemName = "screen-fader";
        public const int LayerOrder = 890;

        private enum Phase
        {
            Idle,
            Out,
            Hold,
            In,
        }

        private Phase _phase;
        private float _time, _seconds, _hold, _inSeconds;
        private bool _thenIn;
        private Action _atBlack, _atFadeIn;
        private Texture2D _tex;
        private Sprite _sprite;

        public float Alpha { get; private set; }

        public bool Busy => _phase == Phase.Out || _phase == Phase.Hold;

        public int Order => LayerOrder;

        public bool Visible => Alpha > 0f;

        /// <summary>True only while an <c>atBlack</c> callback runs (GameApp.AttachHost keeps the cover then — it is part of a
        /// screen change; called on its own it clears the cover so a test or ShotTour scene is shown at once).</summary>
        public bool InAtBlack { get; private set; }

        /// <summary>Number of times an <c>atBlack</c> ran (tests).</summary>
        public int BlackCount { get; private set; }

        /// <summary>Sets the cover to fully black at once and stops any fade (boot: "처음부터 검정", P-01).</summary>
        public void SetBlack()
        {
            _phase = Phase.Idle;
            _atBlack = _atFadeIn = null;
            Alpha = 1f;
        }

        /// <summary>Clears the cover at once and stops any fade without running a pending <c>atBlack</c> (tests, error screen).</summary>
        public void Clear()
        {
            _phase = Phase.Idle;
            _atBlack = _atFadeIn = null;
            Alpha = 0f;
        }

        /// <summary>0 → 1 over <paramref name="seconds"/>; at the end frame <paramref name="atBlack"/> runs once and the cover stays black.
        /// Busy → ignored, false.</summary>
        public bool FadeOut(float seconds, Action atBlack)
        {
            if (Busy) return false;
            BeginOut(seconds, atBlack, false, 0f, 0f, null);
            return true;
        }

        /// <summary>1 → 0 over <paramref name="seconds"/> (from the current alpha). Busy → ignored, false.</summary>
        public bool FadeIn(float seconds)
        {
            if (Busy) return false;
            _atFadeIn = null;
            BeginIn(seconds);
            return true;
        }

        /// <summary>
        /// P-01 screen change: fade out over <paramref name="outSeconds"/>, run <paramref name="atBlack"/> on the black frame, stay black
        /// <paramref name="holdSeconds"/>, then fade in over <paramref name="inSeconds"/>. Busy → ignored, false. outSeconds ≤ 0 (or the
        /// cover already black) → <paramref name="atBlack"/> runs inside this call.
        /// <para><paramref name="holdSeconds"/> is an optional extension of the IC-21b signature for the P-01 "검은 채 유지" column
        /// (reported in the 058 completion report).</para>
        /// </summary>
        public bool Transition(float outSeconds, Action atBlack, float inSeconds, float holdSeconds = 0f) =>
            Transition(outSeconds, atBlack, inSeconds, holdSeconds, null);

        /// <summary>
        /// <see cref="Transition(float, Action, float, float)"/> + <paramref name="atFadeIn"/>, run once on the frame the fade-in
        /// starts (after the hold) — 062: the P-26 title music ("타이틀 밝아짐 시작에 bgm_title 페이드인 1.0") and the P-27 toast out.
        /// A cleared or replaced transition drops it.
        /// </summary>
        public bool Transition(float outSeconds, Action atBlack, float inSeconds, float holdSeconds, Action atFadeIn)
        {
            if (Busy) return false;
            BeginOut(outSeconds, atBlack, true, holdSeconds, inSeconds, atFadeIn);
            return true;
        }

        public void Tick(float dt)
        {
            if (dt < 0f || float.IsNaN(dt)) dt = 0f;
            switch (_phase)
            {
                case Phase.Out:
                    _time += dt;
                    if (_time + 1e-4f >= _seconds) ReachBlack();
                    else
                    {
                        float t = _time / _seconds;
                        Alpha = t * t;
                    }
                    break;
                case Phase.Hold:
                    _time += dt;
                    if (_time + 1e-4f >= _hold)
                    {
                        // The time past the hold already counts for the fade-in (the black frame itself stays fully black).
                        float over = _time - _hold;
                        Action fadeIn = _atFadeIn;
                        _atFadeIn = null;
                        BeginIn(_inSeconds);
                        fadeIn?.Invoke();
                        if (_phase == Phase.In && over > 0f) Tick(over);
                    }
                    break;
                case Phase.In:
                    _time += dt;
                    if (_time + 1e-4f >= _seconds)
                    {
                        Alpha = 0f;
                        _phase = Phase.Idle;
                    }
                    else
                    {
                        float u = 1f - _time / _seconds;
                        Alpha = u * u;
                    }
                    break;
            }
        }

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            if (Alpha <= 0f) return;
            into.Add(new UiItem
            {
                Name = ItemName,
                Kind = UiItemKind.Icon,
                Rect = new Rect(0f, 0f, screenWidth, screenHeight),
                Sprite = BlackSprite(),
                Alpha = Alpha,
                ClickThrough = true,
            });
        }

        /// <summary>Destroys the 1×1 black texture (GameApp.OnDestroy).</summary>
        public void Release()
        {
            if (_sprite != null) UnityEngine.Object.Destroy(_sprite);
            if (_tex != null) UnityEngine.Object.Destroy(_tex);
            _sprite = null;
            _tex = null;
        }

        private void BeginOut(float seconds, Action atBlack, bool thenIn, float hold, float inSeconds, Action atFadeIn)
        {
            _atBlack = atBlack;
            _atFadeIn = atFadeIn;
            _thenIn = thenIn;
            _hold = hold > 0f ? hold : 0f;
            _inSeconds = inSeconds > 0f ? inSeconds : 0f;
            _seconds = seconds > 0f ? seconds : 0f;
            _phase = Phase.Out;
            // Continue the t² curve from the current alpha.
            _time = Mathf.Sqrt(Mathf.Clamp01(Alpha)) * _seconds;
            if (_seconds <= 0f || Alpha >= 1f) ReachBlack();
        }

        private void ReachBlack()
        {
            Alpha = 1f;
            Action black = _atBlack;
            _atBlack = null;
            _time = 0f;
            _phase = _thenIn ? Phase.Hold : Phase.Idle;
            BlackCount++;
            if (black == null) return;
            InAtBlack = true;
            try
            {
                black();
            }
            finally
            {
                InAtBlack = false;
            }
        }

        private void BeginIn(float seconds)
        {
            _seconds = seconds > 0f ? seconds : 0f;
            _phase = Phase.In;
            _time = (1f - Mathf.Sqrt(Mathf.Clamp01(Alpha))) * _seconds;
            if (_seconds <= 0f)
            {
                Alpha = 0f;
                _phase = Phase.Idle;
            }
        }

        private Sprite BlackSprite()
        {
            if (_sprite != null) return _sprite;
            _tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "ScreenFader",
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.HideAndDontSave,
            };
            _tex.SetPixels32(new[] { new Color32(0, 0, 0, 255) });
            _tex.Apply(false);
            _sprite = Sprite.Create(_tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            _sprite.hideFlags = HideFlags.HideAndDontSave;
            return _sprite;
        }
    }
}
