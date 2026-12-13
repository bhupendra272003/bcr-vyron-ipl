using System;
using System.IO;
using NUnit.Framework;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
using IPLLegends.Rules;
using UnityEngine;

namespace IPLLegends.Tests
{
    public sealed class SeasonPerformancePersistenceTests
    {
        private string directory;
        [SetUp] public void SetUp() { directory = Path.Combine(Path.GetTempPath(), "IPL_LEGENDS_SEASON_TEST_" + Guid.NewGuid().ToString("N")); }
        [TearDown] public void TearDown() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }

        [Test]
        public void LedgerSnapshotPreservesPlayerAndMatchRowsAcrossTeamTransfer()
        {
            var ledger = new PlayerPerformanceLedger(); ledger.BeginMatch("match-a");
            ledger.RegisterPlayerDisplayName("player-1", "team-a", "Player One");
            ledger.RegisterDelivery(new DeliveryOutcome { strikerId = "player-1", bowlerId = "bowler-a", batterRuns = 4 }, "team-a", "team-x");
            ledger.EndInnings("player-1", null);
            ledger.BeginMatch("match-b");
            ledger.RegisterDelivery(new DeliveryOutcome { strikerId = "player-1", bowlerId = "bowler-b", batterRuns = 6 }, "team-b", "team-y");
            var restored = PlayerPerformanceLedger.FromSnapshot(ledger.ExportSnapshot());
            Assert.AreEqual(10, restored.GetTournamentPlayerTotals().Find(p => p.playerId == "player-1").runs);
            Assert.AreEqual(2, restored.GetPlayerMatchHistory("player-1").Count);
            Assert.AreEqual(1, restored.GetPlayerMatchHistory("player-1")[0].fours);
            Assert.AreEqual(1, restored.GetPlayerMatchHistory("player-1")[1].sixes);
            restored.RegisterDelivery(new DeliveryOutcome { strikerId = "player-1", bowlerId = "bowler-b", batterRuns = 1 }, "team-b", "team-y");
            Assert.AreEqual(2, restored.GetTournamentPlayerTotals().Find(p => p.playerId == "player-1").matches);
            Assert.AreEqual(2, restored.GetTournamentPlayerTotals().Find(p => p.playerId == "player-1").battingInnings);
        }

        [Test]
        public void CareerSavePersistsSeasonLedgerAndAwardsAfterReload()
        {
            var saves = new CareerSaveService(directory);
            var branding = new FranchiseBranding { franchiseName = "Udaipur Royals", shortName = "UDR", city = "Udaipur",
                primaryColor = "#142B52", secondaryColor = "#F5B83D", homeGroundId = "sawai-mansingh", homeGroundName = "Sawai Mansingh" };
            var franchise = FranchiseService.CreateFranchise(branding, 1000000, 700000, 100000);
            var career = saves.CreateCareer("Season Test", GameMode.FranchiseAuction, "IPL-2026", franchise);
            var ledger = new PlayerPerformanceLedger(); ledger.BeginMatch("final");
            ledger.RegisterDelivery(new DeliveryOutcome { strikerId = "player-1", bowlerId = "bowler-1", batterRuns = 6 }, "UDR", "RIV");
            career.seasonPerformance = ledger.ExportSnapshot(); saves.SaveCareer(career);
            var loaded = saves.LoadCareer(career.careerId);
            var restored = PlayerPerformanceLedger.FromSnapshot(loaded.seasonPerformance);
            var award = PlayerAwardEngine.GetPlayerOfTheTournament(restored);
            Assert.AreEqual(7, loaded.schemaVersion); Assert.AreEqual("player-1", award.playerId);
            Assert.AreEqual(6, restored.GetTournamentPlayerTotals().Find(p => p.playerId == "player-1").runs);
        }

