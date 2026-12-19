using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class M34MatchFlowFieldingBridgeIntegrationTests
    {
        [Test]
        public void MatchFlowCoordinatorConfiguresBridgeAndForwardsAuthoritativeLegalBalls()
        {
            var host = new GameObject("M34 Match Flow Bridge Integration");
            try
            {
                var provider = host.AddComponent<M33FieldingPhaseRuleProvider>();
                var bridge = host.AddComponent<M34FieldingPhaseInningsBridge>();
                var coordinator = host.AddComponent<MatchFlowCoordinator>();

                Assert.IsTrue(coordinator.ConfigureFieldingPhaseRules(IPLSeasonRuleProfile.CreateIpl2026()));
                Assert.IsTrue(provider.HasActiveRule);
                Assert.AreEqual(2, provider.MaxOutsideCircle);
                Assert.AreEqual(1, bridge.ActiveInnings);

                FieldInfo flowField = typeof(MatchFlowCoordinator).GetField("flow",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(flowField);
                var flow = (MatchFlowStateMachine)flowField.GetValue(coordinator);
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(flow.MarkBallSettled());

                coordinator.SubmitAdjudication(new DeliveryAdjudicationInput
                {
                    strikerId = "batter_01",
                    bowlerId = "bowler_01",
                    call = DeliveryCall.Fair
                });

                Assert.AreEqual(1, bridge.LegalBalls);
                Assert.IsTrue(provider.HasActiveRule);
                Assert.IsTrue(provider.ActivePhaseId.EndsWith("/innings-1"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void CoordinatorRejectsSeasonRuleReconfigurationAfterScoringStarts()
        {
            var host = new GameObject("M34 Match Flow Reconfiguration Guard");
            try
            {
                host.AddComponent<M33FieldingPhaseRuleProvider>();
                host.AddComponent<M34FieldingPhaseInningsBridge>();
                var coordinator = host.AddComponent<MatchFlowCoordinator>();
                Assert.IsTrue(coordinator.ConfigureFieldingPhaseRules(IPLSeasonRuleProfile.CreateIpl2026()));

                FieldInfo flowField = typeof(MatchFlowCoordinator).GetField("flow",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var flow = (MatchFlowStateMachine)flowField.GetValue(coordinator);
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(flow.MarkBallSettled());
                coordinator.SubmitAdjudication(new DeliveryAdjudicationInput
                {
                    strikerId = "batter_01",
                    bowlerId = "bowler_01",
                    call = DeliveryCall.Fair
                });

                Assert.IsFalse(coordinator.ConfigureFieldingPhaseRules(IPLSeasonRuleProfile.CreateIpl2026()));
                Assert.AreEqual(1, coordinator.Score.legalBalls);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
