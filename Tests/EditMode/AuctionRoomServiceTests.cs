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