using System;
using System.Collections.Generic;
using IPLLegends.Rules;
using IPLLegends.Franchise;

namespace IPLLegends.Tournament
{
    /// <summary>Offline double-round-robin league, points table, NRR and IPL-style top-four playoff progression.</summary>
    public sealed class TournamentService
    {
        private const int RequiredTeamCount = 10;
        private TournamentSnapshot data = new TournamentSnapshot();

        public string TournamentId => data.tournamentId;
        public int SeasonYear => data.seasonYear;
        public int OversPerSide => data.oversPerSide;
        public string ChampionTeamId => data.championTeamId;
        public IReadOnlyList<TournamentFixture> Fixtures
        {
            get
            {
                var copy = new List<TournamentFixture>();
                foreach (var fixture in data.fixtures) copy.Add(Clone(fixture));
                return copy;
            }
        }

        private TournamentService() { }

        public static TournamentService CreateDoubleRoundRobin(string tournamentId, int seasonYear,
            int oversPerSide, IList<string> teamIds)
        {
            if (string.IsNullOrWhiteSpace(tournamentId)) throw new ArgumentException("Tournament ID is required.", nameof(tournamentId));
            if (seasonYear < 2008) throw new ArgumentOutOfRangeException(nameof(seasonYear));
            if (oversPerSide != 5 && oversPerSide != 10 && oversPerSide != 20)
                throw new ArgumentOutOfRangeException(nameof(oversPerSide));
            ValidateTeams(teamIds);

            var service = new TournamentService();
            service.data = new TournamentSnapshot
            {
                tournamentId = tournamentId.Trim(),
                seasonYear = seasonYear,
                oversPerSide = oversPerSide
            };
            for (int i = 0; i < teamIds.Count; i++)
            {
                service.data.teamIds.Add(teamIds[i].Trim());
                service.data.standings.Add(new TournamentStanding { teamId = teamIds[i].Trim() });
            }
            service.GenerateFixtures();
            return service;
        }

        public static TournamentService FromSnapshot(TournamentSnapshot snapshot)
        {
            if (snapshot == null) return new TournamentService();
            if (snapshot.schemaVersion < 1) throw new ArgumentException("Tournament snapshot version is invalid.", nameof(snapshot));
            if (snapshot.schemaVersion > 2) throw new InvalidOperationException("Tournament snapshot was created by a newer game version.");
            if (string.IsNullOrWhiteSpace(snapshot.tournamentId) &&
                (snapshot.teamIds == null || snapshot.teamIds.Count == 0) &&
                (snapshot.fixtures == null || snapshot.fixtures.Count == 0))
                return new TournamentService();

            if (string.IsNullOrWhiteSpace(snapshot.tournamentId)) throw new ArgumentException("Tournament ID is required.", nameof(snapshot));
            ValidateTeams(snapshot.teamIds);
            if (snapshot.oversPerSide != 5 && snapshot.oversPerSide != 10 && snapshot.oversPerSide != 20)
                throw new ArgumentException("Tournament snapshot has an unsupported match format.", nameof(snapshot));
            if (snapshot.standings == null || snapshot.standings.Count != RequiredTeamCount)
                throw new ArgumentException("Tournament snapshot must contain one standing per team.", nameof(snapshot));

            var service = new TournamentService { data = Clone(snapshot) };
            if (service.data.rewardProfile == null) service.data.rewardProfile = new TournamentRewardProfile();
            service.data.rewardProfile.Validate();
            if (service.data.rewardLedger == null) service.data.rewardLedger = new TournamentRewardLedgerSnapshot();
            TournamentRewardLedger.FromSnapshot(service.data.rewardLedger);
            service.data.schemaVersion = 2;
            service.ValidateSnapshot();
            return service;
        }

        public TournamentRewardLedgerSnapshot ExportRewardLedger() =>
            TournamentRewardLedger.FromSnapshot(data.rewardLedger).ExportSnapshot();

        /// <summary>
        /// Pays champion and runner-up prizes only after the final fixture is conclusively completed.
        /// The transaction IDs make repeated settlement calls safe across refresh and restore.
        /// </summary>
        public int SettleTournamentPrizes(IDictionary<string, FranchiseRecord> franchises, string seasonId)
        {
            if (franchises == null) throw new ArgumentNullException(nameof(franchises));
            TournamentFixture final = data.fixtures.Find(x => x != null && x.stage == TournamentFixtureStage.Final);
            if (final == null || final.status != TournamentFixtureStatus.Completed ||
                string.IsNullOrWhiteSpace(data.championTeamId) || string.IsNullOrWhiteSpace(data.runnerUpTeamId) ||
                final.winnerTeamId != data.championTeamId ||
                (final.homeTeamId != data.runnerUpTeamId && final.awayTeamId != data.runnerUpTeamId) ||
                (final.homeTeamId != data.championTeamId && final.awayTeamId != data.championTeamId))
                throw new InvalidOperationException("Tournament prizes are available only after a completed final with a champion and runner-up.");

            if (data.rewardProfile == null) data.rewardProfile = new TournamentRewardProfile();
            data.rewardProfile.Validate();
            if (!franchises.TryGetValue(data.championTeamId, out FranchiseRecord champion) || champion == null ||
                !franchises.TryGetValue(data.runnerUpTeamId, out FranchiseRecord runnerUp) || runnerUp == null)
                throw new InvalidOperationException("Both finalist franchises must be supplied before prize settlement.");
            if (champion.finance == null || runnerUp.finance == null)
                throw new InvalidOperationException("Finalist franchise finance records are required.");
            var ledger = TournamentRewardLedger.FromSnapshot(data.rewardLedger);
            string championTransactionId = data.tournamentId + ":champion:" + data.championTeamId;
            string runnerUpTransactionId = data.tournamentId + ":runner-up:" + data.runnerUpTeamId;
            if ((!ledger.ContainsTransaction(championTransactionId) &&
                 champion.finance.tournamentPrizeEarnings > long.MaxValue - data.rewardProfile.championPrize) ||
                (!ledger.ContainsTransaction(runnerUpTransactionId) &&
                 runnerUp.finance.tournamentPrizeEarnings > long.MaxValue - data.rewardProfile.runnerUpPrize))
                throw new OverflowException("Tournament prize settlement would exceed the supported franchise earnings balance.");

            int applied = 0;
            if (ledger.TryCreditFranchise(champion, data.championTeamId,
                championTransactionId, data.tournamentId,
                seasonId, TournamentRewardType.ChampionPrize, data.rewardProfile.championPrize))
                applied++;
            if (ledger.TryCreditFranchise(runnerUp, data.runnerUpTeamId,
                runnerUpTransactionId, data.tournamentId,
                seasonId, TournamentRewardType.RunnerUpPrize, data.rewardProfile.runnerUpPrize))
                applied++;
            data.rewardLedger = ledger.ExportSnapshot();
            return applied;
        }

