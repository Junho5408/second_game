using System;
using System.Collections.Generic;
using SpiritDepths.Core.Media;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The per-frame HUD without per-frame allocations (CODING_CONVENTION §3 "프레임마다 할당하지 않는다", review 067 W-8):
    /// <list type="bullet">
    /// <item>The dynamic items (<see cref="MakeDynamic"/>, the tag column) come from a pool. Every frame the pool restarts at its first
    /// item and hands the items out in the same order, each reset to a new item's values (<see cref="ResetItem"/>), so an idle frame
    /// makes no <see cref="UiItem"/>. The static items (<see cref="Make"/>) are new objects as before — they live across frames.</item>
    /// <item>The names, sprite keys, letters and solid sprites the dynamic part needs are made once per HUD (UiNames / SpriteKeys
    /// concatenate on every call, <c>ColorSprites.Solid</c> builds a key string on every call).</item>
    /// </list>
    /// Assumption: a pooled item is valid until the next <see cref="Build"/> (the next <c>UiRoot.Refresh</c>). UiRoot keeps only the
    /// items of its last refresh, and a pending OnGUI press runs before the next refresh, so nothing reads an older pooled item.
    /// </summary>
    public sealed partial class HudLayer
    {
        private readonly List<UiItem> _pool = new List<UiItem>();
        private int _pooled;
        private bool _pooling;

        /// <summary>The pooled dynamic items made so far (tests: idle frames do not grow it — review 067 W-8).</summary>
        public int PoolSize => _pool.Count;

        /// <summary>The dynamic items handed out by the last <see cref="Build"/> (tests).</summary>
        public int PoolUsed => _pooled;

        /// <summary>
        /// Sets every field of <paramref name="item"/> back to the value of a new <see cref="UiItem"/> (the pool's reset). Public so a
        /// test can check it covers every field of UiItem — a field added to UiItem must be added here too.
        /// </summary>
        public static void ResetItem(UiItem item)
        {
            if (item == null) return;
            item.Name = null;
            item.Kind = default;
            item.Rect = default;
            item.Text = null;
            item.Visible = true;
            item.Enabled = true;
            item.Fill = 0f;
            item.SpriteKey = null;
            item.Sprite = null;
            item.Style = 0;
            item.OnClick = null;
            item.Alpha = 1f;
            item.TextColor = null;
            item.FontPx = 0;
            item.Outline = false;
            item.ClickThrough = false;
            item.Clip = null;
            item.Sound = null;
            item.Tooltip = null;
            item.Tint = null;
        }

        /// <summary>A pooled item while the dynamic part builds, else a new one.</summary>
        private UiItem NewItem(string name, UiItemKind kind, Rect r)
        {
            UiItem it;
            if (_pooling)
            {
                if (_pooled == _pool.Count) _pool.Add(new UiItem());
                it = _pool[_pooled++];
                ResetItem(it);
            }
            else it = new UiItem();
            it.Name = name;
            it.Kind = kind;
            it.Rect = r;
            return it;
        }

        /// <summary>Like <see cref="UiItems.Panel"/> (pooled in the dynamic part).</summary>
        internal UiItem NewPanel(string name, Rect r, string text, int style)
        {
            UiItem it = NewItem(name, UiItemKind.Panel, r);
            it.Text = text;
            it.Style = style;
            return it;
        }

        /// <summary>Like <see cref="UiItems.Label"/> (pooled in the dynamic part).</summary>
        internal UiItem NewLabel(string name, Rect r, string text, int style)
        {
            UiItem it = NewItem(name, UiItemKind.Label, r);
            it.Text = text;
            it.Style = style;
            return it;
        }

        /// <summary>Like <see cref="UiItems.Button"/> (pooled in the dynamic part). Pass a cached delegate, not a new lambda.</summary>
        internal UiItem NewButton(string name, Rect r, string text, int style, Action onClick, bool enabled)
        {
            UiItem it = NewItem(name, UiItemKind.Button, r);
            it.Text = text;
            it.Style = style;
            it.OnClick = onClick;
            it.Enabled = enabled;
            return it;
        }

        /// <summary>Like <see cref="UiItems.Icon"/> (pooled in the dynamic part).</summary>
        internal UiItem NewIcon(string name, Rect r, string spriteKey)
        {
            UiItem it = NewItem(name, UiItemKind.Icon, r);
            it.SpriteKey = spriteKey;
            return it;
        }

        // ------------------------------------------------------------------ names and keys made once

        private readonly string[] _memberNames = new string[3], _levelNames = new string[3], _lowHpNames = new string[3],
            _flashNames = new string[3], _hpLostNames = new string[3], _evolveNames = new string[3];
        private readonly string[] _moveNames = new string[4], _moveFlashNames = new string[4];
        private readonly string[,] _statusNames = new string[3, 6], _statusTurnNames = new string[3, 6];
        private readonly string[] _sparkNames = new string[SparkCount];
        private readonly string[] _letters = new string[128];
        private readonly Dictionary<string, string> _creatureKeys = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _statusKeys = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<uint, Sprite> _solids = new Dictionary<uint, Sprite>();
        private object _solidsOwner;
        private KeyMap _defaultKeys;

        private void MakeNames()
        {
            for (int i = 0; i < 3; i++)
            {
                _memberNames[i] = UiNames.HudMember(i);
                _levelNames[i] = UiNames.HudLevel(i);
                _lowHpNames[i] = UiNames.HudLowHp(i);
                _flashNames[i] = UiNames.HudFlash(i);
                _hpLostNames[i] = UiNames.HudHpLost(i);
                _evolveNames[i] = UiNames.HudEvolveFade(i);
                for (int k = 0; k < 6; k++)
                {
                    _statusNames[i, k] = UiNames.HudStatus(i, k);
                    _statusTurnNames[i, k] = UiNames.HudStatusTurns(i, k);
                }
            }
            for (int s = 1; s <= 3; s++)
            {
                _moveNames[s] = UiNames.HudMove(s);
                _moveFlashNames[s] = UiNames.HudMoveFlash(s);
            }
            for (int k = 0; k < SparkCount; k++) _sparkNames[k] = UiNames.HudSparkPrefix + k.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>The key table in use (<c>Services.Keys</c>; none → one default table per HUD, not a new one per call).</summary>
        internal KeyMap Keys => _s.Keys ?? (_defaultKeys ?? (_defaultKeys = KeyMap.Default()));

        /// <summary><see cref="SpriteKeys.Creature"/>, made once per species.</summary>
        internal string CreatureKey(string speciesId)
        {
            if (speciesId == null) return SpriteKeys.Creature(speciesId);
            if (!_creatureKeys.TryGetValue(speciesId, out string key))
            {
                key = SpriteKeys.Creature(speciesId);
                _creatureKeys[speciesId] = key;
            }
            return key;
        }

        /// <summary><see cref="SpriteKeys.StatusIcon"/>, made once per status.</summary>
        private string StatusIconKey(string statusId)
        {
            if (statusId == null) return SpriteKeys.StatusIcon(statusId);
            if (!_statusKeys.TryGetValue(statusId, out string key))
            {
                key = SpriteKeys.StatusIcon(statusId);
                _statusKeys[statusId] = key;
            }
            return key;
        }

        /// <summary>The one-letter string of <paramref name="c"/> (ASCII made once).</summary>
        private string Letter(char c)
        {
            if (c >= _letters.Length) return c.ToString();
            return _letters[c] ?? (_letters[c] = c.ToString());
        }

        /// <summary><c>Services.Swatches.Solid(c)</c>, looked up by the packed colour (no key string per call).</summary>
        private Sprite Solid(Color32 c)
        {
            object owner = _s.Swatches;
            if (!ReferenceEquals(owner, _solidsOwner))
            {
                _solids.Clear();
                _solidsOwner = owner;
            }
            uint key = ((uint)c.r << 24) | ((uint)c.g << 16) | ((uint)c.b << 8) | c.a;
            if (_solids.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;
            sprite = _s.Swatches.Solid(c);
            _solids[key] = sprite;
            return sprite;
        }
    }
}