        [Test]
        public void SchemaOneCareerMigratesWithoutLosingFranchiseData()
        {
            var saves = new CareerSaveService(directory);
            var branding = new FranchiseBranding { franchiseName = "Legacy XI", shortName = "LXI", city = "Udaipur",
                primaryColor = "#142B52", secondaryColor = "#F5B83D", homeGroundId = "sawai-mansingh", homeGroundName = "Sawai Mansingh Stadium" };
            var franchise = FranchiseService.CreateFranchise(branding, 1000000, 700000, 100000);
            var career = CareerSave.Create("Legacy Career", GameMode.FranchiseAuction, "IPL-2025", franchise);
            career.schemaVersion = 1;
            career.seasonPerformance = null;
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "career_" + career.careerId + ".json"), JsonUtility.ToJson(career));

            var migrated = saves.LoadCareer(career.careerId);
            Assert.AreEqual(7, migrated.schemaVersion);
            Assert.IsNotNull(migrated.seasonPerformance);
            Assert.AreEqual("Legacy XI", migrated.franchise.branding.franchiseName);
        }

        [Test]
        public void LegacyVersionOneActiveSnapshotDoesNotInventNotOuts()
        {
            var legacy = new PlayerPerformanceLedgerSnapshot
            {
                snapshotVersion = 1,
                currentMatchId = "legacy-active",
                inningsOpen = true
            };
            legacy.players.Add(new PlayerPerformanceRecord
            {
                playerId = "player", teamId = "TEAM-A", battingInnings = 1, dismissals = 0
            });
            legacy.matchHistory.Add(new MatchPlayerPerformance
            {
                matchId = "legacy-active", playerId = "player", teamId = "TEAM-A", battingInnings = 1
            });
            legacy.inningsParticipants.Add("player");

            var restored = PlayerPerformanceLedger.FromSnapshot(legacy);
            restored.EndInnings("player", null);
            var migrated = restored.ExportSnapshot();
            Assert.AreEqual(3, migrated.snapshotVersion);
            Assert.IsFalse(migrated.activeNotOutTrackingSafe);
            Assert.AreEqual(0, restored.Players[0].notOuts);
        }

        [Test]
        public void ActiveInningsSnapshotRestoresDismissedPlayersForNotOutCalculation()
        {
            var ledger = new PlayerPerformanceLedger();
            ledger.BeginMatch("active-dismissal");
            ledger.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "player", bowlerId = "bowler", isWicket = true,
                wicketKind = WicketKind.Bowled, dismissedPlayerId = "player"
            }, "TEAM-A", "TEAM-B");
            var restored = PlayerPerformanceLedger.FromSnapshot(ledger.ExportSnapshot());
            restored.EndInnings("player", null);

            PlayerPerformanceRecord record = null;
            foreach (var row in restored.Players)
                if (row.playerId == "player" && row.teamId == "TEAM-A") record = row;
            Assert.IsNotNull(record);
            Assert.AreEqual(1, record.dismissals);
            Assert.AreEqual(0, record.notOuts);
        }

        [Test]
        public void PreviousInningsNotOutDoesNotMakeLaterDismissalNotOutAgain()
        {
            var ledger = new PlayerPerformanceLedger();
            ledger.BeginMatch("two-innings");
            ledger.RegisterBatterParticipation("player", "TEAM-A");
            ledger.EndInnings("player", null);

            ledger.BeginInnings();
            ledger.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "player", bowlerId = "bowler", isWicket = true,
                wicketKind = WicketKind.Bowled, dismissedPlayerId = "player"
            }, "TEAM-A", "TEAM-B");
            ledger.EndInnings("player", null);

            var player = ledger.Players;
            PlayerPerformanceRecord record = null;
            foreach (var row in player) if (row.playerId == "player" && row.teamId == "TEAM-A") record = row;
            Assert.IsNotNull(record);
            Assert.AreEqual(2, record.battingInnings);
            Assert.AreEqual(1, record.dismissals);
            Assert.AreEqual(1, record.notOuts);
        }

        [Test]
        public void MatchIdsPersistAndPreventDuplicateMatchAggregation()
        {
            var ledger = new PlayerPerformanceLedger();
            ledger.BeginMatch("match-unique");
            ledger.EndInnings(null, null);
            var restored = PlayerPerformanceLedger.FromSnapshot(ledger.ExportSnapshot());
            Assert.Throws<InvalidOperationException>(() => restored.BeginMatch("match-unique"));
            Assert.DoesNotThrow(() => restored.BeginMatch("match-next"));
        }

        [Test]
        public void BeginInningsCannotDiscardAnOpenInnings()
        {
            var ledger = new PlayerPerformanceLedger();
            ledger.BeginMatch("match-a");
            Assert.Throws<InvalidOperationException>(() => ledger.BeginInnings());
            ledger.EndInnings(null, null);
            Assert.DoesNotThrow(() => ledger.BeginInnings());
        }

        [Test]
        public void SnapshotRejectsFutureVersionAndNegativeCounters()
        {
            var future = new PlayerPerformanceLedgerSnapshot { snapshotVersion = 4 };
            Assert.Throws<InvalidOperationException>(() => PlayerPerformanceLedger.FromSnapshot(future));
            var negative = new PlayerPerformanceLedgerSnapshot();
            negative.players.Add(new PlayerPerformanceRecord { playerId = "p1", teamId = "team-a", runs = -1 });
            Assert.Throws<ArgumentException>(() => PlayerPerformanceLedger.FromSnapshot(negative));
        }

        [Test]
        public void StartingANewMatchCannotDiscardAnOpenInnings()
        {
            var ledger = new PlayerPerformanceLedger();
            ledger.BeginMatch("match-a");
            Assert.Throws<InvalidOperationException>(() => ledger.BeginMatch("match-b"));
            ledger.EndInnings(null, null);
            Assert.DoesNotThrow(() => ledger.BeginMatch("match-b"));
        }

        [Test]
        public void SnapshotRejectsDuplicatePlayerTeamRowsInsteadOfDoubleCounting()
        {
            var snapshot = new PlayerPerformanceLedgerSnapshot();
            snapshot.players.Add(new PlayerPerformanceRecord { playerId = "p1", teamId = "team-a", runs = 10 });
            snapshot.players.Add(new PlayerPerformanceRecord { playerId = "p1", teamId = "team-a", runs = 10 });
            Assert.Throws<ArgumentException>(() => PlayerPerformanceLedger.FromSnapshot(snapshot));
        }
    }
}