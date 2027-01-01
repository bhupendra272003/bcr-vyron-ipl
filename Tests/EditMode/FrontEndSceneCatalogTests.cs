using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FrontEndSceneCatalogTests
    {
        [Test]
        public void CatalogContainsFourFrontEndScenesInNavigationOrder()
        {
            Assert.AreEqual(4, FrontEndSceneCatalog.FrontEndScenes.Count);
            Assert.AreEqual("IPLLegends_MainMenu", FrontEndSceneCatalog.FrontEndScenes[0]);
            Assert.AreEqual("IPLLegends_FranchiseHub", FrontEndSceneCatalog.FrontEndScenes[1]);
            Assert.AreEqual("IPLLegends_TeamSelection", FrontEndSceneCatalog.FrontEndScenes[2]);
            Assert.AreEqual("IPLLegends_MatchSetup", FrontEndSceneCatalog.FrontEndScenes[3]);
        }

        [Test]
        public void MatchBlockoutIsNotPartOfFrontEndRebuildSet()
        {
            Assert.IsFalse(FrontEndSceneCatalog.IsFrontEndScene(FrontEndSceneCatalog.MatchBlockout));
            Assert.IsTrue(FrontEndSceneCatalog.IsFrontEndScene(FrontEndSceneCatalog.MainMenu));
            Assert.IsTrue(FrontEndSceneCatalog.IsFrontEndScene(FrontEndSceneCatalog.FranchiseHub));
            Assert.IsTrue(FrontEndSceneCatalog.IsFrontEndScene(FrontEndSceneCatalog.TeamSelection));
            Assert.IsTrue(FrontEndSceneCatalog.IsFrontEndScene(FrontEndSceneCatalog.MatchSetup));
        }
    }
}
