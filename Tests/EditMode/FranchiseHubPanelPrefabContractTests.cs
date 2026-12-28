using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IPLLegends.Tests
{
    /// <summary>Editor contract ensuring the Franchise Hub consumes its serialized panel template.</summary>
    public sealed class FranchiseHubPanelPrefabContractTests
    {
        private const string PrefabPath = "Assets/Resources/FranchiseHubPanelTemplate.prefab";
        private const string PresenterPath = "Assets/Game/Scripts/Presentation/FranchiseHubCanvas.cs";

        [Test]
        public void PanelTemplateIsAResolvableLightweightRectTransformPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "The reusable Franchise Hub panel prefab must import.");
            Assert.IsNotNull(prefab.GetComponent<RectTransform>(),
                "The panel template must be a UI RectTransform root.");
            Assert.AreEqual(0, prefab.transform.childCount,
                "The template is intentionally content-free; each screen supplies real saved data at runtime.");
            Assert.IsNotEmpty(AssetDatabase.AssetPathToGUID(PrefabPath),
                "The prefab must have stable Unity metadata.");
        }

        [Test]
        public void FranchiseHubPresenterInstantiatesTemplateForBothPrimaryCards()
        {
            Assert.IsTrue(File.Exists(PresenterPath));
            string source = File.ReadAllText(PresenterPath);
            StringAssert.Contains("Resources.Load<GameObject>(\"FranchiseHubPanelTemplate\")", source);
            StringAssert.Contains("CreatePanel(\"Create Franchise Card\", parent)", source);
            StringAssert.Contains("CreatePanel(\"Saved Careers Card\", parent)", source);
        }
    }
}
