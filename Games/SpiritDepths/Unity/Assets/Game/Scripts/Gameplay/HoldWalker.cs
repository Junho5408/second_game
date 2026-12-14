using System.Collections.Generic;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// Hold-to-walk and two-key diagonals (F-027 3, IC-21d). Direction keys = the keys bound to the eight move actions (whatever the
    /// key table says) + keypad 1–9 without 5 (fixed); each has a vector (north = (0, −1), north-east = (+1, −1) …).
    /// <para><b>Combo wait</b>: when not repeating, a newly pressed direction key starts a 0.06 s wait; keys pressed in it count too.
    /// When the wait is over — or a key pressed in it goes up — the held direction keys plus the ones pressed and released during the
    /// wait are summed, each axis clamped to −1..+1; a zero sum (W+S) gives nothing. The result is one first direction
    /// (<see cref="TryTakeDirection"/> with isRepeat false).</para>
    /// <para><b>Repeat</b> (enabled = Settings.HoldToWalk): after the first direction, while any direction key is held,
    /// <see cref="TryTakeDirection"/> gives the sum of the held keys (isRepeat true) — the router asks at each input-ready moment.
    /// Pressing or releasing keys while repeating only changes the set. All keys up → the repeat ends. <see cref="Stop"/> ends it and
    /// drops a pending wait; keys that are still only held never walk again — a new press is needed.</para>
    /// </summary>
    public sealed class HoldWalker
    {
        public const float ComboWait = 0.06f;

        private readonly HashSet<GameKey> _waitKeys = new HashSet<GameKey>();
        private bool _waiting;
        private float _waitTime;
        private Dir? _first;
        private int _heldX, _heldY;
        private bool _heldAny;

        public bool Repeating { get; private set; }

        /// <summary>A combo wait is running (tests).</summary>
        public bool Waiting => _waiting;

        /// <summary>Directions resolved by the combo wait so far (tests).</summary>
        public int FirstDirections { get; private set; }

        /// <summary>One frame: <paramref name="dt"/> presentation seconds, <paramref name="keys"/> the key table, <paramref name="enabled"/>
        /// = hold-to-walk setting (off → one cell per press).</summary>
        public void Update(InputFrame f, KeyMap keys, bool enabled, float dt)
        {
            if (keys == null) keys = KeyMap.Default();
            if (dt < 0f) dt = 0f;
            // Keys still down at the end of the frame (a tap is pressed, held and released in one frame — it is not held after it).
            Sum(f.Held.Except(f.Released), keys, null, out _heldX, out _heldY, out _heldAny);
            if (!enabled) Repeating = false;
            if (Repeating)
            {
                if (!_heldAny) Repeating = false;
                return;   // pressing / releasing while repeating only changes the held set
            }
            if (_waiting)
            {
                _waitTime += dt;
                AddPressed(f, keys);
                if (_waitTime + 1e-5f >= ComboWait || ReleasedOneOf(f)) Resolve(f, keys, enabled);
                return;
            }
            if (!AnyDirection(f.Pressed, keys)) return;
            _waiting = true;
            _waitTime = 0f;
            _waitKeys.Clear();
            AddPressed(f, keys);
            if (ReleasedOneOf(f)) Resolve(f, keys, enabled);
        }

        /// <summary>
        /// The first direction resolved by the combo wait (isRepeat false), else — while repeating — the sum of the held direction keys
        /// (isRepeat true). A zero sum gives nothing.
        /// </summary>
        public bool TryTakeDirection(out Dir dir, out bool isRepeat)
        {
            if (TryTakeFirst(out dir))
            {
                isRepeat = false;
                return true;
            }
            isRepeat = true;
            return TryRepeat(out dir);
        }

        /// <summary>Only the first direction of a combo wait (router step 3i).</summary>
        public bool TryTakeFirst(out Dir dir)
        {
            dir = default;
            if (!_first.HasValue) return false;
            dir = _first.Value;
            _first = null;
            return true;
        }

        /// <summary>Only a repeat direction (router step 5).</summary>
        public bool TryRepeat(out Dir dir)
        {
            dir = default;
            if (!Repeating || !_heldAny) return false;
            return ToDir(_heldX, _heldY, out dir);
        }

        /// <summary>Ends the repeat and drops the combo wait and an untaken first direction (F-027 3).</summary>
        public void Stop()
        {
            Repeating = false;
            _waiting = false;
            _waitTime = 0f;
            _waitKeys.Clear();
            _first = null;
        }

        /// <summary>The direction a key moves in (bound move action or keypad); not a direction key → false.</summary>
        public static bool TryVector(GameKey key, KeyMap keys, out int dx, out int dy)
        {
            dx = dy = 0;
            switch (key)
            {
                case GameKey.Num8: dy = -1; return true;
                case GameKey.Num2: dy = 1; return true;
                case GameKey.Num4: dx = -1; return true;
                case GameKey.Num6: dx = 1; return true;
                case GameKey.Num7: dx = -1; dy = -1; return true;
                case GameKey.Num9: dx = 1; dy = -1; return true;
                case GameKey.Num1: dx = -1; dy = 1; return true;
                case GameKey.Num3: dx = 1; dy = 1; return true;
            }
            if (keys == null || !keys.TryAction(key, out KeyAction a)) return false;
            switch (a)
            {
                case KeyAction.MoveN: dy = -1; return true;
                case KeyAction.MoveS: dy = 1; return true;
                case KeyAction.MoveW: dx = -1; return true;
                case KeyAction.MoveE: dx = 1; return true;
                case KeyAction.MoveNW: dx = -1; dy = -1; return true;
                case KeyAction.MoveNE: dx = 1; dy = -1; return true;
                case KeyAction.MoveSW: dx = -1; dy = 1; return true;
                case KeyAction.MoveSE: dx = 1; dy = 1; return true;
                default: return false;
            }
        }

        /// <summary>Whether <paramref name="key"/> is a direction key under <paramref name="keys"/>.</summary>
        public static bool IsDirectionKey(GameKey key, KeyMap keys) => TryVector(key, keys, out _, out _);

        /// <summary>The move action of a direction (MoveN … MoveSE).</summary>
        public static KeyAction ActionOf(Dir d)
        {
            switch (d)
            {
                case Dir.N: return KeyAction.MoveN;
                case Dir.S: return KeyAction.MoveS;
                case Dir.W: return KeyAction.MoveW;
                case Dir.E: return KeyAction.MoveE;
                case Dir.NW: return KeyAction.MoveNW;
                case Dir.NE: return KeyAction.MoveNE;
                case Dir.SW: return KeyAction.MoveSW;
                default: return KeyAction.MoveSE;
            }
        }

        /// <summary>The direction of a move action; other actions → false.</summary>
        public static bool TryDirOf(KeyAction a, out Dir d)
        {
            switch (a)
            {
                case KeyAction.MoveN: d = Dir.N; return true;
                case KeyAction.MoveS: d = Dir.S; return true;
                case KeyAction.MoveW: d = Dir.W; return true;
                case KeyAction.MoveE: d = Dir.E; return true;
                case KeyAction.MoveNW: d = Dir.NW; return true;
                case KeyAction.MoveNE: d = Dir.NE; return true;
                case KeyAction.MoveSW: d = Dir.SW; return true;
                case KeyAction.MoveSE: d = Dir.SE; return true;
                default: d = Dir.N; return false;
            }
        }

        private void Resolve(InputFrame f, KeyMap keys, bool enabled)
        {
            _waiting = false;
            Sum(f.Held, keys, _waitKeys, out int x, out int y, out _);
            _waitKeys.Clear();
            if (!ToDir(x, y, out Dir d)) return;
            _first = d;
            FirstDirections++;
            Repeating = enabled && _heldAny;   // all keys already up (a tap) → no repeat
        }

        private void AddPressed(InputFrame f, KeyMap keys)
        {
            for (int i = 1; i < KeySet.Capacity; i++)
            {
                var k = (GameKey)i;
                if (f.Pressed.Has(k) && IsDirectionKey(k, keys)) _waitKeys.Add(k);
            }
        }

        private bool ReleasedOneOf(InputFrame f)
        {
            foreach (GameKey k in _waitKeys)
            {
                if (f.Released.Has(k)) return true;
            }
            return false;
        }

        private static bool AnyDirection(KeySet set, KeyMap keys)
        {
            if (set.IsEmpty) return false;
            for (int i = 1; i < KeySet.Capacity; i++)
            {
                var k = (GameKey)i;
                if (set.Has(k) && IsDirectionKey(k, keys)) return true;
            }
            return false;
        }

        /// <summary>Sum of the vectors of the direction keys in <paramref name="held"/> ∪ <paramref name="extra"/> (each key once),
        /// each axis clamped to −1..+1.</summary>
        private static void Sum(KeySet held, KeyMap keys, HashSet<GameKey> extra, out int x, out int y, out bool any)
        {
            x = y = 0;
            any = false;
            for (int i = 1; i < KeySet.Capacity; i++)
            {
                var k = (GameKey)i;
                if (!held.Has(k) && (extra == null || !extra.Contains(k))) continue;
                if (!TryVector(k, keys, out int dx, out int dy)) continue;
                any = true;
                x += dx;
                y += dy;
            }
            x = x < -1 ? -1 : x > 1 ? 1 : x;
            y = y < -1 ? -1 : y > 1 ? 1 : y;
        }

        private static bool ToDir(int x, int y, out Dir d)
        {
            d = Dir.N;
            if (x == 0 && y == 0) return false;
            return Dirs.TryBetween(new Pos(0, 0), new Pos(x, y), out d);
        }
    }
}