        /// <summary>Records a finalized tournament award once against the player's stable roster ID.</summary>
        public bool RecordTournamentPlayerAward(string seasonId, string playerId,
            string franchiseIdAtAward, TournamentRewardType awardType)
        {
            TournamentFixture final = data.fixtures.Find(x => x != null && x.stage == TournamentFixtureStage.Final);
            if (final == null || final.status != TournamentFixtureStatus.Completed ||
                string.IsNullOrWhiteSpace(data.championTeamId) || string.IsNullOrWhiteSpace(data.runnerUpTeamId) ||
                final.winnerTeamId != data.championTeamId ||
                (final.homeTeamId != data.runnerUpTeamId && final.awayTeamId != data.runnerUpTeamId))
                throw new InvalidOperationException("Player tournament awards cannot be finalized before the completed final.");
            if (!Enum.IsDefined(typeof(TournamentRewardType), awardType) ||
                awardType == TournamentRewardType.ChampionPrize || awardType == TournamentRewardType.RunnerUpPrize ||
                awardType == TournamentRewardType.PlayoffParticipation)
                throw new ArgumentOutOfRangeException(nameof(awardType), "A player award type is required.");
            if (data.rewardProfile == null) data.rewardProfile = new TournamentRewardProfile();
            data.rewardProfile.Validate();
            long bonus = data.rewardProfile.GetPlayerAwardBonus(awardType);
            string key = data.tournamentId + ":player-award:" + awardType + ":" + playerId;
            var ledger = TournamentRewardLedger.FromSnapshot(data.rewardLedger);
            bool added = ledger.TryRecordPlayerAward(key, data.tournamentId, seasonId,
                playerId, franchiseIdAtAward, awardType, bonus);
            data.rewardLedger = ledger.ExportSnapshot();
            return added;
        }

        public TournamentSnapshot ExportSnapshot() => Clone(data);

        /// <summary>Returns a defensive copy of a fixture by its stable ID.</summary>
        public TournamentFixture GetFixture(string fixtureId) => Clone(FindFixture(fixtureId));

        public List<TournamentStanding> GetPointsTable()
        {
            var result = new List<TournamentStanding>();
            foreach (var row in data.standings) result.Add(Clone(row));
            result.Sort(CompareStandings);
            return result;
        }

        public void RecordLeagueResult(string fixtureId, MatchResult result)
        {
            TournamentFixture fixture = FindFixture(fixtureId);
            if (fixture.stage != TournamentFixtureStage.League)
                throw new InvalidOperationException("Use RecordPlayoffResult for playoff fixtures.");
            EnsureScheduled(fixture);
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (result.oversPerSide != data.oversPerSide)
                throw new ArgumentException("Match format does not match the tournament rules.", nameof(result));
            ValidateMatchResult(fixture, result);
            if (!TeamsMatchFixture(fixture, result.firstBattingTeamId, result.secondBattingTeamId))
                throw new ArgumentException("Match teams do not match the scheduled fixture.", nameof(result));

            int homeRuns, awayRuns, homeBalls, awayBalls;
            bool homeAllOut, awayAllOut;
            int homeWickets, awayWickets;
            if (result.firstBattingTeamId == fixture.homeTeamId)
            {
                homeRuns = result.firstInningsRuns; awayRuns = result.secondInningsRuns;
                homeBalls = result.firstInningsLegalBalls; awayBalls = result.secondInningsLegalBalls;
                homeAllOut = result.firstInningsAllOut; awayAllOut = result.secondInningsAllOut;
                homeWickets = result.firstInningsWickets; awayWickets = result.secondInningsWickets;
            }
            else
            {
                homeRuns = result.secondInningsRuns; awayRuns = result.firstInningsRuns;
                homeBalls = result.secondInningsLegalBalls; awayBalls = result.firstInningsLegalBalls;
                homeAllOut = result.secondInningsAllOut; awayAllOut = result.firstInningsAllOut;
                homeWickets = result.secondInningsWickets; awayWickets = result.firstInningsWickets;
            }

            fixture.homeRuns = homeRuns; fixture.awayRuns = awayRuns;
            fixture.homeLegalBalls = homeBalls; fixture.awayLegalBalls = awayBalls;
            fixture.homeAllOut = homeAllOut; fixture.awayAllOut = awayAllOut;
            fixture.isTied = result.resultType == MatchResultType.Tie;
            fixture.winnerTeamId = result.winnerTeamId;
            fixture.superOverSeries = SuperOverSeriesService.CloneSnapshot(result.superOverSeries);
            fixture.status = TournamentFixtureStatus.Completed;

            ApplyPlayedPoints(fixture.homeTeamId, fixture.awayTeamId, fixture.isTied, result.winnerTeamId);
            int fullQuotaBalls = data.oversPerSide * 6;
            int homeBallsFaced = homeAllOut ? fullQuotaBalls : homeBalls;
            int awayBallsFaced = awayAllOut ? fullQuotaBalls : awayBalls;
            int homeBallsBowled = awayAllOut ? fullQuotaBalls : awayBalls;
            int awayBallsBowled = homeAllOut ? fullQuotaBalls : homeBalls;
            ApplyNetRunRate(fixture.homeTeamId, homeRuns, homeBallsFaced, awayRuns, homeBallsBowled);
            ApplyNetRunRate(fixture.awayTeamId, awayRuns, awayBallsFaced, homeRuns, awayBallsBowled);
            // Tied matches are completed results too; only fixtures marked NoResult are excluded.
            ApplyWicketRate(fixture.homeTeamId, awayWickets, awayBalls);
            ApplyWicketRate(fixture.awayTeamId, homeWickets, homeBalls);
        }

