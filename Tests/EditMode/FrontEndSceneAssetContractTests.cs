using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.SceneManagement;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    /// <summary>Editor-side contracts for committed front-end scene assets.</summary>
    public sealed class FrontEndSceneAssetContractTests
    {
        private const string ControllerPath = "Assets/Game/Scripts/Presentation/FrontEndSceneController.cs";

        [TestCase(FrontEndSceneCatalog.MainMenu)]
        [TestCase(FrontEndSceneCatalog.FranchiseHub)]
        [TestCase(FrontEndSceneCatalog.TeamSelection)]
        [TestCase(FrontEndSceneCatalog.MatchSetup)]
        public void FrontEndSceneHasStableAssetAndControllerReference(string sceneName)
        {
            string scenePath = "Assets/Scenes/" + sceneName + ".unity";
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath), "Missing scene: " + scenePath);
            Assert.IsNotEmpty(AssetDatabase.AssetPathToGUID(scenePath), "Scene .meta GUID was not imported: " + scenePath);
            string controllerGuid = AssetDatabase.AssetPathToGUID(ControllerPath);
            Assert.IsNotEmpty(controllerGuid, "Front-end controller script is missing.");
            string yaml = File.ReadAllText(scenePath);
            StringAssert.Contains("m_Script: {fileID: 11500000, guid: " + controllerGuid, yaml,
                "Scene must reference the real FrontEndSceneController script.");
        }

        [Test]
        public void BuildSettingsRegisterFrontEndThenMatchSceneExactlyOnce()
        {
            var scenes = EditorBuildSettings.scenes;
            string[] expected = { FrontEndSceneCatalog.MainMenu, FrontEndSceneCatalog.FranchiseHub,
                FrontEndSceneCatalog.TeamSelection, FrontEndSceneCatalog.MatchSetup, FrontEndSceneCatalog.MatchBlockout };
            Assert.AreEqual(expected.Length, scenes.Length, "Build Settings must contain four front-end scenes then match.");
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.IsTrue(scenes[i].enabled, expected[i] + " must be enabled.");
                Assert.AreEqual("Assets/Scenes/" + expected[i] + ".unity", scenes[i].path);
                Assert.IsNotEmpty(AssetDatabase.AssetPathToGUID(scenes[i].path), "Unresolvable scene asset GUID.");
            }
        }
    }
}
