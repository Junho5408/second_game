using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Economy;
using Origami.Core.Recognition;

namespace Origami.Core.Boss
{
    /// <summary>
    /// Boss night state (C-355, D-350, R-025). Immutable: <see cref="BossRules"/> returns a new instance for every change. Outside the
    /// chapter snapshot (the boss-eve snapshot is taken before the boss starts).
    /// </summary>
    public sealed class BossState
    {
        internal BossState(BossPhase phase, int hp, int lamps, int sheetsLeft, int sheetsTotal, IReadOnlyList<string> demands,
            int demandIndex, int hits, int sheetsUsed, int lampsLost, Grade dragonGrade, bool won, bool lost)
        {
            Phase = phase;
            Hp = hp;
            Lamps = lamps;
            SheetsLeft = sheetsLeft;
            SheetsTotal = sheetsTotal;
            Demands = demands;
            DemandIndex = demandIndex;
            Hits = hits;
            SheetsUsed = sheetsUsed;
            LampsLost = lampsLost;
            DragonGrade = dragonGrade;
            Won = won;
            Lost = lost;
        }

        internal static BossState Create(IReadOnlyList<string> demands, int sheets) =>
            new BossState(BossPhase.Demands, RuleConstants.BossHp, RuleConstants.BossLamps, sheets, sheets,
                new ReadOnlyCollection<string>(new List<string>(demands)), 0, 0, 0, 0, Grade.None, false, false);

        internal BossState With(BossPhase? phase = null, int? hp = null, int? lamps = null, int? sheetsLeft = null, int? demandIndex = null,
            int? hits = null, int? sheetsUsed = null, int? lampsLost = null, Grade? dragonGrade = null, bool? won = null, bool? lost = null) =>
            new BossState(phase ?? Phase, hp ?? Hp, lamps ?? Lamps, sheetsLeft ?? SheetsLeft, SheetsTotal, Demands,
                demandIndex ?? DemandIndex, hits ?? Hits, sheetsUsed ?? SheetsUsed, lampsLost ?? LampsLost, dragonGrade ?? DragonGrade,
                won ?? Won, lost ?? Lost);

        public BossPhase Phase { get; }

        /// <summary>Boss HP 12 → 0 (never below 0; stays 0 in phase 2).</summary>
        public int Hp { get; }

        /// <summary>Lit lamps 3 → 0.</summary>
        public int Lamps { get; }

        /// <summary>Boss sheets not taken yet.</summary>
        public int SheetsLeft { get; }

        /// <summary>Boss sheets at the start: 9, or 11 with lamp oil (R-026).</summary>
        public int SheetsTotal { get; }

        /// <summary>The 4 demanded models (<see cref="BossRules.DemandList"/>), cycled. Read-only.</summary>
        public IReadOnlyList<string> Demands { get; }

        /// <summary>0..3, index of the current demand.</summary>
        public int DemandIndex { get; }

        /// <summary>Phase 1: Demands[DemandIndex]; phase 2: null (the shadow is gone).</summary>
        public string CurrentDemandId => Phase == BossPhase.Demands ? Demands[DemandIndex] : null;

        /// <summary>Phase-1 hits.</summary>
        public int Hits { get; }

        /// <summary>Boss sheets taken (TakeSheet count).</summary>
        public int SheetsUsed { get; }

        /// <summary>Lamps gone out.</summary>
        public int LampsLost { get; }

        /// <summary>The dragon's grade when won (★2/★3), otherwise None.</summary>
        public Grade DragonGrade { get; }

        public bool Won { get; }

        /// <summary>All lamps out, or no boss sheet left with an empty table (R-025 loss check).</summary>
        public bool Lost { get; }

        public bool IsOver => Won || Lost;
    }
}
