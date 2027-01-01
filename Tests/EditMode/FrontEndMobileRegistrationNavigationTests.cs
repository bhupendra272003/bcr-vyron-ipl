using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FrontEndMobileRegistrationNavigationTests
    {
        [Test]
        public void TeamSelection_ReservesVisibleFooterOutsideScrollableContent()
        {
            Assert.AreEqual(62f, FrontEndSceneLayoutPolicy.TeamNavigationFooterHeight);
            Assert.AreEqual(538f,
                FrontEndSceneLayoutPolicy.CalculateScrollableViewportHeight(600f, true));
        }

        [Test]
        public void OtherFrontEndPages_CanUseFullScrollablePanel()
        {
            Assert.AreEqual(600f,
                FrontEndSceneLayoutPolicy.CalculateScrollableViewportHeight(600f, false));
        }

        [Test]
        public void CareerSquad_AllowsTwentyFivePlayersNotTwenty()
        {
            Assert.AreEqual(25, CareerSquadService.DefaultMaximumSquadSize);
            Assert.AreEqual(8, CareerSquadService.DefaultMaximumOverseasPlayers);
        }
    }
}