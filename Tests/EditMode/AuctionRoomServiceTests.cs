using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Application;
using IPLLegends.Franchise;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class AuctionRoomServiceTests
    {
        [Test]
        public void HumanBidAndAiBidAdvanceLotAndWinnerReceivesContract()
        {
            FranchiseRecord human = Team("HUMAN", 80000000L);
            FranchiseRecord ai = Team("AI", 80000000L);
            var room = new AuctionRoomService(new[] { human, ai },
                new Dictionary<string, List<PlayerRecord>>());
            PlayerRecord player = PlayerRecord.Create("Test batter", "IND", "India", 24, PlayerRole.Batter);
            player.attributes.batting = 90;
            AuctionLot lot = room.OpenLot("LOT-001", player, 2000000L);

            AuctionBidResult first = room.PlaceHumanBid(lot, human.franchiseId, 2000000L);
            Assert.IsTrue(first.accepted);
            Assert.AreEqual(human.franchiseId, lot.highestBidderFranchiseId);

            IReadOnlyList<AuctionBidResult> aiBids = room.RunAiBidding(lot, human.franchiseId);
            Assert.AreEqual(1, aiBids.Count);
            Assert.IsTrue(aiBids[0].accepted);
            Assert.AreEqual(ai.franchiseId, lot.highestBidderFranchiseId);

            string error;
            Assert.IsTrue(room.CloseLot(lot, 2, out error), error);
            Assert.AreEqual(AuctionLotStatus.Sold, lot.status);
            Assert.IsTrue(player.contract.IsActive);
            Assert.AreEqual(ai.franchiseId, player.contract.franchiseId);
            Assert.AreEqual(80000000L - lot.currentBid, ai.finance.playerPurse);
        }

        [Test]
        public void AuctionRejectsBlockedNationalityAndOverPurseBid()
        {
            FranchiseRecord a = Team("A", 1000000L);
            FranchiseRecord b = Team("B", 1000000L);
            var room = new AuctionRoomService(new[] { a, b }, new Dictionary<string, List<PlayerRecord>>());
            PlayerRecord blocked = PlayerRecord.Create("Blocked player", "PAK", "Pakistan", 25, PlayerRole.Bowler);
            Assert.Throws<System.InvalidOperationException>(() => room.OpenLot("BAD", blocked, 100000L));

            PlayerRecord eligible = PlayerRecord.Create("Eligible player", "IND", "India", 25, PlayerRole.Batter);
            AuctionLot lot = room.OpenLot("GOOD", eligible, 500000L);
            AuctionBidResult result = room.PlaceHumanBid(lot, a.franchiseId, 1500000L);
            Assert.IsFalse(result.accepted);
            StringAssert.Contains("purse", result.error);
            Assert.AreEqual(0L, lot.currentBid);
        }

        [Test]
        public void SamePlayerCannotBeListedInTwoOpenLots()
        {
            AuctionRoomService room = Room();
            PlayerRecord player = PlayerRecord.Create("Duplicate lot player", "IND", "India", 25, PlayerRole.Batter);

            room.OpenLot("LOT-A", player, 500000L);

            Assert.Throws<System.InvalidOperationException>(() => room.OpenLot("LOT-B", player, 500000L));
        }

        [Test]
        public void UnsoldLotReleasesPlayerReservationForRelisting()
        {
            AuctionRoomService room = Room();
            PlayerRecord player = PlayerRecord.Create("Relist player", "IND", "India", 25, PlayerRole.Batter);
            AuctionLot first = room.OpenLot("LOT-A", player, 500000L);

            string error;
            Assert.IsTrue(room.CloseLot(first, 2, out error), error);
            Assert.AreEqual(AuctionLotStatus.Unsold, first.status);

            AuctionLot second = room.OpenLot("LOT-B", player, 500000L);
            Assert.AreEqual(AuctionLotStatus.Open, second.status);
        }

        [Test]
        public void SoldPlayerCannotBeRelistedAndLotCannotBeClosedTwice()
        {
            AuctionRoomService room = Room();
            PlayerRecord player = PlayerRecord.Create("Sold player", "IND", "India", 25, PlayerRole.Batter);
            AuctionLot lot = room.OpenLot("LOT-A", player, 500000L);
            Assert.IsTrue(room.PlaceHumanBid(lot, "A", 500000L).accepted);

            string error;
            Assert.IsTrue(room.CloseLot(lot, 2, out error), error);
            Assert.AreEqual(AuctionLotStatus.Sold, lot.status);
            Assert.Throws<System.InvalidOperationException>(() => room.CloseLot(lot, 2, out error));
            Assert.Throws<System.InvalidOperationException>(() => room.OpenLot("LOT-B", player, 500000L));
        }

        [Test]
        public void AuctionRoomRejectsDuplicateFranchiseIds()
        {
            FranchiseRecord duplicateA = Team("DUP", 1000000L);
            FranchiseRecord duplicateB = Team("DUP", 1000000L);

            Assert.Throws<System.ArgumentException>(() => new AuctionRoomService(
                new[] { duplicateA, duplicateB }, new Dictionary<string, List<PlayerRecord>>()));
        }

        private static AuctionRoomService Room()
        {
            FranchiseRecord a = Team("A", 10000000L);
            FranchiseRecord b = Team("B", 10000000L);
            return new AuctionRoomService(new[] { a, b }, new Dictionary<string, List<PlayerRecord>>());
        }

        private static FranchiseRecord Team(string id, long purse)
        {
            return new FranchiseRecord
            {
                franchiseId = id,
                finance = FranchiseFinance.Create(purse, purse, 0L)
            };
        }
    }
}