#nullable enable

using Aurora.Editor.Build;
using NUnit.Framework;

namespace Aurora.Tests.EditMode
{
    public class BuildDefinesTests
    {
        [TestCase("AURORA_DEV;A;B", "A;B")]
        [TestCase("A; AURORA_DEV ", "A")]
        [TestCase("AURORA_DEV", "")]
        [TestCase("", "")]
        public void ReleaseBuild_NeverInheritsTheDevTools(string current, string expected)
        {
            Assert.AreEqual(expected, BuildDefines.For(current, devTools: false));
        }

        [Test]
        public void DevBuild_AlwaysHasThem_Once()
        {
            Assert.AreEqual("A;AURORA_DEV", BuildDefines.For("A", devTools: true));
            Assert.AreEqual("A;AURORA_DEV", BuildDefines.For("AURORA_DEV;A", devTools: true));
        }

        [Test]
        public void ExtraDefines_AreAdded_WithoutRepeating()
        {
            Assert.AreEqual("A;STEAM_BUILD", BuildDefines.For("A;STEAM_BUILD;AURORA_DEV", devTools: false, new[] { "STEAM_BUILD" }));
        }
    }
}