        public void RecordNoResult(string fixtureId)
        {
            TournamentFixture fixture = FindFixture(fixtureId);
            if (fixture.stage != TournamentFixtureStage.League)
                throw new InvalidOperationException("No-result league points apply only to league fixtures.");
            EnsureScheduled(fixture);
            fixture.status = TournamentFixtureStatus.NoResult;
            ApplyNoResultPoints(fixture.homeTeamId, fixture.awayTeamId);
        }

        public void GeneratePlayoffs()
        {
            if (data.playoffsGenerated) throw new InvalidOperationException("Playoffs have already been generated.");
            if (data.teamIds == null || data.teamIds.Count != RequiredTeamCount ||
                data.standings == null || data.standings.Count != RequiredTeamCount)
                throw new InvalidOperationException("A valid ten-team league must be initialized before playoffs can be generated.");
            int leagueFixtureCount = 0;
            foreach (var fixture in data.fixtures)
                if (fixture != null && fixture.stage == TournamentFixtureStage.League) leagueFixtureCount++;
            if (leagueFixtureCount != 90)
                throw new InvalidOperationException("The complete 90-fixture double round-robin league must be initialized before playoffs can be generated.");
            foreach (var fixture in data.fixtures)
                if (fixture.stage == TournamentFixtureStage.League && fixture.status == TournamentFixtureStatus.Scheduled)
                    throw new InvalidOperationException("Every league fixture must be completed or marked no-result before playoffs.");

            List<TournamentStanding> table = GetPointsTable();
            if (table.Count != RequiredTeamCount)
                throw new InvalidOperationException("The league points table is incomplete; playoffs cannot be generated.");
            // Top-six playoff: Q1 = 3rd vs 5th; Q2 = 4th vs 6th.
            // The top two enter the semi-finals directly after the qualifiers.
            data.fixtures.Add(new TournamentFixture
            {
                fixtureId = "Q1", roundNumber = 19, stage = TournamentFixtureStage.Qualifier1,
                status = TournamentFixtureStatus.Scheduled, homeTeamId = table[2].teamId, awayTeamId = table[4].teamId
            });
            data.fixtures.Add(new TournamentFixture
            {
                fixtureId = "Q2", roundNumber = 19, stage = TournamentFixtureStage.Qualifier2,
                status = TournamentFixtureStatus.Scheduled, homeTeamId = table[3].teamId, awayTeamId = table[5].teamId
            });
            data.fixtures.Add(new TournamentFixture
            {
                fixtureId = "SF1", roundNumber = 20, stage = TournamentFixtureStage.SemiFinal1,
                status = TournamentFixtureStatus.Scheduled, homeTeamId = table[0].teamId
            });
            data.fixtures.Add(new TournamentFixture
            {
                fixtureId = "SF2", roundNumber = 20, stage = TournamentFixtureStage.SemiFinal2,
                status = TournamentFixtureStatus.Scheduled, homeTeamId = table[1].teamId
            });
            data.fixtures.Add(new TournamentFixture
            {
                fixtureId = "FINAL", roundNumber = 21, stage = TournamentFixtureStage.Final,
                status = TournamentFixtureStatus.Scheduled
            });
            data.playoffsGenerated = true;
        }

        public void RecordPlayoffResult(string fixtureId, MatchResult result)
        {
            if (!data.playoffsGenerated) throw new InvalidOperationException("Generate the playoff bracket first.");
            TournamentFixture fixture = FindFixture(fixtureId);
            if (fixture.stage == TournamentFixtureStage.League) throw new InvalidOperationException("This is not a playoff fixture.");
            EnsureScheduled(fixture);
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (result.resultType == MatchResultType.Tie || string.IsNullOrWhiteSpace(result.winnerTeamId))
                throw new InvalidOperationException("A playoff tie must be resolved before the next playoff stage can advance.");
            ValidateMatchResult(fixture, result);
            if (!TeamsMatchFixture(fixture, result.firstBattingTeamId, result.secondBattingTeamId))
                throw new ArgumentException("Match teams do not match the playoff fixture.", nameof(result));
            if (result.resultType == MatchResultType.Tie ||
                (result.winnerTeamId != fixture.homeTeamId && result.winnerTeamId != fixture.awayTeamId))
                throw new InvalidOperationException("A playoff tie must be resolved and the winner must be one of the two teams.");

            StorePlayoffScore(fixture, result);
            AdvancePlayoff(fixture, result.winnerTeamId);
        }

        /// <summary>
        /// Applies the IPL playoff fallback when a tied/no-result playoff cannot be completed by Super Over.
        /// The caller must provide the abandoned Super Over series as evidence that the tie-break was unavailable.
        /// </summary>
        public void ResolvePlayoffByLeaguePosition(string fixtureId, SuperOverSeriesService superOverSeries)
        {
            ResolvePlayoffByLeaguePosition(fixtureId, superOverSeries, null);
        }

