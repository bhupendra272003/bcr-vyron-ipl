using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IPLLegends.Tests
{
    /// <summary>Editor contract for the serialized Main Menu content root.</summary>
    public sealed class MainMenuPrefabContractTests
    {
        private const string PrefabPath = "Assets/Resources/MainMenuCanvasRoot.prefab";
        private const string PresenterPath = "Assets/Game/Scripts/Presentation/FrontEndMainMenuCanvas.cs";

        [Test]
        public void MainMenuTemplateIsAResolvableStretchableRectTransformPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "The Main Menu template must import as a prefab.");
            RectTransform rect = prefab.GetComponent<RectTransform>();
            Assert.IsNotNull(rect, "The prefab root must be a RectTransform.");
            Assert.AreEqual(Vector2.zero, rect.anchorMin);
            Assert.AreEqual(Vector2.one, rect.anchorMax);
            Assert.AreEqual(0, rect.childCount,
                "The template is a content root; live career data and controls remain runtime-owned.");
            Assert.IsNotEmpty(AssetDatabase.AssetPathToGUID(PrefabPath));
        }

        [Test]
        public void MainMenuPresenterLoadsAndInstantiatesTheSerializedTemplateWithFallback()
        {
            Assert.IsTrue(File.Exists(PresenterPath));
            string source = File.ReadAllText(PresenterPath);
            StringAssert.Contains("Resources.Load<GameObject>(\"MainMenuCanvasRoot\")", source);
            StringAssert.Contains("Object.Instantiate(template, parent, false)", source);
            StringAssert.Contains("return Rect(\"Main Menu Content\", parent)", source);
            StringAssert.Contains("CreateMainMenuContent(safe)", source);
        }
    }
}
