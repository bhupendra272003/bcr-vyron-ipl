using System;
using System.Collections.Generic;
using NUnit.Framework;
using BCR.IPL.Data;
using BCR.IPL.Core;
using BCR.IPL.AI;
using BCR.IPL.Match3D;
using BCR.IPL.SaveSystem;
using System.IO;
using UnityEngine;

namespace BCR.IPL.Tests
{
    public class MatchAndTournamentTests
    {
        [TestCase(TournamentFormat.FiveOver, 1)]
        [TestCase(TournamentFormat.TenOver, 2)]
        [TestCase(TournamentFormat.T20, 4)]
        public void BowlerQuota(TournamentFormat format, int quota)
        {
            Assert.AreEqual(quota, MatchRules.BowlerQuota(format));
            Assert.IsTrue(MatchRules.CanBowl((quota * 6) - 1, quota));
            Assert.IsFalse(MatchRules.CanBowl(quota * 6, quota));
        }

        [Test]
        public void TradesCannotLeaveEitherFranchiseWithoutAnAssociatePlayer()
        {
            var db = new TeamDatabase();
            var alpha = new TeamData { id = "A", name = "Alpha" };
            var beta = new TeamData { id = "B", name = "Beta" };
            for (int i = 0; i < 18; i++)
            {
                alpha.players.Add(new PlayerData
                {
                    id = "A" + i,
                    fullName = "Alpha " + i,
                    role = i == 0 ? PlayerRole.WicketKeeper : i < 6 ? PlayerRole.Bowler : PlayerRole.Batter,
                    isAssociate = i == 0
                });
                beta.players.Add(new PlayerData
                {
                    id = "B" + i,
                    fullName = "Beta " + i,
                    role = i == 0 ? PlayerRole.WicketKeeper : i < 6 ? PlayerRole.Bowler : PlayerRole.Batter,
                    isAssociate = i == 0
                });
            }
            db.teams.Add(alpha);
            db.teams.Add(beta);
            var career = new CareerService(db);
            career.Start(CareerMode.TradeWindow, "A", TournamentFormat.T20);

            Assert.IsFalse(career.Trade("A", "A1", "B0", 0),
                "Beta must not trade away its only associate player.");
            career.For("B").players[1].isAssociate = true;
            Assert.IsFalse(career.Trade("A", "A0", "B2", 0),
                "Alpha must not trade away its only associate player.");
            Assert.AreEqual(1, career.For("A").players.FindAll(p => p.isAssociate).Count);
            Assert.AreEqual(2, career.For("B").players.FindAll(p => p.isAssociate).Count);
        }

        [Test]
        public void UserControlsSelectedFranchiseWhetherHomeOrAway()
        {
            LiveMatchContext.Clear();
            LiveMatchContext.UserTeamId = "AWAY";
            Assert.IsFalse(LiveMatchContext.IsUserBatting("HOME"));
            Assert.IsTrue(LiveMatchContext.IsUserBatting("AWAY"));

            LiveMatchContext.UserTeamId = "HOME";
            Assert.IsTrue(LiveMatchContext.IsUserBatting("HOME"));
            Assert.IsFalse(LiveMatchContext.IsUserBatting("AWAY"));

            LiveMatchContext.Clear();
            Assert.IsFalse(LiveMatchContext.IsUserBatting("HOME"));
        }

        [Test]
        public void Nrr()
        {
            Assert.AreEqual(1f, MatchEngine.Nrr(60, 30, 50, 30), .0001f);
        }

        [Test]
        public void ZeroBallsNrr()
        {
            Assert.AreEqual(0f, MatchEngine.Nrr(50, 0, 30, 30));
        }

        [Test]
        public void FourteenMatchSeasonIsBalanced()
        {
            var teams = new List<TeamData>();
            for (int i = 0; i < 10; i++) teams.Add(new TeamData { id = "T" + i });
            var fixtures = TournamentService.BuildSeasonFixtures(teams);
            Assert.AreEqual(70, fixtures.Count);
            foreach (var team in teams)
            {
                Assert.AreEqual(14, fixtures.FindAll(x => x.homeTeamId == team.id || x.awayTeamId == team.id).Count);
                Assert.AreEqual(7, fixtures.FindAll(x => x.homeTeamId == team.id).Count);
                Assert.AreEqual(7, fixtures.FindAll(x => x.awayTeamId == team.id).Count);
            }
        }

