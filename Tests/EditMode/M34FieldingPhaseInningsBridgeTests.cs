using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class M34FieldingPhaseInningsBridgeTests
    {
        private GameObject host;
        private M33FieldingPhaseRuleProvider provider;
        private M34FieldingPhaseInningsBridge bridge;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("M34 Fielding Phase Test");
            provider = host.AddComponent<M33FieldingPhaseRuleProvider>();
            bridge = host.AddComponent<M34FieldingPhaseInningsBridge>();
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
        }

        [Test]
        public void ConfigureRequiresMatchingValidatedSeasonFormat()
        {
            Assert.IsTrue(bridge.Configure(IPLSeasonRuleProfile.CreateIpl2026(), 20));
            Assert.IsFalse(bridge.Configure(IPLSeasonRuleProfile.CreateIpl2026(), 10));
            Assert.IsFalse(provider.HasActiveRule);
        }

        [Test]
        public void SecondInningsStartsFreshPowerplayOnlyAfterFirstInningsCloses()
        {
            Assert.IsTrue(bridge.Configure(IPLSeasonRuleProfile.CreateIpl2026(), 20));
            Assert.IsTrue(bridge.BeginInnings(1));
            Assert.AreEqual(2, provider.MaxOutsideCircle);
            Assert.IsTrue(provider.ActivePhaseId.EndsWith("/innings-1"));

            Assert.IsFalse(bridge.BeginInnings(2));
            Assert.IsTrue(bridge.UpdateLegalBalls(1, 36));
            Assert.AreEqual(5, provider.MaxOutsideCircle);
            Assert.IsTrue(bridge.CompleteInnings(1));
            Assert.IsFalse(provider.HasActiveRule);

            Assert.IsTrue(bridge.BeginInnings(2));
            Assert.AreEqual(0, bridge.LegalBalls);
            Assert.AreEqual(2, provider.MaxOutsideCircle);
            Assert.IsTrue(provider.ActivePhaseId.EndsWith("/innings-2"));
        }

        [Test]
        public void RejectsStaleInningsAndRegressingBallProgress()
        {
            Assert.IsTrue(bridge.Configure(IPLSeasonRuleProfile.CreateIpl2026(), 20));
            Assert.IsTrue(bridge.BeginInnings(1));
            Assert.IsTrue(bridge.UpdateLegalBalls(1, 12));
            Assert.IsFalse(bridge.UpdateLegalBalls(1, 11));
            Assert.IsFalse(bridge.UpdateLegalBalls(2, 12));
            Assert.IsFalse(bridge.CompleteInnings(2));
            Assert.AreEqual(12, bridge.LegalBalls);
        }

        [Test]
        public void RejectsThirdInningsAndProgressBeyondConfiguredOvers()
        {
            Assert.IsTrue(bridge.Configure(IPLSeasonRuleProfile.CreateIpl2026(), 20));
            Assert.IsTrue(bridge.BeginInnings(1));
            Assert.IsFalse(bridge.UpdateLegalBalls(1, 121));
            Assert.IsTrue(bridge.CompleteInnings(1));
            Assert.IsTrue(bridge.BeginInnings(2));
            Assert.IsTrue(bridge.CompleteInnings(2));
            Assert.IsFalse(bridge.BeginInnings(3));
        }
    }
}
