using System.Linq;
using NUnit.Framework;

namespace Endalor.Core.Tests
{
    public sealed class CoreAssemblyTests
    {
        [Test]
        public void CoreAssembly_DoesNotReferenceUnityEngine()
        {
            var references = typeof(CoreAssemblyMarker).Assembly
                .GetReferencedAssemblies()
                .Select(name => name.Name)
                .ToArray();

            Assert.That(references, Has.None.StartsWith("UnityEngine"));
            Assert.That(references, Has.None.StartsWith("UnityEditor"));
        }
    }
}
