using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FrontEndSafeAreaLayoutTests
    {
        [Test]
        public void ReservesBrandHeaderAndKeepsPanelInsidePortraitSafeArea()
        {
            Rect safe = new Rect(0f, 60f, 1080f, 1800f);
            Rect panel = FrontEndSceneLayoutPolicy.CalculatePanelRect(1080f, 1920f, safe, 128f);
            Assert.AreEqual(200f, panel.y, 0.001f);
            Assert.AreEqual(720f, panel.width, 0.001f);
            Assert.GreaterOrEqual(panel.xMin, safe.xMin);
            Assert.LessOrEqual(panel.xMax, safe.xMax);
            Assert.GreaterOrEqual(panel.y, 1920f - safe.yMax + 128f);
            Assert.LessOrEqual(panel.yMax, 1920f - safe.yMin);
        }

        [Test]
        public void HandlesLandscapeAndNarrowSafeAreasWithoutNegativeDimensions()
        {
            Rect safe = new Rect(90f, 24f, 1740f, 1032f);
            Rect panel = FrontEndSceneLayoutPolicy.CalculatePanelRect(1920f, 1080f, safe, 88f);
            Assert.AreEqual(720f, panel.width, 0.001f);
            Assert.Greater(panel.height, 0f);
            Assert.GreaterOrEqual(panel.xMin, safe.xMin);
            Assert.LessOrEqual(panel.xMax, safe.xMax);
            Assert.GreaterOrEqual(panel.y, 1080f - safe.yMax + 88f);
            Assert.LessOrEqual(panel.yMax, 1080f - safe.yMin);
        }

        [Test]
        public void LegacyOverloadStillReturnsUsablePanel()
        {
            Rect panel = FrontEndSceneLayoutPolicy.CalculatePanelRect(1080f, 1920f);
            Assert.AreEqual(720f, panel.width, 0.001f);
            Assert.AreEqual(12f, panel.y, 0.001f);
            Assert.Greater(panel.height, 0f);
        }
    }
}