        public void ResolvePlayoffByLeaguePosition(string fixtureId, SuperOverSeriesService superOverSeries,
            MatchResult tiedMatchResult)
        {
            if (!data.playoffsGenerated) throw new InvalidOperationException("Generate the playoff bracket first.");
            if (superOverSeries == null || superOverSeries.Status != SuperOverSeriesStatus.Abandoned)
                throw new InvalidOperationException("League-position fallback is only available after the Super Over series is abandoned.");
            TournamentFixture fixture = FindFixture(fixtureId);
            if (fixture.stage == TournamentFixtureStage.League)
                throw new InvalidOperationException("League-position fallback applies only to playoff fixtures.");
            EnsureScheduled(fixture);
            if (!SuperOverTeamsMatchFixture(superOverSeries.ExportSnapshot(), fixture))
                throw new InvalidOperationException("The abandoned Super Over must belong to the scheduled playoff teams.");
            if (tiedMatchResult != null)
            {
                SuperOverSeriesSnapshot liveSeries = superOverSeries.ExportSnapshot();
                ValidateMatchResult(fixture, tiedMatchResult);
                if (tiedMatchResult.resultType != MatchResultType.Tie ||
                    !TeamsMatchFixture(fixture, tiedMatchResult.firstBattingTeamId, tiedMatchResult.secondBattingTeamId) ||
                    tiedMatchResult.superOverSeries == null ||
                    tiedMatchResult.superOverSeries.matchId != liveSeries.matchId ||
                    tiedMatchResult.superOverSeries.teamOneId != liveSeries.teamOneId ||
                    tiedMatchResult.superOverSeries.teamTwoId != liveSeries.teamTwoId)
                    throw new InvalidOperationException("The supplied playoff result must be the tied regulation match and abandoned Super Over for this fixture.");
                StorePlayoffScore(fixture, tiedMatchResult);
            }

            List<TournamentStanding> table = GetPointsTable();
            int homeRank = FindStandingRank(table, fixture.homeTeamId);
            int awayRank = FindStandingRank(table, fixture.awayTeamId);
            if (homeRank < 0 || awayRank < 0 || homeRank == awayRank)
                throw new InvalidOperationException("Both playoff teams must have distinct league-table positions.");

            string winner = homeRank < awayRank ? fixture.homeTeamId : fixture.awayTeamId;
            fixture.decidedByLeaguePosition = true;
            fixture.superOverSeries = superOverSeries.ExportSnapshot();
            AdvancePlayoff(fixture, winner);
        }

        private void AdvancePlayoff(TournamentFixture fixture, string winnerTeamId)
        {
            fixture.winnerTeamId = winnerTeamId;
            fixture.isTied = false;
            fixture.status = TournamentFixtureStatus.Completed;
            string loser = winnerTeamId == fixture.homeTeamId ? fixture.awayTeamId : fixture.homeTeamId;

            switch (fixture.stage)
            {
                case TournamentFixtureStage.Qualifier1:
                    data.qualifierOneWinner = winnerTeamId;
                    UpdatePlayoffSlot("SF1", false, winnerTeamId);
                    break;
                case TournamentFixtureStage.Qualifier2:
                    data.qualifierTwoWinner = winnerTeamId;
                    UpdatePlayoffSlot("SF2", false, winnerTeamId);
                    break;
                case TournamentFixtureStage.SemiFinal1:
                    data.semiFinalOneWinner = winnerTeamId;
                    UpdatePlayoffSlot("FINAL", true, winnerTeamId);
                    break;
                case TournamentFixtureStage.SemiFinal2:
                    data.semiFinalTwoWinner = winnerTeamId;
                    UpdatePlayoffSlot("FINAL", false, winnerTeamId);
                    break;
                case TournamentFixtureStage.Final:
                    data.championTeamId = winnerTeamId;
                    data.runnerUpTeamId = loser;
                    break;
            }
        }

        private static int FindStandingRank(List<TournamentStanding> table, string teamId)
        {
            for (int i = 0; i < table.Count; i++)
                if (table[i].teamId == teamId) return i;
            return -1;
        }

        private void GenerateFixtures()
        {
            var rotation = new List<string>(data.teamIds);
            int matchNumber = 1;
            for (int round = 0; round < RequiredTeamCount - 1; round++)
            {
                for (int pair = 0; pair < RequiredTeamCount / 2; pair++)
                {
                    string first = rotation[pair];
                    string second = rotation[RequiredTeamCount - 1 - pair];
                    bool swap = (round + pair) % 2 != 0;
                    data.fixtures.Add(new TournamentFixture
                    {
                        fixtureId = "L1-R" + (round + 1) + "-M" + matchNumber++,
                        roundNumber = round + 1,
                        stage = TournamentFixtureStage.League,
                        status = TournamentFixtureStatus.Scheduled,
                        homeTeamId = swap ? second : first,
                        awayTeamId = swap ? first : second
                    });
                }
                string last = rotation[RequiredTeamCount - 1];
                for (int i = RequiredTeamCount - 1; i > 1; i--) rotation[i] = rotation[i - 1];
                rotation[1] = last;
            }

            var firstLeg = new List<TournamentFixture>(data.fixtures);
            matchNumber = 1;
            foreach (var fixture in firstLeg)
                data.fixtures.Add(new TournamentFixture
                {
                    fixtureId = "L2-R" + (fixture.roundNumber + 9) + "-M" + matchNumber++,
                    roundNumber = fixture.roundNumber + 9,
                    stage = TournamentFixtureStage.League,
                    status = TournamentFixtureStatus.Scheduled,
                    homeTeamId = fixture.awayTeamId,
                    awayTeamId = fixture.homeTeamId
                });
        }

