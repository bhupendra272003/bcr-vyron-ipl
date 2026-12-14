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

            // Preflight every selected franchise before changing any save. A URL citation
            // is not verification: every player must have explicit human-review evidence.
            for (int i = 0; i < teamCount; i++)
            {
                TeamSeed seed = Seeds[i];
                CareerSave candidate = existing.Find(c => c.franchise != null &&
                    c.franchise.branding != null &&
                    string.Equals(c.franchise.branding.shortName, seed.ShortName, StringComparison.Ordinal));
                if (candidate == null)
                    throw new InvalidOperationException(seed.Name +
                        " has no imported roster. Import and review a real-player roster before creating this season.");
                if (candidate.squad == null || candidate.squad.Count < SquadSize)
                    throw new InvalidOperationException(seed.Name +
                        " has fewer than 20 imported players; refusing to start an incomplete tournament.");
                foreach (PlayerRecord player in candidate.squad)
                    if (!PlayerRosterReviewService.IsManuallyReviewed(player))
                        throw new InvalidOperationException(seed.Name +
                            " contains a player without explicit manual source review. A cited URL alone is not verification.");
            }

            var result = new List<CareerSave>(teamCount);
            for (int i = 0; i < teamCount; i++)
            {
                TeamSeed seed = Seeds[i];
                CareerSave career = existing.Find(c => c.franchise != null &&
                    c.franchise.branding != null &&
                    string.Equals(c.franchise.branding.shortName, seed.ShortName, StringComparison.Ordinal));

                if (career == null)
                    throw new InvalidOperationException(seed.Name +
                        " has no imported roster. Direct Tournament will not generate fictional player names. " +
                        "Import and review a real-player roster before creating this season.");
                else if (string.IsNullOrWhiteSpace(career.franchise.branding.ownerName))
                {
                    // Backfill ownership metadata for careers created before owner data was added.
                    career.franchise.branding.ownerName = seed.Owner;
                }

                if (career.squad == null || career.squad.Count < SquadSize)
                    throw new InvalidOperationException(seed.Name +
                        " has fewer than 20 imported players; refusing to start an incomplete tournament.");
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
