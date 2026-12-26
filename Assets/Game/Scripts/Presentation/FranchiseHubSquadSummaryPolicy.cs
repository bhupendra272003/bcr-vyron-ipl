using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>Read-only franchise hub summary derived from persisted squad and Playing XI data.</summary>
    public static class FranchiseHubSquadSummaryPolicy
    {
        public static int GetRegisteredPlayerCount(CareerSave career)
        {
            if (career == null || career.squad == null) return 0;
            int count = 0;
            foreach (PlayerRecord player in career.squad)
                if (player != null && !string.IsNullOrWhiteSpace(player.playerId)) count++;
            return count;
        }

        public static bool CanRegisterPlayer(CareerSave career)
        {
            return career != null && career.franchise != null &&
                !string.IsNullOrWhiteSpace(career.franchise.franchiseId) &&
                GetRegisteredPlayerCount(career) < CareerSquadService.DefaultMaximumSquadSize;
        }

        public static bool HasValidPlayingXI(CareerSave career)
        {
            return career != null && PlayingXISelectionPolicy.Validate(career, career.playingXI).IsValid;
        }

        public static string GetSummary(CareerSave career)
        {
            if (career == null) return "CAREER UNAVAILABLE";
            return "SQUAD  " + GetRegisteredPlayerCount(career) + "/" +
                CareerSquadService.DefaultMaximumSquadSize + "   •   PLAYING XI  " +
                (HasValidPlayingXI(career) ? "READY" : "NOT READY");
        }
    }
}
