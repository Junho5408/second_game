#if !UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using NUnit.Framework;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>
    /// [Sim] part of the SPIRITDEPTHS-033 equivalence guard (AD-44), moved out of <see cref="AiStepEquivalenceTests"/> by
    /// SPIRITDEPTHS-037 (review 033 W-3, CODING_CONVENTION §2 / AD-22: a [Sim] test lives in a whole-file
    /// <c>#if !UNITY_5_3_OR_NEWER</c> <c>*SimTests.cs</c>). Same world, same run, same golden checksums (recorded before the
    /// optimisation, commit c59a1cd) — see <see cref="AiStepEquivalenceTests"/> for what is hashed and when to re-baseline.
    /// Run with <c>dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim</c>.
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class AiStepEquivalenceSimTests
    {
        // Sim guard (dotnet only, AD-13): seeds 1..20, 2000 steps, both configurations.
        private static ulong[,] SimAwake => new ulong[,]
        {
            { 0xF770BF9AD19357E0UL, 0x782DBB859C2FFA37UL }, // seed 1
            { 0xC1132A988CF81F83UL, 0x23EFF6F143A2C360UL }, // seed 2
            { 0x5112083E5FBEB0EFUL, 0x62951E48914C1D51UL }, // seed 3
            { 0x5ABCBE480F5B9126UL, 0xEA8DAF2B9CA3AA03UL }, // seed 4
            { 0xB520FF548E145998UL, 0x5CC63CC872343989UL }, // seed 5
            { 0xD9A78BBCAD8CC6B4UL, 0x4DD7A12FC53BCD75UL }, // seed 6
            { 0x18BB30F48380AF10UL, 0xBA175769C65D1E86UL }, // seed 7
            { 0x31B211CBB79E5362UL, 0xA71E2E0754B175ABUL }, // seed 8
            { 0xDDAC77F45343121BUL, 0x1617021F7FF113ECUL }, // seed 9
            { 0x36DFD7CA495D6913UL, 0x902B20A58030425FUL }, // seed 10
            { 0x88A4A64A5764EBBAUL, 0x8BA66C90982764BFUL }, // seed 11
            { 0x1E25EF79F4BE9232UL, 0xDA28DA0079EC24D6UL }, // seed 12
            { 0xBBBC744871B55F6DUL, 0x2A7CCC9EAE38FB4DUL }, // seed 13
            { 0x2727E68D56BE3488UL, 0xDB1FF587E271BB2AUL }, // seed 14
            { 0x2C03D783FC8DBEB5UL, 0xEBFE4EC3264A2985UL }, // seed 15
            { 0xFB7150EFB2FE796AUL, 0x0D7CFB2AB10F1B70UL }, // seed 16
            { 0xA18B8B1F71E8A416UL, 0x47BB9217BF7E540FUL }, // seed 17
            { 0xD0C13020756CF730UL, 0x660A87546964B151UL }, // seed 18
            { 0xC34228F5D0C66E5EUL, 0x3525E500998B871EUL }, // seed 19
            { 0x8E07DD799FC71B80UL, 0x9F15EE8F4705AD82UL }, // seed 20
        };

        // Mixed rows re-baselined by SPIRITDEPTHS-045 for the SPIRITDEPTHS-044 content (sparknut HP/DEF 24/5, wakePct 10 — inputs
        // listed in AiStepEquivalenceTests' re-baseline rule); seeds 1–5, 8, 11, 14, 17 changed. Before re-baselining, the
        // current code was run on the pre-044 content (git 45f507b~1) and reproduced every original golden value of both
        // tables (pre-optimisation, commit c59a1cd), so the new values carry the same equivalence.
        private static ulong[,] SimMixed => new ulong[,]
        {
            { 0x90323DEF0883DB8FUL, 0x729AD81FE48BCA4FUL }, // seed 1
            { 0x905C47E0498A10EFUL, 0x042A9B7B896F5C46UL }, // seed 2
            { 0xB0DBDC8F566CE049UL, 0x3DB48B5B0FDA28CBUL }, // seed 3
            { 0x3B609C2B0F9A6DE7UL, 0x9C9E301F3C6A139AUL }, // seed 4
            { 0xD8EEAC43DA55EF13UL, 0x87A9179192014938UL }, // seed 5
            { 0xEB967E1516F54D7BUL, 0x2E5E0485F9EAD043UL }, // seed 6
            { 0xA285A84FA38D7420UL, 0xB1112121F8E7C15FUL }, // seed 7
            { 0xF332F03BA7C7E083UL, 0xCB61D0EAC0EDFEDDUL }, // seed 8
            { 0x10F7813FD2EE70ACUL, 0xA0A8E3743FF1CA7CUL }, // seed 9
            { 0x80524F487A35C400UL, 0xE6D2631F31A38B88UL }, // seed 10
            { 0x83280110E908AC02UL, 0xE338E2F46C622937UL }, // seed 11
            { 0x6A4F05423A801C84UL, 0xE16E3A4117E002A1UL }, // seed 12
            { 0x44173624CC132C3BUL, 0x4A1AF26E77E9A9F8UL }, // seed 13
            { 0x5B50EFBE75770CECUL, 0x43A627722BE55C97UL }, // seed 14
            { 0x594E8136162A4051UL, 0xFE00CC656A1BE892UL }, // seed 15
            { 0x653490C8A0A41B32UL, 0x53B477AABECAA307UL }, // seed 16
            { 0x50671D77BFC813B7UL, 0xCE5BBB62558FEEAEUL }, // seed 17
            { 0x5BA5D6F6C597A2A8UL, 0x1C03DABA4B1B2F1BUL }, // seed 18
            { 0xB7EAEA7C7EAC3512UL, 0xCED64DADFF0BA94DUL }, // seed 19
            { 0x556120A54DAA0BF5UL, 0x0A1D37D528B68023UL }, // seed 20
        };

        [Test]
        public void Sim_TwentySeeds_2000Steps_AwakeAndMixed_MatchPreOptimisationChecksums()
        {
            var fails = new List<string>();
            AiStepEquivalenceTests.Check(SimAwake, false, 2000, fails);
            AiStepEquivalenceTests.Check(SimMixed, true, 2000, fails);
            Assert.IsEmpty(fails, string.Join("\n", fails));
        }
    }
}
#endif
