using System.Runtime.CompilerServices;

// AD-21 (CODING_CONVENTION §1.4): only these two test assemblies may use Core's internal
// construction/mutation API (IC-07). PlayMode tests and Runtime have no internal access.
[assembly: InternalsVisibleTo("Core.Tests")]
[assembly: InternalsVisibleTo("SpiritDepths.Tests.EditMode")]
