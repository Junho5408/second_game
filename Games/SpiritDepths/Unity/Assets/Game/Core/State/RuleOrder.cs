namespace SpiritDepths.Core.State
{
    /// <summary>Order constants of the ordered RuleSet lists (IC-08). Lower runs first.</summary>
    public static class RuleOrder
    {
        // ---- TimePhases (R-002 ① (a)~(d)) ----
        public const int StatusTicks = 100;   // P05
        public const int Regen = 200;         // P09
        public const int Light = 300;         // P09
        public const int Respawn = 400;       // P07
        public const int FocusCount = 450;    // P06 (focus target unseen count — no effect on rule order)

        // ---- StatSources (R-005 stages 4~7) ----
        public const int Knot = 400;          // P09
        public const int Terrain = 500;       // P03 TerrainStatSource
        public const int StatusAdd = 600;     // P05
        public const int StatusMul = 700;     // P05
        public const int BossPhaseMul = 710;  // P10

        // ---- MovementListeners ----
        public const int Trap = 100;          // P09
        public const int Shrine = 200;        // P09
        public const int ManualDiscovery = 300; // P09

        // ---- DamageListeners ----
        public const int StatusOnDamage = 100; // P05
        public const int AiOnDamage = 200;     // P06
        public const int BossPhase = 300;      // P10

        // ---- KillRewards ----
        public const int Exp = 100;           // P08
        public const int Drop = 200;          // P09
    }
}