        private void ValidateMatchResult(TournamentFixture fixture, MatchResult result)
        {
            if (result.oversPerSide != data.oversPerSide)
                throw new ArgumentException("Match format does not match the tournament rules.", nameof(result));
            if (!Enum.IsDefined(typeof(MatchResultType), result.resultType))
                throw new ArgumentException("Match result type is invalid.", nameof(result));
            int maxBalls = data.oversPerSide * 6;
            if (result.firstInningsRuns < 0 || result.secondInningsRuns < 0 ||
                result.firstInningsLegalBalls < 0 || result.secondInningsLegalBalls < 0 ||
                result.firstInningsLegalBalls > maxBalls || result.secondInningsLegalBalls > maxBalls ||
                result.firstInningsWickets < 0 || result.firstInningsWickets > 10 ||
                result.secondInningsWickets < 0 || result.secondInningsWickets > 10)
                throw new ArgumentException("Match result contains invalid innings figures.", nameof(result));
            if (result.resultType == MatchResultType.Tie)
            {
                if (result.winnerTeamId != null || result.firstInningsRuns != result.secondInningsRuns)
                    throw new ArgumentException("A tied result must have equal scores and no winner.", nameof(result));
                if (result.superOverSeries == null ||
                    result.superOverSeries.status != SuperOverSeriesStatus.Abandoned ||
                    !SuperOverTeamsMatchFixture(result.superOverSeries, fixture))
                    throw new ArgumentException("A final tied match result requires an abandoned Super Over series for the scheduled teams.", nameof(result));
            }
            else if (result.resultType == MatchResultType.SuperOverWinner)
            {
                if (result.winnerTeamId != fixture.homeTeamId && result.winnerTeamId != fixture.awayTeamId)
                    throw new ArgumentException("Super Over winner must be one of the scheduled teams.", nameof(result));
                if (result.firstInningsRuns != result.secondInningsRuns ||
                    result.superOverSeries == null ||
                    !HasCompletedSuperOverWinner(result.superOverSeries, result.winnerTeamId) ||
                    !SuperOverTeamsMatchFixture(result.superOverSeries, fixture))
                    throw new ArgumentException("A Super Over winner requires a tied regulation score and a matching completed Super Over series for the scheduled teams.", nameof(result));
            }
            else
            {
                if (result.winnerTeamId != fixture.homeTeamId && result.winnerTeamId != fixture.awayTeamId)
                    throw new ArgumentException("Winner must be one of the scheduled teams.", nameof(result));
                bool secondBattingWon = result.resultType == MatchResultType.SecondBattingTeamWonByWickets;
                bool firstBattingWon = result.resultType == MatchResultType.FirstBattingTeamWonByRuns;
                if (!secondBattingWon && !firstBattingWon)
                    throw new ArgumentException("Match result type is not supported.", nameof(result));
                string expectedWinner = secondBattingWon ? result.secondBattingTeamId : result.firstBattingTeamId;
                bool scoreSupportsResult = secondBattingWon
                    ? result.secondInningsRuns > result.firstInningsRuns
                    : result.firstInningsRuns > result.secondInningsRuns;
                if (result.winnerTeamId != expectedWinner || !scoreSupportsResult)
                    throw new ArgumentException("Winner and innings scores contradict the match result.", nameof(result));
            }
        }

        private void StorePlayoffScore(TournamentFixture fixture, MatchResult result)
        {
            fixture.superOverSeries = SuperOverSeriesService.CloneSnapshot(result.superOverSeries);
            if (result.firstBattingTeamId == fixture.homeTeamId)
            {
                fixture.homeRuns = result.firstInningsRuns; fixture.awayRuns = result.secondInningsRuns;
                fixture.homeLegalBalls = result.firstInningsLegalBalls; fixture.awayLegalBalls = result.secondInningsLegalBalls;
                fixture.homeAllOut = result.firstInningsAllOut; fixture.awayAllOut = result.secondInningsAllOut;
            }
            else
            {
                fixture.homeRuns = result.secondInningsRuns; fixture.awayRuns = result.firstInningsRuns;
                fixture.homeLegalBalls = result.secondInningsLegalBalls; fixture.awayLegalBalls = result.firstInningsLegalBalls;
                fixture.homeAllOut = result.secondInningsAllOut; fixture.awayAllOut = result.firstInningsAllOut;
            }
        }

        private void ApplyPlayedPoints(string homeId, string awayId, bool tied, string winnerId)
        {
            TournamentStanding home = FindStanding(homeId);
            TournamentStanding away = FindStanding(awayId);
            home.played++; away.played++;
            if (tied)
            {
                home.tied++; away.tied++;
                home.points++; away.points++;
            }
            else if (winnerId == homeId)
            {
                home.won++; away.lost++;
                home.points += 2;
            }
            else if (winnerId == awayId)
            {
                away.won++; home.lost++;
                away.points += 2;
            }
            else throw new ArgumentException("Winner must be one of the scheduled teams.", nameof(winnerId));
        }

        private void ApplyNoResultPoints(string homeId, string awayId)
        {
            TournamentStanding home = FindStanding(homeId);
            TournamentStanding away = FindStanding(awayId);
            home.played++; away.played++;
            home.noResults++; away.noResults++;
            home.points++; away.points++;
        }

        private void ApplyWicketRate(string teamId, int wicketsTaken, int fairBallsBowled)
        {
            TournamentStanding row = FindStanding(teamId);
            row.wicketsTaken += wicketsTaken;
            row.fairBallsBowled += fairBallsBowled;
        }

        private void ApplyNetRunRate(string teamId, int runsFor, int ballsFaced, int runsAgainst, int ballsBowled)
        {
            TournamentStanding row = FindStanding(teamId);
            row.runsFor += runsFor;
            row.ballsFaced += ballsFaced;
            row.runsAgainst += runsAgainst;
            row.ballsBowled += ballsBowled;
        }

        private void UpdatePlayoffSlot(string fixtureId, bool home, string teamId)
        {
            TournamentFixture fixture = FindFixture(fixtureId);
            if (home) fixture.homeTeamId = teamId;
            else fixture.awayTeamId = teamId;
        }

