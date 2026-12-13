using System;
using System.Collections.Generic;
namespace IPLLegends.Players
{
    /// <summary>Custom IPL LEGENDS nationality policy; not a statement of official IPL regulations.</summary>
    public static class PlayerEligibilityPolicy
    {
        private static readonly HashSet<string> BlockedCountryCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "PAK", "BAN" };
        // ICC Full Members are not Associate nations. Zimbabwe (ZWE) is therefore deliberately absent.
        private static readonly HashSet<string> AssociateCountryCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "IRL", "SCO", "NEP", "NED", "NAM", "OMA", "UAE", "USA", "CAN", "UGA", "PNG",
            "HKG", "JER", "GER", "ITA", "DEN", "AUT", "BEL", "KEN", "NGA", "RWA", "TAN", "BOT",
            "MAL", "SGP", "ESP", "FRA", "NOR", "SWE", "FIN", "CYP", "GRC", "BUL", "CRO", "SRB",
            "CZE", "ROM", "POL", "LUX", "POR", "BRA", "ARG", "MEX", "CHI", "PER", "PAN", "CRC",
            "THA", "JPN", "KOR", "PHI", "INA", "VAN", "FIJ", "SAM", "TUR", "ISR", "KUW", "QAT",
            "BHR", "SAU", "TZA", "GHA", "SLE", "LES", "SWZ", "MOZ", "ZMB", "MWI", "SEY"
        };
        public static bool IsBlocked(string countryCode) => !string.IsNullOrWhiteSpace(countryCode) && BlockedCountryCodes.Contains(countryCode.Trim());
        public static bool IsAssociateCountry(string countryCode) => !string.IsNullOrWhiteSpace(countryCode) && AssociateCountryCodes.Contains(countryCode.Trim());
        public static bool IsEligible(string countryCode) => !string.IsNullOrWhiteSpace(countryCode) && !IsBlocked(countryCode);
        public static bool CountsAsOverseas(string countryCode, string domesticCountryCode = "IND") => !string.Equals(countryCode?.Trim(), domesticCountryCode, StringComparison.OrdinalIgnoreCase);
    }
}