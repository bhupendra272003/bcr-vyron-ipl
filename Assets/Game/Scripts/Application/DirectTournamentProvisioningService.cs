using System;
using System.Collections.Generic;
using System.Linq;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
using IPLLegends.Tournament;

namespace IPLLegends.Application
{
    /// <summary>
    /// Provisions an offline Direct Tournament. Existing saves are reused without duplication.
    /// The initial squads guarantee at least one Associate-nation overseas player per franchise.
    /// </summary>
    public sealed class DirectTournamentProvisioningService
    {
        public const int DefaultTeamCount = 10;
        public const int SquadSize = 20;
        private const long StartingBudget = 1000000000L;
        private const long PlayerPurse = 800000000L;
        private const long OperationsReserve = 100000000L;

        private static readonly TeamSeed[] Seeds =
        {
            new TeamSeed("Rajputana Royals", "RR", "Udaipur", "BCR Cricket Stadium", "C&R Group"),
            new TeamSeed("Mumbai Indians", "MI", "Mumbai", "Wankhede Stadium", "Ambani family (Reliance / Indiawin Sports)"),
            new TeamSeed("Chennai Super Kings", "CSK", "Chennai", "M. A. Chidambaram Stadium", "India Cements"),
            new TeamSeed("Royal Challengers Bengaluru", "RCB", "Bengaluru", "M. Chinnaswamy Stadium", "United Spirits"),
            new TeamSeed("Sunrisers Hyderabad", "SRH", "Hyderabad", "Rajiv Gandhi International Cricket Stadium", "Sun TV Network"),
            new TeamSeed("Delhi Capitals", "DC", "Delhi", "Arun Jaitley Stadium", "JSW–GMR"),
            new TeamSeed("Gujarat Titans", "GT", "Ahmedabad", "Narendra Modi Stadium", "CVC Capital Partners"),
            new TeamSeed("Assam Guardians", "AG", "Guwahati", "Barsapara Cricket Stadium (ACA Stadium)", "Adani Group"),
            new TeamSeed("Punjab Kings", "PBKS", "New Chandigarh", "Maharaja Yadavindra Singh International Cricket Stadium", "Preity Zinta and co-owners"),
            new TeamSeed("Kolkata Knight Riders", "KKR", "Kolkata", "Eden Gardens", "Knight Riders Sports (Shah Rukh Khan and co-owners)")
        };

        private readonly CareerSaveService saves;

        public DirectTournamentProvisioningService(CareerSaveService saves)
        {
            this.saves = saves ?? throw new ArgumentNullException(nameof(saves));
        }

        public List<CareerSave> CreateOrLoad(string tournamentKey, int teamCount = DefaultTeamCount)
        {
            if (string.IsNullOrWhiteSpace(tournamentKey))
                throw new ArgumentException("A tournament key is required.", nameof(tournamentKey));
            if (teamCount < 2 || teamCount > Seeds.Length)
                throw new ArgumentOutOfRangeException(nameof(teamCount), "Direct Tournament supports 2 to 10 teams.");

            string seasonId = "DIRECT-" + tournamentKey.Trim();
            if (seasonId.Length > 64)
                throw new ArgumentException("Tournament key is too long.", nameof(tournamentKey));

            List<CareerSave> existing = saves.ListCareers()
                .Where(c => c != null && c.gameMode == GameMode.DirectTournament &&
                    string.Equals(c.seasonId, seasonId, StringComparison.Ordinal))
                .ToList();

            var result = new List<CareerSave>(teamCount);
            for (int i = 0; i < teamCount; i++)
            {
                TeamSeed seed = Seeds[i];
                CareerSave career = existing.Find(c => c.franchise != null &&
                    c.franchise.branding != null &&
                    string.Equals(c.franchise.branding.shortName, seed.ShortName, StringComparison.Ordinal));

                if (career == null)
                {
                    var branding = new FranchiseBranding
                    {
                        franchiseName = seed.Name,
                        shortName = seed.ShortName,
                        city = seed.City,
                        ownerName = seed.Owner,
                        homeGroundId = StadiumIdFor(seed.ShortName),
                        homeGroundName = seed.Stadium,
                        homeGroundCity = seed.City
                    };
                    FranchiseRecord franchise = FranchiseService.CreateFranchise(
                        branding, StartingBudget, PlayerPurse, OperationsReserve);
                    career = saves.CreateCareer("Direct Tournament - " + seed.Name,
                        GameMode.DirectTournament, seasonId, franchise);
                }
                else if (string.IsNullOrWhiteSpace(career.franchise.branding.ownerName))
                {
                    // Backfill ownership metadata for careers created before owner data was added.
                    career.franchise.branding.ownerName = seed.Owner;
                }

                if (career.squad == null || career.squad.Count == 0)
                    SeedSquad(career, i);
                if (career.squad.Count < SquadSize)
                    throw new InvalidOperationException(seed.Name + " has fewer than 20 players; refusing to start an invalid tournament.");
                if (!PlayingXISelectionPolicy.Validate(career, career.playingXI).IsValid)
                    career.playingXI = BuildPlayingXI(career);

                PlayingXIValidationResult validation =
                    PlayingXISelectionPolicy.Validate(career, career.playingXI);
                if (!validation.IsValid)
                    throw new InvalidOperationException(seed.Name + " has an invalid auto-generated Playing XI: " +
                        string.Join(" ", validation.Errors));

                career.franchise.branding.homeGroundId = StadiumIdFor(seed.ShortName);
                career.franchise.branding.homeGroundIds = new List<string> { career.franchise.branding.homeGroundId };
                career.franchise.branding.homeGroundName = seed.Stadium;
                career.franchise.branding.homeGroundCity = seed.City;
                career.franchise.branding.homeGroundId = StadiumIdFor(seed.ShortName);
                career.franchise.branding.homeGroundIds = new List<string> { career.franchise.branding.homeGroundId };
                career.franchise.branding.homeGroundName = seed.Stadium;
                career.franchise.branding.homeGroundCity = seed.City;
                saves.SaveCareer(career);
                result.Add(career);
            }

            var teamIds = result.Select(team => team.franchise.franchiseId).ToList();
            int seasonYear = 2026;
            int marker = tournamentKey.LastIndexOf('-');
            if (marker >= 0)
            {
                int parsedYear;
                if (int.TryParse(tournamentKey.Substring(marker + 1), out parsedYear) && parsedYear >= 2008)
                    seasonYear = parsedYear;
            }
            string tournamentId = "BCR-DIRECT-" + tournamentKey.Trim();
            TournamentSnapshot snapshot = result[0].tournament;
            if (snapshot == null || !string.Equals(snapshot.tournamentId, tournamentId, StringComparison.Ordinal) ||
                snapshot.fixtures == null || snapshot.fixtures.Count != 90)
            {
                snapshot = TournamentService.CreateDoubleRoundRobin(
                    tournamentId, seasonYear, 20, teamIds).ExportSnapshot();
                foreach (CareerSave team in result)
                {
                    team.tournament = snapshot;
                    saves.SaveCareer(team);
                }
            }
            return result;
        }

