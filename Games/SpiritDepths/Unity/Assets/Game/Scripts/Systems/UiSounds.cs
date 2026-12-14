using System;
using System.Collections.Generic;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// 064 (PRESENTATION P-62, §9.2 "이벤트가 아닌 소리"): the UI sounds. A button press (UiRoot's one path,
    /// <see cref="UiRoot.PressSound"/>) requests <see cref="Of"/> — <c>sfx_ui_click</c>, or the button's own
    /// <see cref="UiItem.Sound"/> (slots, tabs and list rows <c>sfx_ui_soft</c>, the spirit choice <c>sfx_ui_select</c>, "" none).
    /// A window of the <see cref="WindowHost"/> that opens requests <c>sfx_ui_open</c>, one that closes <c>sfx_ui_close</c>
    /// (<see cref="PollWindows"/>, once per frame; the map cursor is a mode, not a window — no sound). UI sounds are never once-per-clip
    /// (clip id 0), only SoundBoard's 0.04 s filter.
    /// </summary>
    public sealed class UiSounds
    {
        public const string Click = "sfx_ui_click", Soft = "sfx_ui_soft", Select = "sfx_ui_select", Confirm = "sfx_ui_confirm",
                            Open = "sfx_ui_open", Close = "sfx_ui_close",
                            // 067 (P-53): a skill's cooldown reached 0
                            Ready = "sfx_ui_ready";

        private readonly Dictionary<WindowId, bool> _open = new Dictionary<WindowId, bool>();
        private readonly WindowId[] _ids;

        public UiSounds()
        {
            var ids = new List<WindowId>();
            foreach (WindowId id in (WindowId[])Enum.GetValues(typeof(WindowId)))
            {
                if (id != WindowId.Cursor) ids.Add(id);
            }
            _ids = ids.ToArray();
        }

        /// <summary>The sound id of a press of <paramref name="button"/>: null item → none; <see cref="UiItem.Sound"/> null →
        /// <see cref="Click"/>; "" → none (null).</summary>
        public static string Of(UiItem button)
        {
            if (button == null) return null;
            if (button.Sound == null) return Click;
            return button.Sound.Length == 0 ? null : button.Sound;
        }

        /// <summary>Requests the press sound of <paramref name="button"/> on <paramref name="sound"/> (null → nothing).</summary>
        public static void PlayPress(SoundBoard sound, UiItem button)
        {
            string id = Of(button);
            if (id != null) sound?.Play(new SfxCue(id, SfxGrade.Ui), 0);
        }

        /// <summary>
        /// Compares every window's IsOpen with the last poll: opened → <see cref="Open"/>, closed → <see cref="Close"/>. The first poll
        /// (and a window seen for the first time) only records the state.
        /// </summary>
        public void PollWindows(WindowHost windows, SoundBoard sound)
        {
            if (windows == null) return;
            foreach (WindowId id in _ids)
            {
                IWindow w = windows.Get(id);
                if (w == null) continue;
                bool open = w.IsOpen;
                if (_open.TryGetValue(id, out bool was) && was != open) sound?.Play(new SfxCue(open ? Open : Close, SfxGrade.Ui), 0);
                _open[id] = open;
            }
        }
    }
}