        [Test]
        public void SixTeamBracket()
        {
            var points = new List<PointsRow>();
            for (int i = 1; i <= 10; i++) points.Add(new PointsRow { teamId = "T" + i, points = 20 - i });
            var bracket = TournamentService.Playoffs(points);
            Assert.AreEqual("T3", bracket[0].homeTeamId);
            Assert.AreEqual("T5", bracket[0].awayTeamId);
            Assert.AreEqual("T4", bracket[1].homeTeamId);
            Assert.AreEqual("T6", bracket[1].awayTeamId);
            Assert.AreEqual("T1", bracket[2].homeTeamId);
            Assert.AreEqual("T2", bracket[3].homeTeamId);
        }

        [Test]
        public void LiveMatchStatsPersistToCareerSave()
        {
            var db = new TeamDatabase();
            var team = new TeamData { id = "A", name = "Alpha" };
            for (int i = 0; i < 18; i++)
                team.players.Add(new PlayerData { id = "P" + i, fullName = "Player " + i, role = i == 0 ? PlayerRole.WicketKeeper : PlayerRole.Batter });
            db.teams.Add(team);
            var career = new CareerService(db);
            career.Start(CareerMode.TradeWindow, "A", TournamentFormat.T20);
            var live = team.Clone();
            live.players[0].seasonStats.runs = 47;
            live.players[0].seasonStats.ballsFaced = 22;
            career.RecordLiveResult(new MatchResult(), live, null);
            Assert.AreEqual(47, career.UserSquad.players[0].seasonStats.runs);
            Assert.AreEqual(22, career.UserSquad.players[0].seasonStats.ballsFaced);
        }


        [Test]
        public void LiveMatchBenchStatsPersistAfterImpactSubstitution()
        {
            var db = new TeamDatabase();
            var team = new TeamData { id = "A", name = "Alpha" };
            for (int i = 0; i < 18; i++)
                team.players.Add(new PlayerData
                {
                    id = "P" + i,
                    fullName = "Player " + i,
                    role = i == 0 ? PlayerRole.WicketKeeper :
                           i < 6 ? PlayerRole.Bowler : PlayerRole.Batter
                });
            db.teams.Add(team);
            var career = new CareerService(db);
            career.Start(CareerMode.TradeWindow, "A", TournamentFormat.T20);
            var live = team.Clone();
            live.players = career.PlayingXIFor("A");
            var bench = career.BenchFor("A");
            Assert.Greater(bench.Count, 0);
            bench[0].seasonStats.runs = 29;
            bench[0].seasonStats.ballsFaced = 14;

            career.RecordLiveResult(new MatchResult(), live, null, bench, null);

            var savedBenchPlayer = career.UserSquad.players.Find(p => p.id == bench[0].id);
            Assert.IsNotNull(savedBenchPlayer);
            Assert.AreEqual(29, savedBenchPlayer.seasonStats.runs);
            Assert.AreEqual(14, savedBenchPlayer.seasonStats.ballsFaced);
        }

        [Test]
        public void AuctionAiRejectsInvalidBidState()
        {
            var player = new PlayerData { id = "OVERSEAS", isOverseas = true, basePriceLakh = 50 };
            Assert.AreEqual(0, AuctionAI.DecideBid(player, 50, 500, 5, 8, 20, new Random(1)));
            Assert.AreEqual(0, AuctionAI.DecideBid(player, 50, 500, 0, 0, 25, new Random(1)));
            Assert.AreEqual(0, AuctionAI.DecideBid(player, 50, 20, 5, 0, 20, new Random(1)));
        }

        [Test]
        public void SimulatedMatchRespectsFiveOverLimit()
        {
            var home = BuildTeam("H");
            var away = BuildTeam("A");
            var result = MatchEngine.Simulate(home, away, new SeasonSettings { format = TournamentFormat.FiveOver }, 12345);
            Assert.LessOrEqual(result.homeBalls, 30);
            Assert.LessOrEqual(result.awayBalls, 30);
            Assert.LessOrEqual(result.homeWickets, 10);
            Assert.LessOrEqual(result.awayWickets, 10);
            Assert.IsTrue(result.winnerTeamId == home.id || result.winnerTeamId == away.id);
        }


        [Test]
        public void BattingOrderRotatesForOddRunsOverEndAndWicket()
        {
            var innings = new InningsState();
            innings.AdvanceBatters(1, false, false, 11);
            Assert.AreEqual(1, innings.strikerIndex);
            Assert.AreEqual(0, innings.nonStrikerIndex);

            innings.AdvanceBatters(0, false, true, 11);
            Assert.AreEqual(0, innings.strikerIndex);
            Assert.AreEqual(1, innings.nonStrikerIndex);

            innings.AdvanceBatters(0, true, false, 11);
            Assert.AreEqual(2, innings.strikerIndex);
            Assert.AreEqual(1, innings.nonStrikerIndex);
            Assert.AreEqual(3, innings.nextBatterIndex);
        }

