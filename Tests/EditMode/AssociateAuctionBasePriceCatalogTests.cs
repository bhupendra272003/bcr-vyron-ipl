using System;
using NUnit.Framework;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class AssociateAuctionBasePriceCatalogTests
    {
        [TestCase(AssociatePlayerTier.Emerging, 2000000L)]
        [TestCase(AssociatePlayerTier.RegularInternational, 3000000L)]
        [TestCase(AssociatePlayerTier.Star, 5000000L)]
        [TestCase(AssociatePlayerTier.Premium, 7500000L)]
        public void ReturnsConfiguredBasePriceForAssociatePlayers(AssociatePlayerTier tier, long expected)
        {
            Assert.AreEqual(expected, AssociateAuctionBasePriceCatalog.GetBasePrice("NEP", tier));
        }

        [Test]
        public void RejectsUndefinedTier()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                AssociateAuctionBasePriceCatalog.GetBasePrice("NEP", (AssociatePlayerTier)999));
        }

        [Test]
        public void RejectsFullMemberAndBlockedCountries()
        {
            Assert.Throws<ArgumentException>(() =>
                AssociateAuctionBasePriceCatalog.GetBasePrice("AUS", AssociatePlayerTier.Emerging));
            Assert.Throws<ArgumentException>(() =>
                AssociateAuctionBasePriceCatalog.GetBasePrice("BAN", AssociatePlayerTier.Emerging));
            Assert.Throws<ArgumentException>(() =>
                AssociateAuctionBasePriceCatalog.GetBasePrice("PAK", AssociatePlayerTier.Emerging));
        }
    }
}
