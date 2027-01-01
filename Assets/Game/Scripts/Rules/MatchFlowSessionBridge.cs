using System;
using System.Collections.Generic;

namespace IPLLegends.Rules
{
    /// <summary>
    /// Coordinates the deterministic delivery state machine with fielding adjudication and the
    /// authoritative match session. It contains no Unity dependencies and can be driven by a scene.
    /// </summary>
    public sealed class MatchFlowSessionBridge
    {
        private readonly MatchFlowStateMachine flow;
        private readonly MatchSessionCoordinator session;
        private readonly FieldingDeliveryPipeline fielding;
        private BatterRunningState activeBatters;
        private string pendingDismissedBatterId;
        private bool pendingOverEndSwap;

        public MatchFlowStateMachine Flow => flow;
        public MatchSessionCoordinator Session => session;

        public MatchFlowSessionBridge(MatchFlowStateMachine flow,
            MatchSessionCoordinator session, FieldingDeliveryPipeline fielding = null)
        {
            this.flow = flow ?? throw new ArgumentNullException(nameof(flow));
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.fielding = fielding ?? new FieldingDeliveryPipeline();
        }

        public bool TryStartDelivery() => flow.TryStartDelivery();

        public bool MarkBallSettled() => flow.MarkBallSettled();

        /// <summary>
        /// Closes the currently completed innings in the authoritative session.
        /// A completed first innings moves the session to InningsBreak; the second
        /// innings moves it to Completed.
        /// </summary>
        public bool CloseCompletedInnings(string strikerId, string nonStrikerId)
        {
            if (flow.State != MatchFlowState.InningsComplete ||
                (session.Phase != MatchSessionPhase.FirstInningsAwaitingClose &&
                 session.Phase != MatchSessionPhase.SecondInningsAwaitingClose))
                return false;

            session.CloseInnings(strikerId, nonStrikerId);
            activeBatters = null;
            pendingDismissedBatterId = null;
            pendingOverEndSwap = false;
            return true;
        }

        /// <summary>Starts the chase after the first innings has been closed.</summary>
        public bool StartSecondInnings()
        {
            if (flow.State != MatchFlowState.InningsComplete ||
                session.Phase != MatchSessionPhase.InningsBreak)
                return false;

            session.StartSecondInnings();
            if (!flow.BeginNextInnings())
                throw new InvalidOperationException("Delivery flow could not reopen for the second innings.");
            activeBatters = null;
            pendingDismissedBatterId = null;
            pendingOverEndSwap = false;
            return true;
        }

        public FieldingDeliveryResult RegisterSettledDelivery(string deliveryId,
            DeliveryAdjudicationInput input, CatchEvidence catchEvidence,
            BatterRunningState batters, WicketBreakEvidence wicketBreak,
            IList<CreaseGroundingEvidence> groundingEvidence, string nonStrikerId)
        {
            if (flow.State != MatchFlowState.AwaitingAdjudication)
                throw new InvalidOperationException("The ball must settle before its delivery can be registered.");

            string activeNonStrikerId = batters == null ? nonStrikerId : batters.NonStrikerAtDeliveryStart;
            FieldingDeliveryResult result = fielding.ResolveAndRegister(deliveryId, input,
                catchEvidence, batters, wicketBreak, groundingEvidence, session, activeNonStrikerId);

            bool overComplete = !result.Snapshot.isComplete && result.Snapshot.legalBalls > 0 &&
                                result.Snapshot.legalBalls % 6 == 0;

            if (batters != null)
            {
                activeBatters = batters;
                if (batters.AttemptState == RunningAttemptState.Running)
                    batters.CancelRun();

                if (result.Outcome.isWicket)
                {
                    pendingDismissedBatterId = result.Outcome.dismissedPlayerId;
                    pendingOverEndSwap = overComplete;
                }
                else if (overComplete)
                {
                    batters.SwapStrikeForOverEnd();
                }

                batters.ResetForNextDelivery();
            }

            flow.MarkDeliveryScored(result.Snapshot.isComplete, overComplete, result.Outcome.isWicket);
            return result;
        }

        public bool CompleteBatterChange()
        {
            if (!string.IsNullOrWhiteSpace(pendingDismissedBatterId))
                throw new InvalidOperationException("Supply the incoming batter ID to complete this dismissal.");
            return flow.CompleteBatterChange();
        }

        public bool CompleteBatterChange(string incomingBatterId)
        {
            if (flow.State != MatchFlowState.AwaitingBatterChange &&
                flow.State != MatchFlowState.AwaitingBatterAndBowlerChange)
                throw new InvalidOperationException("The match flow is not awaiting a batter change.");
            if (!string.IsNullOrWhiteSpace(pendingDismissedBatterId))
            {
                if (activeBatters == null)
                    throw new InvalidOperationException("The active batter state is unavailable for this dismissal.");
                activeBatters.ReplaceBatter(pendingDismissedBatterId, incomingBatterId);
                pendingDismissedBatterId = null;
            }
            if (pendingOverEndSwap && activeBatters != null)
            {
                activeBatters.SwapStrikeForOverEnd();
                pendingOverEndSwap = false;
            }
            return flow.CompleteBatterChange();
        }

        public bool CompleteBowlerChange() => flow.CompleteBowlerChange();
    }
}