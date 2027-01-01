using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    /// <summary>Regression coverage for compact Android front-end viewport geometry.</summary>
    public sealed class FrontEndSceneLayoutPolicyTests
    {
        [Test]
        public void TeamViewportReservesFixedNavigationFooter()
        {
            float result = FrontEndSceneLayoutPolicy.CalculateScrollableViewportHeight(640f, true);
            Assert.AreEqual(640f - FrontEndSceneLayoutPolicy.TeamNavigationFooterHeight, result);
        }

        [Test]
        public void NonTeamViewportDoesNotReserveNavigationFooter()
        {
            Assert.AreEqual(640f,
                FrontEndSceneLayoutPolicy.CalculateScrollableViewportHeight(640f, false));
        }

        [Test]
        public void VerySmallViewportNeverBecomesZeroOrNegative()
        {
            Assert.AreEqual(1f,
                FrontEndSceneLayoutPolicy.CalculateScrollableViewportHeight(20f, true));
            Assert.AreEqual(1f,
                FrontEndSceneLayoutPolicy.CalculateScrollableViewportHeight(-10f, false));
        }

        [Test]
        public void SafeAreaPanelStaysWithinHorizontalInsetsAndReservesHeader()
        {
            const float screenWidth = 1080f;
            const float screenHeight = 2400f;
            Rect safeArea = new Rect(40f, 60f, 1000f, 2280f);
            Rect panel = FrontEndSceneLayoutPolicy.CalculatePanelRect(
                screenWidth, screenHeight, safeArea, 180f);

            Assert.GreaterOrEqual(panel.xMin, safeArea.xMin);
            Assert.LessOrEqual(panel.xMax, safeArea.xMax);
            Assert.GreaterOrEqual(panel.yMin, screenHeight - safeArea.yMax + 180f);
            Assert.Greater(panel.height, 0f);
        }

        [Test]
        public void WideViewportIsCappedToReadablePanelWidth()
        {
            Rect panel = FrontEndSceneLayoutPolicy.CalculatePanelRect(2400f, 1080f);
            Assert.AreEqual(720f, panel.width);
            Assert.AreEqual((2400f - 720f) * 0.5f, panel.x);
        }
    }
}
