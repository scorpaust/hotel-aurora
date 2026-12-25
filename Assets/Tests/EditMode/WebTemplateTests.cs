#nullable enable

using System.IO;
using NUnit.Framework;
using UnityEditor;

namespace Aurora.Tests.EditMode
{
    public class WebTemplateTests
    {
        [Test]
        public void ThePage_HidesChrome_SoMusicStartsAtOnce_BeforeTheGameLoads()
        {
            var page = File.ReadAllText("Assets/WebGLTemplates/AuroraMinimal/index.html");

            var hidden = page.IndexOf("defineProperty(window, \"chrome\", { value: undefined, writable: false, configurable: false }", System.StringComparison.Ordinal);
            Assert.Greater(hidden, 0);
            Assert.Less(hidden, page.IndexOf("createUnityInstance", System.StringComparison.Ordinal));
        }

        [Test]
        public void OnTheWeb_OnlyShortAmbiences_AreDecodedWhole()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio/Music", "Assets/_Project/Audio/Ambience" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var expected = path.Contains("/Ambience/") ? UnityEngine.AudioClipLoadType.DecompressOnLoad : UnityEngine.AudioClipLoadType.CompressedInMemory;
                Assert.AreEqual(expected, ((AudioImporter)AssetImporter.GetAtPath(path)).defaultSampleSettings.loadType, path);
            }
        }
    }
}
