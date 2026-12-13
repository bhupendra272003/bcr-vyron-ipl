using System;
using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;
using IPLLegends.Tournament;

namespace IPLLegends.Tests
{
    public sealed class TournamentServiceTests
    {
        private static List<string> Teams() => new List<string> { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" };
        private static MatchResult Result(string first, string second, string winner, int firstRuns, int secondRuns, int firstBalls = 120, int secondBalls = 110)
        {
            return new MatchResult
            {
                firstBattingTeamId = first, secondBattingTeamId = second, winnerTeamId = winner,
                oversPerSide = 20, firstInningsRuns = firstRuns, secondInningsRuns = secondRuns,
                firstInningsLegalBalls = firstBalls, secondInningsLegalBalls = secondBalls,
                resultType = winner == null ? MatchResultType.Tie :
                    winner == second ? MatchResultType.SecondBattingTeamWonByWickets : MatchResultType.FirstBattingTeamWonByRuns
            };
        }

        [Test]
        public void TenTeamDoubleRoundRobinCreatesNinetyFixturesWithHomeAndAwayPairings()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            Assert.AreEqual(90, tournament.Fixtures.Count);
            var pairs = new Dictionary<string, int>();
            foreach (var f in tournament.Fixtures)
            {
                string key = string.CompareOrdinal(f.homeTeamId, f.awayTeamId) < 0 ? f.homeTeamId + "|" + f.awayTeamId : f.awayTeamId + "|" + f.homeTeamId;
                pairs[key] = pairs.ContainsKey(key) ? pairs[key] + 1 : 1;
            }
            Assert.AreEqual(45, pairs.Count);
            foreach (var count in pairs.Values) Assert.AreEqual(2, count);
        }

        [Test]
        public void LeagueResultsUpdatePointsAndNetRunRate()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var f = tournament.Fixtures[0];
            tournament.RecordLeagueResult(f.fixtureId, Result(f.homeTeamId, f.awayTeamId, f.homeTeamId, 180, 160));
            var table = tournament.GetPointsTable();
            Assert.AreEqual(f.homeTeamId, table[0].teamId);
            Assert.AreEqual(2, table[0].points);
            Assert.AreEqual(1, table[0].won);
            Assert.AreEqual(1, table[1].lost);
            Assert.Greater(table[0].NetRunRate, 0f);
            Assert.Throws<InvalidOperationException>(() => tournament.RecordLeagueResult(f.fixtureId, Result(f.homeTeamId, f.awayTeamId, f.homeTeamId, 180, 160)));
        }

        [Test]
        public void AllOutInningsUseFullQuotaForNetRunRate()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var f = tournament.Fixtures[0];
            var result = Result(f.homeTeamId, f.awayTeamId, f.homeTeamId, 100, 80, 55, 60);
            result.firstInningsAllOut = true; result.secondInningsAllOut = true;
            tournament.RecordLeagueResult(f.fixtureId, result);
            var home = tournament.GetPointsTable().Find(x => x.teamId == f.homeTeamId);
            Assert.AreEqual(120, home.ballsFaced);
            Assert.AreEqual(120, home.ballsBowled);
        }

        [Test]
        public void PlayoffsCannotStartUntilEveryLeagueFixtureIsRecorded()
        {
            var t = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            Assert.Throws<InvalidOperationException>(() => t.GeneratePlayoffs());
        }

        [Test]
        public void TopSixPlayoffBracketAdvancesQualifierWinnersToSemiFinalsThenFinal()
        {
            var t = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            foreach (var f in t.Fixtures) t.RecordLeagueResult(f.fixtureId, Result(f.homeTeamId, f.awayTeamId, f.homeTeamId, 170, 150));
            var table = t.GetPointsTable();
            t.GeneratePlayoffs();

            var q1 = t.GetFixture("Q1");
            var q2 = t.GetFixture("Q2");
            Assert.AreEqual(table[2].teamId, q1.homeTeamId);
            Assert.AreEqual(table[4].teamId, q1.awayTeamId);
            Assert.AreEqual(table[3].teamId, q2.homeTeamId);
            Assert.AreEqual(table[5].teamId, q2.awayTeamId);

            t.RecordPlayoffResult("Q1", Result(q1.homeTeamId, q1.awayTeamId, q1.homeTeamId, 180, 170));
            t.RecordPlayoffResult("Q2", Result(q2.homeTeamId, q2.awayTeamId, q2.awayTeamId, 160, 161));

            var sf1 = t.GetFixture("SF1");
            var sf2 = t.GetFixture("SF2");
            Assert.AreEqual(table[0].teamId, sf1.homeTeamId);
            Assert.AreEqual(q1.homeTeamId, sf1.awayTeamId);
            Assert.AreEqual(table[1].teamId, sf2.homeTeamId);
            Assert.AreEqual(q2.awayTeamId, sf2.awayTeamId);

            t.RecordPlayoffResult("SF1", Result(sf1.homeTeamId, sf1.awayTeamId, sf1.homeTeamId, 175, 160));
            t.RecordPlayoffResult("SF2", Result(sf2.homeTeamId, sf2.awayTeamId, sf2.awayTeamId, 150, 151));
            var final = t.GetFixture("FINAL");
            Assert.AreEqual(sf1.homeTeamId, final.homeTeamId);
            Assert.AreEqual(sf2.awayTeamId, final.awayTeamId);
            t.RecordPlayoffResult("FINAL", Result(final.homeTeamId, final.awayTeamId, final.awayTeamId, 150, 151));
            Assert.AreEqual(final.awayTeamId, t.ChampionTeamId);
        }

        [Test]
        public void SnapshotRoundTripPreservesFixturesAndPoints()
        {
            var t = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var f = t.Fixtures[0];
            t.RecordLeagueResult(f.fixtureId, Result(f.homeTeamId, f.awayTeamId, f.awayTeamId, 140, 141));
            var restored = TournamentService.FromSnapshot(t.ExportSnapshot());
            Assert.AreEqual(90, restored.Fixtures.Count);
            Assert.AreEqual(2, restored.GetPointsTable()[0].points);
            Assert.AreEqual(t.GetPointsTable()[0].teamId, restored.GetPointsTable()[0].teamId);
        }

        [Test]
        public void EmptyTournamentCannotGeneratePlayoffs()
        {
            var empty = TournamentService.FromSnapshot(new TournamentSnapshot());
            Assert.Throws<InvalidOperationException>(() => empty.GeneratePlayoffs());
        }

        [Test]
        public void FixtureCollectionReturnsDefensiveCopies()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var fixture = tournament.Fixtures[0];
            string originalHome = fixture.homeTeamId;
            fixture.homeTeamId = "MUTATED";
            Assert.AreEqual(originalHome, tournament.GetFixture(fixture.fixtureId).homeTeamId);
        }

        [Test]
        public void SnapshotRejectsDuplicateFixtureIds()
        {
            var s = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams()).ExportSnapshot();
            s.fixtures[1].fixtureId = s.fixtures[0].fixtureId;
            Assert.Throws<ArgumentException>(() => TournamentService.FromSnapshot(s));
        }

        [Test]
        public void FixtureResultRejectsWinnerContradictingScore()
        {
            var t = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var f = t.Fixtures[0];
            Assert.Throws<ArgumentException>(() => t.RecordLeagueResult(f.fixtureId, Result(f.homeTeamId, f.awayTeamId, f.homeTeamId, 100, 120)));
        }
    }
}