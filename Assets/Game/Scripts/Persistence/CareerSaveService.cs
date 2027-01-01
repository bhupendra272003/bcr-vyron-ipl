using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Players;
using IPLLegends.Rules;
using IPLLegends.Tournament;
namespace IPLLegends.Persistence
{
    public sealed class CareerSaveService
    {
        private const int CurrentSchemaVersion = 5;
        private readonly string directory;
        public CareerSaveService(string rootDirectory = null)
        {
            directory = string.IsNullOrWhiteSpace(rootDirectory)
                ? Path.Combine(Application.persistentDataPath, "IPL_LEGENDS", "Careers") : rootDirectory;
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
            if (career.tournament == null) career.tournament = new TournamentSnapshot();
            career.tournament = TournamentService.FromSnapshot(career.tournament).ExportSnapshot();
            career.squad = career.squad ?? new List<PlayerRecord>();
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
            if (career.latestMatchDelivery != null)
            {
                MatchDeliveryEvent delivery = career.latestMatchDelivery;
                if (string.IsNullOrWhiteSpace(delivery.matchId) || string.IsNullOrWhiteSpace(delivery.deliveryId) ||
                    delivery.inningsNumber < 1 || delivery.inningsNumber > 2 || delivery.outcome == null ||
                    delivery.score.runs < 0 || delivery.score.wickets < 0 || delivery.score.legalBalls < 0)
                    throw new InvalidDataException("Latest match delivery checkpoint is invalid.");
                delivery.outcome.Validate();
            }
            if (career.latestMatchResult != null &&
                (string.IsNullOrWhiteSpace(career.latestMatchResult.matchId) ||
                 career.latestMatchResult.oversPerSide != 5 && career.latestMatchResult.oversPerSide != 10 &&
                 career.latestMatchResult.oversPerSide != 20))
                throw new InvalidDataException("Latest match result is invalid.");
            career.completedMilestones = career.completedMilestones ?? new List<string>();
            career.schemaVersion = CurrentSchemaVersion;
            FranchiseService.ValidateBranding(career.franchise.branding);
            return career;
        }
    }
}