using NUnit.Framework;
using SpiritDepths.Core.Json;

namespace SpiritDepths.Tests.Json
{
    public class InternalsVisibleToTests
    {
        /// <summary>
        /// AD-21: Core/AssemblyInfo.cs grants internals to "Core.Tests" (dotnet) and "SpiritDepths.Tests.EditMode" (Unity).
        /// This test calls an internal Core member, so it only compiles when the grant for the running test assembly exists.
        /// </summary>
        [Test]
        public void AD21_TestAssemblySeesCoreInternals()
        {
            JsonValue v = JsonValue.FromNumberText("-12.5e3", "p");
            Assert.AreEqual("-12.5e3", v.NumberText);
            Assert.AreEqual("p", v.Path);
            Assert.IsTrue(JsonValue.IsNumberText("0"));
            Assert.IsFalse(JsonValue.IsNumberText("01"));
            Assert.Throws<System.ArgumentException>(() => JsonValue.FromNumberText("NaN"));
        }
    }
}
