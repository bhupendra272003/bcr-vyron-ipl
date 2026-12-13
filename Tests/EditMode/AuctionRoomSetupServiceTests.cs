using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using IPLLegends.Application;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class AuctionRoomSetupServiceTests
    {
        [Test]
        public void FreshRoomContainsOwnerAndConfiguredAiOpponentWithIndependentPurses()
        {
            CareerSave career = OwnerCareer();
            var opponents = new List<FranchiseBranding>
            {
                Branding("Rival XI", "RIVAL", "Rival City")
            };

            AuctionRoomService room = AuctionRoomSetupService.CreateRoom(career, opponents);

            Assert.AreEqual(2, room.GetFranchises().Count);
            Assert.AreSame(career.franchise, room.GetFranchise(career.franchise.franchiseId));
            FranchiseRecord ai = room.GetFranchises().First(team => team.franchiseId != career.franchise.franchiseId);
            Assert.IsNotNull(ai);
            Assert.AreEqual("Rival XI", ai.branding.franchiseName);
            Assert.AreEqual(800000000L, ai.finance.playerPurse);
            Assert.AreEqual(800000000L, career.franchise.finance.playerPurse);
            Assert.AreEqual(0, room.GetSquad(ai.franchiseId).Count);
        }

        [Test]
        public void FreshRoomPreservesOwnersExistingSquad()
        {
            CareerSave career = OwnerCareer();
            PlayerRecord contracted = PlayerRecord.Create("Existing contracted player", "IND", "India", 24, PlayerRole.Batter);
            contracted.contract = PlayerContract.Create(career.franchise.franchiseId, 1000000L, 1);
            career.squad.Add(contracted);

            AuctionRoomService room = AuctionRoomSetupService.CreateRoom(career,
                new[] { Branding("Rival XI", "RIVAL", "Rival City") });

            Assert.AreEqual(1, room.GetSquad(career.franchise.franchiseId).Count);
            Assert.AreEqual(contracted.playerId, room.GetSquad(career.franchise.franchiseId)[0].playerId);
        }

        [Test]
        public void FreshRoomRequiresAtLeastOneAiOpponent()
        {
            Assert.Throws<ArgumentException>(() =>
                AuctionRoomSetupService.CreateRoom(OwnerCareer(), new List<FranchiseBranding>()));
        }

        [Test]
        public void FreshRoomRejectsDirectTournamentCareer()
        {
            CareerSave career = OwnerCareer();
            career.gameMode = GameMode.DirectTournament;

            Assert.Throws<InvalidOperationException>(() =>
                AuctionRoomSetupService.CreateRoom(career,
                    new[] { Branding("Rival XI", "RIVAL", "Rival City") }));
        }

        [Test]
        public void FreshRoomRejectsInvalidOpponentBranding()
        {
            FranchiseBranding invalid = Branding("", "RIVAL", "Rival City");

            Assert.Throws<ArgumentException>(() =>
                AuctionRoomSetupService.CreateRoom(OwnerCareer(), new[] { invalid }));
        }

        [Test]
        public void FreshRoomRejectsDuplicateOpponentIdentity()
        {
            Assert.Throws<ArgumentException>(() =>
                AuctionRoomSetupService.CreateRoom(OwnerCareer(),
                    new[] { Branding("Rival XI", "HOME", "Rival City") }));
        }

        [Test]
        public void FreshRoomRejectsExhaustedOwnerPurse()
        {
            CareerSave career = OwnerCareer();
            career.franchise.finance.playerPurse = 0L;

            Assert.Throws<InvalidOperationException>(() =>
                AuctionRoomSetupService.CreateRoom(career,
                    new[] { Branding("Rival XI", "RIVAL", "Rival City") }));
        }

        [Test]
        public void FreshRoomSupportsTenFranchisesButRejectsEleven()
        {
            var nineOpponents = new List<FranchiseBranding>();
            for (int i = 1; i <= AuctionRoomSetupService.MaximumFranchises - 1; i++)
                nineOpponents.Add(Branding("Rival " + i, "R" + i.ToString("00"), "City " + i));

            AuctionRoomService room = AuctionRoomSetupService.CreateRoom(OwnerCareer(), nineOpponents);
            Assert.AreEqual(AuctionRoomSetupService.MaximumFranchises, room.GetFranchises().Count);

            nineOpponents.Add(Branding("Rival 10", "R10", "City 10"));
            Assert.Throws<ArgumentException>(() =>
                AuctionRoomSetupService.CreateRoom(OwnerCareer(), nineOpponents));
        }

        private static CareerSave OwnerCareer()
        {
            FranchiseRecord franchise = FranchiseService.CreateFranchise(
                Branding("Home Franchise", "HOME", "Home City"),
                1000000000L, 800000000L, 100000000L,
                FranchiseAcquisitionType.Created);
            return CareerSave.Create("Auction test career", GameMode.FranchiseAuction, "TEST-SEASON", franchise);
        }

        private static FranchiseBranding Branding(string name, string shortName, string city)
        {
            return new FranchiseBranding
            {
                franchiseName = name,
                shortName = shortName,
                city = city,
                homeGroundId = "test-ground-" + shortName,
                homeGroundName = "Test Ground " + shortName,
                homeGroundCity = city
            };
        }
    }
}