using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>What <see cref="InputMapper.Resolve"/> reads (IC-21d). 058 fills World and Keys; 059 adds the attack target.</summary>
    public sealed class MapContext
    {
        public World World;
        public KeyMap Keys;
    }

    /// <summary>
    /// Raw input → one Core command at the input-ready moment (IC-21d, replaces IC-18's mapper). Pure: no state, no Unity calls.
    /// <list type="bullet">
    /// <item>Move actions → <c>Move(d, pickup: true)</c> (F-027 3, R-031 ①). Wait/pick-up underfoot (Space, keypad 5) → <c>PickUp</c>
    /// when the top stack underfoot fits the bag at least partly (R-022), else <c>Wait</c> (F-028). Rest, PickUp, Search, Descend
    /// (Enter, '.' — off the stairs Core rejects it with the reason), party modes F1–F3.</item>
    /// <item>Skills, Focus, NextTarget and Resume are the router's (null here); Approach is 059 (null); window and zoom actions are
    /// not commands (null).</item>
    /// <item>A left click (058, the F-024 mouse column until 059's click rules): own cell → Descend on stairs, PickUp on items, else
    /// nothing; neighbour → <c>Move(d, pickup: true)</c>; farther → Travel. Outside the map → null.</item>
    /// <item>HUD command buttons resolve through their action (<see cref="TryButtonAction"/>).</item>
    /// </list>
    /// </summary>
    public static class InputMapper
    {
        /// <summary>HUD command button names (UiNames) → actions.</summary>
        public const string ButtonWait = "hud-btn-wait", ButtonRest = "hud-btn-rest", ButtonSearch = "hud-btn-search";

        /// <summary>Whether game input is mapped at all: not after the run ended (AD-41).</summary>
        public static bool AcceptsGameInput(SessionState state) => state != SessionState.RunEnded;

        /// <summary>The command for a raw input with the World of now; nothing → null. No world or hero → null.</summary>
        public static Command Resolve(RawInput input, MapContext ctx)
        {
            World w = ctx?.World;
            Creature hero = w?.Hero;
            if (hero == null) return null;
            switch (input.Kind)
            {
                case RawKind.Click:
                    return ClickCommand(w, hero.Pos, input.Cell);
                case RawKind.Button:
                    return TryButtonAction(input.ButtonName, out KeyAction b) ? ForAction(b, w, hero) : null;
                default:
                    return ForAction(input.Action, w, hero);
            }
        }

        /// <summary>HUD command button → action: wait → WaitOrPickUp, rest → Rest, search → Search, hud-move-n → Skill n.</summary>
        public static bool TryButtonAction(string name, out KeyAction action)
        {
            action = KeyAction.WaitOrPickUp;
            switch (name)
            {
                case ButtonWait: action = KeyAction.WaitOrPickUp; return true;
                case ButtonRest: action = KeyAction.Rest; return true;
                case ButtonSearch: action = KeyAction.Search; return true;
                case "hud-move-1": action = KeyAction.Skill1; return true;
                case "hud-move-2": action = KeyAction.Skill2; return true;
                case "hud-move-3": action = KeyAction.Skill3; return true;
                default: return false;
            }
        }

        private static Command ForAction(KeyAction a, World w, Creature hero)
        {
            if (HoldWalker.TryDirOf(a, out Dir d)) return Command.Move(d, true);
            switch (a)
            {
                case KeyAction.WaitOrPickUp: return TopStackFits(w, hero.Pos) ? Command.PickUp() : Command.Wait();
                case KeyAction.Rest: return Command.Rest();
                case KeyAction.PickUp: return Command.PickUp();
                case KeyAction.Search: return Command.Search();
                case KeyAction.Descend: return Command.Descend();
                case KeyAction.ModeFollow: return Command.SetPartyMode(PartyMode.Follow);
                case KeyAction.ModeFight: return Command.SetPartyMode(PartyMode.Fight);
                case KeyAction.ModeHold: return Command.SetPartyMode(PartyMode.Hold);
                default: return null;
            }
        }

        /// <summary>F-028 Space rule: the top stack underfoot fits the bag at least partly (R-022).</summary>
        public static bool TopStackFits(World w, Pos cell)
        {
            ItemPile pile = w?.Floor?.PileAt(cell);
            ItemStack top = pile?.Top;
            if (top == null || !w.Content.TryGetItem(top.ItemId, out ItemDef def)) return false;
            return w.Bag.CanAccept(top.ItemId, top.Count, def.StackMax) > 0;
        }

        /// <summary>Window-opening actions (F-027 2): bag, party, log, examine. Esc and the right click are fixed.</summary>
        public static bool IsWindowAction(KeyAction a) =>
            a == KeyAction.Bag || a == KeyAction.Party || a == KeyAction.Log || a == KeyAction.Examine;

        /// <summary>The window an action opens (<see cref="IsWindowAction"/>).</summary>
        public static WindowId WindowOf(KeyAction a)
        {
            switch (a)
            {
                case KeyAction.Party: return WindowId.Party;
                case KeyAction.Log: return WindowId.Log;
                case KeyAction.Examine: return WindowId.Cursor;
                default: return WindowId.Bag;
            }
        }

        /// <summary>
        /// F-027 4 quiet rejections (no line, no sound — P-04 gesture only): a <c>Move</c> Blocked by a wall, a hidden secret door (looks
        /// like a wall) or the map edge; a Travel to a cell the party neither sees nor remembers, or to a wall it knows.
        /// </summary>
        public static bool IsSilentReject(Command c, RejectReason r, World w)
        {
            Creature hero = w?.Hero;
            if (c == null || hero == null || w.Floor == null) return false;
            TileGrid g = w.Floor.Grid;
            if (c.Kind == CommandKind.Move && r == RejectReason.Blocked)
            {
                Pos to = hero.Pos.Step(c.Dir);
                if (!g.InBounds(to)) return true;
                Tile t = g[to];
                return t == Tile.Wall || t == Tile.SecretDoor;
            }
            if (c.Kind == CommandKind.Travel && c.Cell.HasValue && r != RejectReason.None)
            {
                Pos to = c.Cell.Value;
                if (!g.InBounds(to)) return true;
                bool known = w.IsPartyVisible(to) || w.Floor.IsRemembered(to);
                if (!known) return true;
                Tile t = g[to];
                return t == Tile.Wall || t == Tile.SecretDoor;
            }
            return false;
        }

        /// <summary>F-024 mouse column (058): own cell → Descend on stairs, PickUp on items (else nothing); neighbour → Move(d, pickup);
        /// farther → Travel. Outside the map → null.</summary>
        public static Command ClickCommand(World w, Pos hero, Pos cell)
        {
            if (w.Floor == null || !w.Floor.Grid.InBounds(cell)) return null;
            if (cell == hero)
            {
                if (OnStairs(w, hero)) return Command.Descend();
                return w.Floor.PileAt(hero) != null ? Command.PickUp() : null;
            }
            if (Dirs.TryBetween(hero, cell, out Dir d)) return Command.Move(d, true);
            return Command.Travel(cell);
        }

        /// <summary>The direction of the first pressed move key (bound move actions, then keypad 1–9 without 5); none → null. Windows
        /// and the cursor use it (IC-21a R-7).</summary>
        public static Dir? DirectionOf(InputFrame f, KeyMap keys)
        {
            if (keys == null) keys = KeyMap.Default();
            for (int i = 0; i < 8; i++)
            {
                var a = (KeyAction)i;
                if (keys.Pressed(f, a) && HoldWalker.TryDirOf(a, out Dir d)) return d;
            }
            if (f.Pressed.Has(GameKey.Num8)) return Dir.N;
            if (f.Pressed.Has(GameKey.Num2)) return Dir.S;
            if (f.Pressed.Has(GameKey.Num4)) return Dir.W;
            if (f.Pressed.Has(GameKey.Num6)) return Dir.E;
            if (f.Pressed.Has(GameKey.Num7)) return Dir.NW;
            if (f.Pressed.Has(GameKey.Num9)) return Dir.NE;
            if (f.Pressed.Has(GameKey.Num1)) return Dir.SW;
            if (f.Pressed.Has(GameKey.Num3)) return Dir.SE;
            return null;
        }

        public static bool OnStairs(World w, Pos p) =>
            w?.Floor != null && w.Floor.Grid.InBounds(p) && w.Floor.Grid[p] == Tile.StairsDown;
    }
}
