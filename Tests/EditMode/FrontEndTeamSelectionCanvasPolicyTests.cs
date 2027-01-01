using NUnit.Framework;
using IPLLegends.Presentation;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class FrontEndTeamSelectionCanvasPolicyTests
    {
        [TestCase(0, false, true)]
        [TestCase(10, false, true)]
        [TestCase(11, false, false)]
        [TestCase(11, true, true)]
        [TestCase(25, true, true)]
        public void TogglePolicyAllowsRemovalAndCapsNewSelection(int selectedCount, bool currentlySelected, bool expected)
        {
            Assert.AreEqual(expected,
                FrontEndTeamSelectionCanvasPolicy.CanToggleSelection(selectedCount, currentlySelected));
        }

        [Test]
        public void RequiredSelectionCountMatchesPersistedPlayingXiRule()
        {
            Assert.AreEqual(11, PlayingXISelectionPolicy.RequiredPlayers);
        }
    }
}
