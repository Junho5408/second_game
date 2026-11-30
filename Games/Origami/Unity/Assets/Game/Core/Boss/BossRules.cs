using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Recognition;

namespace Origami.Core.Boss
{
    /// <summary>
    /// Boss night rules as pure functions (C-355, R-025, R-026, D-350). Deterministic (no timer, no randomness). The game
    /// (<c>OrigamiGame</c>) calls these and keeps the returned state; the boss never changes completions, sales or failures.
    /// </summary>
    public static class BossRules
    {
        private static readonly string[] FillOrder = { ModelIds.Plane, ModelIds.House, ModelIds.Envelope, ModelIds.Hat };

        /// <summary>
        /// R-025 demand list: the sold models (count &gt; 0) by count descending, ties in catalogue order, first 4; when fewer, filled
        /// with plane, house, envelope, hat (in that order) that are not in the list yet. Read-only copy of 4 IDs.
        /// </summary>
        /// <exception cref="ArgumentNullException">sales is null.</exception>
        public static IReadOnlyList<string> DemandList(SalesCounts sales)
        {
            if (sales == null) throw new ArgumentNullException(nameof(sales));
            var sold = new List<(string Id, int Count, int Index)>();
            var models = ModelCatalog.Models;
            for (int i = 0; i < models.Count; i++)
            {
                int n = sales.Get(models[i].Id);
                if (n > 0) sold.Add((models[i].Id, n, i));
            }
            sold.Sort((a, b) => a.Count != b.Count ? b.Count.CompareTo(a.Count) : a.Index.CompareTo(b.Index));
            var list = new List<string>(RuleConstants.BossDemandCount);
            foreach (var s in sold)
            {
                if (list.Count == RuleConstants.BossDemandCount) break;
                list.Add(s.Id);
            }
            foreach (var id in FillOrder)
            {
                if (list.Count == RuleConstants.BossDemandCount) break;
                if (!list.Contains(id)) list.Add(id);
            }
            return new ReadOnlyCollection<string>(list);
        }

        /// <summary>
        /// R-025 start: phase 1, HP 12, 3 lamps, 9 boss sheets (+2 with lamp oil, R-026), demands = <see cref="DemandList"/>, current
        /// demand = the first one.
        /// </summary>
        /// <exception cref="ArgumentNullException">sales is null.</exception>
        public static BossState Start(SalesCounts sales, bool lampOil)
        {
            var demands = DemandList(sales);
            int sheets = RuleConstants.BossSheets + (lampOil ? RuleConstants.LampOilBossSheets : 0);
            return BossState.Create(demands, sheets);
        }

        /// <summary>One boss sheet onto the table: SheetsLeft −1, SheetsUsed +1.</summary>
        /// <exception cref="ArgumentNullException">s is null.</exception>
        /// <exception cref="InvalidOperationException">no boss sheet left, or the boss night is over.</exception>
        public static BossState TakeSheet(BossState s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (s.IsOver) throw new InvalidOperationException("the boss night is over");
            if (s.SheetsLeft <= 0) throw new InvalidOperationException("no boss sheet left");
            return s.With(sheetsLeft: s.SheetsLeft - 1, sheetsUsed: s.SheetsUsed + 1);
        }

        /// <summary>
        /// R-025 Finish of the sheet on the table (the sheet is gone afterwards).
        /// Phase 1: the current demand → Hit (HP −★ down to 0, hits +1, next demand cyclic; HP 0 → phase 2, EnteredDragonPhase);
        /// anything else (another model, crumpled) → Miss (one lamp out, same demand).
        /// Phase 2: dragon ★2+ → Won (DragonGrade); dragon ★1 → TooWeak (nothing changes); anything else → Miss.
        /// Unless won: lamps 0 or no boss sheet left → Lost.
        /// </summary>
        /// <exception cref="ArgumentNullException">s or r is null.</exception>
        /// <exception cref="InvalidOperationException">the boss night is over.</exception>
        public static BossTurn Finish(BossState s, RecognitionResult r)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (r == null) throw new ArgumentNullException(nameof(r));
            if (s.IsOver) throw new InvalidOperationException("the boss night is over");

            if (s.Phase == BossPhase.Demands)
            {
                if (r.IsPiece && string.Equals(r.ModelId, s.CurrentDemandId, StringComparison.Ordinal))
                {
                    int hp = Math.Max(0, s.Hp - (int)r.Grade);
                    bool dragon = hp == 0;
                    var hit = s.With(phase: dragon ? BossPhase.Dragon : BossPhase.Demands, hp: hp, hits: s.Hits + 1,
                        demandIndex: (s.DemandIndex + 1) % s.Demands.Count);
                    return new BossTurn(CheckLoss(hit), BossTurnKind.Hit, dragon);
                }
                return new BossTurn(CheckLoss(Miss(s)), BossTurnKind.Miss, false);
            }

            if (r.IsPiece && string.Equals(r.ModelId, ModelIds.Dragon, StringComparison.Ordinal))
            {
                if (r.Grade >= Grade.Star2) return new BossTurn(s.With(dragonGrade: r.Grade, won: true), BossTurnKind.Won, false);
                return new BossTurn(CheckLoss(s), BossTurnKind.TooWeak, false);
            }
            return new BossTurn(CheckLoss(Miss(s)), BossTurnKind.Miss, false);
        }

        /// <summary>R-025 Discard (either phase): only the sheet is lost (lamps, HP, demand unchanged), then the loss check.</summary>
        /// <exception cref="ArgumentNullException">s is null.</exception>
        /// <exception cref="InvalidOperationException">the boss night is over.</exception>
        public static BossTurn Discard(BossState s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (s.IsOver) throw new InvalidOperationException("the boss night is over");
            return new BossTurn(CheckLoss(s), BossTurnKind.Discarded, false);
        }

        private static BossState Miss(BossState s) => s.With(lamps: s.Lamps - 1, lampsLost: s.LampsLost + 1);

        /// <summary>After a turn that did not win the table is empty: lamps 0 ∨ no boss sheet left → Lost.</summary>
        private static BossState CheckLoss(BossState s) => s.Lamps == 0 || s.SheetsLeft == 0 ? s.With(lost: true) : s;
    }
}
