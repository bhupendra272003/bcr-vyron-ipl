using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class M35MatchFlowSessionInningsLifecycleTests
    {
        private static DeliveryOutcome Wicket(string striker, string bowler, int runs)
        {
            return new DeliveryOutcome
            {
                strikerId = striker,
                bowlerId = bowler,
                batterRuns = runs,
                isWicket = true,
                wicketKind = WicketKind.Bowled,
                dismissedPlayerId = striker
            };
        }

        private static MatchFlowSessionBridge CreateCompletedFirstInningsBridge(out MatchSessionCoordinator session,
            out MatchFlowStateMachine flow)
        {
            session = new MatchSessionCoordinator("m35-lifecycle", "TEAM-A", "TEAM-B", "TEAM-A", 5, 1);
            session.Start();
            session.RegisterDelivery(Wicket("a1", "b1", 3), "a2");

            flow = new MatchFlowStateMachine();
            Assert.IsTrue(flow.TryStartDelivery());
            Assert.IsTrue(flow.MarkBallSettled());
            flow.MarkDeliveryScored(true, false, false);
            return new MatchFlowSessionBridge(flow, session);
        }

        [Test]
        public void FirstInningsCloseAndSecondInningsStartReopenDeliveryFlow()
        {
            MatchSessionCoordinator session;
            MatchFlowStateMachine flow;
            MatchFlowSessionBridge bridge = CreateCompletedFirstInningsBridge(out session, out flow);

            Assert.IsTrue(bridge.CloseCompletedInnings(null, null));
            Assert.AreEqual(MatchSessionPhase.InningsBreak, session.Phase);
            Assert.IsTrue(bridge.StartSecondInnings());

            Assert.AreEqual(MatchSessionPhase.SecondInnings, session.Phase);
            Assert.AreEqual(4, session.Target);
            Assert.AreEqual("TEAM-B", session.BattingTeamId);
            Assert.AreEqual("TEAM-A", session.BowlingTeamId);
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);
            Assert.IsTrue(flow.TryStartDelivery());
        }

        [Test]
        public void SecondInningsCannotStartBeforeFirstInningsIsClosed()
        {
            MatchSessionCoordinator session;
            MatchFlowStateMachine flow;
            MatchFlowSessionBridge bridge = CreateCompletedFirstInningsBridge(out session, out flow);

            Assert.IsFalse(bridge.StartSecondInnings());
            Assert.AreEqual(MatchSessionPhase.FirstInningsAwaitingClose, session.Phase);
            Assert.AreEqual(MatchFlowState.InningsComplete, flow.State);
        }

        [Test]
        public void SecondInningsCloseCompletesSessionWithoutReopeningFlow()
        {
            MatchSessionCoordinator session;
            MatchFlowStateMachine flow;
            MatchFlowSessionBridge bridge = CreateCompletedFirstInningsBridge(out session, out flow);
            Assert.IsTrue(bridge.CloseCompletedInnings(null, null));
            Assert.IsTrue(bridge.StartSecondInnings());

            session.RegisterDelivery(Wicket("b1", "a1", 0), "b2");
            flow.TryStartDelivery();
            flow.MarkBallSettled();
            flow.MarkDeliveryScored(true, false, false);

            Assert.IsTrue(bridge.CloseCompletedInnings(null, null));
            Assert.AreEqual(MatchSessionPhase.Completed, session.Phase);
            Assert.AreEqual(MatchFlowState.InningsComplete, flow.State);
            Assert.AreEqual("TEAM-A", session.Result.winnerTeamId);
        }
    }
}
