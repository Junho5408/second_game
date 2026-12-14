using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Util;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The P-59 pixel cursor (SPIRITDEPTHS-067): which picture the hardware cursor shows, and setting it. GameApp calls
    /// <see cref="Update"/> at the end of every frame (<c>AppServices.PixelCursor</c>, created by the screens install).
    /// <list type="bullet">
    /// <item><see cref="Aim"/> while the cursor window chooses a target (skill aim, throw, ribbon).</item>
    /// <item><see cref="Grab"/> while <see cref="Grabbing"/> (the P-65 drag look — 068 sets it).</item>
    /// <item><see cref="Attack"/> over a cell whose left click is a basic attack or approach-attack (F-028 click rule 3:
    /// <c>InputMapper.ClickCommand</c> gives a Move into, or an Approach of, a wild the party sees).</item>
    /// <item><see cref="Point"/> otherwise (also over UI — the board then has no hovered cell).</item>
    /// </list>
    /// The picture is the SpriteBank sprite of that id scaled ×U (nearest), hotspot = the table's point × U. No picture or a failing
    /// <c>Cursor.SetCursor</c> → the OS cursor (not an error). The cursor is set only when the id or U changes (<see cref="Sets"/>).
    /// Owns the scaled textures (<see cref="Release"/>).
    /// </summary>
    public sealed class CursorSprites
    {
        public const string Point = "cursor_point", Aim = "cursor_aim", Attack = "cursor_attack", Grab = "cursor_grab";

        private Texture2D _texture;
        private int _u;
        private bool _warned;

        /// <summary>The id chosen by the last <see cref="Update"/> (tests, P-59 AC-01/02).</summary>
        public string CurrentId { get; private set; } = Point;

        /// <summary>True while the board is dragged to look around (P-65; 068 sets it).</summary>
        public bool Grabbing { get; set; }

        /// <summary>Hardware cursor changes made (tests: no change → no call).</summary>
        public int Sets { get; private set; }

        /// <summary>Whether the last change showed the OS cursor (no picture or SetCursor failed).</summary>
        public bool UsesOsCursor { get; private set; } = true;

        /// <summary>The P-59 hotspot (ap) of a cursor id.</summary>
        public static Vector2Int HotspotOf(string id)
        {
            switch (id)
            {
                case Aim: return new Vector2Int(5, 5);
                case Attack: return new Vector2Int(5, 5);
                case Grab: return new Vector2Int(6, 6);
                default: return new Vector2Int(1, 1);
            }
        }

        /// <summary>The id for this frame (pure — see the class remarks).</summary>
        public string Choose(AppServices s, InputFrame frame)
        {
            if (s == null) return Point;
            if (Grabbing) return Grab;
            if (s.Windows != null && s.Windows.Get(WindowId.Cursor) is CursorWindow cw && cw.IsModal &&
                (cw.Mode == CursorMode.Aim || cw.Mode == CursorMode.Throw || cw.Mode == CursorMode.Ribbon))
                return Aim;
            World w = s.Host?.Session?.World;
            if (w?.Hero == null || !frame.HoverCell.HasValue || (s.Windows != null && s.Windows.AnyModalOpen)) return Point;
            Pos cell = frame.HoverCell.Value;
            Command c = InputMapper.ClickCommand(w, w.Hero.Pos, cell);
            if (c == null) return Point;
            if (c.Kind == CommandKind.Approach) return Attack;
            if (c.Kind == CommandKind.Move)
            {
                Creature there = w.IsPartyVisible(cell) ? w.CreatureAt(cell) : null;
                if (there != null && there.Side == Side.Wild && there.Hp > 0) return Attack;
            }
            return Point;
        }

        /// <summary>Chooses the id and sets the hardware cursor when the id or U changed.</summary>
        public void Update(AppServices s, InputFrame frame)
        {
            string id = Choose(s, frame);
            Vector2Int size = s != null && s.Ui != null ? s.Ui.ScreenSize : new Vector2Int(UnityEngine.Screen.width, UnityEngine.Screen.height);
            int u = UiZoom.U(size.x, size.y);
            if (id == CurrentId && u == _u && Sets > 0) return;
            CurrentId = id;
            _u = u;
            Apply(s, id, u);
        }

        private void Apply(AppServices s, string id, int u)
        {
            Sets++;
            Texture2D made = null;
            try
            {
                int w = 0, h = 0;
                uint[] px = s?.Sprites != null && s.Sprites.Has(id) ? s.Sprites.RenderPixels(id, 0, out w, out h) : null;
                if (px != null && w > 0 && h > 0)
                {
                    int tw = w * u, th = h * u;
                    made = new Texture2D(tw, th, TextureFormat.RGBA32, false)
                    {
                        name = "PixelCursor " + id,
                        hideFlags = HideFlags.HideAndDontSave,
                        filterMode = FilterMode.Point,
                        wrapMode = TextureWrapMode.Clamp,
                    };
                    var c = new Color32[tw * th];
                    for (int y = 0; y < th; y++)
                    {
                        int row = y / u;   // art rows go down (top first), texture rows go up
                        for (int x = 0; x < tw; x++) c[(th - 1 - y) * tw + x] = SpriteBank.Unpack(px[row * w + x / u]);
                    }
                    made.SetPixels32(c);
                    made.Apply(false);
                    Vector2Int hot = HotspotOf(id);
                    UnityEngine.Cursor.SetCursor(made, new Vector2(hot.x * u, hot.y * u), UnityEngine.CursorMode.Auto);
                    UsesOsCursor = false;
                }
                else
                {
                    UnityEngine.Cursor.SetCursor(null, Vector2.zero, UnityEngine.CursorMode.Auto);
                    UsesOsCursor = true;
                }
            }
            catch (System.Exception e)
            {
                if (!_warned) Debug.LogWarning("[CursorSprites] the pixel cursor failed, the OS cursor is used: " + e.Message);
                _warned = true;
                UsesOsCursor = true;
                if (made != null) UnityEngine.Object.Destroy(made);
                made = null;
            }
            if (_texture != null) UnityEngine.Object.Destroy(_texture);
            _texture = made;
        }

        /// <summary>Destroys the scaled texture (GameApp.OnDestroy).</summary>
        public void Release()
        {
            if (_texture != null) UnityEngine.Object.Destroy(_texture);
            _texture = null;
        }
    }
}
