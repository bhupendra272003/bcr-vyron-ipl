using System;
using System.Collections.Generic;
using IPLLegends.Tournament;
using IPLLegends.Players;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Local tournament hub presenter. The tournament domain service remains authoritative;
    /// the match launcher subscribes to FixtureSelected and opens the selected match.
    /// </summary>
    public sealed class TournamentHubPanel : MonoBehaviour
    {
        [SerializeField] private Text[] pointsTableRows;
        [SerializeField] private Dropdown fixturesDropdown;
        [SerializeField] private Text fixtureDetailsText;
        [SerializeField] private Text tournamentStatusText;
        [SerializeField] private Text championText;
        [SerializeField] private Button generatePlayoffsButton;
        [SerializeField] private PlayerAwardsPanel playerAwardsPanel;

        private PlayerPerformanceLedger seasonPerformanceLedger;

        private TournamentService tournament;
        private readonly List<TournamentFixture> fixtureOptions = new List<TournamentFixture>();
        private bool rebuildingDropdown;
        private bool listenersBound;

        public event Action<string> FixtureSelected;
        public event Action PlayoffsGenerated;

        public string SelectedFixtureId
        {
            get
            {
                int index = fixturesDropdown != null ? fixturesDropdown.value - 1 : -1;
                return index >= 0 && index < fixtureOptions.Count ? fixtureOptions[index].fixtureId : null;
            }
        }

        private void Awake()
        {
            BindListeners();
            SetStatus("Tournament data is not loaded.");
            if (generatePlayoffsButton != null) generatePlayoffsButton.interactable = false;
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        private void BindListeners()
        {
            if (listenersBound) UnbindListeners();
            if (fixturesDropdown != null) fixturesDropdown.onValueChanged.AddListener(OnFixtureChanged);
            if (generatePlayoffsButton != null) generatePlayoffsButton.onClick.AddListener(GeneratePlayoffs);
            listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (fixturesDropdown != null) fixturesDropdown.onValueChanged.RemoveListener(OnFixtureChanged);
            if (generatePlayoffsButton != null) generatePlayoffsButton.onClick.RemoveListener(GeneratePlayoffs);
            listenersBound = false;
        }

        public void Configure(TournamentService service)
        {
            Configure(service, seasonPerformanceLedger);
        }

        /// <summary>Inject the career-restored season ledger used for final tournament honours.</summary>
        public void Configure(TournamentService service, PlayerPerformanceLedger sharedSeasonLedger)
        {
            tournament = service;
            seasonPerformanceLedger = sharedSeasonLedger;
            BindListeners();
            Refresh();
        }

        public void SetSeasonPerformanceLedger(PlayerPerformanceLedger sharedSeasonLedger)
        {
            seasonPerformanceLedger = sharedSeasonLedger;
            if (tournament != null && !string.IsNullOrWhiteSpace(tournament.ChampionTeamId))
                RenderSeasonAwards();
        }

        /// <summary>Call after a result/no-result is recorded by the match or season coordinator.</summary>
        public void Refresh()
        {
            if (tournament == null)
            {
                fixtureOptions.Clear();
                SetStatus("Tournament data is not loaded.");
                if (generatePlayoffsButton != null) generatePlayoffsButton.interactable = false;
                if (championText != null) championText.text = "Champion: —";
                return;
            }

            RenderPointsTable();
            RenderFixtures();
            RenderChampion();
            bool leagueComplete = tournament.Fixtures.Count == 90 && tournament.GetPointsTable().Count == 10;
            foreach (TournamentFixture fixture in tournament.Fixtures)
            {
                if (fixture.stage == TournamentFixtureStage.League &&
                    fixture.status == TournamentFixtureStatus.Scheduled)
                {
                    leagueComplete = false;
                    break;
                }
            }
            if (generatePlayoffsButton != null)
                generatePlayoffsButton.interactable = leagueComplete && !tournament.ExportSnapshot().playoffsGenerated;
            SetStatus(tournament.TournamentId + " • Season " + tournament.SeasonYear +
                " • " + tournament.OversPerSide + " overs • " + tournament.Fixtures.Count + " fixtures");
        }

        public void GeneratePlayoffs()
        {
            if (tournament == null) return;
            try
            {
                tournament.GeneratePlayoffs();
                Refresh();
                SetStatus("Playoff bracket generated. Select a fixture to open its match.");
                PlayoffsGenerated?.Invoke();
            }
            catch (InvalidOperationException exception)
            {
                SetStatus(exception.Message);
                if (generatePlayoffsButton != null) generatePlayoffsButton.interactable = false;
            }
        }

        private void RenderPointsTable()
        {
            if (pointsTableRows == null) return;
            List<TournamentStanding> table = tournament.GetPointsTable();
            for (int i = 0; i < pointsTableRows.Length; i++)
            {
                if (pointsTableRows[i] == null) continue;
                if (i >= table.Count)
                {
                    pointsTableRows[i].text = string.Empty;
                    continue;
                }

                TournamentStanding row = table[i];
                pointsTableRows[i].text = (i + 1).ToString("00") + "  " + row.teamId +
                    "   P " + row.played + "  W " + row.won + "  L " + row.lost +
                    "  NR " + row.noResults + "  NRR " + row.NetRunRate.ToString("+0.000;-0.000;0.000") +
                    "  Pts " + row.points;
            }
        }

        private void RenderFixtures()
        {
            fixtureOptions.Clear();
            foreach (TournamentFixture fixture in tournament.Fixtures)
                fixtureOptions.Add(fixture);

            rebuildingDropdown = true;
            if (fixturesDropdown != null)
            {
                var labels = new List<string> { "Select fixture" };
                foreach (TournamentFixture fixture in fixtureOptions)
                    labels.Add(FormatFixture(fixture));
                fixturesDropdown.ClearOptions();
                fixturesDropdown.AddOptions(labels);
                fixturesDropdown.value = 0;
                fixturesDropdown.RefreshShownValue();
            }
            rebuildingDropdown = false;
            if (fixtureDetailsText != null)
                fixtureDetailsText.text = "Choose a fixture to see its details.";
        }

        private void OnFixtureChanged(int ignored)
        {
            if (rebuildingDropdown) return;
            TournamentFixture fixture = GetSelectedFixture();
            if (fixture == null)
            {
                if (fixtureDetailsText != null) fixtureDetailsText.text = "Choose a fixture to see its details.";
                return;
            }

            if (fixtureDetailsText != null)
            {
                string score = fixture.status == TournamentFixtureStatus.Scheduled ? "Not played" :
                    fixture.status == TournamentFixtureStatus.NoResult ? "No result" :
                    fixture.homeRuns + "/" + (fixture.homeAllOut ? "all out" : fixture.homeLegalBalls + " balls") +
                    "  —  " + fixture.awayRuns + "/" + (fixture.awayAllOut ? "all out" : fixture.awayLegalBalls + " balls");
                fixtureDetailsText.text = FormatFixture(fixture) + "\n" + score +
                    (string.IsNullOrWhiteSpace(fixture.winnerTeamId) ? string.Empty : "\nWinner: " + fixture.winnerTeamId);
            }
            FixtureSelected?.Invoke(fixture.fixtureId);
        }

        private TournamentFixture GetSelectedFixture()
        {
            int index = fixturesDropdown != null ? fixturesDropdown.value - 1 : -1;
            return index >= 0 && index < fixtureOptions.Count ? fixtureOptions[index] : null;
        }

        private void RenderChampion()
        {
            if (championText != null)
                championText.text = string.IsNullOrWhiteSpace(tournament.ChampionTeamId)
                    ? "Champion: To be decided"
                    : "Champion: " + tournament.ChampionTeamId;
            if (!string.IsNullOrWhiteSpace(tournament.ChampionTeamId))
                RenderSeasonAwards();
        }

        private void RenderSeasonAwards()
        {
            if (playerAwardsPanel == null) playerAwardsPanel = FindObjectOfType<PlayerAwardsPanel>();
            if (playerAwardsPanel != null && seasonPerformanceLedger != null)
                playerAwardsPanel.PresentSeasonAwards(seasonPerformanceLedger);
        }

        private static string FormatFixture(TournamentFixture fixture)
        {
            string stage;
            switch (fixture.stage)
            {
                case TournamentFixtureStage.Qualifier1: stage = "QUALIFIER 1"; break;
                case TournamentFixtureStage.Qualifier2: stage = "QUALIFIER 2"; break;
                case TournamentFixtureStage.SemiFinal1: stage = "SEMI-FINAL 1"; break;
                case TournamentFixtureStage.SemiFinal2: stage = "SEMI-FINAL 2"; break;
                case TournamentFixtureStage.Final: stage = "FINAL"; break;
                case TournamentFixtureStage.Eliminator: stage = "LEGACY ELIMINATOR"; break;
                default: stage = "LEAGUE"; break;
            }
            string home = string.IsNullOrWhiteSpace(fixture.homeTeamId) ? "TBD" : fixture.homeTeamId;
            string away = string.IsNullOrWhiteSpace(fixture.awayTeamId) ? "TBD" : fixture.awayTeamId;
            return stage + " • " + fixture.fixtureId + " • " + home + " vs " + away +
                " • " + fixture.status;
        }

        private void SetStatus(string value)
        {
            if (tournamentStatusText != null) tournamentStatusText.text = value ?? string.Empty;
        }
    }
}