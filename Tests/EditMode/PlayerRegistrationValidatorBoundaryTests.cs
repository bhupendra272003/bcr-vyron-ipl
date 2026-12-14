using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class PlayerRegistrationValidatorBoundaryTests
    {
        private static List<PlayerRecord> SevenNonAssociateOverseasPlayers()
        {
            return new List<PlayerRecord>
            {
                PlayerRecord.Create("Player AUS", "AUS", "Australia", 24, PlayerRole.Batter),
                PlayerRecord.Create("Player ENG", "ENG", "England", 25, PlayerRole.Bowler),
                PlayerRecord.Create("Player NZL", "NZL", "New Zealand", 26, PlayerRole.AllRounder),
                PlayerRecord.Create("Player RSA", "RSA", "South Africa", 27, PlayerRole.Batter),
                PlayerRecord.Create("Player WI", "WI", "West Indies", 28, PlayerRole.Bowler),
                PlayerRecord.Create("Player ZWE", "ZWE", "Zimbabwe", 29, PlayerRole.AllRounder),
                PlayerRecord.Create("Player AFG", "AFG", "Afghanistan", 23, PlayerRole.Batter)
            };
        }

        [Test]
        public void SevenNonAssociateOverseasPlayersMayBeRegisteredBeforeAssociateSlotIsFilled()
        {
            PlayerRegistrationResult result = PlayerRegistrationValidator.Validate(
                SevenNonAssociateOverseasPlayers(), 25, 8);

            Assert.IsTrue(result.IsValid, string.Join(" ", result.Errors));
            Assert.AreEqual(7, result.OverseasCount);
            Assert.AreEqual(0, result.AssociateCount);
        }

        [Test]
        public void EighthNonAssociateOverseasPlayerIsRejectedToReserveAssociateSlot()
        {
            List<PlayerRecord> squad = SevenNonAssociateOverseasPlayers();
            squad.Add(PlayerRecord.Create("Player UAE", "UAE", "United Arab Emirates", 24, PlayerRole.Bowler));

            PlayerRegistrationResult result = PlayerRegistrationValidator.Validate(squad, 25, 8);

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(8, result.OverseasCount);
            Assert.AreEqual(0, result.AssociateCount);
            Assert.IsTrue(result.Errors.Exists(x => x.Contains("final overseas slot is reserved")));
        }

        [Test]
        public void AssociatePlayerCanOccupyTheEighthOverseasSlot()
        {
            List<PlayerRecord> squad = SevenNonAssociateOverseasPlayers();
            squad.Add(PlayerRecord.Create("Associate Player", "NEP", "Nepal", 24, PlayerRole.AllRounder));

            PlayerRegistrationResult result = PlayerRegistrationValidator.Validate(squad, 25, 8);

            Assert.IsTrue(result.IsValid, string.Join(" ", result.Errors));
            Assert.AreEqual(8, result.OverseasCount);
            Assert.AreEqual(1, result.AssociateCount);
        }

        [Test]
        public void SquadAboveConfiguredMaximumIsRejected()
        {
            var squad = new List<PlayerRecord>();
            for (int i = 0; i < 26; i++)
                squad.Add(PlayerRecord.Create("Domestic " + i, "IND", "India", 24, PlayerRole.Batter));

            PlayerRegistrationResult result = PlayerRegistrationValidator.Validate(squad, 25, 8);

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(26, result.SquadSize);
            Assert.IsTrue(result.Errors.Exists(x => x.Contains("exceeds the maximum size")));
        }

        [Test]
        public void NullSquadAndNullEntriesAreRejectedWithoutThrowing()
        {
            PlayerRegistrationResult missing = PlayerRegistrationValidator.Validate(null, 25, 8);
            PlayerRegistrationResult withNull = PlayerRegistrationValidator.Validate(
                new PlayerRecord[] { null }, 25, 8);

            Assert.IsFalse(missing.IsValid);
            Assert.IsFalse(withNull.IsValid);
            Assert.IsTrue(withNull.Errors.Exists(x => x.Contains("empty player record")));
        }
    }
}