        private TournamentFixture FindFixture(string fixtureId)
        {
            if (string.IsNullOrWhiteSpace(fixtureId)) throw new ArgumentException("Fixture ID is required.", nameof(fixtureId));
            foreach (var fixture in data.fixtures)
                if (fixture.fixtureId == fixtureId) return fixture;
            throw new KeyNotFoundException("Fixture was not found: " + fixtureId);
        }

        private TournamentStanding FindStanding(string teamId)
        {
            foreach (var row in data.standings) if (row.teamId == teamId) return row;
            throw new KeyNotFoundException("Team was not found in tournament standings: " + teamId);
        }

        private void EnsureScheduled(TournamentFixture fixture)
        {
            if (fixture.status != TournamentFixtureStatus.Scheduled)
                throw new InvalidOperationException("This fixture has already been recorded.");
            if (string.IsNullOrWhiteSpace(fixture.homeTeamId) || string.IsNullOrWhiteSpace(fixture.awayTeamId))
                throw new InvalidOperationException("The playoff fixture is waiting for its qualifying teams.");
        }

        private static void ValidateSuperOverSnapshot(SuperOverSeriesSnapshot series, TournamentFixture fixture)
        {
            if (series == null || string.IsNullOrWhiteSpace(series.matchId) ||
                series.currentRoundNumber < 1 || series.rounds == null)
                throw new ArgumentException("Super Over snapshot metadata is incomplete.");
            if (series.status == SuperOverSeriesStatus.Completed &&
                (string.IsNullOrWhiteSpace(series.winnerTeamId) ||
                 (series.winnerTeamId != fixture.homeTeamId && series.winnerTeamId != fixture.awayTeamId) ||
                 series.rounds.Count == 0 || series.rounds[series.rounds.Count - 1].winnerTeamId != series.winnerTeamId))
                throw new ArgumentException("Completed Super Over snapshot has an invalid winner or final round.");
            if (series.status == SuperOverSeriesStatus.Abandoned && !string.IsNullOrWhiteSpace(series.winnerTeamId))
                throw new ArgumentException("An abandoned Super Over cannot have a winner.");

            int expectedRound = 1;
            foreach (SuperOverRoundSnapshot round in series.rounds)
            {
                if (round == null || round.roundNumber != expectedRound++ ||
                    (round.firstBattingTeamId != fixture.homeTeamId && round.firstBattingTeamId != fixture.awayTeamId) ||
                    (round.secondBattingTeamId != fixture.homeTeamId && round.secondBattingTeamId != fixture.awayTeamId) ||
                    round.firstBattingTeamId == round.secondBattingTeamId)
                    throw new ArgumentException("Super Over round history contains invalid teams or ordering.");
                if (round.firstTeamNomination == null || round.secondTeamNomination == null ||
                    round.firstTeamNomination.teamId != round.firstBattingTeamId ||
                    round.secondTeamNomination.teamId != round.secondBattingTeamId)
                    throw new ArgumentException("Super Over round history is missing team nominations.");
                ValidateSuperOverInnings(round.firstInnings, round.firstBattingTeamId, round.secondBattingTeamId);
                if (round.secondInnings != null)
                    ValidateSuperOverInnings(round.secondInnings, round.secondBattingTeamId, round.firstBattingTeamId);
                if (round.isTied && (round.isAbandoned || round.firstInnings == null || round.secondInnings == null ||
                    round.firstInnings.runs != round.secondInnings.runs || !round.firstInnings.isComplete ||
                    !round.secondInnings.isComplete || !string.IsNullOrWhiteSpace(round.winnerTeamId)))
                    throw new ArgumentException("A tied Super Over round must contain two completed equal-score innings.");
                if (round.isAbandoned && !string.IsNullOrWhiteSpace(round.winnerTeamId))
                    throw new ArgumentException("An abandoned Super Over round cannot have a winner.");
                if (!string.IsNullOrWhiteSpace(round.winnerTeamId))
                {
                    if (round.winnerTeamId != round.firstBattingTeamId && round.winnerTeamId != round.secondBattingTeamId)
                        throw new ArgumentException("Super Over round winner is not one of its teams.");
                    if (round.firstInnings == null || round.secondInnings == null ||
                        !round.firstInnings.isComplete || !round.secondInnings.isComplete ||
                        (round.winnerTeamId == round.firstBattingTeamId && round.firstInnings.runs <= round.secondInnings.runs) ||
                        (round.winnerTeamId == round.secondBattingTeamId && round.secondInnings.runs <= round.firstInnings.runs))
                        throw new ArgumentException("Super Over round winner contradicts the innings scores.");
                }
            }
            if (series.currentRoundNumber < series.rounds.Count)
                throw new ArgumentException("Super Over current round number precedes its stored history.");
        }

        private static void ValidateSuperOverInnings(SuperOverInningsResult innings, string battingTeamId, string bowlingTeamId)
        {
            if (innings == null || innings.battingTeamId != battingTeamId || innings.bowlingTeamId != bowlingTeamId ||
                string.IsNullOrWhiteSpace(innings.bowlerId) || innings.runs < 0 || innings.wickets < 0 ||
                innings.wickets > 2 || innings.legalBalls < 0 || innings.legalBalls > 6 ||
                innings.unsuccessfulReviewsUsed < 0 || innings.unsuccessfulReviewsUsed > 1 ||
                innings.dismissedBatterIds == null || innings.dismissedBatterIds.Count != innings.wickets)
                throw new ArgumentException("Super Over innings snapshot contains invalid figures.");
        }

        private static bool HasCompletedSuperOverWinner(SuperOverSeriesSnapshot series, string winnerTeamId)
        {
            if (series == null || series.status != SuperOverSeriesStatus.Completed ||
                string.IsNullOrWhiteSpace(winnerTeamId) || series.winnerTeamId != winnerTeamId ||
                series.rounds == null || series.rounds.Count == 0) return false;
            SuperOverRoundSnapshot lastRound = series.rounds[series.rounds.Count - 1];
            return lastRound != null && !lastRound.isTied && lastRound.winnerTeamId == winnerTeamId;
        }

