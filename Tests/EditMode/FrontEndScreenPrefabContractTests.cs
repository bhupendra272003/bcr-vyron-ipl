using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IPLLegends.Tests.EditMode
{
    public sealed class FrontEndScreenPrefabContractTests
    {
        [TestCase("Assets/Resources/TeamSelectionCanvasRoot.prefab")]
        [TestCase("Assets/Resources/MatchSetupCanvasRoot.prefab")]
        public void ScreenRootPrefab_HasStretchAnchoredRectTransform(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, "Expected serialized screen-root prefab at " + path);
            RectTransform rect = prefab.GetComponent<RectTransform>();
            Assert.That(rect, Is.Not.Null);
            Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(rect.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(rect.sizeDelta, Is.EqualTo(Vector2.zero));
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.Not.Empty);
        }

        [Test]
        public void TeamSelectionAndMatchSetupPresenters_LoadTheirSerializedRoots()
        {
            string team = System.IO.File.ReadAllText("Assets/Game/Scripts/Presentation/FrontEndTeamSelectionCanvas.cs");
            string setup = System.IO.File.ReadAllText("Assets/Game/Scripts/Presentation/FrontEndMatchSetupCanvas.cs");
            StringAssert.Contains("Resources.Load<GameObject>(resourceKey)", team);
            StringAssert.Contains("TeamSelectionCanvasRoot", team);
            StringAssert.Contains("MatchSetupCanvasRoot", setup);
            StringAssert.Contains("CreateScreenRoot", team);
            StringAssert.Contains("CreateScreenRoot", setup);
        }
    }
}
