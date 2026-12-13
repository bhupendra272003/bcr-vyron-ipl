using System;
using System.IO;
using NUnit.Framework;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
namespace IPLLegends.Tests
{
    public sealed class CareerSquadServiceTests
    {
        private string directory; private CareerSave career; private CareerSaveService saves; private CareerSquadService squads;
        [SetUp] public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "IPL_SQUAD_TEST_" + Guid.NewGuid().ToString("N"));
            saves = new CareerSaveService(directory);
            var branding = new FranchiseBranding { franchiseName = "Udaipur Royals", shortName = "UDR", city = "Udaipur", homeGroundId = "udaipur-ground", homeGroundName = "Udaipur Ground" };
            FranchiseRecord franchise = FranchiseService.CreateFranchise(branding, 1000000, 700000, 100000);
            career = saves.CreateCareer("Squad Test", GameMode.FranchiseAuction, "IPL-TEST", franchise);
            squads = new CareerSquadService(saves);
        }
        [TearDown] public void TearDown() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        [Test] public void RegistersAndPersistsOnlyPlayersContractedToCareerFranchise()
        {
            PlayerRecord player = ContractedPlayer("Aarav", "IND", PlayerRole.Batter);
            Assert.IsTrue(squads.RegisterPlayer(career.careerId, player).Success);
            Assert.AreEqual(1, squads.GetSquad(career.careerId).Count);
            Assert.AreEqual(player.playerId, saves.LoadCareer(career.careerId).squad[0].playerId);
            Assert.AreEqual(5, saves.LoadCareer(career.careerId).schemaVersion);
        }
        [Test] public void RejectsPlayerWithoutMatchingActiveFranchiseContract()
        {
            PlayerRecord player = PlayerRecord.Create("Unsigned", "IND", "India", 24, PlayerRole.Batter);
            player.contract = PlayerContract.Create("another-franchise", 1000, 1);
            Assert.IsFalse(squads.RegisterPlayer(career.careerId, player).Success);
            Assert.AreEqual(0, squads.GetSquad(career.careerId).Count);
        }
        [Test] public void RejectsDuplicateIdsAndOverseasLimitWithoutSavingPartialChanges()
        {
            PlayerRecord first = ContractedPlayer("First", "IND", PlayerRole.Batter);
            Assert.IsTrue(squads.RegisterPlayer(career.careerId, first).Success);
            PlayerRecord duplicate = ContractedPlayer("Duplicate", "IND", PlayerRole.Bowler); duplicate.playerId = first.playerId;
            Assert.IsFalse(squads.RegisterPlayer(career.careerId, duplicate).Success);
            var limited = new CareerSquadService(saves, 25, 1);
            Assert.IsTrue(limited.RegisterPlayer(career.careerId, ContractedPlayer("Associate", "NEP", PlayerRole.Bowler)).Success);
            Assert.IsFalse(limited.RegisterPlayer(career.careerId, ContractedPlayer("Overseas Two", "ENG", PlayerRole.AllRounder)).Success);
            Assert.AreEqual(2, squads.GetSquad(career.careerId).Count);
        }
        [Test] public void ReservesEighthOverseasSlotForAssociateUntilAssociateIsSelected()
        {
            for (int i = 0; i < 7; i++)
                Assert.IsTrue(squads.RegisterPlayer(career.careerId, ContractedPlayer("Overseas " + i, "AUS", PlayerRole.Bowler)).Success);
            Assert.IsFalse(squads.RegisterPlayer(career.careerId, ContractedPlayer("Eighth non-Associate", "ENG", PlayerRole.Batter)).Success);
            Assert.IsTrue(squads.RegisterPlayer(career.careerId, ContractedPlayer("Associate slot", "NEP", PlayerRole.AllRounder)).Success);
            Assert.AreEqual(8, PlayerRegistrationValidator.Validate(squads.GetSquad(career.careerId), 25, 8).OverseasCount);
        }
        [Test] public void AssociateCanBeSelectedEarlierAndThenAllRemainingOverseasSlotsRemainAvailable()
        {
            Assert.IsTrue(squads.RegisterPlayer(career.careerId, ContractedPlayer("Associate", "NEP", PlayerRole.AllRounder)).Success);
            for (int i = 0; i < 7; i++)
                Assert.IsTrue(squads.RegisterPlayer(career.careerId, ContractedPlayer("Overseas " + i, "AUS", PlayerRole.Bowler)).Success);
            Assert.AreEqual(8, PlayerRegistrationValidator.Validate(squads.GetSquad(career.careerId), 25, 8).OverseasCount);
        }
        [Test] public void ReleaseRemovesPlayerFromActiveSquad()
        {
            PlayerRecord player = ContractedPlayer("Release Me", "IND", PlayerRole.Batter);
            Assert.IsTrue(squads.RegisterPlayer(career.careerId, player).Success);
            Assert.IsTrue(squads.ReleasePlayer(career.careerId, player.playerId));
            Assert.IsFalse(squads.ReleasePlayer(career.careerId, player.playerId));
            Assert.AreEqual(0, squads.GetSquad(career.careerId).Count);
        }
        [Test] public void ReleasingSelectedPlayerClearsSavedPlayingXI()
        {
            var xiService = new PlayingXISelectionService(saves); PlayerRecord[] players = new PlayerRecord[11];
            for (int i = 0; i < players.Length; i++)
            {
                PlayerRole role = i == 0 ? PlayerRole.WicketKeeperBatter : (i >= 8 ? PlayerRole.Bowler : PlayerRole.Batter);
                players[i] = ContractedPlayer("XI Player " + i, "IND", role);
                Assert.IsTrue(squads.RegisterPlayer(career.careerId, players[i]).Success);
            }
            var selection = new PlayingXISelection(); foreach (PlayerRecord player in players) selection.playerIds.Add(player.playerId);
            selection.captainId = players[1].playerId; selection.wicketKeeperId = players[0].playerId;
            selection.openingStrikerId = players[1].playerId; selection.openingNonStrikerId = players[2].playerId;
            selection.openingBowlerId = players[8].playerId;
            Assert.IsTrue(xiService.Save(career.careerId, selection).IsValid);
            Assert.IsTrue(squads.ReleasePlayer(career.careerId, players[0].playerId));
            Assert.IsNull(xiService.Load(career.careerId)); Assert.AreEqual(10, squads.GetSquad(career.careerId).Count);
        }
        private PlayerRecord ContractedPlayer(string name, string country, PlayerRole role)
        {
            PlayerRecord player = PlayerRecord.Create(name, country, country == "IND" ? "India" : country, 24, role);
            player.contract = PlayerContract.Create(career.franchise.franchiseId, 1000, 1); return player;
        }
    }
}