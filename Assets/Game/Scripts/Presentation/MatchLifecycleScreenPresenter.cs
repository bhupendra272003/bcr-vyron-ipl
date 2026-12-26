using System;
using System.Collections.Generic;
using IPLLegends.Players;
using IPLLegends.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Inspector-wired innings-break and result screens. The caller supplies the actual
    /// second-innings team rosters; this component never fabricates player identities.
    /// </summary>
    public sealed class MatchLifecycleScreenPresenter : MonoBehaviour
    {
        [Header("Coordinator and panels")]
        [SerializeField] private MatchFlowCoordinator matchCoordinator;
        [SerializeField] private CanvasGroup inningsBreakPanel;
        [SerializeField] private CanvasGroup matchResultPanel;

        [Header("Innings break")]
        [SerializeField] private Text inningsBreakTitle;
        [SerializeField] private Text firstInningsScoreText;
        [SerializeField] private Text targetText;
        [SerializeField] private Dropdown strikerDropdown;
        [SerializeField] private Dropdown nonStrikerDropdown;
        [SerializeField] private Dropdown openingBowlerDropdown;
        [SerializeField] private Button startSecondInningsButton;
        [SerializeField] private Text selectionStatusText;

        [Header("Match result")]
        [SerializeField] private Text resultSummaryText;
        [SerializeField] private Text firstInningsResultText;
        [SerializeField] private Text secondInningsResultText;
        [SerializeField] private Text resultDetailText;

        private readonly List<PlayerRecord> battingOptions = new List<PlayerRecord>();
        private readonly List<PlayerRecord> bowlingOptions = new List<PlayerRecord>();
        private bool configured;
        private bool handlingTransition;

        private void Awake()
        {
            if (startSecondInningsButton != null)
                startSecondInningsButton.onClick.AddListener(StartSecondInningsFromSelection);
            SetPanel(inningsBreakPanel, false);
            SetPanel(matchResultPanel, false);
            RefreshStartButton();
        }

        private void OnEnable()
        {
            if (matchCoordinator != null)
                matchCoordinator.StateChanged += HandleMatchStateChanged;
        }

        private void OnDisable()
        {
            if (matchCoordinator != null)
                matchCoordinator.StateChanged -= HandleMatchStateChanged;
        }

        private void OnDestroy()
        {
            if (startSecondInningsButton != null)
                startSecondInningsButton.onClick.RemoveListener(StartSecondInningsFromSelection);
        }

        /// <summary>
        /// Configure with the roster belonging to the team batting second and the team
        /// bowling second. Lists must already be scoped to the two selected match teams.
        /// </summary>
        public void Configure(MatchFlowCoordinator coordinator,
            IList<PlayerRecord> secondInningsBattingRoster,
            IList<PlayerRecord> secondInningsBowlingRoster)
        {
            if (coordinator == null) throw new ArgumentNullException(nameof(coordinator));
            matchCoordinator = coordinator;
            CopyValidPlayers(secondInningsBattingRoster, battingOptions, false);
            CopyValidPlayers(secondInningsBowlingRoster, bowlingOptions, true);
            configured = battingOptions.Count >= 2 && bowlingOptions.Count >= 1;
            PopulateDropdown(strikerDropdown, battingOptions, "Select opening striker");
            PopulateDropdown(nonStrikerDropdown, battingOptions, "Select non-striker");
            PopulateDropdown(openingBowlerDropdown, bowlingOptions, "Select opening bowler");
            RefreshStartButton();
            SetStatus(configured
                ? "Choose two different batters and an eligible bowler."
                : "Roster setup needs at least two batters and one eligible bowler.");
            if (isActiveAndEnabled)
            {
                matchCoordinator.StateChanged -= HandleMatchStateChanged;
                matchCoordinator.StateChanged += HandleMatchStateChanged;
            }
        }

        private void HandleMatchStateChanged(MatchFlowState state)
        {
            if (handlingTransition || matchCoordinator == null || state != MatchFlowState.InningsComplete)
                return;

            if (matchCoordinator.SessionPhase == MatchSessionPhase.FirstInningsAwaitingClose)
            {
                RenderInningsBreak();
            }
            else if (matchCoordinator.SessionPhase == MatchSessionPhase.SecondInningsAwaitingClose)
            {
                handlingTransition = true;
                bool finalized = matchCoordinator.FinalizeMatch();
                handlingTransition = false;
                if (finalized) RenderMatchResult(matchCoordinator.MatchResult);
                else SetStatus("The second innings is complete, but match finalization is waiting for a valid session state.");
            }
        }

        private void RenderInningsBreak()
        {
            InningsSnapshot score = matchCoordinator.Score;
            SetText(inningsBreakTitle, "INNINGS BREAK");
            SetText(firstInningsScoreText, "FIRST INNINGS  " + score.runs + "/" + score.wickets +
                "  (" + FormatOvers(score.legalBalls) + " overs)");
            SetText(targetText, "CHASE TARGET  " + (score.runs + 1));
            SetPanel(matchResultPanel, false);
            SetPanel(inningsBreakPanel, true);
            RefreshStartButton();
        }

        public void StartSecondInningsFromSelection()
        {
            if (!configured || matchCoordinator == null)
            {
                SetStatus("Configure both team rosters before starting the chase.");
                return;
            }

            PlayerRecord striker = SelectedPlayer(strikerDropdown, battingOptions);
            PlayerRecord nonStriker = SelectedPlayer(nonStrikerDropdown, battingOptions);
            PlayerRecord bowler = SelectedPlayer(openingBowlerDropdown, bowlingOptions);
            if (!InningsBreakSelectionPolicy.IsValidOpeningSelection(striker, nonStriker, bowler))
            {
                SetStatus("Select two different batters and an eligible bowling player.");
                RefreshStartButton();
                return;
            }

            bool started = matchCoordinator.StartSecondInnings(
                striker.playerId, DisplayName(striker),
                nonStriker.playerId, DisplayName(nonStriker),
                bowler.playerId, DisplayName(bowler));

            if (!started)
            {
                SetStatus("The second innings could not start. Check the match-flow state and selections.");
                return;
            }

            SetPanel(inningsBreakPanel, false);
            SetStatus("Second innings started. Target: " + matchCoordinator.TargetRuns);
        }

        private void RenderMatchResult(MatchResult result)
        {
            if (result == null)
            {
                SetStatus("Match completed, but no result snapshot was returned.");
                return;
            }

            SetText(resultSummaryText, result.summary);
            SetText(firstInningsResultText, result.firstBattingTeamId + "  " +
                result.firstInningsRuns + "/" + result.firstInningsWickets + "  (" +
                FormatOvers(result.firstInningsLegalBalls) + " overs)");
            SetText(secondInningsResultText, result.secondBattingTeamId + "  " +
                result.secondInningsRuns + "/" + result.secondInningsWickets + "  (" +
                FormatOvers(result.secondInningsLegalBalls) + " overs)");
            string detail = result.resultType == MatchResultType.Tie
                ? "RESULT  TIE"
                : "WINNER  " + (string.IsNullOrWhiteSpace(result.winnerTeamId) ? "—" : result.winnerTeamId);
            if (result.firstInningsAllOut) detail += "\nFirst innings ended all out";
            if (result.secondInningsAllOut) detail += "\nSecond innings ended all out";
            SetText(resultDetailText, detail);
            SetPanel(inningsBreakPanel, false);
            SetPanel(matchResultPanel, true);
        }

        private void RefreshStartButton()
        {
            if (startSecondInningsButton == null) return;
            PlayerRecord striker = SelectedPlayer(strikerDropdown, battingOptions);
            PlayerRecord nonStriker = SelectedPlayer(nonStrikerDropdown, battingOptions);
            PlayerRecord bowler = SelectedPlayer(openingBowlerDropdown, bowlingOptions);
            startSecondInningsButton.interactable = configured &&
                InningsBreakSelectionPolicy.IsValidOpeningSelection(striker, nonStriker, bowler);
        }

        private static void CopyValidPlayers(IList<PlayerRecord> source,
            List<PlayerRecord> destination, bool bowlingOnly)
        {
            destination.Clear();
            if (source == null) return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (PlayerRecord player in source)
            {
                if (player == null || string.IsNullOrWhiteSpace(player.playerId) ||
                    string.IsNullOrWhiteSpace(player.displayName) || !seen.Add(player.playerId))
                    continue;
                if (bowlingOnly && !InningsBreakSelectionPolicy.CanOpenBowl(player)) continue;
                destination.Add(player);
            }
        }

        private void PopulateDropdown(Dropdown dropdown, IList<PlayerRecord> players, string placeholder)
        {
            if (dropdown == null) return;
            var labels = new List<string> { placeholder };
            foreach (PlayerRecord player in players) labels.Add(DisplayName(player));
            dropdown.ClearOptions();
            dropdown.AddOptions(labels);
            dropdown.value = 0;
            dropdown.RefreshShownValue();
            dropdown.onValueChanged.RemoveListener(HandleDropdownChanged);
            dropdown.onValueChanged.AddListener(HandleDropdownChanged);
        }

        private void HandleDropdownChanged(int ignored)
        {
            RefreshStartButton();
        }

        private static PlayerRecord SelectedPlayer(Dropdown dropdown, IList<PlayerRecord> options)
        {
            if (dropdown == null || options == null || dropdown.value <= 0 ||
                dropdown.value > options.Count) return null;
            return options[dropdown.value - 1];
        }

        private static string DisplayName(PlayerRecord player)
        {
            return player == null ? string.Empty : player.displayName.Trim();
        }

        private static string FormatOvers(int legalBalls)
        {
            int safeBalls = Math.Max(0, legalBalls);
            return (safeBalls / 6) + "." + (safeBalls % 6);
        }

        private static void SetPanel(CanvasGroup panel, bool visible)
        {
            if (panel == null) return;
            panel.alpha = visible ? 1f : 0f;
            panel.interactable = visible;
            panel.blocksRaycasts = visible;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null) target.text = value ?? string.Empty;
        }

        private void SetStatus(string value)
        {
            SetText(selectionStatusText, value);
        }
    }

    /// <summary>Small pure policy surface used by both the UI and EditMode tests.</summary>
    public static class InningsBreakSelectionPolicy
    {
        public static bool CanOpenBowl(PlayerRecord player)
        {
            return PlayingXISelectionPolicy.CanBowl(player);
        }

        public static bool IsValidOpeningSelection(PlayerRecord striker,
            PlayerRecord nonStriker, PlayerRecord bowler)
        {
            return striker != null && nonStriker != null && bowler != null &&
                   !string.IsNullOrWhiteSpace(striker.playerId) &&
                   !string.IsNullOrWhiteSpace(nonStriker.playerId) &&
                   !string.IsNullOrWhiteSpace(bowler.playerId) &&
                   !string.Equals(striker.playerId, nonStriker.playerId, StringComparison.Ordinal) &&
                   CanOpenBowl(bowler);
        }
    }
}
