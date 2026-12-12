using System;
using NUnit.Framework;
using IPLLegends.Presentation;
namespace IPLLegends.Tests
{
    public sealed class FrontEndMatchSetupPolicyTests
    {
        [TestCase(5,1)][TestCase(10,2)][TestCase(20,4)]
        public void RulesetUsesCanonicalBowlerQuota(int overs,int quota)
        {
            var rules=FrontEndMatchSetupPolicy.CreateRuleset(overs);
            Assert.AreEqual(overs,rules.inningsOvers);
            Assert.AreEqual(quota,rules.maxOversPerBowler);
            Assert.DoesNotThrow(()=>rules.Validate());
        }
        [Test]
        public void BothOfflineModesHaveDistinctUserFacingLabels()
        {
            Assert.AreEqual("FRANCHISE OWNER / PLAYER AUCTION",
                FrontEndGameModePolicy.GetTitle(IPLLegends.Core.GameMode.FranchiseAuction));
            Assert.AreEqual("DIRECT TOURNAMENT",
                FrontEndGameModePolicy.GetTitle(IPLLegends.Core.GameMode.DirectTournament));
            Assert.IsTrue(FrontEndGameModePolicy.GetDescription(IPLLegends.Core.GameMode.FranchiseAuction)
                .Contains("purse"));
            Assert.IsTrue(FrontEndGameModePolicy.GetDescription(IPLLegends.Core.GameMode.DirectTournament)
                .Contains("Skip the auction"));
        }

        [Test]
        public void UnsupportedFormatIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>FrontEndMatchSetupPolicy.CreateRuleset(8));
        }
    }
}