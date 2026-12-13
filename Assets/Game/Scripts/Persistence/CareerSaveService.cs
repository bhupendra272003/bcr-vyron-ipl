using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using IPLLegends.Core;
using IPLLegends.Application;
using IPLLegends.Franchise;
using IPLLegends.Players;
using IPLLegends.Rules;
using IPLLegends.Tournament;
namespace IPLLegends.Persistence
{
    public sealed class CareerSaveService
    {
        private const int CurrentSchemaVersion = 7;
        private readonly string directory;
        public CareerSaveService(string rootDirectory = null)
        {
            directory = string.IsNullOrWhiteSpace(rootDirectory)
                ? Path.Combine(UnityEngine.Application.persistentDataPath, "IPL_LEGENDS", "Careers") : rootDirectory;
        }
        public CareerSave CreateCareer(string careerName, GameMode gameMode, string seasonId, FranchiseRecord franchise)
        {
            if (string.IsNullOrWhiteSpace(careerName)) throw new ArgumentException("Career name is required.", nameof(careerName));
            if (!Enum.IsDefined(typeof(GameMode), gameMode)) throw new ArgumentOutOfRangeException(nameof(gameMode));
            if (franchise == null) throw new ArgumentNullException(nameof(franchise));
            FranchiseService.ValidateBranding(franchise.branding);
            if (franchise.finance == null || franchise.finance.startingBudget <= 0)
                throw new ArgumentException("A valid franchise budget is required.", nameof(franchise));
            var career = CareerSave.Create(careerName, gameMode, seasonId, franchise);
            SaveCareer(career);
            return career;
        }
        public void SaveCareer(CareerSave career)
        {
            Validate(career);
            Directory.CreateDirectory(directory);
            career.schemaVersion = CurrentSchemaVersion;
            career.modifiedUtcTicks = DateTime.UtcNow.Ticks;
            var path = GetPath(career.careerId);
            var temp = path + ".tmp";
            var backup = path + ".bak";
            File.WriteAllText(temp, JsonUtility.ToJson(career, true), Encoding.UTF8);
            if (File.Exists(path))
            {
                if (File.Exists(backup)) File.Delete(backup);
                File.Copy(path, backup);
                File.Delete(path);
            }
            File.Move(temp, path);
        }
        public CareerSave LoadCareer(string careerId)
        {
            var path = GetPath(careerId);
            var backup = path + ".bak";
            if (!File.Exists(path) && File.Exists(backup)) File.Copy(backup, path);
            if (!File.Exists(path)) return null;
            try { return Validate(JsonUtility.FromJson<CareerSave>(File.ReadAllText(path, Encoding.UTF8))); }
            catch (InvalidOperationException) { throw; }
            catch
            {
                if (!File.Exists(backup)) throw;
                var recovered = Validate(JsonUtility.FromJson<CareerSave>(File.ReadAllText(backup, Encoding.UTF8)));
                File.Copy(backup, path, true);
                return recovered;
            }
        }
        public List<CareerSave> ListCareers()
        {
            var result = new List<CareerSave>();
            if (!Directory.Exists(directory)) return result;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in Directory.GetFiles(directory, "career_*.json*"))
            {
                var fileName = Path.GetFileName(path);
                var id = fileName.Substring("career_".Length);
                if (id.EndsWith(".json.bak", StringComparison.OrdinalIgnoreCase)) id = id.Substring(0, id.Length - ".json.bak".Length);
                else if (id.EndsWith(".json.tmp", StringComparison.OrdinalIgnoreCase)) id = id.Substring(0, id.Length - ".json.tmp".Length);
                else if (id.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) id = id.Substring(0, id.Length - ".json".Length);
                if (!seen.Add(id)) continue;
                try { var save = LoadCareer(id); if (save != null) result.Add(save); }
                catch (InvalidOperationException) { throw; }
                catch { }
            }
            result.Sort((a, b) => b.modifiedUtcTicks.CompareTo(a.modifiedUtcTicks));
            return result;
        }
        public bool DeleteCareer(string careerId)
        {
            var path = GetPath(careerId);
            var existed = File.Exists(path) || File.Exists(path + ".bak");
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            return existed;
        }
        private string GetPath(string careerId)
        {
            if (string.IsNullOrWhiteSpace(careerId) || careerId.Length != 32)
                throw new ArgumentException("Career ID must be a 32-character GUID.", nameof(careerId));
            for (var i = 0; i < careerId.Length; i++)
                if (!Uri.IsHexDigit(careerId[i])) throw new ArgumentException("Career ID contains invalid characters.", nameof(careerId));
            return Path.Combine(directory, "career_" + careerId + ".json");
        }
        private static bool IsUnconfiguredPlayingXI(PlayingXISelection selection)
        {
            return (selection.playerIds == null || selection.playerIds.Count == 0) &&
                string.IsNullOrWhiteSpace(selection.captainId) &&
                string.IsNullOrWhiteSpace(selection.wicketKeeperId) &&
                string.IsNullOrWhiteSpace(selection.openingStrikerId) &&
                string.IsNullOrWhiteSpace(selection.openingNonStrikerId) &&
                string.IsNullOrWhiteSpace(selection.openingBowlerId);
        }