        private static string StadiumIdFor(string franchiseCode)
        {
            switch (franchiseCode)
            {
                case "RR": return "bcr-cricket-stadium";
                case "MI": return "wankhede";
                case "CSK": return "chepauk";
                case "RCB": return "chinnaswamy";
                case "SRH": return "rajiv-gandhi";
                case "DC": return "arun-jaitley";
                case "GT": return "narendra-modi";
                case "AG": return "barsapara";
                case "PBKS": return "mullanpur";
                case "KKR": return "eden-gardens";
                default: throw new ArgumentOutOfRangeException(nameof(franchiseCode), franchiseCode, "Unknown direct tournament franchise.");
            }
        }

        private static string StadiumIdFor(string franchiseCode)
        {
            switch (franchiseCode)
            {
                case "RR": return "bcr-cricket-stadium";
                case "MI": return "wankhede";
                case "CSK": return "chepauk";
                case "RCB": return "chinnaswamy";
                case "SRH": return "rajiv-gandhi";
                case "DC": return "arun-jaitley";
                case "GT": return "narendra-modi";
                case "AG": return "barsapara";
                case "PBKS": return "mullanpur";
                case "KKR": return "eden-gardens";
                default: throw new ArgumentOutOfRangeException(nameof(franchiseCode), franchiseCode, "Unknown direct tournament franchise.");
            }
        }

        private void SeedSquad(CareerSave career, int teamIndex)
        {
            career.squad = new List<PlayerRecord>(SquadSize);
            for (int i = 0; i < SquadSize; i++)
            {
                PlayerRole role = RoleFor(i);
                string countryCode = i < 16 ? "IND" :
                    i == 16 ? AssociateCountryFor(teamIndex) : FullMemberCountryFor(teamIndex, i - 17);
                string countryName = CountryName(countryCode);
                string name = FictionalPlayerName(teamIndex, i, countryCode);
                PlayerRecord player = PlayerRecord.Create(name, countryCode, countryName, 19 + ((teamIndex + i) % 14), role);
                player.contract = PlayerContract.Create(career.franchise.franchiseId, 1000000L + (i * 100000L), 1);
                player.attributes.batting = Math.Min(95, 58 + ((teamIndex * 7 + i * 3) % 31));
                player.attributes.bowling = Math.Min(95, 52 + ((teamIndex * 5 + i * 4) % 36));
                player.attributes.wicketKeeping = role == PlayerRole.WicketKeeperBatter ? 72 + ((teamIndex + i) % 20) : 0;
                player.attributes.leadership = i == 1 ? 78 + (teamIndex % 15) : 45 + ((teamIndex + i) % 25);
                player.bowlingStyle = CanBowlRole(role) ? BowlingStyle.RightArmMedium : BowlingStyle.None;
                career.squad.Add(player);
            }
        }

