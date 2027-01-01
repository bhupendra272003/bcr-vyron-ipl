using System;
using System.IO;
using NUnit.Framework;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
namespace IPLLegends.Tests
{
    public sealed class CareerSquadEntryTests
    {
        private string directory;
        private CareerSave career;
        private CareerSaveService saves;
        private CareerSquadService squads;
        [SetUp]
        public void SetUp()
        {
            directory=Path.Combine(Path.GetTempPath(),"IPL_SQUAD_ENTRY_"+Guid.NewGuid().ToString("N"));
            saves=new CareerSaveService(directory);
            var branding=new FranchiseBranding { franchiseName="Test Royals",shortName="TRY",city="Udaipur",homeGroundId="test",homeGroundName="Test Ground" };
            career=saves.CreateCareer("Entry Test",GameMode.FranchiseAuction,"TEST",FranchiseService.CreateFranchise(branding,1000000,700000,100000));
            squads=new CareerSquadService(saves);
        }
        [TearDown]
        public void TearDown(){if(Directory.Exists(directory))Directory.Delete(directory,true);}
        [Test]
        public void CreatesPlayerWithGeneratedIdAndMatchingActiveContract()
        {
            CareerSquadResult result=squads.CreateAndRegisterPlayer(career.careerId,"Entered Player","IND","India",24,PlayerRole.Batter,5000000,1);
            Assert.IsTrue(result.Success);
            PlayerRecord saved=squads.GetSquad(career.careerId)[0];
            Assert.IsNotEmpty(saved.playerId);
            Assert.AreEqual("Entered Player",saved.displayName);
            Assert.IsTrue(saved.contract.IsActive);
            Assert.AreEqual(career.franchise.franchiseId,saved.contract.franchiseId);
            Assert.AreEqual(5000000,saved.contract.salary);
        }
        [Test]
        public void RejectsInvalidFieldsBeforePersisting()
        {
            Assert.IsFalse(squads.CreateAndRegisterPlayer(career.careerId,"","IND","India",24,PlayerRole.Batter,1,1).Success);
            Assert.IsFalse(squads.CreateAndRegisterPlayer(career.careerId,"Name","IN","India",24,PlayerRole.Batter,1,1).Success);
            Assert.IsFalse(squads.CreateAndRegisterPlayer(career.careerId,"Name","IND","India",15,PlayerRole.Batter,1,1).Success);
            Assert.IsFalse(squads.CreateAndRegisterPlayer(career.careerId,"Name","IND","India",24,PlayerRole.Batter,0,1).Success);
            Assert.AreEqual(0,squads.GetSquad(career.careerId).Count);
        }
        [Test]
        public void RegistrationTwentyOnePersistsAndCanBeLoadedAgain()
        {
            for (int i = 1; i <= 20; i++)
                Assert.IsTrue(squads.CreateAndRegisterPlayer(career.careerId,
                    "Squad Player " + i, "IND", "India", 24, PlayerRole.Batter, 100000, 1).Success);

            CareerSquadResult twentyFirst = squads.CreateAndRegisterPlayer(career.careerId,
                "Squad Player 21", "IND", "India", 24, PlayerRole.Batter, 100000, 1);

            Assert.IsTrue(twentyFirst.Success, string.Join(" ", twentyFirst.Errors));
            Assert.AreEqual(21, new CareerSquadService(new CareerSaveService(directory))
                .GetSquad(career.careerId).Count);
        }

        [Test]
        public void AllowsTwentyFivePlayersAndRejectsTwentySixthWithoutLosingSavedSquad()
        {
            for (int i = 1; i <= 25; i++)
            {
                CareerSquadResult result = squads.CreateAndRegisterPlayer(career.careerId,
                    "Domestic Player " + i, "IND", "India", 24, PlayerRole.Batter, 100000, 1);
                Assert.IsTrue(result.Success, "Registration failed at player " + i + ": " +
                    string.Join(" ", result.Errors));
            }

            Assert.AreEqual(25, squads.GetSquad(career.careerId).Count);
            CareerSquadResult overflow = squads.CreateAndRegisterPlayer(career.careerId,
                "Twenty Sixth Player", "IND", "India", 24, PlayerRole.Batter, 100000, 1);

            Assert.IsFalse(overflow.Success);
            Assert.IsTrue(string.Join(" ", overflow.Errors).Contains("maximum size of 25"));
            Assert.AreEqual(25, squads.GetSquad(career.careerId).Count);
        }

        [Test]
        public void EnforcesOverseasLimitWhenCreatingPlayers()
        {
            var limited=new CareerSquadService(saves,25,1);
            Assert.IsTrue(limited.CreateAndRegisterPlayer(career.careerId,"Overseas A","AUS","Australia",24,PlayerRole.Bowler,100,1).Success);
            Assert.IsFalse(limited.CreateAndRegisterPlayer(career.careerId,"Overseas B","ENG","England",25,PlayerRole.Bowler,100,1).Success);
            Assert.AreEqual(1,squads.GetSquad(career.careerId).Count);
        }
    }
}