        private static bool IsUnconfiguredDeliveryOutcome(DeliveryOutcome outcome)
        {
            return outcome == null ||
                (string.IsNullOrWhiteSpace(outcome.strikerId) &&
                 string.IsNullOrWhiteSpace(outcome.bowlerId) &&
                 outcome.batterRuns == 0 && outcome.extraRuns == 0 &&
                 outcome.extraType == ExtraType.None && !outcome.isNoBall &&
                 !outcome.isWicket && outcome.wicketKind == WicketKind.None &&
                 string.IsNullOrWhiteSpace(outcome.dismissedPlayerId) &&
                 string.IsNullOrWhiteSpace(outcome.fielderId) &&
                 string.IsNullOrWhiteSpace(outcome.assistFielderId));
        }

        private static bool IsUnconfiguredMatchDelivery(MatchDeliveryEvent delivery)
        {
            if (delivery == null) return true;
            InningsSnapshot score = delivery.score;
            return string.IsNullOrWhiteSpace(delivery.matchId) &&
                string.IsNullOrWhiteSpace(delivery.deliveryId) &&
                delivery.inningsNumber == 0 &&
                string.IsNullOrWhiteSpace(delivery.battingTeamId) &&
                string.IsNullOrWhiteSpace(delivery.bowlingTeamId) &&
                IsUnconfiguredDeliveryOutcome(delivery.outcome) &&
                score.runs == 0 && score.wickets == 0 && score.legalBalls == 0 &&
                score.totalOvers == 0 && score.target == 0 &&
                !score.isComplete && string.IsNullOrWhiteSpace(score.completionReason) &&
                delivery.phase == MatchSessionPhase.NotStarted;
        }

        private static bool IsUnconfiguredSuperOverSeries(SuperOverSeriesSnapshot series)
        {
            return series != null &&
                series.schemaVersion == 1 &&
                string.IsNullOrWhiteSpace(series.matchId) &&
                string.IsNullOrWhiteSpace(series.teamOneId) &&
                string.IsNullOrWhiteSpace(series.teamTwoId) &&
                string.IsNullOrWhiteSpace(series.regulationSecondBattingTeamId) &&
                string.IsNullOrWhiteSpace(series.winnerTeamId) &&
                series.status == SuperOverSeriesStatus.AwaitingNominations &&
                series.currentRoundNumber == 1 &&
                string.IsNullOrWhiteSpace(series.nextRoundFirstBattingTeamId) &&
                (series.teamOneDismissedInSuperOvers == null || series.teamOneDismissedInSuperOvers.Count == 0) &&
                (series.teamTwoDismissedInSuperOvers == null || series.teamTwoDismissedInSuperOvers.Count == 0) &&
                string.IsNullOrWhiteSpace(series.teamOnePreviousBowlerId) &&
                string.IsNullOrWhiteSpace(series.teamTwoPreviousBowlerId) &&
                string.IsNullOrWhiteSpace(series.teamOneSelectedBallId) &&
                string.IsNullOrWhiteSpace(series.teamTwoSelectedBallId) &&
                string.IsNullOrWhiteSpace(series.teamOnePreviousBowlingEndId) &&
                string.IsNullOrWhiteSpace(series.teamTwoPreviousBowlingEndId) &&
                (series.rounds == null || series.rounds.Count == 0);
        }