        private static string AssociateCountryFor(int teamIndex)
        {
            string[] pool = { "NEP", "NED", "SCO", "USA", "NAM", "UAE", "OMA", "CAN", "PNG", "UGA" };
            return pool[teamIndex % pool.Length];
        }

        private static string FullMemberCountryFor(int teamIndex, int slot)
        {
            string[] pool = { "AUS", "ENG", "WI", "SA", "NZ", "AFG", "SL", "ZIM" };
            return pool[(teamIndex * 3 + slot * 2) % pool.Length];
        }

        private static string CountryName(string code)
        {
            switch (code)
            {
                case "IND": return "India";
                case "AUS": return "Australia";
                case "ENG": return "England";
                case "WI": return "West Indies";
                case "SA": return "South Africa";
                case "NZ": return "New Zealand";
                case "AFG": return "Afghanistan";
                case "SL": return "Sri Lanka";
                case "ZIM": return "Zimbabwe";
                case "NEP": return "Nepal";
                case "NED": return "Netherlands";
                case "SCO": return "Scotland";
                case "USA": return "United States";
                case "UAE": return "United Arab Emirates";
                case "NAM": return "Namibia";
                case "OMA": return "Oman";
                case "CAN": return "Canada";
                case "PNG": return "Papua New Guinea";
                case "UGA": return "Uganda";
                default: throw new InvalidOperationException("Unsupported generated nationality: " + code);
            }
        }

        private static string FictionalPlayerName(int teamIndex, int playerIndex, string countryCode)
        {
            string[] first = { "Aarav", "Vihaan", "Kabir", "Arjun", "Reyansh", "Ishaan", "Dev", "Rudra", "Aditya", "Kiaan" };
            string[] last = { "Rathore", "Mehta", "Shekhawat", "Bedi", "Kulkarni", "Rana", "Chauhan", "Patel", "Nair", "Deshmukh" };
            string[] intlFirst = { "Liam", "Noah", "Oliver", "Ethan", "Mason", "Ryan", "Caleb", "Jaden", "Kai", "Daniel" };
            string[] intlLast = { "Bennett", "Morgan", "Hayes", "Campbell", "Reid", "Williams", "Peters", "Joseph", "Taylor", "Clarke" };
            int seed = (teamIndex * 11 + playerIndex * 7) % 10;
            if (countryCode == "IND")
                return first[seed] + " " + last[(seed + teamIndex + playerIndex) % 10];
            return intlFirst[seed] + " " + intlLast[(seed + teamIndex + playerIndex) % 10] + " (" + countryCode + ")";
        }

        private static PlayingXISelection BuildPlayingXI(CareerSave career)
        {
            var xi = new PlayingXISelection();
            List<PlayerRecord> squad = career.squad;
            foreach (PlayerRecord player in squad.Take(11))
                xi.playerIds.Add(player.playerId);
            PlayerRecord keeper = xi.playerIds.Select(id => squad.Find(p => p.playerId == id))
                .First(p => p.role == PlayerRole.WicketKeeperBatter);
            List<PlayerRecord> batters = xi.playerIds.Select(id => squad.Find(p => p.playerId == id))
                .Where(p => p.role == PlayerRole.Batter || p.role == PlayerRole.WicketKeeperBatter ||
                    p.role == PlayerRole.AllRounder).ToList();
            PlayerRecord bowler = xi.playerIds.Select(id => squad.Find(p => p.playerId == id))
                .First(p => PlayingXISelectionPolicy.CanBowl(p));
            xi.captainId = batters[1].playerId;
            xi.wicketKeeperId = keeper.playerId;
            xi.openingStrikerId = batters[0].playerId;
            xi.openingNonStrikerId = batters[1].playerId;
            xi.openingBowlerId = bowler.playerId;
            return xi;
        }

        private static PlayerRole RoleFor(int index)
        {
            if (index == 0) return PlayerRole.WicketKeeperBatter;
            if (index >= 1 && index <= 4) return PlayerRole.Batter;
            if (index == 5 || index == 6 || index == 7 || index == 16) return PlayerRole.AllRounder;
            if (index == 8 || index == 9 || index == 17) return PlayerRole.BowlingAllRounder;
            if (index == 14) return PlayerRole.WicketKeeperBatter;
            if (index == 15 || index == 18) return PlayerRole.Batter;
            return PlayerRole.Bowler;
        }

        private static bool CanBowlRole(PlayerRole role)
        {
            return role == PlayerRole.AllRounder || role == PlayerRole.BowlingAllRounder ||
                role == PlayerRole.Bowler;
        }

        private sealed class TeamSeed
        {
            public readonly string Name;
            public readonly string ShortName;
            public readonly string City;
            public readonly string Stadium;
            public readonly string Owner;
            public TeamSeed(string name, string shortName, string city, string stadium, string owner)
            {
                Name = name; ShortName = shortName; City = city; Stadium = stadium; Owner = owner;
            }
        }
    }
}
