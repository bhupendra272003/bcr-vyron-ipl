using System.IO;
using System;
using NUnit.Framework;
using IPLLegends.Application;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class PlayerTradeWindowServiceTests
    {
        private CareerSave buyer;
        private CareerSave seller;
        private PlayerRecord reserve;

        [SetUp]
        public void SetUp()
        {
            buyer = CreateCareer("BUY", "Buyer");
            seller = CreateCareer("SELL", "Seller");
            for (int i = 0; i < 17; i++) AddPlayer(seller, "IND", "India");
            reserve = AddPlayer(seller, "NEP", "Nepal");
            for (int i = 0; i < 18; i++) AddPlayer(buyer, i < 14 ? "IND" : "USA", i < 14 ? "India" : "United States");
            seller.playingXI = new PlayingXISelection();
            for (int i = 0; i < 11; i++) seller.playingXI.playerIds.Add(seller.squad[i].playerId);
            buyer.franchise.finance.playerPurse = 50000000;
            seller.franchise.finance.playerPurse = 10000000;
        }

        [Test]
        public void TradesAssociateNationReserveAndMovesPurseAndContract()
        {
            string error;
            Assert.IsTrue(PlayerTradeWindowService.TryTrade(buyer, seller, reserve.playerId, 2500000, true, out error), error);
            Assert.IsFalse(seller.squad.Exists(p => p.playerId == reserve.playerId));
            Assert.IsTrue(buyer.squad.Exists(p => p.playerId == reserve.playerId));
            Assert.AreEqual(buyer.franchise.franchiseId, reserve.contract.franchiseId);
            Assert.AreEqual(47500000, buyer.franchise.finance.playerPurse);
            Assert.AreEqual(12500000, seller.franchise.finance.playerPurse);
            Assert.AreEqual(19, buyer.squad.Count);
            Assert.AreEqual(18, seller.squad.Count);
            Assert.AreEqual("NEP", reserve.countryCode);
        }

        [Test]
        public void RejectsTradeWhenWindowClosedOrPlayerIsInPlayingXiWithoutMutation()
        {
            string error;
            Assert.IsFalse(PlayerTradeWindowService.TryTrade(buyer, seller, reserve.playerId, 1000000, false, out error));
            Assert.IsTrue(seller.squad.Exists(p => p.playerId == reserve.playerId));
            seller.playingXI.playerIds.Add(reserve.playerId);
            Assert.IsFalse(PlayerTradeWindowService.TryTrade(buyer, seller, reserve.playerId, 1000000, true, out error));
            Assert.AreEqual(seller.franchise.franchiseId, reserve.contract.franchiseId);
        }

        [Test]
        public void RejectsDifferentSeasonAndInsufficientPurse()
        {
            string error;
            buyer.seasonId = "OTHER";
            Assert.IsFalse(PlayerTradeWindowService.TryTrade(buyer, seller, reserve.playerId, 1000000, true, out error));
            buyer.seasonId = seller.seasonId;
            buyer.franchise.finance.playerPurse = 10;
            Assert.IsFalse(PlayerTradeWindowService.TryTrade(buyer, seller, reserve.playerId, 1000000, true, out error));
        }


        [Test]
        public void GrantsBonusWhenSquadReachesTwentyFiveAfterWindowWasOpened()
        {
            Assert.AreEqual(0L, PlayerTradeWindowService.PrepareTradeWindow(buyer));
            for (int i = 0; i < 7; i++)
                AddPlayer(buyer, i < 4 ? "IND" : "AUS", i < 4 ? "India" : "Australia");
            Assert.AreEqual(20000000L, PlayerTradeWindowService.PrepareTradeWindow(buyer));
            buyer.franchise.finance.tradeWindowBonusRemaining = 0L;
            Assert.AreEqual(0L, PlayerTradeWindowService.PrepareTradeWindow(buyer),
                "A spent allowance must not be granted again in the same season.");
            buyer.seasonId = "DIRECT-NEXT-SEASON";
            Assert.AreEqual(20000000L, PlayerTradeWindowService.PrepareTradeWindow(buyer),
                "A new season gets a fresh allowance when the squad has 25 players.");
        }

        private static CareerSave CreateCareer(string id, string name)
        {
            var branding = new FranchiseBranding { franchiseName = name, shortName = id, city = "Udaipur",
                homeGroundId = id + "-ground", homeGroundName = "Ground", homeGroundCity = "Udaipur" };
            var franchise = FranchiseService.CreateFranchise(branding, 1000000000L, 800000000L, 100000000L);
            CareerSave career = CareerSave.Create(name, GameMode.DirectTournament, "DIRECT-TEST-2026", franchise);
            return career;
        }

        [Test]
        public void AllowsIndianForForeignReserveTradeButNeverAboveEightForeignPlayers()
        {
            string error;
            PlayerRecord indianReserve = buyer.squad[13];
            Assert.IsTrue(PlayerTradeWindowService.TryTrade(seller, buyer, indianReserve.playerId, 1000000, true, out error), error);
            Assert.AreEqual(18, seller.squad.Count);
            Assert.AreEqual(19, buyer.squad.Count);
            Assert.IsTrue(SquadCompositionPolicy.ValidateComplete(seller.squad).IsValid);
            Assert.IsTrue(SquadCompositionPolicy.ValidateComplete(buyer.squad).IsValid);
            Assert.AreEqual(seller.franchise.franchiseId, indianReserve.contract.franchiseId);
        }

        private static PlayerRecord AddPlayer(CareerSave career, string code, string country)
        {
            PlayerRecord player = PlayerRecord.Create("Fictional " + career.squad.Count, code, country, 24, PlayerRole.Batter);
            player.contract = PlayerContract.Create(career.franchise.franchiseId, 1000000, 1);
            career.squad.Add(player);
            return player;
        }
    }
}