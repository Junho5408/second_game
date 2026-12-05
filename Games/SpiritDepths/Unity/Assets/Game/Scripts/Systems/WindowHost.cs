using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// Window registry and input layer (IC-18). P15 registers the windows; <see cref="GameApp"/> gives each frame's input here
    /// first — the open window with the highest Order gets it; an open modal swallows every input. Opening an unregistered window
    /// is ignored with one warning per id (P12 has no windows).
    /// </summary>
    public sealed class WindowHost
    {
        private readonly UiRoot _ui;
        private readonly List<IWindow> _windows = new List<IWindow>();
        private readonly HashSet<WindowId> _warned = new HashSet<WindowId>();

        public WindowHost(UiRoot ui)
        {
            _ui = ui;
        }

        /// <summary>Registers the window (also as a UiRoot layer). Same id twice → InvalidOperationException.</summary>
        public void Register(IWindow w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (Get(w.Id) != null) throw new InvalidOperationException("window " + w.Id + " is already registered");
            _windows.Add(w);
            if (_ui != null) _ui.Register(w);
        }

        /// <summary>None → null.</summary>
        public IWindow Get(WindowId id)
        {
            for (int i = 0; i < _windows.Count; i++)
            {
                if (_windows[i].Id == id) return _windows[i];
            }
            return null;
        }

        public bool IsRegistered(WindowId id) => Get(id) != null;

        /// <summary>Opens a registered window; an unregistered id is ignored (one warning per id).</summary>
        public void Open(WindowId id, object arg = null)
        {
            IWindow w = Get(id);
            if (w == null)
            {
                if (_warned.Add(id)) Debug.LogWarning("[WindowHost] window " + id + " is not registered — ignored");
                return;
            }
            w.Open(arg);
        }

        public void Close(WindowId id) => Get(id)?.Close();

        public bool AnyOpen
        {
            get
            {
                for (int i = 0; i < _windows.Count; i++)
                {
                    if (_windows[i].IsOpen) return true;
                }
                return false;
            }
        }

        public bool AnyModalOpen
        {
            get
            {
                for (int i = 0; i < _windows.Count; i++)
                {
                    if (_windows[i].IsOpen && _windows[i].IsModal) return true;
                }
                return false;
            }
        }

        /// <summary>Open windows from the highest Order down: the first that consumes the input wins; an open modal consumes
        /// everything. Returns true when the board must not see this input.</summary>
        public bool HandleInput(InputFrame f)
        {
            var open = new List<IWindow>();
            for (int i = 0; i < _windows.Count; i++)
            {
                if (_windows[i].IsOpen) open.Add(_windows[i]);
            }
            if (open.Count == 0) return false;
            open.Sort((a, b) => b.Order.CompareTo(a.Order));
            for (int i = 0; i < open.Count; i++)
            {
                if (open[i].HandleInput(f)) return true;
                if (open[i].IsModal) return true;
            }
            return false;
        }
    }
}
