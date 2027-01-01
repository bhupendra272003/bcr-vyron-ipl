using System;
using System.IO;
using NUnit.Framework;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class MatchBootstrapServiceTests
    {
        private string directory;
        private CareerSaveService saves;
        private CareerSquadService squads;
        private PlayingXISelectionService xiService;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "IPL_MATCH_BOOTSTRAP_" + Guid.NewGuid().ToString("N"));
            saves = new CareerSaveService(directory);
            squads = new CareerSquadService(saves);
            xiService = new PlayingXISelectionService(saves);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
            MatchBootstrapContext.Clear();
        }

        [Test]
        public void CreatesMatchFromTwoDistinctValidatedCareerXIs()
        {
            CareerSave home = CreateCareer("Home", "HOM");
            CareerSave away = CreateCareer("Away", "AWY");
            RegisterValidXI(home);
            RegisterValidXI(away);

            MatchBootstrapResult result = MatchBootstrapService.Create(
                saves.LoadCareer(home.careerId), saves.LoadCareer(away.careerId), 10, true);

            Assert.IsTrue(result.IsValid, string.Join(" ", result.Errors));
            Assert.AreEqual(10, result.Data.oversPerInnings);
            Assert.AreEqual(home.franchise.franchiseId, result.Data.firstBattingTeamId);
            Assert.AreEqual(away.franchise.franchiseId, result.Data.secondBattingTeamId);
            Assert.AreEqual(11, result.Data.firstBattingXI.Count);
            Assert.AreEqual(11, result.Data.secondBattingXI.Count);
            Assert.AreEqual(saves.LoadCareer(home.careerId).playingXI.openingStrikerId, result.Data.openingStrikerId);
            Assert.AreEqual(saves.LoadCareer(away.careerId).playingXI.openingBowlerId, result.Data.openingBowlerId);
        }


        [Test]
        public void SupportsOpponentBattingFirstAndUsesHomeOpeningBowler()
        {
            CareerSave home = CreateCareer("Home", "HOM");
            CareerSave away = CreateCareer("Away", "AWY");
            RegisterValidXI(home);
            RegisterValidXI(away);

            MatchBootstrapResult result = MatchBootstrapService.Create(
                saves.LoadCareer(home.careerId), saves.LoadCareer(away.careerId), 5, false);

            Assert.IsTrue(result.IsValid, string.Join(" ", result.Errors));
            Assert.AreEqual(away.franchise.franchiseId, result.Data.firstBattingTeamId);
            Assert.AreEqual(home.franchise.franchiseId, result.Data.secondBattingTeamId);
            Assert.AreEqual(saves.LoadCareer(away.careerId).playingXI.openingStrikerId, result.Data.openingStrikerId);
            Assert.AreEqual(saves.LoadCareer(home.careerId).playingXI.openingBowlerId, result.Data.openingBowlerId);
        }

        [Test]
        public void RejectsOpponentWithoutValidatedPlayingXI()
        {
            CareerSave home = CreateCareer("Home", "HOM");
            CareerSave away = CreateCareer("Away", "AWY");
            RegisterValidXI(home);

            MatchBootstrapResult result = MatchBootstrapService.Create(
                saves.LoadCareer(home.careerId), saves.LoadCareer(away.careerId), 20, true);

            Assert.IsFalse(result.IsValid);
            Assert.IsNull(result.Data);
            Assert.IsTrue(result.Errors.Exists(x => x.Contains("Opponent Playing XI")));
        }

        [Test]
        public void RejectsSameFranchiseAndUnsupportedFormat()
        {
            CareerSave home = CreateCareer("Home", "HOM");
            RegisterValidXI(home);
            CareerSave duplicate = saves.CreateCareer("Duplicate career", GameMode.FranchiseAuction,
                "IPL-TEST", home.franchise);
            RegisterValidXI(duplicate);

            MatchBootstrapResult sameTeam = MatchBootstrapService.Create(
                saves.LoadCareer(home.careerId), saves.LoadCareer(duplicate.careerId), 5, true);
            Assert.IsFalse(sameTeam.IsValid);

            CareerSave away = CreateCareer("Away", "AWY");
            RegisterValidXI(away);
            MatchBootstrapResult badFormat = MatchBootstrapService.Create(
                saves.LoadCareer(home.careerId), saves.LoadCareer(away.careerId), 8, true);
            Assert.IsFalse(badFormat.IsValid);
        }

        [Test]
        public void OpponentEligibilityAcceptsOnlyDistinctCareerWithValidSavedXi()
        {
            CareerSave home = CreateCareer("Home", "HOM");
            CareerSave away = CreateCareer("Away", "AWY");
            RegisterValidXI(home);
            RegisterValidXI(away);

            Assert.IsTrue(FrontEndMatchSetupPolicy.IsEligibleOpponent(
                saves.LoadCareer(home.careerId), saves.LoadCareer(away.careerId)));
            Assert.IsFalse(FrontEndMatchSetupPolicy.IsEligibleOpponent(
                saves.LoadCareer(home.careerId), saves.LoadCareer(home.careerId)));
        }

        [Test]
        public void OpponentEligibilityRejectsSameFranchiseAndIncompleteOpponent()
        {
            CareerSave home = CreateCareer("Home", "HOM");
            RegisterValidXI(home);
            CareerSave duplicate = saves.CreateCareer("Second save", GameMode.FranchiseAuction,
                "IPL-TEST", home.franchise);
            RegisterValidXI(duplicate);
            CareerSave incomplete = CreateCareer("Incomplete", "INC");

            Assert.IsFalse(FrontEndMatchSetupPolicy.IsEligibleOpponent(
                saves.LoadCareer(home.careerId), saves.LoadCareer(duplicate.careerId)));
            Assert.IsFalse(FrontEndMatchSetupPolicy.IsEligibleOpponent(
                saves.LoadCareer(home.careerId), saves.LoadCareer(incomplete.careerId)));
        }

        [Test]
        public void OpponentEligibilityRejectsMissingOrMalformedFranchiseIdentity()
        {
            CareerSave home = CreateCareer("Home", "HOM");
            CareerSave away = CreateCareer("Away", "AWY");
            RegisterValidXI(home);
            RegisterValidXI(away);
            away.franchise.branding = null;

            Assert.IsFalse(FrontEndMatchSetupPolicy.IsEligibleOpponent(home, away));
            Assert.IsFalse(FrontEndMatchSetupPolicy.IsEligibleOpponent(home, null));
            Assert.IsFalse(FrontEndMatchSetupPolicy.IsEligibleOpponent(null, away));
        }

        private CareerSave CreateCareer(string careerName, string shortName)
        {
            var branding = new FranchiseBranding
            {
                franchiseName = careerName + " Franchise",
                shortName = shortName,
                city = "Udaipur",
                homeGroundId = "ground-" + shortName,
                homeGroundName = "Home Ground"
            };
            FranchiseRecord franchise = FranchiseService.CreateFranchise(
                branding, 1000000000L, 800000000L, 100000000L);
            return saves.CreateCareer(careerName, GameMode.FranchiseAuction, "IPL-TEST", franchise);
        }

        private void RegisterValidXI(CareerSave career)
        {
            PlayerRecord[] players = new PlayerRecord[11];
            for (int i = 0; i < players.Length; i++)
            {
                PlayerRole role = i == 0 ? PlayerRole.WicketKeeperBatter :
                    (i >= 8 ? PlayerRole.Bowler : PlayerRole.Batter);
                players[i] = PlayerRecord.Create(career.careerName + " Player " + i,
                    "IND", "India", 24, role);
                players[i].contract = PlayerContract.Create(career.franchise.franchiseId, 1000000, 1);
                Assert.IsTrue(squads.RegisterPlayer(career.careerId, players[i]).Success);
            }
            var selection = new PlayingXISelection();
            foreach (PlayerRecord player in players) selection.playerIds.Add(player.playerId);
            selection.captainId = players[1].playerId;
            selection.wicketKeeperId = players[0].playerId;
            selection.openingStrikerId = players[1].playerId;
            selection.openingNonStrikerId = players[2].playerId;
            selection.openingBowlerId = players[8].playerId;
            PlayingXIValidationResult validation = xiService.Save(career.careerId, selection);
            Assert.IsTrue(validation.IsValid, string.Join(" ", validation.Errors));
        }
    }
}