        [Test]
        public void ChaseCompletesOnlyAfterScoreExceedsTarget()
        {
            Assert.IsFalse(MatchRules.ChaseComplete(150, 150));
            Assert.IsTrue(MatchRules.ChaseComplete(151, 150));
        }


        [Test]
        public void WideDoesNotCountButNoBallCountsAsBallsFaced()
        {
            var wideBatter = new PlayerData { id = "WB", ratings = new PlayerRatings() };
            var wideBowler = new PlayerData { id = "WW", ratings = new PlayerRatings() };
            var wide = MatchEngine.ResolveDelivery(
                wideBatter, wideBowler,
                new DeliveryIntent { line = 0f, timing = .5f, power = .5f },
                Difficulty.Medium, new Random(1));
            Assert.IsTrue(wide.wide);
            Assert.AreEqual(0, wideBatter.seasonStats.ballsFaced);
            Assert.AreEqual(0, wideBowler.seasonStats.ballsBowled);

            var noBallBatter = new PlayerData { id = "NB", ratings = new PlayerRatings() };
            var noBallBowler = new PlayerData { id = "NW", ratings = new PlayerRatings() };
            var noBall = MatchEngine.ResolveDelivery(
                noBallBatter, noBallBowler,
                new DeliveryIntent { line = .5f, timing = .5f, power = .5f, variation = "NoBall" },
                Difficulty.Medium, new Random(1));
            Assert.IsTrue(noBall.noBall);
            Assert.AreEqual(1, noBallBatter.seasonStats.ballsFaced);
            Assert.AreEqual(0, noBallBowler.seasonStats.ballsBowled);
        }

        [Test]
        public void IllegalDeliveryExtraDoesNotChangeEndsWithoutCompletedBatRuns()
        {
            var innings = new InningsState();
            innings.AdvanceBatters(0, false, false, 11);
            Assert.AreEqual(0, innings.strikerIndex);
            Assert.AreEqual(1, innings.nonStrikerIndex);
            Assert.AreEqual(0, innings.legalBalls);
        }


        [Test]
        public void ImpactSubstitutionRequiresInningsBreakAndPreservesXI()
        {
            var team = BuildTeam("H");
            var bench = new List<PlayerData> { new PlayerData { id = "impact", fullName = "Impact", role = PlayerRole.Bowler } };
            PlayerData replaced;
            string reason;
            Assert.IsFalse(ImpactPlayerService.TryApplyAtInningsBreak(team, bench, "impact", false, false, out replaced, out reason));
            Assert.AreEqual(11, team.players.Count);
            Assert.AreEqual(1, bench.Count);
            Assert.IsTrue(ImpactPlayerService.TryApplyAtInningsBreak(team, bench, "impact", true, false, out replaced, out reason));
            Assert.IsNotNull(replaced);
            Assert.AreEqual(11, team.players.Count);
            Assert.IsTrue(team.players.Exists(p => p.id == "impact"));
            Assert.IsTrue(bench.Exists(p => p.id == replaced.id));
            Assert.GreaterOrEqual(team.players.FindAll(SquadRules.IsBowlingOption).Count, 5);
        }

        [Test]
        public void ImpactSubstitutionRejectsFifthOverseasAndDuplicateUse()
        {
            var team = BuildTeam("H");
            for (int i = 1; i <= 4; i++) team.players[i].isOverseas = true;
            var bench = new List<PlayerData> { new PlayerData { id = "impact-os", fullName = "Overseas Impact", role = PlayerRole.Batter, isOverseas = true } };
            PlayerData replaced;
            string reason;
            Assert.IsFalse(ImpactPlayerService.TryApplyAtInningsBreak(team, bench, "impact-os", true, false, out replaced, out reason));
            Assert.AreEqual(11, team.players.Count);
            var domesticImpact = new PlayerData { id = "impact-dom", fullName = "Domestic Impact", role = PlayerRole.Batter };
            bench.Add(domesticImpact);
            Assert.IsTrue(ImpactPlayerService.TryApplyAtInningsBreak(team, bench, "impact-dom", true, false, out replaced, out reason));
            Assert.IsNotNull(replaced);
            Assert.IsFalse(ImpactPlayerService.TryApplyAtInningsBreak(team, bench, "impact-dom", true, true, out replaced, out reason));
        }

