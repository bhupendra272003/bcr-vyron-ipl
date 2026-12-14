using System;
using System.Collections.Generic;
using System.Linq;
using IPLLegends.Franchise;

namespace IPLLegends.Application
{
    /// <summary>
    /// Canonical set of the ten playable BCR's IPL franchises.
    /// Returns fresh branding objects so callers cannot mutate the catalog.
    /// </summary>
    public static class FixedFranchiseCatalog
    {
        private sealed class TeamSeed
        {
            public readonly string Name, Code, City, StadiumId, Stadium, Owner;
            public TeamSeed(string name, string code, string city, string stadiumId, string stadium, string owner)
            {
                Name = name; Code = code; City = city; StadiumId = stadiumId; Stadium = stadium; Owner = owner;
            }
        }

        private static readonly TeamSeed[] Seeds =
        {
            new TeamSeed("Rajputana Royals", "RR", "Udaipur", "bcr-cricket-stadium", "BCR Cricket Stadium", "C&R Group"),
            new TeamSeed("Mumbai Indians", "MI", "Mumbai", "wankhede", "Wankhede Stadium", "Ambani family (Reliance / Indiawin Sports)"),
            new TeamSeed("Chennai Super Kings", "CSK", "Chennai", "chepauk", "M. A. Chidambaram Stadium", "India Cements"),
            new TeamSeed("Royal Challengers Bengaluru", "RCB", "Bengaluru", "chinnaswamy", "M. Chinnaswamy Stadium", "United Spirits"),
            new TeamSeed("Sunrisers Hyderabad", "SRH", "Hyderabad", "rajiv-gandhi", "Rajiv Gandhi International Cricket Stadium", "Sun TV Network"),
            new TeamSeed("Delhi Capitals", "DC", "Delhi", "arun-jaitley", "Arun Jaitley Stadium", "JSW–GMR"),
            new TeamSeed("Gujarat Titans", "GT", "Ahmedabad", "narendra-modi", "Narendra Modi Stadium", "CVC Capital Partners"),
            new TeamSeed("Assam Guardians", "AG", "Guwahati", "barsapara", "Barsapara Cricket Stadium (ACA Stadium)", "Adani Group"),
            new TeamSeed("Punjab Kings", "PBKS", "New Chandigarh", "mullanpur", "Maharaja Yadavindra Singh International Cricket Stadium", "Preity Zinta and co-owners"),
            new TeamSeed("Kolkata Knight Riders", "KKR", "Kolkata", "eden-gardens", "Eden Gardens", "Knight Riders Sports (Shah Rukh Khan and co-owners)")
        };

        public static IList<FranchiseBranding> GetAll()
        {
            return Seeds.Select(CreateBranding).ToList().AsReadOnly();
        }

        public static FranchiseBranding GetByShortName(string shortName)
        {
            if (string.IsNullOrWhiteSpace(shortName)) return null;
            TeamSeed seed = Seeds.FirstOrDefault(x =>
                string.Equals(x.Code, shortName.Trim(), StringComparison.OrdinalIgnoreCase));
            return seed == null ? null : CreateBranding(seed);
        }

        public static IList<FranchiseBranding> CreateAiOpponents(string selectedShortName)
        {
            if (GetByShortName(selectedShortName) == null)
                throw new ArgumentException("Select one of the ten fixed BCR franchises.", nameof(selectedShortName));
            return Seeds.Where(x => !string.Equals(x.Code, selectedShortName.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .Select(CreateBranding).ToList().AsReadOnly();
        }

        private static FranchiseBranding CreateBranding(TeamSeed seed)
        {
            return new FranchiseBranding
            {
                franchiseName = seed.Name,
                shortName = seed.Code,
                city = seed.City,
                ownerName = seed.Owner,
                homeGroundId = seed.StadiumId,
                homeGroundName = seed.Stadium,
                homeGroundCity = seed.City,
                homeGroundIds = new List<string> { seed.StadiumId }
            };
        }
    }
}
