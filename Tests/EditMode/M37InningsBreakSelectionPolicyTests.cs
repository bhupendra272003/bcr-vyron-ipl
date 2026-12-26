using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Presentation;

namespace IPLLegends.EditModeTests
{
    public sealed class M37InningsBreakSelectionPolicyTests
    {
        [Test]
        public void OpeningSelection_RequiresTwoDifferentBattersAndEligibleBowler()
        {
            PlayerRecord striker = PlayerRecord.Create("Striker", "IN", "India", 25, PlayerRole.Batter);
            PlayerRecord nonStriker = PlayerRecord.Create("Partner", "IN", "India", 26, PlayerRole.WicketKeeperBatter);
            PlayerRecord bowler = PlayerRecord.Create("Bowler", "IN", "India", 27, PlayerRole.Bowler);

            Assert.IsTrue(InningsBreakSelectionPolicy.IsValidOpeningSelection(striker, nonStriker, bowler));
            Assert.IsFalse(InningsBreakSelectionPolicy.IsValidOpeningSelection(striker, striker, bowler));
        }

        [Test]
        public void OpeningBowler_RejectsPureBatterAndInjuredBowler()
        {
            PlayerRecord batter = PlayerRecord.Create("Batter", "IN", "India", 24, PlayerRole.Batter);
            PlayerRecord injuredBowler = PlayerRecord.Create("Injured", "IN", "India", 28, PlayerRole.Bowler);
            injuredBowler.condition.injuryStatus = PlayerInjuryStatus.Injured;

            Assert.IsFalse(InningsBreakSelectionPolicy.CanOpenBowl(batter));
            Assert.IsFalse(InningsBreakSelectionPolicy.CanOpenBowl(injuredBowler));
        }

        [Test]
        public void OpeningBowler_AllRounderCanOpenBowl()
        {
            PlayerRecord allRounder = PlayerRecord.Create("All-rounder", "IN", "India", 29, PlayerRole.AllRounder);
            Assert.IsTrue(InningsBreakSelectionPolicy.CanOpenBowl(allRounder));
        }
    }
}
