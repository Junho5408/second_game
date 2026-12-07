using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>
    /// SPIRITDEPTHS-047 item (5), AD-66 / review 041 W-5: the AI's hp% (R-015 definition, used by the R-016 step 2 heal and the
    /// R-018 wild self heal) is computed in long and capped at int.MaxValue, like <c>Targeting.HpPct</c> and the recruit rules.
    /// An edited save may hold HP up to <c>World.HpLimit</c> (2^30) far above the maximum; before the cap the int cast wrapped to
    /// a negative hp% and the wild healed itself at "full" HP.
    /// </summary>
    public sealed class AiHpPctTests
    {
        /// <summary>A wild 흙강아지 with max HP 16 and the heal move spring_mend at <paramref name="hp"/> HP.</summary>
        private static Creature HealerWild(int hp, out GameSession s)
        {
            var b = AiFixtures.Builder();
            b.Room(5, 3);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 2).Stats(16, null, null, null).Moves("spring_mend").Ai(WildAiState.Hunting);
            s = b.Build();
            Creature c = AiFixtures.C(s, wild);
            // AD-21: an HP above the maximum (an edited save, up to World.HpLimit) cannot be built with the public API.
            c.Hp = hp;
            return c;
        }

        [TestCase(0, 0)]
        [TestCase(1, 6)]
        [TestCase(8, 50)]
        [TestCase(16, 100)]
        [TestCase(32, 200)]
        public void AD66_HpPctIsTheIntFormulaForOrdinaryValues(int hp, int pct)
        {
            Creature c = HealerWild(hp, out _);
            Assert.AreEqual(16, c.MaxHp, "premise");

            Assert.AreEqual(pct, AiActions.HpPct(c));
        }

        [Test]
        public void AD66_HpPctIsCappedAtIntMaxValue()
        {
            Creature c = HealerWild(World.HpLimit, out _);
            Assert.AreEqual(1 << 30, World.HpLimit, "premise: the engine hp limit");
            Assert.Greater((long)c.Hp * 100 / c.MaxHp, (long)int.MaxValue, "premise: the long value does not fit an int");

            Assert.AreEqual(int.MaxValue, AiActions.HpPct(c));
        }

        /// <summary>R-018: the wild heals itself at hp% ≤ allyHealHpPct (40) — never with an edited HP far above its maximum.</summary>
        [Test]
        public void AD66_AWildWithAnEditedHugeHpDoesNotHealItself()
        {
            Creature low = HealerWild(4, out GameSession s1);
            Assert.IsTrue(AiActions.TryHealSelf(s1.World, low), "control: 25% → the wild heals itself");

            Creature huge = HealerWild(World.HpLimit, out GameSession s2);
            string before = s2.Fingerprint();

            Assert.IsFalse(AiActions.TryHealSelf(s2.World, huge));
            Assert.AreEqual(before, s2.Fingerprint(), "no move was used");
        }
    }
}
