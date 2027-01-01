using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FrontEndContinueNavigationTests
    {
        [Test]
        public void ContinueOpensTeamSelectionWhenALocalCareerExists()
        {
            Assert.AreEqual(FrontEndSceneCatalog.TeamSelection,
                FrontEndSceneCatalog.GetContinueCareerTarget(true));
        }

        [Test]
        public void ContinueOpensFranchiseHubWhenNoLocalCareerExists()
        {
            Assert.AreEqual(FrontEndSceneCatalog.FranchiseHub,
                FrontEndSceneCatalog.GetContinueCareerTarget(false));
        }
        [TestCase(FrontEndSceneCatalog.FranchiseHub, false, FrontEndSceneCatalog.MainMenu)]
        [TestCase(FrontEndSceneCatalog.TeamSelection, false, FrontEndSceneCatalog.FranchiseHub)]
        [TestCase(FrontEndSceneCatalog.MatchSetup, false, FrontEndSceneCatalog.TeamSelection)]
        [TestCase(FrontEndSceneCatalog.MatchBlockout, false, FrontEndSceneCatalog.MatchSetup)]
        public void AndroidBackReturnsToPreviousFrontEndScene(string current, bool registrationOpen, string expected)
        {
            Assert.AreEqual(expected, FrontEndBackNavigationPolicy.GetTarget(current, registrationOpen));
        }

        [Test]
        public void AndroidBackClosesRegistrationWithoutLeavingTeamSelection()
        {
            Assert.IsNull(FrontEndBackNavigationPolicy.GetTarget(FrontEndSceneCatalog.TeamSelection, true));
        }

        [Test]
        public void AndroidBackDoesNotNavigateAwayFromMainMenu()
        {
            Assert.IsNull(FrontEndBackNavigationPolicy.GetTarget(FrontEndSceneCatalog.MainMenu, false));
        }
    }
}