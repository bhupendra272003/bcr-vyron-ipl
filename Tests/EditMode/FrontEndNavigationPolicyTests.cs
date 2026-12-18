using System;
using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    /// <summary>Regression coverage for offline front-end scene routing and match format policy.</summary>
    public sealed class FrontEndNavigationPolicyTests
    {
        [Test]
        public void ContinueTargetUsesHubWithoutSavesAndTeamSelectionWithSaves()
        {
            Assert.AreEqual(FrontEndSceneCatalog.FranchiseHub,
                FrontEndSceneCatalog.GetContinueCareerTarget(false));
            Assert.AreEqual(FrontEndSceneCatalog.TeamSelection,
                FrontEndSceneCatalog.GetContinueCareerTarget(true));
        }

        [Test]
        public void CatalogContainsOnlyTheFourFrontEndScenes()
        {
            Assert.AreEqual(4, FrontEndSceneCatalog.FrontEndScenes.Count);
            Assert.IsTrue(FrontEndSceneCatalog.IsFrontEndScene(FrontEndSceneCatalog.MainMenu));
            Assert.IsTrue(FrontEndSceneCatalog.IsFrontEndScene(FrontEndSceneCatalog.FranchiseHub));
            Assert.IsTrue(FrontEndSceneCatalog.IsFrontEndScene(FrontEndSceneCatalog.TeamSelection));
            Assert.IsTrue(FrontEndSceneCatalog.IsFrontEndScene(FrontEndSceneCatalog.MatchSetup));
            Assert.IsFalse(FrontEndSceneCatalog.IsFrontEndScene(FrontEndSceneCatalog.MatchBlockout));
        }

        [TestCase(FrontEndSceneCatalog.FranchiseHub, false, FrontEndSceneCatalog.MainMenu)]
        [TestCase(FrontEndSceneCatalog.TeamSelection, false, FrontEndSceneCatalog.FranchiseHub)]
        [TestCase(FrontEndSceneCatalog.MatchSetup, false, FrontEndSceneCatalog.TeamSelection)]
        [TestCase(FrontEndSceneCatalog.MatchBlockout, false, FrontEndSceneCatalog.MatchSetup)]
        [TestCase(FrontEndSceneCatalog.TeamSelection, true, null)]
        [TestCase(FrontEndSceneCatalog.MainMenu, false, null)]
        public void AndroidBackRoutesToExpectedPreviousScreen(
            string currentScene, bool registrationOpen, string expected)
        {
            Assert.AreEqual(expected,
                FrontEndBackNavigationPolicy.GetTarget(currentScene, registrationOpen));
        }

        [TestCase(5, 1)]
        [TestCase(10, 2)]
        [TestCase(20, 4)]
        public void MatchFormatsUseSharedBowlingQuota(int overs, int expectedQuota)
        {
            MatchRuleset rules = FrontEndMatchSetupPolicy.CreateRuleset(overs);
            Assert.AreEqual(overs, rules.inningsOvers);
            Assert.AreEqual(expectedQuota, rules.maxOversPerBowler);
        }

        [Test]
        public void UnsupportedMatchFormatIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => FrontEndMatchSetupPolicy.CreateRuleset(8));
        }
    }
}