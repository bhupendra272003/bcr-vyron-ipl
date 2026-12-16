using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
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
            MatchCollection controllerReferences = Regex.Matches(yaml,
                "m_Script: \\{fileID: 11500000, guid: " + Regex.Escape(controllerGuid));
            Assert.AreEqual(1, controllerReferences.Count,
                "Scene must contain exactly one real FrontEndSceneController component.");
        }

        [Test]
        public void OfficialBcrLogoIsImportedFromRuntimeResources()
        {
            const string logoPath = "Assets/Resources/BCRGroupLogo.png";
            Assert.IsTrue(File.Exists(logoPath), "Official BCR GROUP logo file is missing.");
            Assert.IsNotEmpty(AssetDatabase.AssetPathToGUID(logoPath),
                "Official BCR GROUP logo .meta GUID was not imported.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(logoPath),
                "Official BCR GROUP logo must import as a Texture2D.");
            Assert.AreEqual("BCRGroupLogo", System.IO.Path.GetFileNameWithoutExtension(logoPath),
                "Resources.Load<Texture2D>(\"BCRGroupLogo\") depends on this exact asset name.");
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
                string assetGuid = AssetDatabase.AssetPathToGUID(scenes[i].path);
                Assert.IsNotEmpty(assetGuid, "Unresolvable scene asset GUID.");
                Assert.AreEqual(assetGuid, scenes[i].guid,
                    expected[i] + " Build Settings GUID must match the imported scene .meta GUID.");
            }
        }
    }
}
