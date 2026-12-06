#if !UNITY_5_3_OR_NEWER
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Items
{
    /// <summary>
    /// [Sim] F-015 AC-07 (AD-22): dotnet only, run with <c>dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim</c>.
    /// 5,000 real kills (hero basic attack on an HP-1 clodpup, seeds 1..5000, the drop roll left to the Progress stream) drop in
    /// 8~12 % of the cases; summon and boss kills drop nothing. The light version is DropAndLampTests.F015_AC07_Light.
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public class DropSimTests
    {
        private const int Kills = 5000;

        [Test]
        public void F015_AC07_DropRateOverFiveThousandKillsAndNoneFromSummonsOrBosses()
        {
            RuleSet rules = RuleSetFactory.CreateDefault();
            int drops = 0;
            for (int i = 0; i < Kills; i++) drops += KillOnce(rules, (uint)(i + 1), "clodpup", false);
            Assert.That(drops, Is.InRange(Kills * 8 / 100, Kills * 12 / 100), drops + " drops in " + Kills + " kills");

            int special = 0;
            for (int i = 0; i < Kills / 10; i++)
            {
                special += KillOnce(rules, (uint)(i + 1), "clodpup", true);
                special += KillOnce(rules, (uint)(i + 1), "moundmother", false);
            }
            Assert.AreEqual(0, special, "summons and bosses never drop");
        }

        /// <summary>One basic-attack kill (hit d100 1, V 100); the drop roll is not forced. Returns the number of Loot drops.</summary>
        private static int KillOnce(RuleSet rules, uint seed, string species, bool summon)
        {
            var b = new ScenarioBuilder(Db, rules).Room(3, 1).Seed(seed).Roll(1, 100);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put(species, 1, Side.Wild, 2, 1).Hp(1).Ai(WildAiState.Hunting);
            if (summon) wild.Summon();
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(1, Of<CreatureFaintedEvent>(r.Events).Count, species + " seed " + seed);
            return Of<ItemPlacedEvent>(r.Events).FindAll(e => e.Reason == PlaceReason.Loot).Count;
        }
    }
}
#endif
