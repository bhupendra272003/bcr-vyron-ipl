using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IPLLegends.Tests.EditMode
{
    public sealed class FrontEndSceneCanvasHostContractTests
    {
        private static readonly string[] SceneFiles =
        {
            "IPLLegends_MainMenu.unity",
            "IPLLegends_FranchiseHub.unity",
            "IPLLegends_TeamSelection.unity",
            "IPLLegends_MatchSetup.unity"
        };

        private const string CanvasHostGuid = "c1d2e3f405164a7b8c9d0e1f2a3b4c5d";
        private const string EventSystemHostGuid = "d2e3f405164a7b8c9d0e1f2a3b4c5d6e";

        [TestCase("IPLLegends_MainMenu.unity")]
        [TestCase("IPLLegends_FranchiseHub.unity")]
        [TestCase("IPLLegends_TeamSelection.unity")]
        [TestCase("IPLLegends_MatchSetup.unity")]
        public void FrontEndSceneSerializesCanvasAndEventSystemHosts(string sceneFile)
        {
            string assetPath = "Assets/Scenes/" + sceneFile;
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(assetPath), assetPath);

            string yaml = File.ReadAllText(Path.GetFullPath(assetPath));
            Assert.AreEqual(1, Count(yaml, "m_Name: FrontEndCanvasHost"), "Canvas host count: " + sceneFile);
            Assert.AreEqual(1, Count(yaml, "m_Name: FrontEndEventSystemHost"), "EventSystem host count: " + sceneFile);
            StringAssert.Contains("guid: " + CanvasHostGuid, yaml);
            StringAssert.Contains("guid: " + EventSystemHostGuid, yaml);
            StringAssert.Contains("--- !u!223 &6002", yaml);
            StringAssert.Contains("m_Roots:", yaml);
            StringAssert.Contains("- {fileID: 6001}", yaml);
            StringAssert.Contains("- {fileID: 7001}", yaml);
        }

        [Test]
        public void FourFrontEndScenesAreCoveredByTheContract()
        {
            Assert.AreEqual(4, SceneFiles.Length);
            foreach (string sceneFile in SceneFiles)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/" + sceneFile));
        }

        private static int Count(string source, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = source.IndexOf(value, index, System.StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }
    }
}
