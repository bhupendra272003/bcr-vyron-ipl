using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using IPLLegends.Application;
using IPLLegends.Core;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class DirectTournamentProvisioningServiceTests
    {
        private string directory;
        private CareerSaveService saves;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "IPL_DIRECT_TOURNAMENT_" + Guid.NewGuid().ToString("N"));
            saves = new CareerSaveService(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void CreatesTenOfflineTeamsWithTwentyPlayersAndValidAutomaticXis()
        {
            var service = new DirectTournamentProvisioningService(saves);
            var teams = service.CreateOrLoad("TEST-SEASON");
            Assert.AreEqual(10, teams.Count);
            Assert.AreEqual(10, teams.Select(t => t.franchise.franchiseId).Distinct().Count());
            Assert.AreEqual(90, teams[0].tournament.fixtures.Count);
            Assert.AreEqual(10, teams[0].tournament.standings.Count);
            foreach (var team in teams)
            {
                Assert.AreEqual(GameMode.DirectTournament, team.gameMode);
                Assert.AreEqual(20, team.squad.Count);
                var composition = SquadCompositionPolicy.ValidateComplete(team.squad);
                Assert.IsTrue(composition.IsValid, string.Join(" ", composition.Errors));
                Assert.AreEqual(4, composition.OverseasPlayers);
                Assert.AreEqual(16, composition.IndianPlayers);
                Assert.AreEqual(1, team.squad.Count(p => PlayerEligibilityPolicy.IsAssociateCountry(p.countryCode)),
                    team.franchise.branding.shortName + " must start with one Associate player.");
                Assert.IsTrue(team.squad.Any(p => PlayerEligibilityPolicy.IsAssociateCountry(p.countryCode)));
                Assert.IsFalse(team.squad.Any(p => p.countryCode == "PAK" || p.countryCode == "BAN"));
                Assert.IsTrue(PlayingXISelectionPolicy.Validate(team, team.playingXI).IsValid);
                Assert.AreEqual(11, team.playingXI.playerIds.Count);
                Assert.IsTrue(team.squad.All(p => p.contract != null && p.contract.IsActive &&
                    p.contract.franchiseId == team.franchise.franchiseId));
                Assert.IsFalse(string.IsNullOrWhiteSpace(team.franchise.branding.ownerName));
            }
            Assert.AreEqual("C&R Group", teams.Single(t => t.franchise.branding.shortName == "RR").franchise.branding.ownerName);
            Assert.AreEqual("Adani Group", teams.Single(t => t.franchise.branding.shortName == "AG").franchise.branding.ownerName);
            Assert.AreEqual("bcr-cricket-stadium", teams.Single(t => t.franchise.branding.shortName == "RR").franchise.branding.homeGroundId);
            Assert.AreEqual("barsapara", teams.Single(t => t.franchise.branding.shortName == "AG").franchise.branding.homeGroundId);
            Assert.AreEqual("bcr-cricket-stadium", teams.Single(t => t.franchise.branding.shortName == "RR").franchise.branding.homeGroundId);
            Assert.AreEqual("barsapara", teams.Single(t => t.franchise.branding.shortName == "AG").franchise.branding.homeGroundId);
        }

        [Test]
        public void RepeatingProvisioningReusesSavedTeamsWithoutDuplicates()
        {
            var service = new DirectTournamentProvisioningService(saves);
            var first = service.CreateOrLoad("RETRY-SEASON");
            var second = service.CreateOrLoad("RETRY-SEASON");
            Assert.AreEqual(10, first.Count);
            Assert.AreEqual(10, second.Count);
            Assert.AreEqual(10, saves.ListCareers().Count(c =>
                c.gameMode == GameMode.DirectTournament && c.seasonId == "DIRECT-RETRY-SEASON"));
            string originalTournamentId = saves.LoadCareer(first[0].careerId).tournament.tournamentId;
            service.CreateOrLoad("RETRY-SEASON");
            Assert.AreEqual(originalTournamentId,
                saves.LoadCareer(first[0].careerId).tournament.tournamentId,
                "Re-provisioning must retain the existing tournament save.");
            CollectionAssert.AreEqual(
                first.Select(c => c.careerId).OrderBy(x => x).ToArray(),
                second.Select(c => c.careerId).OrderBy(x => x).ToArray());
        }

        [Test]
        public void RejectsInvalidTeamCountAndBlankTournamentKey()
        {
            var service = new DirectTournamentProvisioningService(saves);
            Assert.Throws<ArgumentException>(() => service.CreateOrLoad(" "));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.CreateOrLoad("BAD-COUNT", 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.CreateOrLoad("BAD-COUNT", 11));
        }
    }
}