        private static bool SuperOverTeamsMatchFixture(SuperOverSeriesSnapshot series, TournamentFixture fixture)
        {
            if (series == null) return false;
            return (series.teamOneId == fixture.homeTeamId && series.teamTwoId == fixture.awayTeamId) ||
                   (series.teamOneId == fixture.awayTeamId && series.teamTwoId == fixture.homeTeamId);
        }

        private static bool TeamsMatchFixture(TournamentFixture fixture, string first, string second)
        {
            return (first == fixture.homeTeamId && second == fixture.awayTeamId) ||
                   (first == fixture.awayTeamId && second == fixture.homeTeamId);
        }

        private void ValidateSnapshot()
        {
            var teamSet = new HashSet<string>(data.teamIds, StringComparer.Ordinal);
            if (teamSet.Count != RequiredTeamCount) throw new ArgumentException("Tournament team IDs must be unique.");
            var standingsSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in data.standings)
            {
                if (row == null || !teamSet.Contains(row.teamId) || !standingsSet.Add(row.teamId))
                    throw new ArgumentException("Tournament standings contain an invalid or duplicate team.");
                if (row.played < 0 || row.won < 0 || row.lost < 0 || row.tied < 0 || row.noResults < 0 ||
                    row.points < 0 || row.runsFor < 0 || row.ballsFaced < 0 || row.runsAgainst < 0 || row.ballsBowled < 0 ||
                    row.wicketsTaken < 0 || row.fairBallsBowled < 0)
                    throw new ArgumentException("Tournament standings contain negative statistics.");
            }
            var fixtureSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (var fixture in data.fixtures)
            {
                if (fixture == null || string.IsNullOrWhiteSpace(fixture.fixtureId) || !fixtureSet.Add(fixture.fixtureId))
                    throw new ArgumentException("Tournament fixtures contain an invalid or duplicate ID.");
                if (!Enum.IsDefined(typeof(TournamentFixtureStage), fixture.stage) ||
                    !Enum.IsDefined(typeof(TournamentFixtureStatus), fixture.status))
                    throw new ArgumentException("Tournament fixture contains an unknown stage or status.");
                if (!string.IsNullOrWhiteSpace(fixture.homeTeamId) && !teamSet.Contains(fixture.homeTeamId))
                    throw new ArgumentException("Tournament fixture contains an unknown home team.");
                if (!string.IsNullOrWhiteSpace(fixture.awayTeamId) && !teamSet.Contains(fixture.awayTeamId))
                    throw new ArgumentException("Tournament fixture contains an unknown away team.");
                if (fixture.stage == TournamentFixtureStage.League ||
                    (!string.IsNullOrWhiteSpace(fixture.homeTeamId) && !string.IsNullOrWhiteSpace(fixture.awayTeamId)))
                {
                    if (string.IsNullOrWhiteSpace(fixture.homeTeamId) || string.IsNullOrWhiteSpace(fixture.awayTeamId) ||
                        fixture.homeTeamId == fixture.awayTeamId)
                        throw new ArgumentException("Tournament fixture contains invalid teams.");
                }
                if (fixture.homeRuns < 0 || fixture.awayRuns < 0 || fixture.homeLegalBalls < 0 || fixture.awayLegalBalls < 0)
                    throw new ArgumentException("Tournament fixture contains negative match figures.");
                if (fixture.status == TournamentFixtureStatus.Completed)
                {
                    if (fixture.isTied && !string.IsNullOrWhiteSpace(fixture.winnerTeamId))
                        throw new ArgumentException("A tied fixture cannot have a winner.");
                    if (!fixture.isTied && (fixture.winnerTeamId != fixture.homeTeamId && fixture.winnerTeamId != fixture.awayTeamId))
                        throw new ArgumentException("Completed fixture must have a valid winner or be tied.");
                }
                if (fixture.status == TournamentFixtureStatus.NoResult &&
                    (!string.IsNullOrWhiteSpace(fixture.winnerTeamId) || fixture.isTied))
                    throw new ArgumentException("A no-result fixture cannot have a winner or be tied.");
                if (fixture.decidedByLeaguePosition &&
                    (fixture.stage == TournamentFixtureStage.League ||
                     fixture.status != TournamentFixtureStatus.Completed ||
                     string.IsNullOrWhiteSpace(fixture.winnerTeamId)))
                    throw new ArgumentException("League-position fallback must resolve a completed playoff fixture.");
                if (fixture.superOverSeries != null)
                {
                    if (!Enum.IsDefined(typeof(SuperOverSeriesStatus), fixture.superOverSeries.status) ||
                        !SuperOverTeamsMatchFixture(fixture.superOverSeries, fixture))
                        throw new ArgumentException("Fixture contains an invalid or mismatched Super Over series.");
                    if (fixture.superOverSeries.status != SuperOverSeriesStatus.Completed &&
                        fixture.superOverSeries.status != SuperOverSeriesStatus.Abandoned)
                        throw new ArgumentException("A completed fixture cannot persist an in-progress Super Over series.");
                    ValidateSuperOverSnapshot(fixture.superOverSeries, fixture);
                    if (fixture.isTied && (fixture.decidedByLeaguePosition ||
                        fixture.superOverSeries.status != SuperOverSeriesStatus.Abandoned))
                        throw new ArgumentException("A completed tied fixture must have an abandoned Super Over series and no fallback winner.");
                    if (fixture.decidedByLeaguePosition &&
                        fixture.superOverSeries.status != SuperOverSeriesStatus.Abandoned)
                        throw new ArgumentException("League-position fallback requires an abandoned Super Over series.");
                    if (!fixture.isTied && fixture.superOverSeries.status == SuperOverSeriesStatus.Abandoned &&
                        !fixture.decidedByLeaguePosition)
                        throw new ArgumentException("An abandoned Super Over playoff fixture must use the league-position fallback.");
                    if (!fixture.isTied && fixture.superOverSeries.status == SuperOverSeriesStatus.Completed &&
                        !fixture.decidedByLeaguePosition &&
                        !HasCompletedSuperOverWinner(fixture.superOverSeries, fixture.winnerTeamId))
                        throw new ArgumentException("Fixture winner does not match the completed Super Over series.");
                }
            }
            if (!string.IsNullOrWhiteSpace(data.championTeamId) && !teamSet.Contains(data.championTeamId))
                throw new ArgumentException("Tournament champion is not registered.");
            if (!string.IsNullOrWhiteSpace(data.runnerUpTeamId) &&
                (!teamSet.Contains(data.runnerUpTeamId) || data.runnerUpTeamId == data.championTeamId))
                throw new ArgumentException("Tournament runner-up must be a registered team different from the champion.");
        }

