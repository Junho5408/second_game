using System.Collections.Generic;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The cursor's board marks (ARCHITECTURE §9 sorting: cursor 40 — <see cref="BoardView.OrderCursor"/>): sprite renderers
    /// under the board root for the cursor cell (<c>ui_cursor</c>, or <c>ui_target_bad</c> when the cell is not valid — "빨갛게"),
    /// the flight / line preview (<c>ui_target</c>, dimmed) and the 3×3 dew outline (<c>ui_target</c>). Missing art → a coloured
    /// placeholder from the sprite bank (cached and owned by the bank). Pooled; hidden when the cursor is idle. Presentation
    /// only — the rules never read it.
    /// </summary>
    public sealed class CursorMarks
    {
        private static readonly Color PathTint = new Color(1f, 1f, 1f, 0.55f);
        private static readonly Color AreaTint = new Color(1f, 0.85f, 0.4f, 0.9f);

        private readonly AppServices _s;
        private readonly List<SpriteRenderer> _pool = new List<SpriteRenderer>();
        private GameObject _root;
        private int _used;

        public CursorMarks(AppServices services)
        {
            _s = services;
        }

        /// <summary>Marks shown now (tests).</summary>
        public int Shown => _used;

        /// <summary>Shows the marks: cursor cell, path cells, area cells. No board → nothing.</summary>
        public void Show(Pos cursor, bool valid, IReadOnlyList<Pos> path, IReadOnlyList<Pos> area)
        {
            if (!EnsureRoot()) return;
            _used = 0;
            if (path != null)
            {
                for (int i = 0; i < path.Count; i++)
                {
                    if (path[i] != cursor) Place(path[i], Pick("target", new Color32(120, 200, 255, 255)), PathTint, 0);
                }
            }
            if (area != null)
            {
                for (int i = 0; i < area.Count; i++) Place(area[i], Pick("target", new Color32(255, 210, 90, 255)), AreaTint, 1);
            }
            Place(cursor, valid ? Pick("cursor", new Color32(255, 255, 255, 255)) : Pick("target_bad", new Color32(230, 60, 60, 255)),
                valid ? Color.white : new Color(1f, 0.35f, 0.35f, 1f), 2);
            for (int i = _used; i < _pool.Count; i++) _pool[i].enabled = false;
        }

        public void Hide()
        {
            _used = 0;
            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool[i] != null) _pool[i].enabled = false;
            }
        }

        private bool EnsureRoot()
        {
            if (_root != null) return true;
            Transform parent = _s.Board != null ? _s.Board.Root : null;
            if (parent == null) return false;
            _root = new GameObject("[CursorMarks]");
            _root.transform.SetParent(parent, false);
            return true;
        }

        private void Place(Pos p, Sprite sprite, Color tint, int layer)
        {
            SpriteRenderer r;
            if (_used < _pool.Count && _pool[_used] != null)
            {
                r = _pool[_used];
            }
            else
            {
                var go = new GameObject("mark");
                go.transform.SetParent(_root.transform, false);
                r = go.AddComponent<SpriteRenderer>();
                if (_used < _pool.Count) _pool[_used] = r;
                else _pool.Add(r);
            }
            _used++;
            r.sprite = sprite;
            r.color = tint;
            r.sortingOrder = BoardView.OrderCursor + layer;
            r.transform.localPosition = BoardView.CellCenter(p);
            r.enabled = true;
        }

        private Sprite Pick(string name, Color32 fallback)
        {
            SpriteBank bank = _s.Sprites;
            if (bank == null) return null;
            string key = SpriteKeys.Ui(name);
            return bank.Has(key) ? bank.Get(key) : bank.Placeholder(16, fallback, '\0');
        }
    }
}
