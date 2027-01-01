using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FranchiseHubSquadSummaryPolicyTests
    {
        [Test]
        public void MissingCareerCannotRegisterAndHasNoPlayers()
        {
            Assert.AreEqual(0, FranchiseHubSquadSummaryPolicy.GetRegisteredPlayerCount(null));
            Assert.IsFalse(FranchiseHubSquadSummaryPolicy.CanRegisterPlayer(null));
            Assert.IsFalse(FranchiseHubSquadSummaryPolicy.HasValidPlayingXI(null));
            Assert.AreEqual("CAREER UNAVAILABLE", FranchiseHubSquadSummaryPolicy.GetSummary(null));
        }

        [Test]
        public void SummaryCountsOnlyIdentifiablePersistedPlayerRecords()
        {
            var career = new CareerSave
            {
                squad = new List<PlayerRecord>
                {
                    PlayerRecord.Create("A", "IND", "India", 24, PlayerRole.Batter),
                    null,
                    new PlayerRecord()
                }
            };

            Assert.AreEqual(1, FranchiseHubSquadSummaryPolicy.GetRegisteredPlayerCount(career));
            StringAssert.Contains("SQUAD  1/25", FranchiseHubSquadSummaryPolicy.GetSummary(career));
            StringAssert.Contains("PLAYING XI  NOT READY", FranchiseHubSquadSummaryPolicy.GetSummary(career));
        }

        [Test]
        public void RegistrationRequiresAValidFranchiseAndAvailableSquadSlot()
        {
            var career = new CareerSave
            {
                franchise = new FranchiseRecord { franchiseId = "persisted-franchise" },
                squad = new List<PlayerRecord>()
            };

            Assert.IsTrue(FranchiseHubSquadSummaryPolicy.CanRegisterPlayer(career));
            for (int i = 0; i < CareerSquadService.DefaultMaximumSquadSize; i++)
                career.squad.Add(PlayerRecord.Create("Player " + i, "IND", "India", 24, PlayerRole.Batter));

            Assert.IsFalse(FranchiseHubSquadSummaryPolicy.CanRegisterPlayer(career));
        }

        [Test]
        public void CareerWithoutFranchiseCannotRegisterPlayers()
        {
            Assert.IsFalse(FranchiseHubSquadSummaryPolicy.CanRegisterPlayer(new CareerSave()));
        }
    }
}
