using System;

namespace IPLLegends.Players
{
    public enum AssociatePlayerTier
    {
        Emerging,
        RegularInternational,
        Star,
        Premium
    }

    /// <summary>Offline auction base-price schedule for eligible Associate-nation players.</summary>
    public static class AssociateAuctionBasePriceCatalog
    {
        public const long EmergingBasePrice = 2000000L;
        public const long RegularBasePrice = 3000000L;
        public const long StarBasePrice = 5000000L;
        public const long PremiumBasePrice = 7500000L;

        public static long GetBasePrice(string countryCode, AssociatePlayerTier tier)
        {
            if (!PlayerEligibilityPolicy.IsEligible(countryCode) ||
                !PlayerEligibilityPolicy.IsAssociateCountry(countryCode))
                throw new ArgumentException("An eligible Associate-nation player is required.", nameof(countryCode));
            switch (tier)
            {
                case AssociatePlayerTier.Emerging: return EmergingBasePrice;
                case AssociatePlayerTier.RegularInternational: return RegularBasePrice;
                case AssociatePlayerTier.Star: return StarBasePrice;
                case AssociatePlayerTier.Premium: return PremiumBasePrice;
                default: throw new ArgumentOutOfRangeException(nameof(tier));
            }
        }
    }
}
