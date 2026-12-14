using System;
using System.Collections.Generic;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>P-13 text sizes: pixel-font numbers Small / Normal / Big, Korean words (drawn by <see cref="FloatingWordLayer"/>).</summary>
    public enum FloatSize
    {
        Small,
        Normal,
        Big,
        Word,
    }

    /// <summary>
    /// One floating text (IC-21b, 060). <see cref="Age"/> and <see cref="End"/> are seconds since it appeared: it is gone when
    /// Age ≥ End (1.0, or less once a newer text pushed it: End = min(End, age then + 0.70)). Alpha = clamp((End − Age) / 0.5, 0, 1).
    /// </summary>
    public sealed class FloatingText
    {
        internal FloatingText(int creatureId, Pos cell, string text, Color32 color, FloatSize size, Vector2 baseWorld, int serial)
        {
            CreatureId = creatureId;
            Cell = cell;
            Text = text;
            Color = color;
            Size = size;
            Base = baseWorld;
            Serial = serial;
            End = FloatingTextLayer.Life;
            Fresh = true;
        }

        public int CreatureId { get; }
        public Pos Cell { get; }
        public string Text { get; }
        public Color32 Color { get; }
        public FloatSize Size { get; }

        /// <summary>Bottom centre now (world units): start + rise (16 ap OutQuad over the life) + the stacking push.</summary>
        public Vector2 World => new Vector2(Base.x, Base.y + (Rise(Age) + StackAp) * FloatingTextLayer.ApWorld);

        public float Age { get; internal set; }
        public float End { get; internal set; }
        public float Alpha => Mathf.Clamp01((End - Age) / FloatingTextLayer.FadeSeconds);

        /// <summary>Where it appeared: the sprite top + 2 ap, horizontally centred (world units).</summary>
        public Vector2 Base { get; }

        /// <summary>Extra height (ap) from newer texts of the same creature pushing it up.</summary>
        public float StackAp { get; internal set; }

        internal int Serial { get; }
        internal bool Fresh;

        /// <summary><see cref="FloatingTextLayer.ShowAbove"/>: the text it must stay ≥ 2 ap above (null = none).</summary>
        internal FloatingText Anchor;
        internal GameObject Go;
        internal readonly List<SpriteRenderer> Ink = new List<SpriteRenderer>();
        internal readonly List<SpriteRenderer> Edge = new List<SpriteRenderer>();

        internal static float Rise(float age) => FloatingTextLayer.RiseAp * Ease.Apply(EaseKind.OutQuad, age / FloatingTextLayer.Life);

        public override string ToString() => "\"" + Text + "\" #" + CreatureId + " age " + Age + "/" + End;
    }

    /// <summary>
    /// P-13 floating text model + the pixel-font drawing of numbers and "..." (IC-21b, 060). Words (<see cref="FloatSize.Word"/>) are
    /// in the model only — <see cref="FloatingWordLayer"/> draws them with the Korean UI font. Board world space, sorting order 900/901
    /// (BoardLayers.AboveFog). Glyph cell = screen px Small Z, Normal floor(1.5Z), Big 2Z with a 1 screen-px outline #1B1426;
    /// <see cref="Zoom"/> = the board zoom Z (GameApp sets it each frame). A text shown during a frame's playback is not aged by the
    /// same frame's <see cref="Tick"/>.
    /// </summary>
    public sealed class FloatingTextLayer
    {
        public const float Life = 1.0f, RiseAp = 16f, FadeSeconds = 0.5f, PushedEnd = 0.70f, StackGapAp = 2f;
        public const int MaxPerCreature = 4;
        public const int InkOrder = 901, EdgeOrder = 900;   // BoardLayers.AboveFog (Gameplay)

        internal const float ApWorld = 1f / 16f;

        private static readonly Vector2[] EdgeOffsets =
        {
            new Vector2(-1f, -1f), new Vector2(0f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 0f),
            new Vector2(1f, 0f), new Vector2(-1f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f),
        };

        private readonly Transform _parent;
        private readonly SpriteBank _sprites;
        private readonly List<FloatingText> _items = new List<FloatingText>();
        private int _serial;

        public FloatingTextLayer(Transform parent, SpriteBank sprites)
        {
            _parent = parent;
            _sprites = sprites;
        }

        /// <summary>The board zoom Z (screen pixels per ap) the glyph sizes follow; at least 1.</summary>
        public int Zoom
        {
            get => _zoom;
            set => _zoom = Math.Max(1, value);
        }

        private int _zoom = 2;

        public IReadOnlyList<FloatingText> Items => _items;

        public int Count => _items.Count;

        /// <summary>Texts shown so far (tests).</summary>
        public int Shown { get; private set; }

        /// <summary>Live texts of one creature (tests: P-13 AC-06 at most 4).</summary>
        public int CountFor(int creatureId)
        {
            int n = 0;
            foreach (FloatingText t in _items)
            {
                if (t.CreatureId == creatureId) n++;
            }
            return n;
        }

        /// <summary>P-13 AC-04: glyph cell size in screen pixels (Small Z, Normal floor(1.5Z), Big 2Z; Word = the font size max(8, 7Z)).</summary>
        public static int GlyphCellPixels(FloatSize size, int z)
        {
            z = Math.Max(1, z);
            switch (size)
            {
                case FloatSize.Small: return z;
                case FloatSize.Big: return 2 * z;
                case FloatSize.Word: return WordFontPixels(z);
                default: return (int)Math.Floor(1.5 * z);
            }
        }

        /// <summary>Text height in screen pixels without the outline: 5 glyph cells (numbers) or the word font size.</summary>
        public static int HeightPixels(FloatSize size, int z) =>
            size == FloatSize.Word ? WordFontPixels(z) : PixelFont.Height * GlyphCellPixels(size, z);

        /// <summary>P-13: words are 7 × Z screen pixels, at least 8.</summary>
        public static int WordFontPixels(int z) => Math.Max(8, 7 * Math.Max(1, z));

        /// <summary>
        /// A text over a creature (callers show it only for creatures the board shows, §1.6). <paramref name="spriteTopWorld"/> = the
        /// top centre of the picture; the text starts 2 ap above. Older live texts of the same creature (creature 0 → same cell) are
        /// pushed up so their bottom is ≥ 2 ap above the new text's top, and their End becomes min(End, age + 0.70). A fifth text
        /// removes the oldest. Empty text → nothing.
        /// </summary>
        public FloatingText Show(int creatureId, Pos cell, Vector2 spriteTopWorld, string text, Color32 color, FloatSize size)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var t = new FloatingText(creatureId, cell, text, color, size, spriteTopWorld + new Vector2(0f, StackGapAp * ApWorld), ++_serial);
            // Older texts of the same creature, newest first.
            var group = new List<FloatingText>();
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (SameGroup(_items[i], t)) group.Add(_items[i]);
            }
            float below = t.World.y + HeightAp(t.Size) * ApWorld;   // the new text's top
            // Push from the lowest up, so texts keep their vertical order (a status word placed above its number by ShowAbove stays
            // above it); equal heights: the newer one lower.
            var byHeight = new List<FloatingText>(group);
            byHeight.Sort((x, y) => x.World.y != y.World.y ? x.World.y.CompareTo(y.World.y) : y.Serial.CompareTo(x.Serial));
            foreach (FloatingText old in byHeight)
            {
                float bottom = old.World.y;
                float need = below + StackGapAp * ApWorld;
                if (bottom < need) old.StackAp += (need - bottom) / ApWorld;
                old.End = Mathf.Min(old.End, old.Age + PushedEnd);
                below = old.World.y + HeightAp(old.Size) * ApWorld;
            }
            while (group.Count >= MaxPerCreature)
            {
                FloatingText oldest = group[group.Count - 1];
                group.RemoveAt(group.Count - 1);
                Remove(oldest);
            }
            _items.Add(t);
            Shown++;
            Build(t);
            Draw(t);
            return t;
        }

        /// <summary>
        /// P-08 "숫자 위에 쌓임": a status word that follows a hit in the same clip is placed above the live texts of the same creature
        /// (its bottom ≥ the highest top + 2 ap) instead of pushing the number up; nothing is pushed or shortened. The
        /// 4-per-creature cap still applies (the oldest goes). No live text of the group → same as <see cref="Show"/>.
        /// </summary>
        public FloatingText ShowAbove(int creatureId, Pos cell, Vector2 spriteTopWorld, string text, Color32 color, FloatSize size)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var t = new FloatingText(creatureId, cell, text, color, size, spriteTopWorld + new Vector2(0f, StackGapAp * ApWorld), ++_serial);
            var group = new List<FloatingText>();
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (SameGroup(_items[i], t)) group.Add(_items[i]);
            }
            if (group.Count == 0) return Show(creatureId, cell, spriteTopWorld, text, color, size);
            foreach (FloatingText g in group)
            {
                if (t.Anchor == null || Top(g) > Top(t.Anchor)) t.Anchor = g;
            }
            KeepAbove(t);
            while (group.Count >= MaxPerCreature)
            {
                FloatingText oldest = group[group.Count - 1];
                group.RemoveAt(group.Count - 1);
                Remove(oldest);
            }
            _items.Add(t);
            Shown++;
            Build(t);
            Draw(t);
            return t;
        }

        /// <summary>Text height in ap at the current zoom (outline included).</summary>
        public float HeightAp(FloatSize size) => (HeightPixels(size, Zoom) + 2f) / Zoom;

        public void Tick(float dt)
        {
            if (dt < 0f || float.IsNaN(dt)) dt = 0f;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                FloatingText t = _items[i];
                if (t.Fresh) t.Fresh = false;
                else t.Age += dt;
                if (t.Age >= t.End - 1e-5f) Remove(t);
            }
            // A word placed by ShowAbove stays ≥ 2 ap above its anchor while both live (the older anchor keeps rising).
            foreach (FloatingText t in _items) KeepAbove(t);
            foreach (FloatingText t in _items) Draw(t);
        }

        private float Top(FloatingText t) => t.World.y + HeightAp(t.Size) * ApWorld;

        private void KeepAbove(FloatingText t)
        {
            if (t.Anchor == null) return;
            if (!_items.Contains(t.Anchor))
            {
                t.Anchor = null;
                return;
            }
            float need = Top(t.Anchor) + StackGapAp * ApWorld;
            if (t.World.y < need) t.StackAp += (need - t.World.y) / ApWorld;
        }

        /// <summary>Floor / screen change: every text goes.</summary>
        public void Clear()
        {
            for (int i = _items.Count - 1; i >= 0; i--) Remove(_items[i]);
        }

        private static bool SameGroup(FloatingText a, FloatingText b) =>
            a.CreatureId != 0 || b.CreatureId != 0 ? a.CreatureId == b.CreatureId : a.Cell == b.Cell;

        private void Remove(FloatingText t)
        {
            _items.Remove(t);
            if (t.Go != null) UnityEngine.Object.Destroy(t.Go);
            t.Go = null;
        }

        /// <summary>Numbers and "...": one ink and eight outline renderers per glyph (words: nothing — the word layer draws them).</summary>
        private void Build(FloatingText t)
        {
            if (t.Size == FloatSize.Word || _sprites == null) return;
            t.Go = new GameObject("Float " + t.Text);
            if (_parent != null) t.Go.transform.SetParent(_parent, false);
            for (int i = 0; i < t.Text.Length; i++)
            {
                Sprite glyph = _sprites.GlyphSprite(t.Text[i]);
                for (int k = 0; k < EdgeOffsets.Length; k++) t.Edge.Add(Glyph(t.Go, glyph, EdgeOrder));
                t.Ink.Add(Glyph(t.Go, glyph, InkOrder));
            }
        }

        private static SpriteRenderer Glyph(GameObject parent, Sprite s, int order)
        {
            var g = new GameObject("g");
            g.transform.SetParent(parent.transform, false);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        private void Draw(FloatingText t)
        {
            if (t.Go == null) return;
            int z = Zoom;
            float cell = GlyphCellPixels(t.Size, z) / (float)z;      // ap per font pixel
            float px = 1f / z;                                        // one screen pixel in ap
            float advance = (PixelFont.Width + 1) * cell;
            float width = t.Text.Length * advance - cell;
            Vector2 w = t.World;
            t.Go.transform.localPosition = new Vector3(w.x, w.y, 0f);
            float a = t.Alpha;
            var ink = new Color(t.Color.r / 255f, t.Color.g / 255f, t.Color.b / 255f, a);
            var edge = new Color(FxColors.Outline.r / 255f, FxColors.Outline.g / 255f, FxColors.Outline.b / 255f, a);
            for (int i = 0; i < t.Ink.Count; i++)
            {
                float cx = (-width / 2f + i * advance + PixelFont.Width * cell / 2f) * ApWorld;
                float cy = (px + PixelFont.Height * cell / 2f) * ApWorld;   // the outline pixel sits below the glyph
                Place(t.Ink[i], cx, cy, cell, ink);
                for (int k = 0; k < EdgeOffsets.Length; k++)
                    Place(t.Edge[i * EdgeOffsets.Length + k], cx + EdgeOffsets[k].x * px * ApWorld, cy + EdgeOffsets[k].y * px * ApWorld, cell, edge);
            }
        }

        private static void Place(SpriteRenderer r, float x, float y, float scale, Color c)
        {
            r.transform.localPosition = new Vector3(x, y, 0f);
            r.transform.localScale = new Vector3(scale, scale, 1f);
            r.color = c;
        }
    }
}