        private static bool IsUnconfiguredMatchResult(MatchResult result)
        {
            return result != null &&
                string.IsNullOrWhiteSpace(result.matchId) &&
                string.IsNullOrWhiteSpace(result.winnerTeamId) &&
                string.IsNullOrWhiteSpace(result.firstBattingTeamId) &&
                string.IsNullOrWhiteSpace(result.secondBattingTeamId) &&
                result.firstInningsRuns == 0 && result.firstInningsWickets == 0 &&
                result.secondInningsRuns == 0 && result.secondInningsWickets == 0 &&
                result.oversPerSide == 0 && result.firstInningsLegalBalls == 0 &&
                result.secondInningsLegalBalls == 0 && !result.firstInningsAllOut &&
                !result.secondInningsAllOut && result.winningMargin == 0 &&
                string.IsNullOrWhiteSpace(result.summary) &&
                (result.superOverSeries == null || IsUnconfiguredSuperOverSeries(result.superOverSeries));
        }

        private static bool IsUnconfiguredAuctionSnapshot(AuctionRoomSnapshot snapshot)
        {
            // JsonUtility can materialize a null nested reference as an empty object.
            // A valid auction always has at least two franchises and their squad checkpoints.
            return snapshot != null && snapshot.schemaVersion == 1 &&
                (snapshot.franchises == null || snapshot.franchises.Count == 0) &&
                (snapshot.squads == null || snapshot.squads.Count == 0) &&
                (snapshot.openLots == null || snapshot.openLots.Count == 0) &&
                (snapshot.bidEvents == null || snapshot.bidEvents.Count == 0);
        }

