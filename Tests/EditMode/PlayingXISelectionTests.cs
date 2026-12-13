using System;
using System.IO;
using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
namespace IPLLegends.Tests
{
    public sealed class PlayingXISelectionTests
    {
        private string directory;
        private CareerSave career;
        private CareerSaveService saves;
        private PlayingXISelectionService service;
        private List<PlayerRecord> players;
        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "IPL_XI_" + Guid.NewGuid().ToString("N"));
            saves = new CareerSaveService(directory);
            var branding = new FranchiseBranding { franchiseName="XI Test", shortName="XIT", city="Udaipur", homeGroundId="xi", homeGroundName="XI Ground" };
            var franchise = FranchiseService.CreateFranchise(branding, 10000000, 7000000, 1000000);
            career = saves.CreateCareer("XI Test", GameMode.FranchiseAuction, "TEST", franchise);
            players = new List<PlayerRecord>();
            for (int i=0;i<11;i++)
            {
                PlayerRole role = i==0 ? PlayerRole.WicketKeeperBatter : (i>=6 ? PlayerRole.Bowler : PlayerRole.Batter);
                PlayerRecord p = PlayerRecord.Create("Player "+i, "IND", "India", 24, role);
                p.contract = PlayerContract.Create(franchise.franchiseId, 1000, 1);
                players.Add(p);
            }
            career.squad = players;
            saves.SaveCareer(career);
            career = saves.LoadCareer(career.careerId);
            players = career.squad;
            service = new PlayingXISelectionService(saves);
        }
        [TearDown]
        public void TearDown() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        private PlayingXISelection Valid()
        {
            var s = new PlayingXISelection();
            foreach (PlayerRecord p in players) s.playerIds.Add(p.playerId);
            s.captainId=players[1].playerId; s.wicketKeeperId=players[0].playerId;
            s.openingStrikerId=players[1].playerId; s.openingNonStrikerId=players[2].playerId;
            s.openingBowlerId=players[8].playerId; return s;
        }
        [Test]
        public void PersistsValidXIAndRoleAssignments()
        {
            PlayingXIValidationResult r=service.Save(career.careerId,Valid());
            Assert.IsTrue(r.IsValid,string.Join(" ",r.Errors));
            Assert.AreEqual(11,service.Load(career.careerId).playerIds.Count);
        }
        [Test]
        public void RejectsWrongCountAndDuplicateIds()
        {
            PlayingXISelection s=Valid(); s.playerIds.RemoveAt(10);
            Assert.IsFalse(PlayingXISelectionPolicy.Validate(career,s).IsValid);
            s=Valid(); s.playerIds[10]=s.playerIds[0];
            Assert.IsFalse(PlayingXISelectionPolicy.Validate(career,s).IsValid);
        }
        [Test]
        public void RejectsForeignAndInactivePlayers()
        {
            PlayingXISelection s=Valid(); s.playerIds[10]=Guid.NewGuid().ToString("N");
            Assert.IsFalse(PlayingXISelectionPolicy.Validate(career,s).IsValid);
            s=Valid(); players[10].contract.status=PlayerContractStatus.Released;
            Assert.IsFalse(PlayingXISelectionPolicy.Validate(career,s).IsValid);
        }
        [Test]
        public void EnforcesFourOverseasPlayersMaximum()
        {
            PlayingXISelection s=Valid();
            for(int i=0;i<5;i++){players[i].countryCode="AUS";players[i].countryName="Australia";}
            Assert.IsFalse(PlayingXISelectionPolicy.Validate(career,s).IsValid);
        }

        [Test]
        public void RequiresAtLeastFiveBowlingOptions()
        {
            PlayingXISelection selection = Valid();
            players[10].role = PlayerRole.Batter;
            players[10].attributes.bowling = 50;
            PlayingXIValidationResult result = PlayingXISelectionPolicy.Validate(career, selection);
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.Errors.Exists(e => e.Contains("at least five bowling options")));
        }

        [Test]
        public void PartTimeBowlerCountsWhenStyleAndAbilityAreRecorded()
        {
            PlayingXISelection selection = Valid();
            players[10].role = PlayerRole.Batter;
            players[10].bowlingStyle = BowlingStyle.RightArmMedium;
            players[10].attributes.bowling = 50;
            PlayingXIValidationResult result = PlayingXISelectionPolicy.Validate(career, selection);
            Assert.IsTrue(result.IsValid, string.Join(" ", result.Errors));
        }

        [Test]
        public void BatterMayOpenBowlingButWicketkeeperMayNot()
        {
            PlayingXISelection selection = Valid();
            selection.openingBowlerId = players[3].playerId;
            PlayingXIValidationResult result = PlayingXISelectionPolicy.Validate(career, selection);
            Assert.IsTrue(result.IsValid, string.Join(" ", result.Errors));
            selection.openingBowlerId = players[0].playerId;
            result = PlayingXISelectionPolicy.Validate(career, selection);
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.Errors.Exists(e => e.Contains("Opening bowler")));
        }

        [Test]
        public void InvalidSaveDoesNotReplacePreviouslySavedXI()
        {
            PlayingXISelection valid = Valid();
            Assert.IsTrue(service.Save(career.careerId, valid).IsValid);
            PlayingXISelection invalid = Valid();
            invalid.playerIds.RemoveAt(10);
            PlayingXIValidationResult result = service.Save(career.careerId, invalid);
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(11, service.Load(career.careerId).playerIds.Count);
        }

        [Test]
        public void RequiresEveryStartingRoleAssignment()
        {
            PlayingXISelection selection = Valid();
            selection.captainId = "";
            selection.wicketKeeperId = "";
            selection.openingStrikerId = "";
            selection.openingNonStrikerId = "";
            selection.openingBowlerId = "";
            PlayingXIValidationResult result = PlayingXISelectionPolicy.Validate(career, selection);
            Assert.IsFalse(result.IsValid);
            Assert.GreaterOrEqual(result.Errors.Count, 5);
        }

        [Test]
        public void RequiresKeeperDistinctOpenersAndEligibleBowler()
        {
            PlayingXISelection s=Valid(); s.wicketKeeperId=players[3].playerId;
            s.openingNonStrikerId=players[1].playerId; s.openingBowlerId=players[4].playerId;
            Assert.IsFalse(PlayingXISelectionPolicy.Validate(career,s).IsValid);
        }
    }
}