        [Test]
        public void ImpactSubstitutionPreservesOnlyWicketkeeper()
        {
            var team = BuildTeam("K");
            team.players[5].role = PlayerRole.WicketKeeper;
            var bench = new List<PlayerData>
            {
                new PlayerData { id = "impact-batter", role = PlayerRole.Batter }
            };
            PlayerData replaced;
            string reason;
            Assert.IsTrue(ImpactPlayerService.TryApplyAtInningsBreak(
                team, bench, "impact-batter", true, false, out replaced, out reason));
            Assert.IsNotNull(replaced);
            Assert.AreNotEqual(PlayerRole.WicketKeeper, replaced.role);
            Assert.AreEqual(11, team.players.Count);
            Assert.AreEqual(1, team.players.FindAll(p => p.role == PlayerRole.WicketKeeper).Count);
        }

        [Test]
        public void RtmIsRestrictedToOriginalFranchiseAndConsumesOneToken()
        {
            var db = new TeamDatabase();
            db.teams.Add(new TeamData { id = "RR", name = "Rajputana Royals", retainedPurseLakh = 1000 });
            db.teams.Add(new TeamData { id = "DC", name = "Delhi Capitals", retainedPurseLakh = 1000 });
            db.auctionPool.Add(new PlayerData
            {
                id = "released-rr-player",
                fullName = "Released RR Player",
                currentTeamId = "FREE",
                previousTeamId = "RR",
                basePriceLakh = 50,
                role = PlayerRole.Batter
            });
            var career = new CareerService(db);
            career.Start(CareerMode.FullAuction, "RR", TournamentFormat.T20);

            Assert.IsTrue(career.CanUseRTM("RR", "released-rr-player", 100));
            Assert.IsFalse(career.CanUseRTM("DC", "released-rr-player", 100));
            Assert.IsTrue(career.UseRTM("RR", "released-rr-player", 100));
            Assert.AreEqual(1, career.UserSquad.players.Count);
            Assert.AreEqual(900, career.UserSquad.purseLakh);
            Assert.AreEqual(0, career.UserSquad.rtmTokensRemaining);
            Assert.IsFalse(career.CanUseRTM("RR", "released-rr-player", 100));
        }

        [Test]
        public void RtmRejectsInsufficientPurseAndDisabledSetting()
        {
            var db = new TeamDatabase();
            db.teams.Add(new TeamData { id = "RR", name = "Rajputana Royals", retainedPurseLakh = 40 });
            db.auctionPool.Add(new PlayerData
            {
                id = "released-rr-player",
                fullName = "Released RR Player",
                currentTeamId = "FREE",
                previousTeamId = "RR",
                basePriceLakh = 50,
                role = PlayerRole.Batter
            });
            var career = new CareerService(db);
            career.Start(CareerMode.FullAuction, "RR", TournamentFormat.T20);
            Assert.IsFalse(career.CanUseRTM("RR", "released-rr-player", 50));

            career.Save.settings.rtmEnabled = false;
            Assert.IsFalse(career.CanUseRTM("RR", "released-rr-player", 30));
        }


        [Test]
        public void CareerSaveRecoversFromCorruptPrimaryUsingBackup()
        {
            var primary = Path.Combine(Application.persistentDataPath, "bcr_ipl_career.json");
            var backup = primary + ".bak";
            var temp = primary + ".tmp";
            byte[] oldPrimary = File.Exists(primary) ? File.ReadAllBytes(primary) : null;
            byte[] oldBackup = File.Exists(backup) ? File.ReadAllBytes(backup) : null;
            byte[] oldTemp = File.Exists(temp) ? File.ReadAllBytes(temp) : null;

            try
            {
                CareerSaveService.Delete();
                var expected = new CareerSave
                {
                    userTeamId = "RR",
                    phase = "League",
                    settings = new SeasonSettings { format = TournamentFormat.TenOver }
                };
                expected.results.Add(new MatchResult
                {
                    matchId = "save-test-match",
                    winnerTeamId = "RR",
                    homeRuns = 145,
                    awayRuns = 139
                });
                CareerSaveService.Save(expected);
                var newer = new CareerSave
                {
                    userTeamId = "MI",
                    phase = "Awards",
                    settings = new SeasonSettings { format = TournamentFormat.T20 }
                };
                CareerSaveService.Save(newer);

                Assert.IsTrue(File.Exists(backup), "A successful save must retain the previous valid save.");
                File.WriteAllText(primary, "{corrupt json");
                var recovered = CareerSaveService.Load();

                Assert.IsNotNull(recovered);
                Assert.AreEqual("RR", recovered.userTeamId);
                Assert.AreEqual("League", recovered.phase);
                Assert.AreEqual(TournamentFormat.TenOver, recovered.settings.format);
                Assert.AreEqual("save-test-match", recovered.results[0].matchId);
                Assert.IsTrue(File.Exists(primary));
            }
            finally
            {
                RestoreTestFile(primary, oldPrimary);
                RestoreTestFile(backup, oldBackup);
                RestoreTestFile(temp, oldTemp);
            }
        }

