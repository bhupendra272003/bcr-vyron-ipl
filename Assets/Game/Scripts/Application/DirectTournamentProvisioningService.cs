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
        public const int SquadSize = 18;
        private const long StartingBudget = 1000000000L;
        private const long PlayerPurse = 800000000L;
        private const long OperationsReserve = 100000000L;

        private static readonly TeamSeed[] Seeds =
        {
            new TeamSeed("Aravalli Falcons", "ARF", "Udaipur"),
            new TeamSeed("Desert Strikers", "DST", "Jaisalmer"),
            new TeamSeed("Coastal Comets", "CCM", "Kochi"),
            new TeamSeed("Deccan Chargers XI", "DCX", "Hyderabad"),
            new TeamSeed("Eastern Eagles", "EAE", "Kolkata"),
            new TeamSeed("Himalayan Hawks", "HMH", "Dehradun"),
            new TeamSeed("Metro Mavericks", "MMV", "Pune"),
            new TeamSeed("Riverland Royals", "RLR", "Lucknow"),
            new TeamSeed("Southern Spartans", "SSP", "Chennai"),
            new TeamSeed("Western Warriors", "WWR", "Ahmedabad")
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
                        homeGroundName = seed.City + " Cricket Ground",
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
                string name = "Club " + (teamIndex + 1) + " Player " + (i + 1);
                string[] reserveCodes = { "NEP", "NED", "SCO", "USA" };
                string[] reserveCountries = { "Nepal", "Netherlands", "Scotland", "United States" };
                string countryCode = i >= 14 ? reserveCodes[i - 14] : "IND";
                string countryName = i >= 14 ? reserveCountries[i - 14] : "India";
                PlayerRecord player = PlayerRecord.Create(name, countryCode, countryName, 19 + (i % 14), role);
                player.contract = PlayerContract.Create(career.franchise.franchiseId, 1000000L + (i * 100000L), 1);
                player.attributes.batting = role == PlayerRole.Bowler ? 48 : 65;
                player.attributes.bowling = role == PlayerRole.Batter || role == PlayerRole.WicketKeeperBatter ? 35 : 72;
                player.attributes.wicketKeeping = role == PlayerRole.WicketKeeperBatter ? 80 : 0;
                player.attributes.leadership = i == 1 ? 82 : 50;
                player.bowlingStyle = CanBowlRole(role) ? BowlingStyle.RightArmMedium : BowlingStyle.None;
                career.squad.Add(player);
            }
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
            if (index >= 1 && index <= 5) return PlayerRole.Batter;
            if (index == 6 || index == 7) return PlayerRole.AllRounder;
            if (index == 8) return PlayerRole.BowlingAllRounder;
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

            public TeamSeed(string name, string shortName, string city)
            {
                Name = name;
                ShortName = shortName;
                City = city;
            }
        }
    }
}
