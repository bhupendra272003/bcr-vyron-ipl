using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    /// <summary>Ensures front-end scene controllers are explicit, dedicated scene roots.</summary>
    public sealed class FrontEndSceneControllerHierarchyTests
    {
        private const string ControllerGuid = "b4d1a2c3e4f547f8a9b0c1d2e3f40516";

        [TestCase(FrontEndSceneCatalog.MainMenu)]
        [TestCase(FrontEndSceneCatalog.FranchiseHub)]
        [TestCase(FrontEndSceneCatalog.TeamSelection)]
        [TestCase(FrontEndSceneCatalog.MatchSetup)]
        public void ControllerIsOneDedicatedRootNotAttachedToStadiumGround(string sceneName)
        {
            string path = "Assets/Scenes/" + sceneName + ".unity";
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(path), "Missing scene " + path);
            string yaml = File.ReadAllText(path);
            MatchCollection references = Regex.Matches(yaml,
                @"m_Script: \{fileID: 11500000, guid: " + Regex.Escape(ControllerGuid) + @", type: 3\}");
            Assert.AreEqual(1, references.Count, "Exactly one serialized front-end controller is required.");

            StringAssert.Contains("m_Name: FrontEndSceneController", yaml);
            StringAssert.Contains("--- !u!114 &5002\nMonoBehaviour:", yaml);
            StringAssert.Contains("m_GameObject: {fileID: 5000}", yaml);
            StringAssert.Contains("  - {fileID: 5001}\n", yaml);
            StringAssert.DoesNotContain("  - component: {fileID: 3005}\n", yaml,
                "The controller must not remain attached to StadiumGround_Blockout.");
        }
    }
}
