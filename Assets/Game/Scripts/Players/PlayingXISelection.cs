using System;
using System.Collections.Generic;
using IPLLegends.Persistence;
namespace IPLLegends.Players
{
    [Serializable]
    public sealed class PlayingXISelection
    {
        public List<string> playerIds = new List<string>();
        public string captainId;
        public string wicketKeeperId;
        public string openingStrikerId;
        public string openingNonStrikerId;
        public string openingBowlerId;
        public long savedUtcTicks;
    }
    public sealed class PlayingXIValidationResult
    {
        public bool IsValid => Errors.Count == 0;
        public List<string> Errors { get; } = new List<string>();
        public int OverseasCount { get; internal set; }
    }
    public static class PlayingXISelectionPolicy
    {
        public const int RequiredPlayers = 11;
        public const int MaximumOverseasPlayers = 4;
        public const int MinimumBowlingOptions = 5;
        public static PlayingXIValidationResult Validate(CareerSave career, PlayingXISelection selection)
        {
            var result = new PlayingXIValidationResult();
            if (career == null || career.franchise == null || string.IsNullOrWhiteSpace(career.franchise.franchiseId))
            { result.Errors.Add("A valid franchise career is required."); return result; }
            if (selection == null || selection.playerIds == null)
            { result.Errors.Add("Select a playing XI first."); return result; }
            if (selection.playerIds.Count != RequiredPlayers) result.Errors.Add("A playing XI must contain exactly 11 players.");
            var squad = career.squad ?? new List<PlayerRecord>();
            var byId = new Dictionary<string, PlayerRecord>(StringComparer.Ordinal);
            foreach (PlayerRecord p in squad)
                if (p != null && !string.IsNullOrWhiteSpace(p.playerId) && !byId.ContainsKey(p.playerId)) byId.Add(p.playerId, p);
            var selected = new Dictionary<string, PlayerRecord>(StringComparer.Ordinal);
            foreach (string id in selection.playerIds)
            {
                if (string.IsNullOrWhiteSpace(id)) { result.Errors.Add("The XI contains an empty player ID."); continue; }
                if (selected.ContainsKey(id)) { result.Errors.Add("Duplicate player in XI: " + id); continue; }
                PlayerRecord p;
                if (!byId.TryGetValue(id, out p)) { result.Errors.Add("Selected player is not in this career squad: " + id); continue; }
                if (p.contract == null || !p.contract.IsActive ||
                    !string.Equals(p.contract.franchiseId, career.franchise.franchiseId, StringComparison.Ordinal))
                { result.Errors.Add(p.displayName + " does not have an active contract with this franchise."); continue; }
                if (!PlayerEligibilityPolicy.IsEligible(p.countryCode))
                { result.Errors.Add(p.displayName + " has an ineligible nationality."); continue; }
                if (PlayerEligibilityPolicy.CountsAsOverseas(p.countryCode)) result.OverseasCount++;
                selected.Add(id, p);
            }
            if (result.OverseasCount > MaximumOverseasPlayers) result.Errors.Add("A playing XI may contain no more than four overseas players.");
            int bowlingOptions = 0;
            foreach (PlayerRecord selectedPlayer in selected.Values)
                if (CountsAsBowlingOption(selectedPlayer)) bowlingOptions++;
            if (bowlingOptions < MinimumBowlingOptions)
                result.Errors.Add("A playing XI must include at least five bowling options (bowlers or bowling-capable all-rounders).");
            Require(selected, selection.captainId, "Captain", result);
            PlayerRecord keeper = Require(selected, selection.wicketKeeperId, "Wicketkeeper", result);
            PlayerRecord striker = Require(selected, selection.openingStrikerId, "Opening striker", result);
            PlayerRecord nonStriker = Require(selected, selection.openingNonStrikerId, "Opening non-striker", result);
            PlayerRecord bowler = Require(selected, selection.openingBowlerId, "Opening bowler", result);
            if (keeper != null && keeper.role != PlayerRole.WicketKeeperBatter &&
                (keeper.attributes == null || keeper.attributes.wicketKeeping < 60))
                result.Errors.Add("Wicketkeeper must have the keeper role or a wicketkeeping rating of at least 60.");
            if (striker != null && nonStriker != null && striker.playerId == nonStriker.playerId)
                result.Errors.Add("Opening batters must be different players.");
            if (bowler != null && (bowler.playerId == selection.wicketKeeperId || (bowler.condition != null && bowler.condition.injuryStatus == PlayerInjuryStatus.Injured))) result.Errors.Add("Opening bowler must be a non-wicketkeeper who is not injured.");
            return result;
        }
        public static bool CountsAsBowlingOption(PlayerRecord p)
        {
            if (p == null || string.IsNullOrWhiteSpace(p.playerId)) return false;
            if (p.condition != null && p.condition.injuryStatus == PlayerInjuryStatus.Injured) return false;
            if (p.role == PlayerRole.Bowler || p.role == PlayerRole.BowlingAllRounder ||
                p.role == PlayerRole.AllRounder) return true;
            // A genuine part-timer needs both a recorded bowling style and usable skill.
            // The default rating alone must not turn every batter into a bowling option.
            return p.attributes != null && p.bowlingStyle != BowlingStyle.None && p.attributes.bowling >= 45;
        }
        public static bool CanBowl(PlayerRecord p) => CountsAsBowlingOption(p);
        private static PlayerRecord Require(Dictionary<string, PlayerRecord> selected, string id, string label, PlayingXIValidationResult result)
        {
            if (string.IsNullOrWhiteSpace(id)) { result.Errors.Add(label + " must be assigned."); return null; }
            PlayerRecord p;
            if (!selected.TryGetValue(id, out p)) { result.Errors.Add(label + " must be one of the selected XI."); return null; }
            return p;
        }
    }
    public sealed class PlayingXISelectionService
    {
        private readonly CareerSaveService saves;
        public PlayingXISelectionService(CareerSaveService saves) { this.saves = saves ?? throw new ArgumentNullException(nameof(saves)); }
        public PlayingXIValidationResult Save(string careerId, PlayingXISelection selection)
        {
            CareerSave career = saves.LoadCareer(careerId);
            if (career == null) throw new InvalidOperationException("The requested career does not exist.");
            PlayingXIValidationResult result = PlayingXISelectionPolicy.Validate(career, selection);
            if (!result.IsValid) return result;
            selection.savedUtcTicks = DateTime.UtcNow.Ticks;
            career.playingXI = selection;
            saves.SaveCareer(career);
            return result;
        }
        public PlayingXISelection Load(string careerId)
        {
            CareerSave career = saves.LoadCareer(careerId);
            return career == null ? null : career.playingXI;
        }
    }
}