using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// Game-screen keys and mouse → one Core command (F-024 table, IC-18). Pure: no state, no Unity calls, so PlayMode tests and
    /// the frame loop share it. Windows (bag, party, log, menu, info cursor/panel) are P15 — <see cref="TryWindow"/> only names
    /// them; <c>WindowHost</c> ignores unregistered ones.
    /// <para>Priority inside one frame: window keys, then direction, wait, rest, pick up, search, moves 1–3, descend, party
    /// modes, focus, then the left click (own cell: descend on stairs / pick up; adjacent: move; farther: Travel).</para>
    /// </summary>
    public static class InputMapper
    {
        /// <summary>
        /// Whether game-screen keys, clicks and window keys are mapped at all. After the run ended (result screen) they are not:
        /// no RunEnded rejection lines or reject sounds, no windows over the result (review pre-check; P14 owns that screen).
        /// </summary>
        public static bool AcceptsGameInput(SessionState state) => state != SessionState.RunEnded;

        /// <summary>Direction of the first pressed move key (arrows, WASD, QEZC, keypad 1–9 without 5); none → null.</summary>
        public static Dir? DirectionOf(InputFrame f)
        {
            if (f.Pressed(GameKey.Up) || f.Pressed(GameKey.W) || f.Pressed(GameKey.Num8)) return Dir.N;
            if (f.Pressed(GameKey.Down) || f.Pressed(GameKey.S) || f.Pressed(GameKey.Num2)) return Dir.S;
            if (f.Pressed(GameKey.Left) || f.Pressed(GameKey.A) || f.Pressed(GameKey.Num4)) return Dir.W;
            if (f.Pressed(GameKey.Right) || f.Pressed(GameKey.D) || f.Pressed(GameKey.Num6)) return Dir.E;
            if (f.Pressed(GameKey.Q) || f.Pressed(GameKey.Num7)) return Dir.NW;
            if (f.Pressed(GameKey.E) || f.Pressed(GameKey.Num9)) return Dir.NE;
            if (f.Pressed(GameKey.Z) || f.Pressed(GameKey.Num1)) return Dir.SW;
            if (f.Pressed(GameKey.C) || f.Pressed(GameKey.Num3)) return Dir.SE;
            return null;
        }

        /// <summary>I bag, P party, L log, Esc menu, X info cursor, right click → info panel for that cell (arg = Pos).</summary>
        public static bool TryWindow(InputFrame f, out WindowId id, out object arg)
        {
            arg = null;
            id = WindowId.Bag;
            if (f.Pressed(GameKey.I)) id = WindowId.Bag;
            else if (f.Pressed(GameKey.P)) id = WindowId.Party;
            else if (f.Pressed(GameKey.L)) id = WindowId.Log;
            else if (f.Pressed(GameKey.Escape)) id = WindowId.EscMenu;
            else if (f.Pressed(GameKey.X)) id = WindowId.Cursor;
            else if (f.ClickCell.HasValue && f.RightClick)
            {
                id = WindowId.Info;
                arg = f.ClickCell.Value;
            }
            else return false;
            return true;
        }

        /// <summary>The command for this frame on the game screen; nothing → null. No world or hero → null.</summary>
        public static Command Map(InputFrame f, World w)
        {
            Creature hero = w?.Hero;
            if (hero == null) return null;

            Dir? dir = DirectionOf(f);
            if (dir.HasValue) return Command.Move(dir.Value);
            if (f.Pressed(GameKey.Space) || f.Pressed(GameKey.Num5)) return Command.Wait();
            if (f.Pressed(GameKey.R)) return Command.Rest();
            if (f.Pressed(GameKey.G)) return Command.PickUp();
            if (f.Pressed(GameKey.F)) return Command.Search();
            if (f.Pressed(GameKey.Alpha1)) return Command.UseMove(1);
            if (f.Pressed(GameKey.Alpha2)) return Command.UseMove(2);
            if (f.Pressed(GameKey.Alpha3)) return Command.UseMove(3);
            if (f.Pressed(GameKey.Greater)) return Command.Descend();
            if (f.Pressed(GameKey.Enter) && OnStairs(w, hero.Pos)) return Command.Descend();
            if (f.Pressed(GameKey.F1)) return Command.SetPartyMode(PartyMode.Follow);
            if (f.Pressed(GameKey.F2)) return Command.SetPartyMode(PartyMode.Fight);
            if (f.Pressed(GameKey.F3)) return Command.SetPartyMode(PartyMode.Hold);
            if (f.Pressed(GameKey.F4) && w.LastHeroTargetId.HasValue) return Command.Focus(w.LastHeroTargetId.Value);

            if (f.ClickCell.HasValue && !f.RightClick) return ClickCommand(w, hero.Pos, f.ClickCell.Value);
            return null;
        }

        /// <summary>F-024 mouse column: own cell → Descend on stairs, else PickUp when items lie there (else nothing);
        /// adjacent → Move; farther → Travel (the item pick-up at the end is Core's, F-023 AC-05). Outside the map → null.</summary>
        public static Command ClickCommand(World w, Pos hero, Pos cell)
        {
            if (w.Floor == null || !w.Floor.Grid.InBounds(cell)) return null;
            if (cell == hero)
            {
                if (OnStairs(w, hero)) return Command.Descend();
                return w.Floor.PileAt(hero) != null ? Command.PickUp() : null;
            }
            if (Dirs.TryBetween(hero, cell, out Dir d)) return Command.Move(d);
            return Command.Travel(cell);
        }

        public static bool OnStairs(World w, Pos p) =>
            w.Floor != null && w.Floor.Grid.InBounds(p) && w.Floor.Grid[p] == Tile.StairsDown;
    }
}