        static void RestoreTestFile(string path, byte[] original)
        {
            if (original == null)
            {
                if (File.Exists(path)) File.Delete(path);
                return;
            }
            File.WriteAllBytes(path, original);
        }

        static TeamData BuildTeam(string id)
        {
            var team = new TeamData { id = id, name = id };
            for (int i = 0; i < 11; i++)
                team.players.Add(new PlayerData { id = id + i, fullName = id + " Player " + i, role = i < 5 ? PlayerRole.Bowler : PlayerRole.Batter });
            return team;
        }
        [Test]
        public void AwardsUseQualifiedCandidatesAndStoreTheWinnersOwnValue()
        {
            var unqualified = new PlayerData
            {
                id = "unqualified",
                fullName = "Unqualified",
                age = 22,
                seasonStats = new PlayerSeasonStats { matches = 1, runs = 100, ballsFaced = 1 }
            };
            var battingLeader = new PlayerData
            {
                id = "runs",
                fullName = "Runs Leader",
                age = 27,
                seasonStats = new PlayerSeasonStats
                {
                    matches = 1, runs = 120, ballsFaced = 80,
                    fours = 8, sixes = 4, ballsBowled = 24,
                    runsConceded = 36, wickets = 2
                }
            };
            var strikeRateLeader = new PlayerData
            {
                id = "sr",
                fullName = "Strike Rate Leader",
                age = 23,
                seasonStats = new PlayerSeasonStats
                {
                    matches = 1, runs = 90, ballsFaced = 30,
                    fours = 6, sixes = 3
                }
            };
            var economyLeader = new PlayerData
            {
                id = "economy",
                fullName = "Economy Leader",
                age = 29,
                seasonStats = new PlayerSeasonStats
                {
                    matches = 1, runs = 20, ballsFaced = 15,
                    ballsBowled = 24, runsConceded = 12, wickets = 3
                }
            };

            var awards = AwardsService.Calculate(new[]
            {
                unqualified, battingLeader, strikeRateLeader, economyLeader
            });

            var orange = awards.Find(x => x.awardName == "Orange Cap");
            var purple = awards.Find(x => x.awardName == "Purple Cap");
            var bestRate = awards.Find(x => x.awardName == "Best Strike Rate");
            var bestEconomy = awards.Find(x => x.awardName == "Best Economy");
            Assert.AreEqual("runs", orange.playerId);
            Assert.AreEqual(120f, orange.value);
            Assert.AreEqual("economy", purple.playerId);
            Assert.AreEqual(3f, purple.value);
            Assert.AreEqual("sr", bestRate.playerId);
            Assert.AreEqual(strikeRateLeader.seasonStats.StrikeRate, bestRate.value, .001f);
            Assert.AreEqual("economy", bestEconomy.playerId);
            Assert.AreEqual(economyLeader.seasonStats.Economy, bestEconomy.value, .001f);
            Assert.AreNotEqual("unqualified", bestRate.playerId);
        }

        [Test]
        public void PlayoffsCannotStartUntilEveryLeagueFixtureIsComplete()
        {
            var db = new TeamDatabase();
            for (int t = 0; t < 10; t++)
            {
                var team = new TeamData { id = "T" + t, name = "Team " + t };
                for (int i = 0; i < 18; i++)
                {
                    team.players.Add(new PlayerData
                    {
                        id = "T" + t + "P" + i,
                        fullName = "Player " + t + " " + i,
                        age = 24,
                        role = i == 0 ? PlayerRole.WicketKeeper :
                               i < 6 ? PlayerRole.Bowler : PlayerRole.Batter,
                        isAssociate = i == 17
                    });
                }
                db.teams.Add(team);
            }
            var career = new CareerService(db);
            career.Start(CareerMode.TradeWindow, "T0", TournamentFormat.FiveOver);
            career.Save.fixtures = TournamentService.BuildSeasonFixtures(db.teams);
            career.Save.phase = "League";

            Assert.IsFalse(career.LeagueComplete);
            Assert.IsNull(career.SimulatePlayoffs());

            foreach (var fixture in career.Save.fixtures)
                fixture.completed = true;

            Assert.IsTrue(career.LeagueComplete);
            var outcome = career.SimulatePlayoffs();
            Assert.IsNotNull(outcome);
            Assert.AreEqual(5, outcome.results.Count);
            Assert.AreEqual("Awards", career.Save.phase);
        }

    }
}