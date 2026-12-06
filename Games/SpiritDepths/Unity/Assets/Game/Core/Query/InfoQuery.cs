using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Query
{
    /// <summary>
    /// F-020 정보 보기 (IC-15): what the party knows about a cell. Read-only — time, state and the fingerprint do not change
    /// (F-020 AC-01; only the world's vision cache may be filled, which is not state).
    /// <para>Shown names come from content and Session <c>Texts.ItemName</c> (AD-46 ④ — the single source of shown item names;
    /// that is why Query references Session, which never references Query). The fixed panel phrases (terrain names and
    /// effects, the unknown/remembered notes, the unidentified description) are the constants and table below — content JSON
    /// has no terrain table and Session <c>Texts</c> is outside this task's scope.</para>
    /// </summary>
    public static class InfoQuery
    {
        /// <summary>F-020 "안 가 본 칸".</summary>
        internal const string UnexploredName = "아직 가 보지 않은 곳";

        /// <summary>F-020 "기억만 된 칸" (the remembered top item is still listed).</summary>
        internal const string NotVisibleNote = "지금은 보이지 않는다";

        /// <summary>F-020 "<색> 이슬 — 아직 무엇인지 모른다": the only description of an unidentified kind (R-023 — never its effect).</summary>
        internal const string UnidentifiedDescription = "아직 무엇인지 모른다";

        /// <summary>
        /// The party's view of <paramref name="cell"/> (see <see cref="CellInfo"/>). A world without a floor or a cell outside
        /// the grid → Unknown. <paramref name="w"/> null → <see cref="ArgumentNullException"/>.
        /// </summary>
        public static CellInfo Inspect(World w, Pos cell)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            FloorState f = w.Floor;
            if (f == null || !f.Grid.InBounds(cell) || !(w.IsPartyVisible(cell) || w.IsRemembered(cell))) return Unknown(cell);
            bool visible = w.IsPartyVisible(cell);
            Tile shown = f.Grid[cell] == Tile.SecretDoor ? Tile.Wall : f.Grid[cell];
            string effect = visible ? TerrainEffectOf(shown) : NotVisibleNote;
            CreatureInfo creature = null;
            var items = new List<ItemInfo>();
            if (visible)
            {
                Creature c = w.CreatureAt(cell);
                if (c != null) creature = Describe(w, c);
                ItemPile pile = f.PileAt(cell);
                if (pile != null)
                {
                    for (int i = pile.Stacks.Count - 1; i >= 0; i--) items.Add(Item(w, pile.Stacks[i].ItemId, pile.Stacks[i].Count));
                }
            }
            else
            {
                string top = f.RememberedTopItem[f.Grid.Index(cell)];
                if (top != null) items.Add(Item(w, top, 0));
            }
            TrapInfo trap = null;
            TrapState t = f.TrapAt(cell);
            if (t != null && !t.Hidden)
            {
                TrapDef def = w.Content.TryGetTrap(t.TrapId, out TrapDef d) ? d : null;
                trap = new TrapInfo(t.TrapId, def?.Name ?? t.TrapId, def?.Description ?? string.Empty);
            }
            return new CellInfo(cell, visible ? CellVisibility.Visible : CellVisibility.Remembered, shown, TerrainNameOf(shown), effect,
                creature, items.AsReadOnly(), trap);
        }

        /// <summary>The panel data of one creature, whether or not it is visible (callers decide what to show — <see cref="Inspect"/>
        /// only describes visible creatures). Hero/ally/wild alike. Null arguments → <see cref="ArgumentNullException"/>.</summary>
        internal static CreatureInfo Describe(World w, Creature c)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            ContentDb db = w.Content;
            SpeciesDef sp = c.Species;
            var statuses = new List<StatusInfo>();
            for (int i = 0; i < c.Statuses.Count; i++)
            {
                StatusInstance s = c.Statuses[i];
                StatusDef def = db.Status(s.StatusId);
                bool actions = def.Timing == StatusTiming.Actions;
                int left = actions ? s.ActionsLeft : CeilTurns(s.EndsAt - w.Now);
                statuses.Add(new StatusInfo(s.StatusId, def.Name, left, actions));
            }
            var moves = new List<MoveInfo>();
            for (int i = 0; i < c.MoveSlots.Count; i++)
            {
                string id = c.MoveSlots[i];
                if (id == null) continue;
                MoveDef m = db.Move(id);
                GameTime ready = c.CooldownReadyAt(id);
                bool isReady = w.Now >= ready;
                moves.Add(new MoveInfo(i + 1, id, m.Name, m.ElementId, isReady, isReady ? 0 : CeilTurns(ready - w.Now)));
            }
            bool wild = c.Side == Side.Wild;
            bool canRecruit = wild && RecruitRules.IsRecruitable(c);
            int? chance = canRecruit ? RecruitRules.Chance(w, c) : (int?)null;
            int? evolve = sp.Stage == SpeciesStage.First && sp.EvolvesToId != null ? db.Progression.EvolveLevel : (int?)null;
            int display = c.IsBoss && sp.BossDisplayLevel > 0 ? sp.BossDisplayLevel : c.Level;
            return new CreatureInfo(c.Id, c.SpeciesId, sp.Name, c.ElementId, c.Level, c.Hp, c.MaxHp, c.IsBoss, display,
                statuses.AsReadOnly(), wild ? c.Ai : (WildAiState?)null, moves.AsReadOnly(), c.KnotId, Matchups(w, c), chance,
                canRecruit, evolve);
        }

        /// <summary>상성 힌트 (F-020 AC-02): for each non-empty hero move slot, the R-007 multiplier of the move's element against
        /// <paramref name="defender"/>'s current element — above normal → Strong, below → Weak, else Normal. No hero → empty.</summary>
        internal static IReadOnlyList<Matchup> Matchups(World w, Creature defender)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (defender == null) throw new ArgumentNullException(nameof(defender));
            var list = new List<Matchup>();
            Creature hero = w.Hero;
            if (hero == null) return list.AsReadOnly();
            ElementChart chart = w.Content.Elements;
            for (int i = 0; i < hero.MoveSlots.Count; i++)
            {
                string id = hero.MoveSlots[i];
                if (id == null) continue;
                int mult = chart.Multiplier(w.Content.Move(id).ElementId, defender.ElementId);
                list.Add(mult > chart.Normal ? Matchup.Strong : mult < chart.Normal ? Matchup.Weak : Matchup.Normal);
            }
            return list.AsReadOnly();
        }

        /// <summary>
        /// One item as the panel shows it: identified (or never unidentified) → content name and description; an unidentified
        /// dew/charm kind → the assigned colour/glyph name and <see cref="UnidentifiedDescription"/> (R-023). An id that is not
        /// in the content → the id as name, empty description.
        /// </summary>
        internal static ItemInfo Item(World w, string itemId, int count)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            string name = Texts.ItemName(w, itemId);
            if (!w.Content.TryGetItem(itemId, out ItemDef def)) return new ItemInfo(itemId, name, string.Empty, count, true);
            bool identified = !def.Unidentified || w.Identify.IsIdentified(itemId);
            return new ItemInfo(itemId, name, identified ? def.Description : UnidentifiedDescription, count, identified);
        }

        /// <summary>Korean terrain name (R-003 칸 종류). A hidden secret door is never asked for (shown as a wall).</summary>
        internal static string TerrainNameOf(Tile t)
        {
            switch (t)
            {
                case Tile.Wall:
                case Tile.SecretDoor: return "벽";
                case Tile.Floor: return "바닥";
                case Tile.Door: return "문";
                case Tile.TallGrass: return "키 큰 풀";
                case Tile.ShortGrass: return "짧은 풀";
                case Tile.Water: return "얕은 물";
                case Tile.StairsUp: return "올라온 계단";
                case Tile.StairsDown: return "내려가는 계단";
                case Tile.Spring: return "빛샘";
                case Tile.SpringDry: return "마른 샘";
                case Tile.Ash: return "잿더미";
                default: throw new ArgumentOutOfRangeException(nameof(t));
            }
        }

        /// <summary>Rule effect of a terrain (R-003, R-010 샘터, R-019); "" when it has none.</summary>
        internal static string TerrainEffectOf(Tile t)
        {
            switch (t)
            {
                case Tile.Wall:
                case Tile.SecretDoor: return "지나갈 수 없음";
                case Tile.Door: return "시야와 직선을 막음, 들어서면 열림";
                case Tile.TallGrass: return "시야를 막음, 들어서면 짧은 풀이 됨";
                case Tile.Water: return "그을음을 씻어 냄, 물 정령 AGI +3";
                case Tile.StairsDown: return "다음 층으로 내려감";
                case Tile.Spring: return "주인공이 들어서면 파티 HP를 모두 채우고 나쁜 상태를 없앰(한 번)";
                default: return string.Empty;
            }
        }

        private static CellInfo Unknown(Pos cell) =>
            new CellInfo(cell, CellVisibility.Unknown, Tile.Wall, UnexploredName, string.Empty, null, new List<ItemInfo>().AsReadOnly(), null);

        /// <summary>Whole turns, rounded up, of a non-negative duration (negative → 0).</summary>
        private static int CeilTurns(GameTime span)
        {
            int q = span.Quarters;
            if (q <= 0) return 0;
            return (q + GameTime.QuartersPerTurn - 1) / GameTime.QuartersPerTurn;
        }
    }
}
