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

        [Test]
        public void OpenLotCommitmentsPreventPurseOverbooking()
        {
            FranchiseRecord a = Team("A", 1000000L);
            FranchiseRecord b = Team("B", 1000000L);
            var room = new AuctionRoomService(new[] { a, b }, new Dictionary<string, List<PlayerRecord>>());
            AuctionLot first = room.OpenLot("PURSE-1",
                PlayerRecord.Create("First committed player", "IND", "India", 24, PlayerRole.Batter), 500000L);
            AuctionLot second = room.OpenLot("PURSE-2",
                PlayerRecord.Create("Second committed player", "IND", "India", 25, PlayerRole.Batter), 500000L);

            Assert.IsTrue(room.PlaceHumanBid(first, "A", 700000L).accepted);
            AuctionBidResult overCommit = room.PlaceHumanBid(second, "A", 500000L);

            Assert.IsFalse(overCommit.accepted);
            StringAssert.Contains("purse", overCommit.error);
            Assert.AreEqual(0L, second.currentBid);
        }

        [Test]
        public void OpenLotCommitmentsPreventSquadCapacityOverbooking()
        {
            FranchiseRecord a = Team("A", 10000000L);
            FranchiseRecord b = Team("B", 10000000L);
            var existingSquad = new List<PlayerRecord>();
            for (int i = 0; i < AuctionRoomService.MaximumSquadSize - 1; i++)
                existingSquad.Add(PlayerRecord.Create("Existing player " + i, "IND", "India", 24, PlayerRole.Batter));
            var squads = new Dictionary<string, List<PlayerRecord>> { { "A", existingSquad } };
            var room = new AuctionRoomService(new[] { a, b }, squads);
            AuctionLot first = room.OpenLot("SQUAD-1",
                PlayerRecord.Create("First squad commitment", "IND", "India", 24, PlayerRole.Batter), 500000L);
            AuctionLot second = room.OpenLot("SQUAD-2",
                PlayerRecord.Create("Second squad commitment", "IND", "India", 25, PlayerRole.Batter), 500000L);

            Assert.IsTrue(room.PlaceHumanBid(first, "A", 500000L).accepted);
            AuctionBidResult overCommit = room.PlaceHumanBid(second, "A", 500000L);

            Assert.IsFalse(overCommit.accepted);
            StringAssert.Contains("squad", overCommit.error);
            Assert.AreEqual(0L, second.currentBid);
        }

        [Test]
        public void BidIncrementDoesNotOverflowAtLongMaximum()
        {
            AuctionRoomService room = new AuctionRoomService(
                new[] { Team("A", long.MaxValue), Team("B", long.MaxValue) },
                new Dictionary<string, List<PlayerRecord>>());
            AuctionLot lot = room.OpenLot("MAX-BID",
                PlayerRecord.Create("Maximum bid player", "IND", "India", 25, PlayerRole.Batter), long.MaxValue);

            AuctionBidResult first = room.PlaceHumanBid(lot, "A", long.MaxValue);
            Assert.IsTrue(first.accepted);
            Assert.AreEqual(long.MaxValue, first.nextMinimumBid);

            AuctionBidResult second = room.PlaceHumanBid(lot, "B", long.MaxValue);
            Assert.IsFalse(second.accepted);
            StringAssert.Contains("maximum", second.error);
        }

        [Test]
        public void AiBiddingSkipsLotWhenPurseIsReservedByAnotherOpenLot()
        {
            FranchiseRecord human = Team("HUMAN", 10000000L);
            FranchiseRecord ai = Team("AI", 1000000L);
            var room = new AuctionRoomService(new[] { human, ai },
                new Dictionary<string, List<PlayerRecord>>());
            AuctionLot committed = room.OpenLot("AI-COMMITTED",
                PlayerRecord.Create("Committed player", "IND", "India", 24, PlayerRole.Batter), 1000000L);
            AuctionLot next = room.OpenLot("AI-NEXT",
                PlayerRecord.Create("Next player", "IND", "India", 25, PlayerRole.Bowler), 500000L);

            Assert.IsTrue(room.PlaceHumanBid(committed, ai.franchiseId, 1000000L).accepted);
            IReadOnlyList<AuctionBidResult> results = room.RunAiBidding(next, human.franchiseId);

            Assert.AreEqual(0, results.Count);
            Assert.AreEqual(0L, next.currentBid);
            Assert.AreEqual(0L, room.GetAvailablePurseForBid(ai.franchiseId, next.lotId));
        }

        [Test]
        public void OverseasLimitRequiresAssociatePlayerInSquad()
        {
            FranchiseRecord a = Team("A", 10000000L);
            FranchiseRecord b = Team("B", 10000000L);
            var existingSquad = new List<PlayerRecord>();
            for (int i = 0; i < AuctionRoomService.MaximumOverseasPlayers - 1; i++)
                existingSquad.Add(PlayerRecord.Create("Overseas " + i, "AUS", "Australia", 24, PlayerRole.Batter));
            var squads = new Dictionary<string, List<PlayerRecord>> { { "A", existingSquad } };
            var room = new AuctionRoomService(new[] { a, b }, squads);
            AuctionLot fullMemberLot = room.OpenLot("OVERSEAS-FULL",
                PlayerRecord.Create("Full member player", "ENG", "England", 25, PlayerRole.Batter), 500000L);

            AuctionBidResult rejected = room.PlaceHumanBid(fullMemberLot, "A", 500000L);
            Assert.IsFalse(rejected.accepted);
            StringAssert.Contains("overseas", rejected.error);
        }

        [Test]
        public void AssociatePlayerCanFillReservedOverseasSlot()
        {
            FranchiseRecord a = Team("A", 10000000L);
            FranchiseRecord b = Team("B", 10000000L);
            var existingSquad = new List<PlayerRecord>();
            for (int i = 0; i < AuctionRoomService.MaximumOverseasPlayers - 1; i++)
                existingSquad.Add(PlayerRecord.Create("Overseas " + i, "AUS", "Australia", 24, PlayerRole.Batter));
            var squads = new Dictionary<string, List<PlayerRecord>> { { "A", existingSquad } };
            var room = new AuctionRoomService(new[] { a, b }, squads);
            AuctionLot associateLot = room.OpenLot("OVERSEAS-ASSOCIATE",
                PlayerRecord.Create("Associate player", "IRL", "Ireland", 25, PlayerRole.Batter), 500000L);

            AuctionBidResult accepted = room.PlaceHumanBid(associateLot, "A", 500000L);
            Assert.IsTrue(accepted.accepted, accepted.error);
        }

        [Test]
        public void PresentationQueriesReturnCommittedPurseAndSafeNextBid()
        {
            AuctionRoomService room = Room();
            AuctionLot first = room.OpenLot("UI-1",
                PlayerRecord.Create("UI first player", "IND", "India", 24, PlayerRole.Batter), 500000L);
            AuctionLot second = room.OpenLot("UI-2",
                PlayerRecord.Create("UI second player", "IND", "India", 25, PlayerRole.Bowler), 500000L);

            Assert.AreEqual("A", room.GetFranchise("A").franchiseId);
            Assert.AreEqual(10000000L, room.GetAvailablePurseForBid("A", first.lotId));
            Assert.IsTrue(room.PlaceHumanBid(first, "A", 7000000L).accepted);
            Assert.AreEqual(3000000L, room.GetAvailablePurseForBid("A", second.lotId));
            Assert.AreEqual(500000L, room.GetNextMinimumBidForLot(second.lotId));
            Assert.AreEqual(7500000L, room.GetNextMinimumBidForLot(first.lotId));
        }

        [Test]
        public void ExistingSquadsRejectDuplicatePlayerIdsAcrossFranchises()
        {
            PlayerRecord shared = PlayerRecord.Create("Shared player", "IND", "India", 24, PlayerRole.Batter);
            var squads = new Dictionary<string, List<PlayerRecord>>
            {
                { "A", new List<PlayerRecord> { shared } },
                { "B", new List<PlayerRecord> { PlayerRecord.Create("Other", "IND", "India", 25, PlayerRole.Bowler), shared } }
            };

            Assert.Throws<System.ArgumentException>(() =>
                new AuctionRoomService(new[] { Team("A", 1000000L), Team("B", 1000000L) }, squads));
        }

        [Test]
        public void ExistingSquadsRejectDuplicateIdsWithinOneFranchise()
        {
            PlayerRecord first = PlayerRecord.Create("First record", "IND", "India", 24, PlayerRole.Batter);
            PlayerRecord duplicate = PlayerRecord.Create("Second record", "IND", "India", 25, PlayerRole.Bowler);
            duplicate.playerId = first.playerId;
            var squads = new Dictionary<string, List<PlayerRecord>>
            {
                { "A", new List<PlayerRecord> { first, duplicate } }
            };

            Assert.Throws<System.ArgumentException>(() =>
                new AuctionRoomService(new[] { Team("A", 1000000L), Team("B", 1000000L) }, squads));
        }

        [Test]
        public void ExistingSquadsRejectActiveContractOwnedByAnotherFranchise()
        {
            PlayerRecord player = PlayerRecord.Create("Wrong franchise player", "IND", "India", 24, PlayerRole.Batter);
            player.contract = IPLLegends.Players.PlayerContract.Create("B", 1000L, 1);
            var squads = new Dictionary<string, List<PlayerRecord>>
            {
                { "A", new List<PlayerRecord> { player } }
            };

            Assert.Throws<System.ArgumentException>(() =>
                new AuctionRoomService(new[] { Team("A", 1000000L), Team("B", 1000000L) }, squads));
        }

        [Test]
        public void ExistingSquadsRejectNullOrMissingPlayerIdentity()
        {
            var nullEntry = new Dictionary<string, List<PlayerRecord>>
            {
                { "A", new List<PlayerRecord> { null } }
            };
            var missingId = PlayerRecord.Create("No identity", "IND", "India", 24, PlayerRole.Batter);
            missingId.playerId = "";
            var emptyId = new Dictionary<string, List<PlayerRecord>>
            {
                { "A", new List<PlayerRecord> { missingId } }
            };

            Assert.Throws<System.ArgumentException>(() =>
                new AuctionRoomService(new[] { Team("A", 1000000L), Team("B", 1000000L) }, nullEntry));
            Assert.Throws<System.ArgumentException>(() =>
                new AuctionRoomService(new[] { Team("A", 1000000L), Team("B", 1000000L) }, emptyId));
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