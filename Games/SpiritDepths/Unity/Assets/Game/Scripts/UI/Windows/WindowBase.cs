using System.Collections.Generic;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Common part of the P15 windows (IC-18 <see cref="IWindow"/>): open flag, item cache and the shared keys.
    /// <para>Items are rebuilt only when what they show changed (IC-18 "문자열은 상태가 바뀔 때만"): the window's own
    /// <see cref="Changed"/> counter, the screen size, the world, its last step and time, and whether a window above covers this
    /// one (then every button is disabled — review 016 R-3).</para>
    /// <para>Every P15 window is modal except the info panel and the idle cursor (IsModal): while one is open no game command
    /// is sent and the time does not pass (F-026 "이 창들이 열려 있는 동안 … 시각은 흐르지 않는다").</para>
    /// </summary>
    public abstract class WindowBase : IWindow
    {
        private readonly List<UiItem> _items = new List<UiItem>();
        private int _version, _builtVersion = -1, _bw, _bh, _bNow, _bLog;
        private object _bWorld, _bStep;
        private bool _bCovered;

        protected WindowBase(WindowContext ctx)
        {
            Ctx = ctx;
        }

        protected WindowContext Ctx { get; }

        /// <summary>The shared context (tests reach the other windows, the layers and the clock through it).</summary>
        public WindowContext Context => Ctx;

        public abstract WindowId Id { get; }

        public abstract int Order { get; }

        public virtual bool IsModal => true;

        public virtual bool IsOpen => Opened;

        /// <summary>
        /// The flag <see cref="Close"/> acts on: set by <see cref="Open"/>, cleared by <see cref="Close"/>. A subclass may set or
        /// clear it itself when its open state starts or ends another way (review 046 W2-1, SPIRITDEPTHS-047: the cursor sets it
        /// whenever a choice starts and clears it in <c>Cancel()</c>, so <c>Close(WindowId.Cursor)</c> ends the current choice
        /// however it started and whatever happened before).
        /// </summary>
        protected bool Opened { get; set; }

        public virtual bool Visible => IsOpen && Ctx.S.ContentErrors.Count == 0;

        /// <summary>Times the item list was rebuilt (tests: unchanged state → no rebuild).</summary>
        public int Rebuilds { get; private set; }

        public void Open(object arg)
        {
            if (!CanOpen(arg)) return;
            Opened = true;
            _modal.Reset();
            OnOpen(arg);
            Changed();
        }

        public void Close()
        {
            if (!Opened) return;
            Opened = false;
            OnClose();
            Changed();
        }

        /// <summary>
        /// IWindow input (WindowHost, top window first). 067 (P-51): for a window with <see cref="OutsideClickIsEsc"/>, a left click whose
        /// press and release are both outside the window frame (the first named Panel, <see cref="FrameRect"/>) is handed to the window as
        /// an Esc press — "창 바깥 클릭 = 그 창의 Esc와 같다"; a choice window that Esc does not close stays as it is. A click needs a real
        /// mouse position (the board-cell test frames with the mouse at (0, 0) are not outside clicks).
        /// </summary>
        public bool HandleInput(InputFrame f)
        {
            if (IsOpen && OutsideClickIsEsc && _modal.OutsideClick(f, FrameRect)) f = InputFrame.Key(GameKey.Escape);
            return HandleWindowInput(f);
        }

        /// <summary>The window's own input handling (see <see cref="HandleInput"/>).</summary>
        protected abstract bool HandleWindowInput(InputFrame f);

        /// <summary>067 (P-51): an outside click acts as Esc (default: modal windows). The aiming cursor takes board clicks → false.</summary>
        protected virtual bool OutsideClickIsEsc => IsModal;

        /// <summary>067 (P-51): the full-screen #000000 α0.5 scrim behind the window and its 2 up shadow (default: modal windows).</summary>
        protected virtual bool DimsBehind => IsModal;

        /// <summary>067: the window frame (the first named Panel of the last build; none → null).</summary>
        public Rect? FrameRect { get; private set; }

        private readonly ModalChrome _modal = new ModalChrome();

        /// <summary>Marks the shown state as changed (next Build rebuilds).</summary>
        protected void Changed() => _version++;

        /// <summary>Whether <see cref="Open"/> may open the window now (default: a run is on the game screen).</summary>
        protected virtual bool CanOpen(object arg) => Ctx.OnGameScreen;

        protected virtual void OnOpen(object arg)
        {
        }

        protected virtual void OnClose()
        {
        }

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            World w = Ctx.World;
            GameSession s = Ctx.Session;
            object step = s?.LastResult;
            int now = w != null ? w.Now.Quarters : -1;
            int log = w != null ? w.Log.Lines.Count : -1;
            bool covered = Ctx.CoveredAbove(this);
            if (_builtVersion != _version || _bw != screenWidth || _bh != screenHeight || !ReferenceEquals(_bWorld, w) ||
                !ReferenceEquals(_bStep, step) || _bNow != now || _bLog != log || _bCovered != covered || AlwaysRebuild)
            {
                _builtVersion = _version;
                _bw = screenWidth;
                _bh = screenHeight;
                _bWorld = w;
                _bStep = step;
                _bNow = now;
                _bLog = log;
                _bCovered = covered;
                _items.Clear();
                Make(_items, screenWidth, screenHeight, !covered);
                FrameRect = null;
                for (int i = 0; i < _items.Count && !FrameRect.HasValue; i++)
                {
                    if (_items[i].Kind == UiItemKind.Panel && _items[i].Name != null) FrameRect = _items[i].Rect;
                }
                if (DimsBehind) ModalChrome.AddUnder(_items, FrameRect, screenWidth, screenHeight);   // P-51
                Rebuilds++;
            }
            UiItems.AddAll(into, _items);
        }

        /// <summary>True when the items depend on something outside the cache key (rebuild every frame).</summary>
        protected virtual bool AlwaysRebuild => false;

        /// <summary>Builds the items. <paramref name="enabled"/> false → no window above may be clicked through: disable buttons.</summary>
        protected abstract void Make(List<UiItem> items, int w, int h, bool enabled);

        // ------------------------------------------------------------------ shared keys

        /// <summary>1..9 from the number row, 0 when none.</summary>
        protected static int NumberKey(InputFrame f)
        {
            for (int i = 0; i < 9; i++)
            {
                if (f.Pressed.Has(GameKey.Alpha1 + i)) return i + 1;
            }
            return 0;
        }

        /// <summary>The key table in use (<c>Services.Keys</c>, IC-21a R-7); never null.</summary>
        protected KeyMap Keys => Ctx.S.Keys ?? KeyMap.Default();

        /// <summary>Up in a list: the MoveN action's keys, the ↑ arrow or keypad 8 (fixed).</summary>
        protected bool Up(InputFrame f) => Keys.Pressed(f, KeyAction.MoveN) || f.Pressed.Has(GameKey.Up) || f.Pressed.Has(GameKey.Num8);

        protected bool Down(InputFrame f) => Keys.Pressed(f, KeyAction.MoveS) || f.Pressed.Has(GameKey.Down) || f.Pressed.Has(GameKey.Num2);

        protected bool Left(InputFrame f) => Keys.Pressed(f, KeyAction.MoveW) || f.Pressed.Has(GameKey.Left) || f.Pressed.Has(GameKey.Num4);

        protected bool Right(InputFrame f) => Keys.Pressed(f, KeyAction.MoveE) || f.Pressed.Has(GameKey.Right) || f.Pressed.Has(GameKey.Num6);

        /// <summary>Confirm: Enter or keypad Enter (fixed, F-027 5).</summary>
        protected static bool ConfirmKey(InputFrame f) => f.Pressed.Has(GameKey.Enter) || f.Pressed.Has(GameKey.NumEnter);

        /// <summary>Moves a selection index by the frame's up/down keys inside 0..count−1 (wraps).</summary>
        protected int MoveSelection(InputFrame f, int index, int count)
        {
            if (count <= 0) return 0;
            if (Up(f)) return (index - 1 + count) % count;
            if (Down(f)) return (index + 1) % count;
            return index;
        }
    }
}
