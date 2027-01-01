using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FrontEndMobileChromePolicyTests
    {
        [TestCase(1280f, 88f)]
        [TestCase(1920f, 128.64f)]
        [TestCase(2560f, 132f)]
        public void HeaderHeightScalesWithinMobileSafeBounds(float referenceHeight, float expected)
        {
            Assert.AreEqual(expected, FrontEndMobileChromePolicy.CalculateHeaderHeight(referenceHeight), 0.01f);
        }

        [Test]
        public void HeaderHasStableReferenceHeightForCanvasLayout()
        {
            Assert.AreEqual(128f, FrontEndMobileChromePolicy.HeaderHeight);
        }
    }
}
