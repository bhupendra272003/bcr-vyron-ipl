using System;
using System.Collections.Generic;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    [Serializable]
    public sealed class MatchBootstrapData
    {
        public string matchId;
        public int oversPerInnings;
        public string firstBattingTeamId;
        public string secondBattingTeamId;
        public string firstBattingTeamName;
        public string secondBattingTeamName;
        public List<PlayerRecord> firstBattingXI = new List<PlayerRecord>();
        public List<PlayerRecord> secondBattingXI = new List<PlayerRecord>();
        public string openingStrikerId;
        public string openingNonStrikerId;
        public string openingBowlerId;
    }

    public sealed class MatchBootstrapResult
    {
        public MatchBootstrapData Data { get; internal set; }
        public List<string> Errors { get; } = new List<string>();
        public bool IsValid => Data != null && Errors.Count == 0;
    }

    /// <summary>Builds a match only from two distinct, locally saved and validated franchise careers.</summary>
    public static class MatchBootstrapService
    {
        public static MatchBootstrapResult Create(CareerSave home, CareerSave away, int oversPerInnings,
            bool homeBatsFirst)
        {
            var result = new MatchBootstrapResult();
            if (home == null || away == null)
            {
                result.Errors.Add("Choose both a home career and an opponent career.");
                return result;
            }
            if (home.franchise == null || away.franchise == null ||
                string.IsNullOrWhiteSpace(home.franchise.franchiseId) ||
                string.IsNullOrWhiteSpace(away.franchise.franchiseId) ||
                home.franchise.branding == null || away.franchise.branding == null ||
                string.IsNullOrWhiteSpace(home.franchise.branding.franchiseName) ||
                string.IsNullOrWhiteSpace(away.franchise.branding.franchiseName))
            {
                result.Errors.Add("Both careers must contain a valid franchise identity.");
                return result;
            }
            if (string.Equals(home.franchise.franchiseId, away.franchise.franchiseId, StringComparison.Ordinal))
                result.Errors.Add("A franchise cannot play against itself.");
            if (oversPerInnings != 5 && oversPerInnings != 10 && oversPerInnings != 20)
                result.Errors.Add("Match format must be 5, 10 or 20 overs.");
            PlayingXIValidationResult homeValidation = PlayingXISelectionPolicy.Validate(home, home.playingXI);
            PlayingXIValidationResult awayValidation = PlayingXISelectionPolicy.Validate(away, away.playingXI);
            if (!homeValidation.IsValid)
                result.Errors.Add("Home Playing XI: " + string.Join(" ", homeValidation.Errors));
            if (!awayValidation.IsValid)
                result.Errors.Add("Opponent Playing XI: " + string.Join(" ", awayValidation.Errors));
            if (result.Errors.Count > 0) return result;

            var homePlayers = Resolve(home, home.playingXI.playerIds);
            var awayPlayers = Resolve(away, away.playingXI.playerIds);
            var allIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (PlayerRecord player in homePlayers) allIds.Add(player.playerId);
            foreach (PlayerRecord player in awayPlayers)
                if (!allIds.Add(player.playerId))
                    result.Errors.Add("Player IDs must be unique across both match teams.");
            if (result.Errors.Count > 0) return result;

            CareerSave first = homeBatsFirst ? home : away;
            CareerSave second = homeBatsFirst ? away : home;
            List<PlayerRecord> firstXI = homeBatsFirst ? homePlayers : awayPlayers;
            List<PlayerRecord> secondXI = homeBatsFirst ? awayPlayers : homePlayers;
            PlayingXISelection firstSelection = first.playingXI;
            PlayingXISelection secondSelection = second.playingXI;
            result.Data = new MatchBootstrapData
            {
                matchId = Guid.NewGuid().ToString("N"),
                oversPerInnings = oversPerInnings,
                firstBattingTeamId = first.franchise.franchiseId,
                secondBattingTeamId = second.franchise.franchiseId,
                firstBattingTeamName = first.franchise.branding.franchiseName,
                secondBattingTeamName = second.franchise.branding.franchiseName,
                firstBattingXI = firstXI,
                secondBattingXI = secondXI,
                openingStrikerId = firstSelection.openingStrikerId,
                openingNonStrikerId = firstSelection.openingNonStrikerId,
                openingBowlerId = secondSelection.openingBowlerId
            };
            return result;
        }

        private static List<PlayerRecord> Resolve(CareerSave career, IList<string> ids)
        {
            var result = new List<PlayerRecord>();
            List<PlayerRecord> squad = career.squad ?? new List<PlayerRecord>();
            foreach (string id in ids)
            {
                PlayerRecord player = squad.Find(p => p != null && p.playerId == id);
                if (player != null) result.Add(player);
            }
            return result;
        }
    }

    /// <summary>Scene bridge consumes the validated bootstrap context after the stadium scene loads.</summary>
    public sealed class MatchBootstrapSceneBridge : UnityEngine.MonoBehaviour
    {
        private void Start()
        {
            MatchBootstrapData data = MatchBootstrapContext.Current;
            if (data == null)
            {
                UnityEngine.Debug.LogError("No validated offline match setup was supplied. Return to Match Setup.");
                return;
            }
            MatchFlowCoordinator coordinator = FindObjectOfType<MatchFlowCoordinator>();
            MatchLifecycleScreenPresenter presenter = FindObjectOfType<MatchLifecycleScreenPresenter>();
            if (coordinator == null || presenter == null)
            {
                UnityEngine.Debug.LogError("Match bootstrap requires the match coordinator and lifecycle presenter.");
                return;
            }
            if (!coordinator.ConfigureMatchBootstrap(data))
            {
                UnityEngine.Debug.LogError("The match coordinator rejected the validated match setup.");
                return;
            }
            presenter.Configure(coordinator, data.secondBattingXI, data.firstBattingXI);
            MatchRosterIdentityBinder rosterBinder = FindObjectOfType<MatchRosterIdentityBinder>();
            if (rosterBinder == null || !rosterBinder.Configure(coordinator))
            {
                UnityEngine.Debug.LogError("Match bootstrap could not bind selected player IDs to live batter and crease scene identities.");
                return;
            }
        }
    }

    public static class MatchBootstrapContext
    {
        public static MatchBootstrapData Current { get; private set; }
        public static void Set(MatchBootstrapData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            Current = data;
        }
        public static void Clear() { Current = null; }
    }
}