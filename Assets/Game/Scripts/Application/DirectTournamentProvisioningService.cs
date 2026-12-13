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
    /// Provisions a complete offline Direct Tournament using original fictional teams and players.
    /// Re-running with the same tournament key reuses saved teams instead of duplicating them.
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
            new TeamSeed("Rajputana Royals", "RR", "Udaipur", "BCR Cricket Stadium"),
            new TeamSeed("Mumbai Indians", "MI", "Mumbai", "Wankhede Stadium"),
            new TeamSeed("Chennai Super Kings", "CSK", "Chennai", "M. A. Chidambaram Stadium"),
            new TeamSeed("Royal Challengers Bengaluru", "RCB", "Bengaluru", "M. Chinnaswamy Stadium"),
            new TeamSeed("Sunrisers Hyderabad", "SRH", "Hyderabad", "Rajiv Gandhi International Stadium"),
            new TeamSeed("Delhi Capitals", "DC", "Delhi", "Arun Jaitley Stadium"),
            new TeamSeed("Gujarat Titans", "GT", "Ahmedabad", "Narendra Modi Stadium"),
            new TeamSeed("Sikkim Stallions", "SIK", "Guwahati", "Barsapara Cricket Stadium (ACA Stadium)"),
            new TeamSeed("Punjab Kings", "PBKS", "New Chandigarh", "Maharaja Yadavindra Singh International Cricket Stadium"),
            new TeamSeed("Chhattisgarh Warriors", "CHW", "Raipur", "Shaheed Veer Narayan Singh International Cricket Stadium")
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
                        homeGroundId = "direct-" + seed.ShortName.ToLowerInvariant() + "-ground",
                        homeGroundName = seed.Stadium,
                        homeGroundCity = seed.City
                    };
                    FranchiseRecord franchise = FranchiseService.CreateFranchise(
                        branding, StartingBudget, PlayerPurse, OperationsReserve);
                    career = saves.CreateCareer("Direct Tournament - " + seed.Name,
                        GameMode.DirectTournament, seasonId, franchise);
                }

                if (career.squad == null || career.squad.Count == 0)
                    SeedSquad(career, i);
                if (career.squad.Count < SquadSize)
                    throw new InvalidOperationException(seed.Name + " has fewer than 11 players; refusing to start an invalid tournament.");

                if (!PlayingXISelectionPolicy.Validate(career, career.playingXI).IsValid)
                    career.playingXI = BuildPlayingXI(career);

                PlayingXIValidationResult validation =
                    PlayingXISelectionPolicy.Validate(career, career.playingXI);
                if (!validation.IsValid)
                    throw new InvalidOperationException(seed.Name + " has an invalid auto-generated Playing XI: " +
                        string.Join(" ", validation.Errors));

                saves.SaveCareer(career);
                result.Add(career);
            }

            // Create the authoritative double-round-robin fixture list once, then persist
            // the same tournament snapshot in every participating career save.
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

        private void SeedSquad(CareerSave career, int teamIndex)
        {
            career.squad = new List<PlayerRecord>(SquadSize);
            for (int i = 0; i < SquadSize; i++)
            {
                PlayerRole role = RoleFor(i);
                string countryCode = i >= 16 ? OverseasCountryFor(teamIndex, i - 16) : "IND";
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

        private static string OverseasCountryFor(int teamIndex, int slot)
        {
            string[] pool = { "AUS", "ENG", "WI", "SA", "NZ", "AFG", "SL", "IRE", "ZIM", "NEP", "NED", "SCO", "USA", "UAE", "NAM", "OMA" };
            return pool[(teamIndex * 3 + slot * 4) % pool.Length];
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
                case "IRE": return "Ireland";
                case "ZIM": return "Zimbabwe";
                case "NEP": return "Nepal";
                case "NED": return "Netherlands";
                case "SCO": return "Scotland";
                case "USA": return "United States";
                case "UAE": return "United Arab Emirates";
                case "NAM": return "Namibia";
                case "OMA": return "Oman";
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

            public TeamSeed(string name, string shortName, string city, string stadium)
            {
                Name = name;
                ShortName = shortName;
                City = city;
                Stadium = stadium;
            }
        }
    }
}
