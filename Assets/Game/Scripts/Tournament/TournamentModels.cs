using System;
using System.Collections.Generic;

namespace IPLLegends.Tournament
{
    public enum TournamentFixtureStage { League, Qualifier1, Eliminator, Qualifier2, Final, SemiFinal1, SemiFinal2 }
    public enum TournamentFixtureStatus { Scheduled, Completed, NoResult }

    [Serializable]
    public sealed class TournamentFixture
    {
        public string fixtureId;
        public int roundNumber;
        public TournamentFixtureStage stage;
        public TournamentFixtureStatus status;
        public string homeTeamId;
        public string awayTeamId;
        public string winnerTeamId;
        public bool isTied;
        public bool decidedByLeaguePosition;
        public SuperOverSeriesSnapshot superOverSeries;
        public int homeRuns;
        public int awayRuns;
        public int homeLegalBalls;
        public int awayLegalBalls;
        public bool homeAllOut;
        public bool awayAllOut;
    }

    [Serializable]
    public sealed class TournamentStanding
    {
        public string teamId;
        public int played;
        public int won;
        public int lost;
        public int tied;
        public int noResults;
        public int points;
        public int runsFor;
        public int ballsFaced;
        public int runsAgainst;
        public int ballsBowled;
        public int wicketsTaken;
        public int fairBallsBowled;

        public float WicketsPerFairBall => fairBallsBowled <= 0 ? 0f : wicketsTaken / (float)fairBallsBowled;

        public float NetRunRate
        {
            get
            {
                if (ballsFaced <= 0 || ballsBowled <= 0) return 0f;
                return runsFor * 6f / ballsFaced - runsAgainst * 6f / ballsBowled;
            }
        }
    }

    [Serializable]
    public sealed class TournamentSnapshot
    {
        public int schemaVersion = 2;
        public string tournamentId = string.Empty;
        public int seasonYear;
        public int oversPerSide = 20;
        public bool playoffsGenerated;
        public string championTeamId;
        public string runnerUpTeamId;
        public TournamentRewardProfile rewardProfile = new TournamentRewardProfile();
        public TournamentRewardLedgerSnapshot rewardLedger = new TournamentRewardLedgerSnapshot();
        public string qualifierOneWinner;
        public string qualifierOneLoser;
        public string eliminatorWinner;
        public string qualifierTwoWinner;
        public string semiFinalOneWinner;
        public string semiFinalTwoWinner;
        public List<string> teamIds = new List<string>();
        public List<TournamentFixture> fixtures = new List<TournamentFixture>();
        public List<TournamentStanding> standings = new List<TournamentStanding>();
    }
}