        private static void ValidateTeams(IList<string> teams)
        {
            if (teams == null || teams.Count != RequiredTeamCount)
                throw new ArgumentException("IPL LEGENDS requires exactly ten franchise teams.", nameof(teams));
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string team in teams)
                if (string.IsNullOrWhiteSpace(team) || !seen.Add(team.Trim()))
                    throw new ArgumentException("Tournament team IDs must be non-empty and unique.", nameof(teams));
        }

        private static int CompareStandings(TournamentStanding a, TournamentStanding b)
        {
            int order = b.points.CompareTo(a.points);
            if (order != 0) return order;
            order = b.won.CompareTo(a.won);
            if (order != 0) return order;
            order = b.NetRunRate.CompareTo(a.NetRunRate);
            if (order != 0) return order;
            order = b.WicketsPerFairBall.CompareTo(a.WicketsPerFairBall);
            return order != 0 ? order : string.Compare(a.teamId, b.teamId, StringComparison.Ordinal);
        }

        private static TournamentSnapshot Clone(TournamentSnapshot source)
        {
            var copy = new TournamentSnapshot
            {
                schemaVersion = source.schemaVersion,
                tournamentId = source.tournamentId,
                seasonYear = source.seasonYear,
                oversPerSide = source.oversPerSide,
                playoffsGenerated = source.playoffsGenerated,
                championTeamId = source.championTeamId,
                runnerUpTeamId = source.runnerUpTeamId,
                rewardProfile = source.rewardProfile == null ? new TournamentRewardProfile() : Clone(source.rewardProfile),
                rewardLedger = source.rewardLedger == null ? new TournamentRewardLedgerSnapshot() : Clone(source.rewardLedger),
                qualifierOneWinner = source.qualifierOneWinner,
                qualifierOneLoser = source.qualifierOneLoser,
                eliminatorWinner = source.eliminatorWinner,
                qualifierTwoWinner = source.qualifierTwoWinner,
                semiFinalOneWinner = source.semiFinalOneWinner,
                semiFinalTwoWinner = source.semiFinalTwoWinner
            };
            if (source.teamIds != null) copy.teamIds.AddRange(source.teamIds);
            if (source.standings != null) foreach (var row in source.standings) copy.standings.Add(Clone(row));
            if (source.fixtures != null) foreach (var fixture in source.fixtures) copy.fixtures.Add(Clone(fixture));
            return copy;
        }

        private static TournamentStanding Clone(TournamentStanding row)
        {
            if (row == null) return null;
            return new TournamentStanding
            {
                teamId = row.teamId, played = row.played, won = row.won, lost = row.lost,
                tied = row.tied, noResults = row.noResults, points = row.points,
                runsFor = row.runsFor, ballsFaced = row.ballsFaced,
                runsAgainst = row.runsAgainst, ballsBowled = row.ballsBowled,
                wicketsTaken = row.wicketsTaken, fairBallsBowled = row.fairBallsBowled
            };
        }

        private static TournamentRewardProfile Clone(TournamentRewardProfile source) => new TournamentRewardProfile
        {
            schemaVersion = source.schemaVersion, currencyLabel = source.currencyLabel,
            championPrize = source.championPrize, runnerUpPrize = source.runnerUpPrize,
            playoffParticipationPrize = source.playoffParticipationPrize, orangeCapBonus = source.orangeCapBonus,
            purpleCapBonus = source.purpleCapBonus, playerOfTheTournamentBonus = source.playerOfTheTournamentBonus,
            mostValuablePlayerBonus = source.mostValuablePlayerBonus, emergingPlayerBonus = source.emergingPlayerBonus,
            playerOfTheMatchBonus = source.playerOfTheMatchBonus
        };

        private static TournamentRewardLedgerSnapshot Clone(TournamentRewardLedgerSnapshot source)
        {
            return TournamentRewardLedger.FromSnapshot(source).ExportSnapshot();
        }

        private static TournamentFixture Clone(TournamentFixture fixture)
        {
            if (fixture == null) return null;
            return new TournamentFixture
            {
                fixtureId = fixture.fixtureId, roundNumber = fixture.roundNumber, stage = fixture.stage,
                status = fixture.status, homeTeamId = fixture.homeTeamId, awayTeamId = fixture.awayTeamId,
                winnerTeamId = fixture.winnerTeamId, isTied = fixture.isTied,
                decidedByLeaguePosition = fixture.decidedByLeaguePosition,
                superOverSeries = SuperOverSeriesService.CloneSnapshot(fixture.superOverSeries),
                homeRuns = fixture.homeRuns, awayRuns = fixture.awayRuns,
                homeLegalBalls = fixture.homeLegalBalls, awayLegalBalls = fixture.awayLegalBalls,
                homeAllOut = fixture.homeAllOut, awayAllOut = fixture.awayAllOut
            };
        }
    }
}