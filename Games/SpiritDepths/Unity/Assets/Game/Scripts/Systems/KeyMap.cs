using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>The 29 key actions of the F-024 key table, in table order (IC-21e).</summary>
    public enum KeyAction
    {
        MoveN, MoveS, MoveW, MoveE, MoveNW, MoveNE, MoveSW, MoveSE, WaitOrPickUp, Rest, PickUp, Approach, NextTarget, Resume,
        Skill1, Skill2, Skill3, Bag, Party, Search, Log, Descend, Examine, ModeFollow, ModeFight, ModeHold, Focus, ZoomIn, ZoomOut,
    }

    /// <summary>
    /// The key table (IC-21e, F-024 "키 표", F-027 5): every action has two slots (slot 0 = 칸 1, slot 1 = 칸 2), a key is in at most
    /// one slot of the whole table, slots may be empty. Immutable — <see cref="Assign"/> returns a new table. <c>AppServices.Keys</c>
    /// holds the table in use (settings apply, IC-21k). Fixed keys (Esc, keypad, Backspace/Delete — <see cref="IsFixed"/>) are never
    /// in the table; the router, windows and the cursor handle them directly.
    /// </summary>
    public sealed class KeyMap
    {
        public const int Slots = 2;

        /// <summary>Number of actions (29).</summary>
        public const int ActionCount = 29;

        /// <summary>Shown by <see cref="KeyLabel"/> for an action with both slots empty (F-027 5).</summary>
        public const string NoKeyLabel = "키 없음";

        private static readonly string[] Ids =
        {
            "move_n", "move_s", "move_w", "move_e", "move_nw", "move_ne", "move_sw", "move_se", "wait", "rest", "pickup", "approach",
            "next_target", "resume", "skill_1", "skill_2", "skill_3", "bag", "party", "search", "log", "descend", "examine", "mode_follow",
            "mode_fight", "mode_hold", "focus", "zoom_in", "zoom_out",
        };

        private static readonly string[] Names =
        {
            "북으로", "남으로", "서로", "동으로", "북서로", "북동으로", "남서로", "남동으로", "기다리기/발밑 줍기", "쉬기", "줍기", "다가가 공격",
            "공격 대상 바꾸기", "이어 가기", "기술 1", "기술 2", "기술 3", "가방", "파티 창", "찾기", "로그", "내려가기", "살펴보기", "따라와",
            "싸워", "기다려", "집중", "확대", "축소",
        };

        private static readonly HashSet<string> s_warned = new HashSet<string>(StringComparer.Ordinal);

        // index = (int)action * Slots + slot; GameKey.None = empty.
        private readonly GameKey[] _slots;

        private KeyMap(GameKey[] slots)
        {
            _slots = slots;
        }

        /// <summary>The F-024 key table.</summary>
        public static KeyMap Default() => new KeyMap(DefaultSlots());

        private static GameKey[] DefaultSlots()
        {
            var s = new GameKey[ActionCount * Slots];
            void Set(KeyAction a, GameKey k0, GameKey k1 = GameKey.None)
            {
                s[(int)a * Slots] = k0;
                s[(int)a * Slots + 1] = k1;
            }

            Set(KeyAction.MoveN, GameKey.W, GameKey.Up);
            Set(KeyAction.MoveS, GameKey.S, GameKey.Down);
            Set(KeyAction.MoveW, GameKey.A, GameKey.Left);
            Set(KeyAction.MoveE, GameKey.D, GameKey.Right);
            Set(KeyAction.WaitOrPickUp, GameKey.Space);
            Set(KeyAction.Rest, GameKey.Z);
            Set(KeyAction.PickUp, GameKey.G);
            Set(KeyAction.Approach, GameKey.Q);
            Set(KeyAction.NextTarget, GameKey.Tab);
            Set(KeyAction.Resume, GameKey.R);
            Set(KeyAction.Skill1, GameKey.Alpha1);
            Set(KeyAction.Skill2, GameKey.Alpha2);
            Set(KeyAction.Skill3, GameKey.Alpha3);
            Set(KeyAction.Bag, GameKey.I);
            Set(KeyAction.Party, GameKey.P);
            Set(KeyAction.Search, GameKey.F);
            Set(KeyAction.Log, GameKey.L);
            Set(KeyAction.Descend, GameKey.Enter, GameKey.Period);
            Set(KeyAction.Examine, GameKey.E, GameKey.X);
            Set(KeyAction.ModeFollow, GameKey.F1);
            Set(KeyAction.ModeFight, GameKey.F2);
            Set(KeyAction.ModeHold, GameKey.F3);
            Set(KeyAction.Focus, GameKey.F4);
            Set(KeyAction.ZoomIn, GameKey.Equals);
            Set(KeyAction.ZoomOut, GameKey.Minus);
            return s;
        }

        /// <summary>
        /// The table stored in the profile (F-027 5, DS-21 <c>settings.keys</c>): null → <see cref="Default"/>. An unknown action id,
        /// an unknown key name, a key that cannot be bound (fixed keys included), a slot list that is not 2 long or one key in two
        /// slots → the <b>whole</b> table is <see cref="Default"/>. An action missing from the table gets its default keys, except a
        /// default key already used by another slot (that slot stays empty).
        /// </summary>
        public static KeyMap FromSettings(IReadOnlyDictionary<string, IReadOnlyList<string>> keys)
        {
            if (keys == null) return Default();
            var s = new GameKey[ActionCount * Slots];
            var present = new bool[ActionCount];
            var used = new HashSet<GameKey>();
            foreach (KeyValuePair<string, IReadOnlyList<string>> kv in keys)
            {
                if (!TryActionOfId(kv.Key, out KeyAction a)) return Default();
                IReadOnlyList<string> list = kv.Value;
                if (list == null || list.Count != Slots) return Default();
                present[(int)a] = true;
                for (int slot = 0; slot < Slots; slot++)
                {
                    string name = list[slot];
                    if (name == null) continue;
                    if (!TryParseKey(name, out GameKey k) || !IsBindable(k) || !used.Add(k)) return Default();
                    s[(int)a * Slots + slot] = k;
                }
            }
            GameKey[] defaults = DefaultSlots();
            for (int a = 0; a < ActionCount; a++)
            {
                if (present[a]) continue;
                for (int slot = 0; slot < Slots; slot++)
                {
                    GameKey k = defaults[a * Slots + slot];
                    if (k == GameKey.None || !used.Add(k)) continue;
                    s[a * Slots + slot] = k;
                }
            }
            return new KeyMap(s);
        }

        /// <summary>All 29 actions by profile id, each a 2-slot list of key names (empty slot null) — <c>Settings.WithKeys</c>.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> ToSettings()
        {
            var d = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            for (int a = 0; a < ActionCount; a++)
            {
                var list = new string[Slots];
                for (int slot = 0; slot < Slots; slot++)
                {
                    GameKey k = _slots[a * Slots + slot];
                    list[slot] = k == GameKey.None ? null : k.ToString();
                }
                d[Ids[a]] = Array.AsReadOnly(list);
            }
            return d;
        }

        /// <summary>The key in a slot (0 or 1; else ArgumentOutOfRangeException); empty → null.</summary>
        public GameKey? Get(KeyAction action, int slot)
        {
            CheckAction(action);
            if (slot < 0 || slot >= Slots) throw new ArgumentOutOfRangeException(nameof(slot));
            GameKey k = _slots[(int)action * Slots + slot];
            return k == GameKey.None ? (GameKey?)null : k;
        }

        /// <summary>The action a bound key triggers (fixed keys are never here).</summary>
        public bool TryAction(GameKey key, out KeyAction action)
        {
            if (key != GameKey.None)
            {
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i] != key) continue;
                    action = (KeyAction)(i / Slots);
                    return true;
                }
            }
            action = KeyAction.MoveN;
            return false;
        }

        /// <summary>One of the action's slot keys went down in <paramref name="f"/> — the one path windows, the cursor and the router
        /// use to find an action (IC-21a R-7).</summary>
        public bool Pressed(InputFrame f, KeyAction action)
        {
            CheckAction(action);
            for (int slot = 0; slot < Slots; slot++)
            {
                GameKey k = _slots[(int)action * Slots + slot];
                if (k != GameKey.None && f.Pressed.Has(k)) return true;
            }
            return false;
        }

        /// <summary>One of the action's slot keys is held in <paramref name="f"/> (hold-to-walk).</summary>
        public bool Held(InputFrame f, KeyAction action)
        {
            CheckAction(action);
            for (int slot = 0; slot < Slots; slot++)
            {
                GameKey k = _slots[(int)action * Slots + slot];
                if (k != GameKey.None && f.Held.Has(k)) return true;
            }
            return false;
        }

        /// <summary>
        /// F-027 5 swap rule: <paramref name="key"/> goes into (action, slot); if it was in another slot, that slot gets this slot's
        /// old key (or becomes empty). <paramref name="key"/> null = empty the slot. A key that cannot be bound → ArgumentException;
        /// slot outside 0..1 → ArgumentOutOfRangeException.
        /// </summary>
        public KeyMap Assign(KeyAction action, int slot, GameKey? key)
        {
            CheckAction(action);
            if (slot < 0 || slot >= Slots) throw new ArgumentOutOfRangeException(nameof(slot));
            if (key.HasValue && !IsBindable(key.Value)) throw new ArgumentException("key cannot be bound: " + key.Value, nameof(key));
            var s = (GameKey[])_slots.Clone();
            int at = (int)action * Slots + slot;
            GameKey old = s[at];
            GameKey k = key ?? GameKey.None;
            if (k != GameKey.None)
            {
                for (int i = 0; i < s.Length; i++)
                {
                    if (i != at && s[i] == k) s[i] = old;
                }
            }
            s[at] = k;
            return new KeyMap(s);
        }

        /// <summary>F-027 5 "묶을 수 있는 키": letters, number row, F1–F12, arrows, Space, Enter, Tab, punctuation, Insert/Home/End/Page Up/Down.</summary>
        public static bool IsBindable(GameKey key)
        {
            switch (key)
            {
                case GameKey.Up: case GameKey.Down: case GameKey.Left: case GameKey.Right:
                case GameKey.Space: case GameKey.Enter: case GameKey.Tab:
                case GameKey.Backquote: case GameKey.Minus: case GameKey.Equals: case GameKey.LeftBracket: case GameKey.RightBracket:
                case GameKey.Backslash: case GameKey.Semicolon: case GameKey.Quote: case GameKey.Comma: case GameKey.Period: case GameKey.Slash:
                case GameKey.Insert: case GameKey.Home: case GameKey.End: case GameKey.PageUp: case GameKey.PageDown:
                    return true;
            }
            return IsLetter(key) || IsDigitRow(key) || FunctionNumber(key) > 0;
        }

        /// <summary>F-027 5 fixed keys: Esc, keypad 0–9 · . * / + − Enter, Backspace, Delete.</summary>
        public static bool IsFixed(GameKey key)
        {
            switch (key)
            {
                case GameKey.Escape: case GameKey.Backspace: case GameKey.Delete:
                case GameKey.Num0: case GameKey.Num1: case GameKey.Num2: case GameKey.Num3: case GameKey.Num4:
                case GameKey.Num5: case GameKey.Num6: case GameKey.Num7: case GameKey.Num8: case GameKey.Num9:
                case GameKey.NumPeriod: case GameKey.NumMultiply: case GameKey.NumDivide: case GameKey.NumPlus: case GameKey.NumMinus:
                case GameKey.NumEnter:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Profile id of an action ("move_n" … "zoom_out") — a saved value (contract).</summary>
        public static string Id(KeyAction action)
        {
            CheckAction(action);
            return Ids[(int)action];
        }

        /// <summary>F-024 action name ("북으로" … "확대") — the "동작" of <c>{키:동작}</c>.</summary>
        public static string DisplayName(KeyAction action)
        {
            CheckAction(action);
            return Names[(int)action];
        }

        /// <summary>The action with this profile id.</summary>
        public static bool TryActionOfId(string id, out KeyAction action)
        {
            for (int i = 0; i < Ids.Length; i++)
            {
                if (!string.Equals(Ids[i], id, StringComparison.Ordinal)) continue;
                action = (KeyAction)i;
                return true;
            }
            action = KeyAction.MoveN;
            return false;
        }

        /// <summary>CONTENT §16 key notation: a letter "Z", a digit "1", Space, Enter, Tab, Esc, F1–F12, ↑ ↓ ← →, punctuation as is,
        /// Insert/Home/End/Page Up/Page Down, keypad "Num 8" …; None → "".</summary>
        public static string KeyName(GameKey key)
        {
            if (IsLetter(key)) return key.ToString();
            if (IsDigitRow(key)) return ((int)DigitOf(key)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            int fn = FunctionNumber(key);
            if (fn > 0) return "F" + fn.ToString(System.Globalization.CultureInfo.InvariantCulture);
            switch (key)
            {
                case GameKey.None: return "";
                case GameKey.Up: return "↑";
                case GameKey.Down: return "↓";
                case GameKey.Left: return "←";
                case GameKey.Right: return "→";
                case GameKey.Space: return "Space";
                case GameKey.Enter: return "Enter";
                case GameKey.Tab: return "Tab";
                case GameKey.Escape: return "Esc";
                case GameKey.Backquote: return "`";
                case GameKey.Minus: return "-";
                case GameKey.Equals: return "=";
                case GameKey.LeftBracket: return "[";
                case GameKey.RightBracket: return "]";
                case GameKey.Backslash: return "\\";
                case GameKey.Semicolon: return ";";
                case GameKey.Quote: return "'";
                case GameKey.Comma: return ",";
                case GameKey.Period: return ".";
                case GameKey.Slash: return "/";
                case GameKey.Insert: return "Insert";
                case GameKey.Home: return "Home";
                case GameKey.End: return "End";
                case GameKey.PageUp: return "Page Up";
                case GameKey.PageDown: return "Page Down";
                case GameKey.Backspace: return "Backspace";
                case GameKey.Delete: return "Delete";
                case GameKey.NumPeriod: return "Num .";
                case GameKey.NumMultiply: return "Num *";
                case GameKey.NumDivide: return "Num /";
                case GameKey.NumPlus: return "Num +";
                case GameKey.NumMinus: return "Num -";
                case GameKey.NumEnter: return "Num Enter";
            }
            if (key >= GameKey.Num1 && key <= GameKey.Num9) return "Num " + (key - GameKey.Num1 + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (key == GameKey.Num0) return "Num 0";
            return key.ToString();
        }

        /// <summary>Slot 1's key name, else slot 2's, else <see cref="NoKeyLabel"/> (F-027 5).</summary>
        public string KeyLabel(KeyAction action)
        {
            for (int slot = 0; slot < Slots; slot++)
            {
                GameKey? k = Get(action, slot);
                if (k.HasValue) return KeyName(k.Value);
            }
            return NoKeyLabel;
        }

        /// <summary>Replaces every <c>{키:&lt;DisplayName&gt;}</c> with <see cref="KeyLabel"/>. An unknown action name keeps the
        /// placeholder (one warning per name). null → null.</summary>
        public string Format(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf("{키:", StringComparison.Ordinal) < 0) return text;
            var sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                int open = text.IndexOf("{키:", i, StringComparison.Ordinal);
                if (open < 0)
                {
                    sb.Append(text, i, text.Length - i);
                    break;
                }
                int close = text.IndexOf('}', open);
                if (close < 0)
                {
                    sb.Append(text, i, text.Length - i);
                    break;
                }
                sb.Append(text, i, open - i);
                string name = text.Substring(open + 3, close - open - 3);
                if (TryActionOfName(name, out KeyAction a))
                {
                    sb.Append(KeyLabel(a));
                }
                else
                {
                    sb.Append(text, open, close - open + 1);
                    lock (s_warned)
                    {
                        if (s_warned.Add(name)) Debug.LogWarning("[KeyMap] unknown action in {키:" + name + "}");
                    }
                }
                i = close + 1;
            }
            return sb.ToString();
        }

        public override string ToString()
        {
            var sb = new StringBuilder("KeyMap(");
            for (int a = 0; a < ActionCount; a++)
            {
                if (a > 0) sb.Append(' ');
                sb.Append(Ids[a]).Append('=').Append(_slots[a * Slots]).Append('/').Append(_slots[a * Slots + 1]);
            }
            return sb.Append(')').ToString();
        }

        private static bool TryActionOfName(string name, out KeyAction action)
        {
            for (int i = 0; i < Names.Length; i++)
            {
                if (!string.Equals(Names[i], name, StringComparison.Ordinal)) continue;
                action = (KeyAction)i;
                return true;
            }
            action = KeyAction.MoveN;
            return false;
        }

        private static bool TryParseKey(string name, out GameKey key)
        {
            key = GameKey.None;
            if (string.IsNullOrEmpty(name) || !char.IsLetter(name[0])) return false;   // no numeric enum strings
            if (!Enum.TryParse(name, false, out GameKey k) || !Enum.IsDefined(typeof(GameKey), k)) return false;
            if (!string.Equals(k.ToString(), name, StringComparison.Ordinal)) return false;
            key = k;
            return k != GameKey.None;
        }

        private static void CheckAction(KeyAction action)
        {
            if ((int)action < 0 || (int)action >= ActionCount) throw new ArgumentOutOfRangeException(nameof(action));
        }

        private static bool IsLetter(GameKey k)
        {
            switch (k)
            {
                case GameKey.A: case GameKey.B: case GameKey.C: case GameKey.D: case GameKey.E: case GameKey.F: case GameKey.G:
                case GameKey.H: case GameKey.I: case GameKey.J: case GameKey.K: case GameKey.L: case GameKey.M: case GameKey.N:
                case GameKey.O: case GameKey.P: case GameKey.Q: case GameKey.R: case GameKey.S: case GameKey.T: case GameKey.U:
                case GameKey.V: case GameKey.W: case GameKey.X: case GameKey.Y: case GameKey.Z:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsDigitRow(GameKey k) => k == GameKey.Alpha0 || (k >= GameKey.Alpha1 && k <= GameKey.Alpha9);

        private static int DigitOf(GameKey k) => k == GameKey.Alpha0 ? 0 : k - GameKey.Alpha1 + 1;

        private static int FunctionNumber(GameKey k)
        {
            if (k >= GameKey.F1 && k <= GameKey.F4) return k - GameKey.F1 + 1;
            if (k >= GameKey.F5 && k <= GameKey.F12) return k - GameKey.F5 + 5;
            return 0;
        }
    }
}
