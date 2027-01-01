using System;
using System.Collections.Generic;
using IPLLegends.Persistence;
namespace IPLLegends.Players
{
    public sealed class CareerSquadResult
    {
        public bool Success { get; internal set; }
        public IReadOnlyList<string> Errors => errors;
        private readonly List<string> errors = new List<string>();
        internal void AddError(string error) { errors.Add(error); }
    }
    /// <summary>Career-local squad registration. Requires real player data and an active matching franchise contract.</summary>
    public sealed class CareerSquadService
    {
        public const int DefaultMaximumSquadSize = 25;
        public const int DefaultMaximumOverseasPlayers = 8;
        private readonly CareerSaveService saves;
        private readonly int maximumSquadSize;
        private readonly int maximumOverseasPlayers;
        public CareerSquadService(CareerSaveService saves,
            int maximumSquadSize = DefaultMaximumSquadSize,
            int maximumOverseasPlayers = DefaultMaximumOverseasPlayers)
        {
            this.saves = saves ?? throw new ArgumentNullException(nameof(saves));
            if (maximumSquadSize < 1) throw new ArgumentOutOfRangeException(nameof(maximumSquadSize));
            if (maximumOverseasPlayers < 0) throw new ArgumentOutOfRangeException(nameof(maximumOverseasPlayers));
            this.maximumSquadSize = maximumSquadSize;
            this.maximumOverseasPlayers = maximumOverseasPlayers;
        }
        public List<PlayerRecord> GetSquad(string careerId)
        {
            CareerSave career = RequireCareer(careerId);
            return new List<PlayerRecord>(career.squad);
        }
        public CareerSquadResult RegisterPlayer(string careerId, PlayerRecord player)
        {
            var result = new CareerSquadResult();
            CareerSave career = RequireCareer(careerId);
            if (player == null) { result.AddError("Player record is required."); return result; }
            player.Normalize();
            if (player.contract == null || !player.contract.IsActive ||
                !string.Equals(player.contract.franchiseId, career.franchise.franchiseId, StringComparison.Ordinal))
            {
                result.AddError("Player must have an active contract with this career's franchise.");
                return result;
            }
            var candidate = new List<PlayerRecord>(career.squad);
            candidate.Add(player);
            PlayerRegistrationResult validation = PlayerRegistrationValidator.Validate(candidate, maximumSquadSize, maximumOverseasPlayers);
            if (!validation.IsValid)
            {
                foreach (string error in validation.Errors) result.AddError(error);
                return result;
            }
            career.squad = candidate;
            saves.SaveCareer(career);
            result.Success = true;
            return result;
        }
        /// <summary>Creates a player record from explicitly supplied user/catalogue data and contracts it to this career.</summary>
        public CareerSquadResult CreateAndRegisterPlayer(string careerId, string displayName, string countryCode,
            string countryName, int age, PlayerRole role, long salary, int seasons)
        {
            var result = new CareerSquadResult();
            if (string.IsNullOrWhiteSpace(displayName)) { result.AddError("Player name is required."); return result; }
            if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Trim().Length != 3)
            { result.AddError("Use a three-letter country code."); return result; }
            if (string.IsNullOrWhiteSpace(countryName)) { result.AddError("Country name is required."); return result; }
            if (age < 16 || age > 50) { result.AddError("Player age must be between 16 and 50."); return result; }
            if (!Enum.IsDefined(typeof(PlayerRole), role)) { result.AddError("Player role is invalid."); return result; }
            if (salary <= 0) { result.AddError("Contract salary must be positive."); return result; }
            if (seasons < 1) { result.AddError("Contract duration must be at least one season."); return result; }
            CareerSave career = RequireCareer(careerId);
            PlayerRecord player = PlayerRecord.Create(displayName, countryCode, countryName, age, role);
            player.contract = PlayerContract.Create(career.franchise.franchiseId, salary, seasons);
            return RegisterPlayer(careerId, player);
        }
        public bool ReleasePlayer(string careerId, string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Player ID is required.", nameof(playerId));
            CareerSave career = RequireCareer(careerId);
            PlayerRecord player = career.squad.Find(x => x != null && string.Equals(x.playerId, playerId, StringComparison.Ordinal));
            if (player == null) return false;
            if (player.contract != null)
            {
                player.contract.status = PlayerContractStatus.Released;
                player.contract.franchiseId = string.Empty;
            }
            career.squad.Remove(player);
            if (career.playingXI != null && career.playingXI.playerIds != null &&
                career.playingXI.playerIds.Contains(playerId))
                career.playingXI = null;
            saves.SaveCareer(career);
            return true;
        }
        private CareerSave RequireCareer(string careerId)
        {
            CareerSave career = saves.LoadCareer(careerId);
            if (career == null) throw new InvalidOperationException("The requested career does not exist.");
            if (career.franchise == null || string.IsNullOrWhiteSpace(career.franchise.franchiseId))
                throw new InvalidOperationException("The career has no valid franchise identity.");
            if (career.squad == null) career.squad = new List<PlayerRecord>();
            return career;
        }
    }
}