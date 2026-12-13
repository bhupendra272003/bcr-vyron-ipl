using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using IPLLegends.Application;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class AuctionCareerPersistenceTests
    {
        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "IPL_LEGENDS_AUCTION_SAVE_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void CareerSaveRestoresOrderedBidsAcrossLotsAndKeepsOwnerPurseSynchronized()
        {
            var saves = new CareerSaveService(directory);
            CareerSave career = saves.CreateCareer("Auction Resume", GameMode.FranchiseAuction, "IPL-2026",
                CreateFranchise("Owner", "OWN"));
            FranchiseRecord ai = CreateFranchise("AI Franchise", "AIF");
            var room = new AuctionRoomService(new[] { career.franchise, ai },
                new Dictionary<string, List<PlayerRecord>>
                {
                    { career.franchise.franchiseId, new List<PlayerRecord>() },
                    { ai.franchiseId, new List<PlayerRecord>() }
                });

            AuctionLot first = room.OpenLot("LOT-001",
                PlayerRecord.Create("First auction player", "IND", "India", 24, PlayerRole.Batter), 500000L);
            AuctionLot second = room.OpenLot("LOT-002",
                PlayerRecord.Create("Second auction player", "IND", "India", 25, PlayerRole.Bowler), 500000L);

            Assert.IsTrue(room.PlaceHumanBid(first, career.franchise.franchiseId, 500000L).accepted);
            Assert.IsTrue(room.PlaceHumanBid(second, ai.franchiseId, 500000L).accepted);
            Assert.IsTrue(room.PlaceHumanBid(first, ai.franchiseId, 1000000L).accepted);
            Assert.IsTrue(room.PlaceHumanBid(second, career.franchise.franchiseId, 1000000L).accepted);

            var autosave = new AuctionCareerAutosaveBridge(saves, career, room);
            Assert.IsTrue(autosave.TrySaveNow(), autosave.LastSaveError);

            CareerSave loaded = saves.LoadCareer(career.careerId);
            AuctionRoomService restored = AuctionCareerAutosaveBridge.RestoreRoom(loaded);
            Assert.AreEqual(2, loaded.auction.openLots.Count);
            Assert.AreEqual(4, loaded.auction.bidEvents.Count);
            Assert.AreEqual(ai.franchiseId,
                restored.ExportSnapshot().openLots.Find(x => x.lotId == "LOT-001").highestBidderFranchiseId);
            Assert.AreEqual(career.franchise.franchiseId,
                restored.ExportSnapshot().openLots.Find(x => x.lotId == "LOT-002").highestBidderFranchiseId);

            AuctionLot restoredSecond = FindLot(restored, "LOT-002");
            string error;
            Assert.IsTrue(restored.CloseLot(restoredSecond, 2, out error), error);
            var resumedAutosave = new AuctionCareerAutosaveBridge(saves, loaded, restored);
            Assert.IsTrue(resumedAutosave.TrySaveNow(), resumedAutosave.LastSaveError);

            CareerSave afterClose = saves.LoadCareer(career.careerId);
            Assert.AreEqual(799000000L, afterClose.franchise.finance.playerPurse);
            Assert.AreEqual(1, afterClose.squad.Count);
            Assert.AreEqual("Second auction player", afterClose.squad[0].displayName);
            Assert.AreEqual(1, afterClose.auction.openLots.Count);
        }

        [Test]
        public void CareerWithoutAuctionCheckpointReloadsAsNoActiveAuction()
        {
            var saves = new CareerSaveService(directory);
            CareerSave career = saves.CreateCareer("No Auction", GameMode.FranchiseAuction,
                "IPL-2026", CreateFranchise("Owner", "OWN"));

            CareerSave loaded = saves.LoadCareer(career.careerId);

            Assert.IsNotNull(loaded);
            Assert.IsNull(loaded.auction);
        }

        [Test]
        public void CareerSaveRejectsAuctionCheckpointWithUnknownBidLot()
        {
            var saves = new CareerSaveService(directory);
            CareerSave career = saves.CreateCareer("Invalid Auction", GameMode.FranchiseAuction, "IPL-2026",
                CreateFranchise("Owner", "OWN"));
            FranchiseRecord ai = CreateFranchise("AI Franchise", "AIF");
            var room = new AuctionRoomService(new[] { career.franchise, ai },
                new Dictionary<string, List<PlayerRecord>>());
            AuctionLot lot = room.OpenLot("LOT-001",
                PlayerRecord.Create("Checkpoint player", "IND", "India", 24, PlayerRole.Batter), 500000L);
            Assert.IsTrue(room.PlaceHumanBid(lot, career.franchise.franchiseId, 500000L).accepted);
            career.auction = room.ExportSnapshot();
            career.auction.bidEvents[0].lotId = "MISSING-LOT";

            Assert.Throws<InvalidOperationException>(() => saves.SaveCareer(career));
        }

        private static AuctionLot FindLot(AuctionRoomService room, string lotId)
        {
            AuctionLot lot = room.GetOpenLot(lotId);
            Assert.IsNotNull(lot, "Expected open lot was not restored: " + lotId);
            return lot;
        }

        private static FranchiseRecord CreateFranchise(string name, string shortName)
        {
            var branding = new FranchiseBranding
            {
                franchiseName = name, shortName = shortName, city = "Udaipur",
                primaryColor = "#142B52", secondaryColor = "#F5B83D",
                homeGroundId = "udaipur-arena", homeGroundName = "Udaipur Arena"
            };
            return FranchiseService.CreateFranchise(branding, 1000000000L, 800000000L, 100000000L);
        }
    }
}