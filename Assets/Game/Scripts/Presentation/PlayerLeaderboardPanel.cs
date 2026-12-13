using System.Collections.Generic;
using System.Text;
using IPLLegends.Players;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>Renders season-wide or franchise-scoped rankings from the supplied performance ledger.</summary>
    public sealed class PlayerLeaderboardPanel : MonoBehaviour
    {
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private Dropdown categoryDropdown;
        [SerializeField] private Dropdown teamDropdown;
        [SerializeField] private Text leaderboardText;
        [SerializeField] private List<string> franchiseIds = new List<string>();

        private PlayerPerformanceLedger seasonLedger;

        private readonly List<PerformanceCategory> categories = new List<PerformanceCategory>
        {
            PerformanceCategory.OrangeCap, PerformanceCategory.PurpleCap, PerformanceCategory.MostFours,
            PerformanceCategory.MostSixes, PerformanceCategory.BestStrikeRate, PerformanceCategory.BestBattingAverage,
            PerformanceCategory.BestEconomy, PerformanceCategory.BestBowlingFigures, PerformanceCategory.MostDotBalls,
            PerformanceCategory.MostMaidens, PerformanceCategory.MostCatches,
            PerformanceCategory.MostRunOuts, PerformanceCategory.MostStumpings, PerformanceCategory.TopFielder
        };

        private void Awake()
        {
            NormalizeFranchiseIds();
            PopulateOptions();
        }

        private void OnEnable()
        {
            if (categoryDropdown != null) categoryDropdown.onValueChanged.AddListener(OnSelectionChanged);
            if (teamDropdown != null) teamDropdown.onValueChanged.AddListener(OnSelectionChanged);
            if (matchFlow != null) matchFlow.DeliveryScored += OnDeliveryScored;
            Refresh();
        }

        private void OnDisable()
        {
            if (categoryDropdown != null) categoryDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            if (teamDropdown != null) teamDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            if (matchFlow != null) matchFlow.DeliveryScored -= OnDeliveryScored;
        }

        /// <summary>Inject the career's shared season ledger, rather than showing only one scene-local match ledger.</summary>
        public void Configure(PlayerPerformanceLedger sharedSeasonLedger, IList<string> teamIds = null)
        {
            seasonLedger = sharedSeasonLedger;
            franchiseIds = teamIds == null ? new List<string>() : new List<string>(teamIds);
            NormalizeFranchiseIds();
            PopulateOptions();
            Refresh();
        }

        public void SetSeasonLedger(PlayerPerformanceLedger sharedSeasonLedger)
        {
            seasonLedger = sharedSeasonLedger;
            Refresh();
        }

        public void Refresh()
        {
            if (leaderboardText == null) return;
            PlayerPerformanceLedger ledger = seasonLedger ?? (matchFlow != null ? matchFlow.Performance : null);
            if (ledger == null)
            {
                leaderboardText.text = "Season performance ledger is not assigned.";
                return;
            }

            int categoryIndex = categoryDropdown == null ? 0 : Mathf.Clamp(categoryDropdown.value, 0, categories.Count - 1);
            int teamIndex = teamDropdown == null ? 0 : Mathf.Clamp(teamDropdown.value, 0, franchiseIds.Count);
            string teamId = teamIndex == 0 ? null : franchiseIds[teamIndex - 1];
            List<LeaderboardEntry> entries = ledger.GetLeaderboard(categories[categoryIndex], teamId);
            var text = new StringBuilder();
            text.AppendLine(Title(categories[categoryIndex]));
            text.AppendLine(string.IsNullOrEmpty(teamId) ? "Season leaderboard" : "Team: " + teamId);
            text.AppendLine("--------------------------------");
            foreach (var entry in entries)
            {
                var player = entry.performance;
                text.Append(entry.rank).Append(". ")
                    .Append(string.IsNullOrWhiteSpace(player.displayName) ? player.playerId : player.displayName)
                    .Append("  ").Append(Primary(categories[categoryIndex], player)).AppendLine();
            }
            if (entries.Count == 0) text.AppendLine("No qualified player records yet.");
            leaderboardText.text = text.ToString();
        }

        private void NormalizeFranchiseIds()
        {
            if (franchiseIds == null) franchiseIds = new List<string>();
            var unique = new List<string>();
            var seen = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (string id in franchiseIds)
                if (!string.IsNullOrWhiteSpace(id) && seen.Add(id.Trim())) unique.Add(id.Trim());
            franchiseIds = unique;
        }

        private void PopulateOptions()
        {
            if (categoryDropdown != null)
            {
                categoryDropdown.ClearOptions();
                var labels = new List<string>();
                foreach (var category in categories) labels.Add(Title(category));
                categoryDropdown.AddOptions(labels);
                categoryDropdown.value = 0;
                categoryDropdown.RefreshShownValue();
            }
            if (teamDropdown != null)
            {
                teamDropdown.ClearOptions();
                var labels = new List<string> { "Season" };
                foreach (var id in franchiseIds) labels.Add(id);
                teamDropdown.AddOptions(labels);
                teamDropdown.value = 0;
                teamDropdown.RefreshShownValue();
            }
        }

        private void OnSelectionChanged(int value) => Refresh();
        private void OnDeliveryScored(IPLLegends.Rules.DeliveryOutcome outcome) => Refresh();

        private static string Primary(PerformanceCategory category, PlayerPerformanceRecord player)
        {
            switch (category)
            {
                case PerformanceCategory.OrangeCap: return player.runs + " runs";
                case PerformanceCategory.PurpleCap: return player.wickets + " wickets";
                case PerformanceCategory.MostFours: return player.fours + " fours";
                case PerformanceCategory.MostSixes: return player.sixes + " sixes";
                case PerformanceCategory.BestStrikeRate: return player.StrikeRate.ToString("0.0") + " SR";
                case PerformanceCategory.BestBattingAverage: return player.BattingAverage.ToString("0.0") + " avg";
                case PerformanceCategory.BestEconomy: return player.Economy.ToString("0.00") + " econ";
                case PerformanceCategory.BestBowlingFigures: return player.wickets + "/" + player.runsConceded;
                case PerformanceCategory.MostDotBalls: return player.dotBalls + " dot balls";
                case PerformanceCategory.MostMaidens: return player.maidens + " maidens";
                case PerformanceCategory.MostCatches: return player.catches + " catches";
                case PerformanceCategory.MostRunOuts: return player.runOuts + " run-outs";
                case PerformanceCategory.MostStumpings: return player.stumpings + " stumpings";
                case PerformanceCategory.TopFielder: return player.FieldingImpact + " impact";
                default: return string.Empty;
            }
        }

        private static string Title(PerformanceCategory category)
        {
            switch (category)
            {
                case PerformanceCategory.OrangeCap: return "Orange Cap — Top Run Scorers";
                case PerformanceCategory.PurpleCap: return "Purple Cap — Top Wicket Takers";
                case PerformanceCategory.MostFours: return "Most Fours";
                case PerformanceCategory.MostSixes: return "Most Sixes";
                case PerformanceCategory.BestStrikeRate: return "Best Strike Rate";
                case PerformanceCategory.BestBattingAverage: return "Best Batting Average";
                case PerformanceCategory.BestEconomy: return "Best Bowling Economy";
                case PerformanceCategory.BestBowlingFigures: return "Best Bowling Figures";
                case PerformanceCategory.MostDotBalls: return "Most Dot Balls";
                case PerformanceCategory.MostMaidens: return "Most Maiden Overs";
                case PerformanceCategory.MostCatches: return "Most Catches";
                case PerformanceCategory.MostRunOuts: return "Most Run-outs";
                case PerformanceCategory.MostStumpings: return "Most Stumpings";
                case PerformanceCategory.TopFielder: return "Top Fielder";
                default: return category.ToString();
            }
        }
    }
}