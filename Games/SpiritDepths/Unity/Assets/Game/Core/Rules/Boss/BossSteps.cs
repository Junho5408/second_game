using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Boss
{
    /// <summary>
    /// The data-driven steps the boss scripts share (R-026, bosses.json DS-12). Stateless helpers; every value comes from
    /// <see cref="BossDef"/> and species.json <c>boss.phases</c>.
    /// </summary>
    internal static class BossSteps
    {
        /// <summary>The bosses.json entry of <paramref name="speciesId"/>; none → null.</summary>
        internal static BossDef DefOf(ContentDb db, string speciesId)
        {
            IReadOnlyList<BossDef> bosses = db.Bosses;
            for (int i = 0; i < bosses.Count; i++)
            {
                if (string.Equals(bosses[i].SpeciesId, speciesId, StringComparison.Ordinal)) return bosses[i];
            }
            return null;
        }

        /// <summary>Living summons on the floor (R-026 "살아 있는 소환물").</summary>
        internal static int AliveSummons(World w)
        {
            int n = 0;
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].IsSummon) n++;
            }
            return n;
        }

        /// <summary>R-026 burrow_call cells: the 8 neighbours of <paramref name="center"/> in the fixed direction order
        /// (N → NE → … → NW) that are on the grid, not a wall (passable) and hold no creature. No floor → empty.</summary>
        internal static List<Pos> FreeNeighbours(World w, Pos center)
        {
            var cells = new List<Pos>();
            if (w.Floor == null) return cells;
            IReadOnlyList<Dir> dirs = Dirs.All;
            for (int i = 0; i < dirs.Count; i++)
            {
                Pos p = center.Step(dirs[i]);
                if (!w.Floor.Grid.InBounds(p) || !Tiles.Passable(w.Floor.Grid[p]) || w.CreatureAt(p) != null) continue;
                cells.Add(p);
            }
            return cells;
        }

        /// <summary>RejectReason.None from <see cref="MoveUse.ValidateMove"/> (no target — summon/self/burst moves).</summary>
        internal static bool CanUse(World w, Creature boss, string moveId) =>
            moveId != null && MoveUse.ValidateMove(w, boss, moveId, null) == RejectReason.None;

        /// <summary>Whether <paramref name="moveId"/> is in the boss's current move set.</summary>
        internal static bool Knows(Creature boss, string moveId)
        {
            for (int i = 0; i < boss.MoveSlots.Count; i++)
            {
                if (string.Equals(boss.MoveSlots[i], moveId, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>
        /// The bosses.json phase-2 data (DS-12 <c>phase2</c>): clearStatuses → every status removed (StatusRemoved Phase),
        /// then selfStatus for selfStatusTurns through the status slot, then the forced next move.
        /// </summary>
        internal static void ApplyPhase2Data(World w, Creature boss, BossDef def)
        {
            if (def == null) return;
            if (def.Phase2ClearStatuses) w.Rules.Status.RemoveAll(w, boss, RemoveReason.Phase);
            if (def.Phase2SelfStatusId != null && def.Phase2SelfStatusTurns > 0)
                w.Rules.Status.Apply(w, boss, def.Phase2SelfStatusId, def.Phase2SelfStatusTurns, boss);
            if (def.Phase2ForcedMoveId != null) boss.ForcedMoveId = def.Phase2ForcedMoveId;
        }

        /// <summary>
        /// R-026 defeat, in rule order: remaining summons disappear (CreatureRemoved SummonDispelled, no experience) → the
        /// bosses.json reward stacked on the defeat cell in list order (ItemPlaced Reward, last = top) → the stairs down on
        /// the floor's <see cref="FloorState.BossStairsCell"/> (TileChanged) → killExp to every living party member in party
        /// order (R-012, through the growth slot) → victory (<see cref="World.EndInVictory"/>, AD-35 — the Session announces
        /// the end). Stops as soon as the run has ended.
        /// </summary>
        internal static void Defeat(World w, Creature boss, BossDef def)
        {
            if (def == null) return;
            DispelSummons(w);
            PlaceRewards(w, boss.Pos, def);
            OpenStairs(w);
            GiveKillExp(w, def.KillExp);
            if (def.Victory && !w.Run.Ended) w.EndInVictory();
        }

        private static void DispelSummons(World w)
        {
            var summons = new List<Creature>();
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].IsSummon) summons.Add(all[i]);
            }
            for (int i = 0; i < summons.Count; i++)
            {
                Creature c = summons[i];
                w.RemoveCreature(c, RemovalReason.SummonDispelled);
                w.Emit(new CreatureRemovedEvent(w.Now, c.Id, RemovalReason.SummonDispelled));
                if (w.Party.FocusId != c.Id) continue;
                // R-016: a focus target that left the floor is released.
                w.Party.FocusId = null;
                w.Party.FocusUnseenTurns = 0;
                w.Emit(new FocusChangedEvent(w.Now, null));
            }
        }

        private static void PlaceRewards(World w, Pos cell, BossDef def)
        {
            if (w.Floor == null || !w.Floor.Grid.InBounds(cell)) return;
            for (int i = 0; i < def.Reward.Count; i++)
            {
                ItemCount it = def.Reward[i];
                w.Floor.PutItem(cell, it.ItemId, it.Count);
                w.Emit(new ItemPlacedEvent(w.Now, cell, it.ItemId, it.Count, PlaceReason.Reward));
            }
        }

        private static void OpenStairs(World w)
        {
            FloorState f = w.Floor;
            if (f == null || !f.BossStairsCell.HasValue) return;
            Pos cell = f.BossStairsCell.Value;
            if (!f.Grid.InBounds(cell)) return;
            f.Grid.SetTile(cell, Tile.StairsDown);
            f.StairsDown = cell;
            w.Emit(new TileChangedEvent(w.Now, cell, Tile.StairsDown));
        }

        private static void GiveKillExp(World w, int amount)
        {
            if (amount <= 0) return;
            var members = new List<Creature>(w.PartyOrder);
            for (int i = 0; i < members.Count; i++)
            {
                if (w.Run.Ended) return;
                Creature m = members[i];
                if (m.Hp <= 0 || w.Get(m.Id) != m) continue;
                w.Rules.Growth.GiveExp(w, m, amount);
            }
        }
    }
}