        private static CareerSave Validate(CareerSave career)
        {
            if (career == null || string.IsNullOrWhiteSpace(career.careerId) ||
                string.IsNullOrWhiteSpace(career.careerName) || career.franchise == null)
                throw new InvalidDataException("Career save is incomplete or corrupt.");
            if (career.schemaVersion > CurrentSchemaVersion)
                throw new InvalidOperationException("Career save was created by a newer game version.");
            if (career.schemaVersion < 1) throw new InvalidDataException("Career save schema version is invalid.");
            if (career.seasonPerformance == null) career.seasonPerformance = new PlayerPerformanceLedgerSnapshot();
            career.seasonPerformance = PlayerPerformanceLedger.FromSnapshot(career.seasonPerformance).ExportSnapshot();
            if (career.careerRewardLedger == null) career.careerRewardLedger = new TournamentRewardLedgerSnapshot();
            career.careerRewardLedger = TournamentRewardLedger.FromSnapshot(career.careerRewardLedger).ExportSnapshot();
            if (career.tournament == null) career.tournament = new TournamentSnapshot();
            career.tournament = TournamentService.FromSnapshot(career.tournament).ExportSnapshot();
            // JsonUtility may deserialize an absent nested auction field as an empty object.
            // Treat only a completely empty checkpoint as no active auction; partial/corrupt data
            // remains subject to strict validation below.
            if (IsUnconfiguredAuctionSnapshot(career.auction))
                career.auction = null;

            // Validate and canonicalize any in-progress auction by replaying its ordered bid log.
            // Older career files have no auction field and migrate as an empty checkpoint.
            if (career.auction != null)
            {
                int ownerIndex = career.auction.franchises == null ? -1 :
                    career.auction.franchises.FindIndex(team => team != null &&
                        string.Equals(team.franchiseId, career.franchise.franchiseId, StringComparison.Ordinal));
                if (ownerIndex < 0)
                    throw new InvalidDataException("Auction checkpoint does not contain the career owner's franchise.");

                // CareerSave.franchise remains the owner-facing canonical record. Reconnect the
                // checkpoint to it after JSON deserialization so purse changes stay in sync.
                career.auction.franchises[ownerIndex] = career.franchise;
                if (career.auction.squads == null)
                    throw new InvalidDataException("Auction checkpoint has no squad collection.");
                AuctionSquadSnapshot ownerSquad = career.auction.squads.Find(entry => entry != null &&
                    string.Equals(entry.franchiseId, career.franchise.franchiseId, StringComparison.Ordinal));
                if (ownerSquad == null || ownerSquad.players == null)
                    throw new InvalidDataException("Auction checkpoint does not contain the career owner's squad.");
                career.squad = new List<PlayerRecord>(ownerSquad.players);
                career.auction = AuctionRoomService.RestoreSnapshot(career.auction).ExportSnapshot();
            }
            career.squad = career.squad ?? new List<PlayerRecord>();
            // Unity JsonUtility can materialize an unconfigured nested reference as an empty
            // object when a null field is round-tripped. Treat only a truly untouched XI as
            // absent; any partially configured XI remains subject to strict validation.
            if (career.playingXI != null && IsUnconfiguredPlayingXI(career.playingXI))
                career.playingXI = null;
            if (career.playingXI != null)
            {
                PlayingXIValidationResult xiValidation = PlayingXISelectionPolicy.Validate(career, career.playingXI);
                if (!xiValidation.IsValid) throw new InvalidDataException("Career playing XI is invalid: " + string.Join(" ", xiValidation.Errors));
            }
            foreach (PlayerRecord player in career.squad)
            {
                if (player == null) throw new InvalidDataException("Career squad contains an empty player record.");
                player.Normalize();
            }
            PlayerRegistrationResult squadValidation = PlayerRegistrationValidator.Validate(career.squad, 25, 8);
            if (!squadValidation.IsValid)
                throw new InvalidDataException("Career squad is invalid: " + string.Join(" ", squadValidation.Errors));
            if (career.latestMatchDelivery != null && IsUnconfiguredMatchDelivery(career.latestMatchDelivery))
                career.latestMatchDelivery = null;
            if (career.latestMatchDelivery != null)
            {
                MatchDeliveryEvent delivery = career.latestMatchDelivery;
                if (string.IsNullOrWhiteSpace(delivery.matchId) || string.IsNullOrWhiteSpace(delivery.deliveryId) ||
                    delivery.inningsNumber < 1 || delivery.inningsNumber > 2 ||
                    string.IsNullOrWhiteSpace(delivery.battingTeamId) ||
                    string.IsNullOrWhiteSpace(delivery.bowlingTeamId) || delivery.outcome == null ||
                    delivery.score.runs < 0 || delivery.score.wickets < 0 || delivery.score.legalBalls < 0)
                    throw new InvalidDataException("Latest match delivery checkpoint is invalid.");
                delivery.outcome.Validate();
            }
            // JsonUtility can also materialize a null nested MatchResult as an empty object.
            // Normalize only the all-default placeholder; partially populated results stay invalid.
            if (career.latestMatchResult != null && IsUnconfiguredMatchResult(career.latestMatchResult))
                career.latestMatchResult = null;
            if (career.latestMatchResult != null &&
                (string.IsNullOrWhiteSpace(career.latestMatchResult.matchId) ||
                 career.latestMatchResult.oversPerSide != 5 && career.latestMatchResult.oversPerSide != 10 &&
                 career.latestMatchResult.oversPerSide != 20))
                throw new InvalidDataException("Latest match result is invalid.");
            career.completedMilestones = career.completedMilestones ?? new List<string>();
            career.schemaVersion = CurrentSchemaVersion;
            FranchiseService.ValidateBranding(career.franchise.branding);
            if (career.franchise.finance == null || career.franchise.finance.tournamentPrizeEarnings < 0)
                throw new InvalidDataException("Career franchise prize earnings are invalid.");
            return career;
        }
    }
}