using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// Builds the <see cref="RuleSet"/> (IC-08, ARCHITECTURE §3.2). Every later module implements one partial method below in
    /// its own folder's install file (namespace SpiritDepths.Core.Session, first line <c>r.MarkInstalled("&lt;module&gt;")</c>,
    /// CODING_CONVENTION §1.3). A partial without an implementation compiles to nothing, so the install markers make a missing
    /// install visible (AD-23). Tests must not assert install results (Null slots, the full InstalledModules list) — IC-08.
    /// </summary>
    public static partial class RuleSetFactory
    {
        /// <summary>CreateBare → session install (Move/Wait/Rest/Descend/Travel/Approach handlers, FallbackFloorBuilder, terrain stat
        /// source, marker "session") → every module install in the order below → Freeze.</summary>
        public static RuleSet CreateDefault()
        {
            RuleSet r = RuleSet.CreateBare();
            InstallSession(r);
            InstallCombat(r);
            InstallStatus(r);
            InstallMoves(r);
            InstallAi(r);
            InstallGen(r);
            InstallGrowth(r);
            InstallRecruit(r);
            InstallInventory(r);
            InstallItems(r);
            InstallSurvival(r);
            InstallTraps(r);
            InstallBoss(r);
            r.Freeze();
            return r;
        }

        /// <summary>
        /// Tests (review 002 N-03, AD-31): CreateBare → session install only, NOT frozen. The test adds fakes (growth slot,
        /// listeners, brains, phases, handlers), calls <see cref="RuleSet.Freeze"/> and passes it on.
        /// </summary>
        public static RuleSet CreateSessionOnly()
        {
            RuleSet r = RuleSet.CreateBare();
            InstallSession(r);
            return r;
        }

        private static void InstallSession(RuleSet r)
        {
            r.MarkInstalled("session");
            r.CommandHandlers[CommandKind.Move] = new MoveHandler();
            r.CommandHandlers[CommandKind.Wait] = new WaitHandler();
            r.CommandHandlers[CommandKind.Rest] = new RestHandler();
            r.CommandHandlers[CommandKind.Descend] = new DescendHandler();
            r.CommandHandlers[CommandKind.Travel] = new TravelHandler();
            r.CommandHandlers[CommandKind.Approach] = new ApproachHandler();   // SPIRITDEPTHS-059 (IC-19c 3)
            r.Floors = new FallbackFloorBuilder();
            r.StatSources.Add(new TerrainStatSource());
        }

        static partial void InstallCombat(RuleSet r);     // P05  Core/Rules/Combat/CombatInstall.cs
        static partial void InstallStatus(RuleSet r);     // P05  Core/Rules/Status/StatusInstall.cs
        static partial void InstallMoves(RuleSet r);      // P05  Core/Rules/Moves/MovesInstall.cs
        static partial void InstallAi(RuleSet r);         // P06  Core/Ai/AiInstall.cs
        static partial void InstallGen(RuleSet r);        // P07  Core/Gen/GenInstall.cs
        static partial void InstallGrowth(RuleSet r);     // P08  Core/Rules/Growth/GrowthInstall.cs
        static partial void InstallRecruit(RuleSet r);    // P08  Core/Rules/Recruit/RecruitInstall.cs
        static partial void InstallInventory(RuleSet r);  // P08  Core/Rules/Inventory/InventoryInstall.cs
        static partial void InstallItems(RuleSet r);      // P09  Core/Rules/Items/ItemsInstall.cs
        static partial void InstallSurvival(RuleSet r);   // P09  Core/Rules/Survival/SurvivalInstall.cs
        static partial void InstallTraps(RuleSet r);      // P09  Core/Rules/Traps/TrapsInstall.cs
        static partial void InstallBoss(RuleSet r);       // P10  Core/Rules/Boss/BossInstall.cs
    }
}
