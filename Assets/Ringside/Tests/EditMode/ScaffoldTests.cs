using System.Linq;
using NUnit.Framework;

namespace Ringside.Tests
{
    /// <summary>Milestone 0 smoke tests. Run in Unity Test Runner (EditMode) or `dotnet test Tools/Ringside.Headless.sln`.</summary>
    public class ScaffoldTests
    {
        [Test]
        public void CoreAssembly_Loads()
        {
            Assert.That(Balance.Version, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void CoreAssembly_HasNoUnityEngineReference()
        {
            // Design constraint 6 + 9: sim, career and world code never touch UnityEngine.
            var refs = typeof(Balance).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
            Assert.That(refs.Any(n => n.StartsWith("UnityEngine") || n.StartsWith("UnityEditor")), Is.False,
                "Ringside.Core must stay pure C#. Referenced: " + string.Join(", ", refs));
        }
    }
}
