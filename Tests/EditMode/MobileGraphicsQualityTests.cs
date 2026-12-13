using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class MobileGraphicsQualityTests
    {
        private int originalFrameRate;
        private int originalVSync;
        private int originalAntiAliasing;
        private float originalShadowDistance;
        private float originalLodBias;
        private ShadowQuality originalShadows;

        [SetUp]
        public void SetUp()
        {
            originalFrameRate = Application.targetFrameRate;
            originalVSync = QualitySettings.vSyncCount;
            originalAntiAliasing = QualitySettings.antiAliasing;
            originalShadowDistance = QualitySettings.shadowDistance;
            originalLodBias = QualitySettings.lodBias;
            originalShadows = QualitySettings.shadows;
        }

        [TearDown]
        public void TearDown()
        {
            Application.targetFrameRate = originalFrameRate;
            QualitySettings.vSyncCount = originalVSync;
            QualitySettings.antiAliasing = originalAntiAliasing;
            QualitySettings.shadowDistance = originalShadowDistance;
            QualitySettings.lodBias = originalLodBias;
            QualitySettings.shadows = originalShadows;
        }

        [Test]
        public void LowPresetPrioritizesFramePacingAndMobilePerformance()
        {
            MobileGraphicsQuality.Apply(MobileGraphicsPreset.Low);
            Assert.AreEqual(30, Application.targetFrameRate);
            Assert.AreEqual(0, QualitySettings.antiAliasing);
            Assert.AreEqual(22f, QualitySettings.shadowDistance);
            Assert.AreEqual(0.75f, QualitySettings.lodBias);
        }

        [Test]
        public void BalancedAndHighPresetsRaiseVisualQualityInSteps()
        {
            MobileGraphicsQuality.Apply(MobileGraphicsPreset.Balanced);
            Assert.AreEqual(45, Application.targetFrameRate);
            float balancedShadowDistance = QualitySettings.shadowDistance;
            float balancedLodBias = QualitySettings.lodBias;

            MobileGraphicsQuality.Apply(MobileGraphicsPreset.High);
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.AreEqual(2, QualitySettings.antiAliasing);
            Assert.Greater(QualitySettings.shadowDistance, balancedShadowDistance);
            Assert.Greater(QualitySettings.lodBias, balancedLodBias);
        }
    }
}