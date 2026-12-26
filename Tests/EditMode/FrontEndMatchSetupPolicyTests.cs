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
        [TestCase(320f, 296f)]
        [TestCase(720f, 696f)]
        [TestCase(1080f, 720f)]
        public void FrontEndPanelFitsCommonAndroidWidths(float screenWidth, float expectedWidth)
        {
            var panel = FrontEndSceneLayoutPolicy.CalculatePanelRect(screenWidth, 800f);
            Assert.AreEqual(expectedWidth, panel.width, 0.001f);
            Assert.GreaterOrEqual(panel.xMin, 0f);
            Assert.LessOrEqual(panel.xMax, screenWidth);
        }

        [Test]
        public void FrontEndPanelKeepsPositiveHeightOnSmallScreens()
        {
            var panel = FrontEndSceneLayoutPolicy.CalculatePanelRect(240f, 180f);
            Assert.Greater(panel.width, 0f);
            Assert.Greater(panel.height, 0f);
            Assert.AreEqual(12f, panel.y);
        }

        [TestCase("", "career-a", true)]
        [TestCase("career-a", "career-b", true)]
        [TestCase("career-a", "career-a", false)]
        public void OpponentSelectionResetsOnlyWhenHomeCareerChanges(string previousHome, string currentHome, bool expected)
        {
            Assert.AreEqual(expected,
                FrontEndMatchSetupPolicy.ShouldResetOpponentSelection(previousHome, currentHome));
        }

        [Test]
        public void UnsupportedFormatIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>FrontEndMatchSetupPolicy.CreateRuleset(8));
        }
    }
}