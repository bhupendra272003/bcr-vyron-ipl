using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FrontEndMatchSetupCanvasPolicyTests
    {
        [TestCase(5, true)]
        [TestCase(10, true)]
        [TestCase(20, true)]
        [TestCase(0, false)]
        [TestCase(8, false)]
        [TestCase(50, false)]
        public void OnlySupportedInningsFormatsAreOffered(int overs, bool expected)
        {
            Assert.AreEqual(expected, FrontEndMatchSetupCanvasPolicy.IsSupportedOvers(overs));
        }

        [TestCase(false, false, false, false)]
        [TestCase(true, false, false, false)]
        [TestCase(true, true, false, false)]
        [TestCase(false, true, true, false)]
        [TestCase(true, true, true, true)]
        public void StartRequiresHomeOpponentAndValidBootstrap(
            bool hasHome, bool hasOpponent, bool bootstrapValid, bool expected)
        {
            Assert.AreEqual(expected,
                FrontEndMatchSetupCanvasPolicy.CanStartMatch(hasHome, hasOpponent, bootstrapValid));
        }
    }
}
