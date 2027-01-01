using NUnit.Framework;
using IPLLegends.Franchise;

namespace IPLLegends.Tests
{
    public sealed class FranchiseHubCanvasContractTests
    {
        [Test]
        public void DefaultFranchiseBudgetAllocationsStayWithinStartingBudget()
        {
            var branding = new FranchiseBranding
            {
                franchiseName = "Test Franchise",
                shortName = "TEST",
                city = "Udaipur",
                homeGroundId = "test-ground",
                homeGroundName = "Test Ground"
            };
            var franchise = FranchiseService.CreateFranchise(branding,
                1000000000L, 800000000L, 100000000L, FranchiseAcquisitionType.Created);
            Assert.AreEqual(1000000000L, franchise.finance.startingBudget);
            Assert.AreEqual(100000000L, franchise.finance.remainingBudget);
            Assert.AreEqual(800000000L, franchise.finance.playerPurse);
            Assert.AreEqual(100000000L, franchise.finance.operationsReserve);
        }
    }
}