using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FrontEndMainMenuPolicyTests
    {
        [Test]
        public void ContinueRoutesToFranchiseHubWhenNoCareerIsSaved()
        {
            Assert.AreEqual(FrontEndSceneCatalog.FranchiseHub,
                FrontEndMainMenuPolicy.GetContinueCareerTarget(0));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void ContinueRoutesToTeamSelectionWhenCareersExist(int savedCareerCount)
        {
            Assert.AreEqual(FrontEndSceneCatalog.TeamSelection,
                FrontEndMainMenuPolicy.GetContinueCareerTarget(savedCareerCount));
        }
    }
}
