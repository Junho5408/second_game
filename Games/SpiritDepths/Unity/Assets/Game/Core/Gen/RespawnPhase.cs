using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// R-021 respawn check, R-002 ① (d) (Order <see cref="RuleOrder.Respawn"/>). With a = the floor's arrival time rounded up,
    /// it acts only at the whole times a + k·respawnInterval (k ≥ 1) — the turn engine also calls time phases at fractional
    /// times (status ticks), which are ignored (QA OBS-2). Each check: when the floor has respawn on and the living wilds
    /// (summons excluded) are fewer than the floor's initial count, one wild appears on a uniformly chosen cell among the
    /// floor-like cells without creature or trap, outside party sight, at walking distance ≥ respawnMinWalk from the hero
    /// (a cell the hero cannot reach has walking distance ∞ and is a candidate too — R-021 as written, review R1). No cell → nothing happens and no card is drawn. Otherwise, from the Progress stream in this
    /// order: species = floor spawn deck draw, level = floor range (SpawnRules.WildLevel), cell = uniform pick. The wild is
    /// "wandering", next action = t + 1.0; event CreatureSpawned(Respawn); FloorState.RespawnsDone + 1. At the creature Id
    /// limit (<see cref="World.MaxNextCreatureId"/>, edited saves only — SPIRITDEPTHS-041) the draws and rolls happen and
    /// RespawnsDone still counts the check, but no wild is added and no event is emitted. Stateless.
    /// </summary>
    public sealed class RespawnPhase : ITimePhase
    {
        public int Order => RuleOrder.Respawn;

        /// <summary>Respawn checks are whole turns, which the turn engine visits anyway → always null.</summary>
        public GameTime? NextTime(World w, GameTime after) => null;

        public void Run(World w, GameTime t)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            FloorState f = w.Floor;
            if (f == null || !f.RespawnEnabled || f.SpawnDeck == null || w.Run.Ended) return;
            if (!IsCheckTime(w, f, t)) return;
            if (LivingWilds(w) >= f.InitialWildCount) return;
            Creature hero = w.Hero;
            if (hero == null) return;
            List<Pos> cells = Candidates(w, f, hero);
            if (cells.Count == 0) return; // R-021 "없으면 생략, 뽑기도 안 함"
            FloorDef def = w.Content.Floor(f.Number);
            string species = SpawnRules.ResolveDeckId(w, f.SpawnDeck.Draw(w.Progress));
            int level = SpawnRules.WildLevel(w.Progress, def, 0);
            Pos cell = cells[w.Progress.Below(cells.Count)];
            Creature c = SpawnRules.CreateWild(w, species, level, cell, WildAiState.Wandering, t, false);
            f.RespawnsDone++;
            if (c == null) return; // creature Id limit reached (World.AddCreature)
            w.Emit(new CreatureSpawnedEvent(t, c.Id, c.SpeciesId, Side.Wild, cell, SpawnReason.Respawn));
        }

        /// <summary>t is whole, after a, and (t − a) is a multiple of balance.respawnInterval.</summary>
        internal static bool IsCheckTime(World w, FloorState f, GameTime t)
        {
            if (!t.IsWhole) return false;
            int a = f.ArrivalTime.CeilWhole().FloorTurns;
            int since = t.FloorTurns - a;
            int interval = w.Content.Balance.Get("respawnInterval");
            return since > 0 && since % interval == 0;
        }

        private static int LivingWilds(World w)
        {
            int n = 0;
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Side == Side.Wild && !all[i].IsSummon) n++;
            }
            return n;
        }

        /// <summary>Candidate cells in (y, x) order.</summary>
        private static List<Pos> Candidates(World w, FloorState f, Creature hero)
        {
            TileGrid g = f.Grid;
            int minWalk = w.Content.Balance.Get("respawnMinWalk");
            var walk = new DistanceField(g.Width, g.Height);
            walk.ComputeWalk(g, hero.Pos, null);
            var cells = new List<Pos>();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (!Tiles.IsFloorLike(g[p])) continue;
                    int d = walk[p];
                    if (d < minWalk) continue; // Unreachable (∞, 공통 약속 "걸음 거리") counts as ≥ minWalk — R-021 as written
                    if (f.TrapAt(p) != null || w.CreatureAt(p) != null) continue;
                    if (w.IsPartyVisible(p)) continue;
                    cells.Add(p);
                }
            }
            return cells;
        }
    }
}
