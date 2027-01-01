using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Persistence;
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

        [Test]
        public void ContinueUsesFirstUsableSavedCareerAndSkipsMalformedEntries()
        {
            var careers = new List<CareerSave>
            {
                null,
                new CareerSave { careerId = "" },
                new CareerSave { careerId = "career-actual-2" },
                new CareerSave { careerId = "career-actual-3" }
            };
            Assert.AreEqual("career-actual-2", FrontEndMainMenuPolicy.GetFirstSavedCareerId(careers));
        }

        [Test]
        public void ContinueReturnsNoCareerForNullOrEmptyCollection()
        {
            Assert.IsNull(FrontEndMainMenuPolicy.GetFirstSavedCareerId(null));
            Assert.IsNull(FrontEndMainMenuPolicy.GetFirstSavedCareerId(new List<CareerSave>()));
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
