using System;
using System.Linq;
using NUnit.Framework;
using IPLLegends.Application;

namespace IPLLegends.Tests
{
    public sealed class FixedFranchiseCatalogTests
    {
        [Test]
        public void ExposesExactlyTheTenApprovedFranchises()
        {
            var teams = FixedFranchiseCatalog.GetAll();
            CollectionAssert.AreEqual(
                new[] { "RR", "MI", "CSK", "RCB", "SRH", "DC", "GT", "AG", "PBKS", "KKR" },
                teams.Select(x => x.shortName).ToArray());
            Assert.AreEqual(10, teams.Select(x => x.franchiseName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.IsFalse(teams.Any(x => x.shortName == "LSG" || x.franchiseName == "Rajasthan Royals"));
        }

        [Test]
        public void RajputanaRoyalsUsesUdaipurAndBcrBranding()
        {
            var rr = FixedFranchiseCatalog.GetByShortName("rr");
            Assert.NotNull(rr);
            Assert.AreEqual("Rajputana Royals", rr.franchiseName);
            Assert.AreEqual("Udaipur", rr.city);
            Assert.AreEqual("C&R Group", rr.ownerName);
            Assert.AreEqual("bcr-cricket-stadium", rr.homeGroundId);
            Assert.AreEqual("BCR Cricket Stadium", rr.homeGroundName);
        }

        [Test]
        public void CreatesExactlyNineAiOpponentsAndExcludesSelectedFranchise()
        {
            var opponents = FixedFranchiseCatalog.CreateAiOpponents("RR");
            Assert.AreEqual(9, opponents.Count);
            Assert.IsFalse(opponents.Any(x => x.shortName == "RR"));
            Assert.AreEqual(9, opponents.Select(x => x.shortName).Distinct(StringComparer.Ordinal).Count());
        }

        [Test]
        public void RejectsUnknownSelectedFranchise()
        {
            Assert.Throws<ArgumentException>(() => FixedFranchiseCatalog.CreateAiOpponents("LSG"));
            Assert.IsNull(FixedFranchiseCatalog.GetByShortName("unknown"));
            Assert.IsNull(FixedFranchiseCatalog.GetByShortName(null));
        }

        [Test]
        public void ReturnedBrandingObjectsDoNotMutateTheCatalog()
        {
            var first = FixedFranchiseCatalog.GetByShortName("MI");
            first.franchiseName = "Changed";
            first.homeGroundIds.Clear();
            var second = FixedFranchiseCatalog.GetByShortName("MI");
            Assert.AreEqual("Mumbai Indians", second.franchiseName);
            CollectionAssert.AreEqual(new[] { "wankhede" }, second.homeGroundIds);
        }
    }
}
