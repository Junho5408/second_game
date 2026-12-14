using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Situation guide notices (F-021, IC-18 <c>toast-guide</c>): every <c>GuideTriggered</c> event of a step (Core's
    /// <c>GuideTracker</c> already decided "first time on this profile, guides on") queues its guide; the queue is shown one at a
    /// time in the HUD side column (<see cref="WindowLayout.Toast"/> — outside the board area, so it blocks no board input, review 017 R-8) for <see cref="Seconds"/> seconds each, in guide id order (AC-06 — two guides of one step
    /// → G01 for 6 s, then G02 for 6 s). It never takes input (an <see cref="IUiLayer"/>, not a window; order 500) and is shown
    /// only on the game screen. Leaving the run clears the queue.
    /// <para>Events arrive through <c>AppServices.StepPlayed</c> (the step's playback started), so a guide shows when its step
    /// plays. Time comes from <see cref="WindowContext.Clock"/>: a guide's 6 s start when it is first built.</para>
    /// </summary>
    public sealed class GuideToastLayer : IUiLayer
    {
        public const string Name = "toast-guide";
        public const float Seconds = 6f;

        private readonly WindowContext _ctx;
        private readonly List<string> _queue = new List<string>();
        private readonly List<UiItem> _items = new List<UiItem>();
        private float _shownAt = -1f;
        private string _builtId;
        private int _bw, _bh;

        public GuideToastLayer(WindowContext ctx)
        {
            _ctx = ctx;
            ctx.S.StepPlayed += OnStepPlayed;
        }

        public int Order => 500;

        public bool Visible => _ctx.OnGameScreen && _queue.Count > 0;

        /// <summary>Guide ids waiting, the shown one first.</summary>
        public IReadOnlyList<string> Queue => _queue.AsReadOnly();

        /// <summary>The guide shown now, or null.</summary>
        public string Current => _queue.Count > 0 ? _queue[0] : null;

        /// <summary>Adds the guides of a step (ascending id order inside the step).</summary>
        public void OnStepPlayed(StepResult r)
        {
            if (r == null) return;
            var ids = new List<string>();
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is GuideTriggeredEvent g && g.GuideId != null) ids.Add(g.GuideId);
            }
            ids.Sort(StringComparer.Ordinal);
            for (int i = 0; i < ids.Count; i++)
            {
                if (!_queue.Contains(ids[i])) _queue.Add(ids[i]);
            }
        }

        /// <summary>Drops every queued guide (leaving the run).</summary>
        public void Clear()
        {
            _queue.Clear();
            _shownAt = -1f;
            _items.Clear();
            _builtId = null;
        }

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            float now = _ctx.Now;
            if (_shownAt < 0f) _shownAt = now;
            while (_queue.Count > 0 && now - _shownAt >= Seconds)
            {
                _queue.RemoveAt(0);
                _shownAt += Seconds;
                if (now - _shownAt >= Seconds) _shownAt = now;   // a long gap: the next guide gets its full 6 s
            }
            if (_queue.Count == 0)
            {
                _shownAt = -1f;
                _items.Clear();
                _builtId = null;
                return;
            }
            string id = _queue[0];
            if (!string.Equals(id, _builtId, StringComparison.Ordinal) || _bw != screenWidth || _bh != screenHeight)
            {
                _builtId = id;
                _bw = screenWidth;
                _bh = screenHeight;
                _items.Clear();
                Rect r = WindowLayout.Toast(screenWidth, screenHeight);
                UiItem toast = UiItems.Panel(Name, r, TextOf(id), UiStyles.Toast);   // 067 P-51 toast chrome, 7 up text
                toast.ClickThrough = true;   // P-60 / F-021 AC-07: a click under the toast reaches the board (review 057 R-22r)
                _items.Add(toast);
            }
            UiItems.AddAllFaded(into, _items, Alpha * Mathf.Clamp01(_ctx.S.HudAlpha));
        }

        /// <summary>P-28 (062): the toast's alpha now — in 0.20 s OutQuad, out 0.20 s InQuad, both inside its 6 s; none → 0.</summary>
        public float Alpha => _shownAt < 0f || _queue.Count == 0 ? 0f : AlphaAt(_ctx.Now - _shownAt);

        /// <summary>The P-28 alpha <paramref name="t"/> s after a toast appeared.</summary>
        public static float AlphaAt(float t)
        {
            if (t < 0f || t >= Seconds) return 0f;
            if (t < FadeSeconds) return Fx.Ease.Apply(Fx.EaseKind.OutQuad, t / FadeSeconds);
            float left = Seconds - t;
            if (left < FadeSeconds) return 1f - Fx.Ease.Apply(Fx.EaseKind.InQuad, 1f - left / FadeSeconds);
            return 1f;
        }

        /// <summary>P-28: the fade in / out time.</summary>
        public const float FadeSeconds = 0.20f;

        /// <summary>The guide's text from the content (guides.json) with every <c>{키:동작}</c> filled from the key table in use
        /// (<c>Services.Keys.Format</c>, F-027 5, 059), or the id.</summary>
        public string TextOf(string id)
        {
            ContentDb db = _ctx.S.Content;
            if (db != null)
            {
                for (int i = 0; i < db.Guides.Count; i++)
                {
                    if (string.Equals(db.Guides[i].Id, id, StringComparison.Ordinal)) return Format(db.Guides[i].Text);
                }
            }
            return id;
        }

        private string Format(string text) => (_ctx.S.Keys ?? KeyMap.Default()).Format(text);
    }
}
