using System;

namespace IPLLegends.Rules
{
    public enum MatchFlowState
    {
        ReadyForDelivery, BallInFlight, AwaitingAdjudication,
        AwaitingBatterChange, AwaitingBowlerChange,
        AwaitingBatterAndBowlerChange, InningsComplete
    }

    /// <summary>Deterministic delivery/over/innings sequencing independent of Unity scene objects.</summary>
    public sealed class MatchFlowStateMachine
    {
        public MatchFlowState State { get; private set; } = MatchFlowState.ReadyForDelivery;

        /// <summary>Reopens delivery flow only after the completed first innings is closed.</summary>
        public bool BeginNextInnings()
        {
            if (State != MatchFlowState.InningsComplete) return false;
            State = MatchFlowState.ReadyForDelivery;
            return true;
        }

        public bool TryStartDelivery()
        {
            if (State != MatchFlowState.ReadyForDelivery) return false;
            State = MatchFlowState.BallInFlight;
            return true;
        }

        public bool CancelUnlaunchedDelivery()
        {
            if (State != MatchFlowState.BallInFlight) return false;
            State = MatchFlowState.ReadyForDelivery;
            return true;
        }

        public bool MarkBallSettled()
        {
            if (State != MatchFlowState.BallInFlight) return false;
            State = MatchFlowState.AwaitingAdjudication;
            return true;
        }

        public void MarkDeliveryScored(bool inningsComplete, bool overComplete, bool batterChangeRequired)
        {
            if (State != MatchFlowState.AwaitingAdjudication)
                throw new InvalidOperationException("A delivery can only be scored after the ball has settled.");
            if (inningsComplete) { State = MatchFlowState.InningsComplete; return; }
            if (batterChangeRequired && overComplete) State = MatchFlowState.AwaitingBatterAndBowlerChange;
            else if (batterChangeRequired) State = MatchFlowState.AwaitingBatterChange;
            else if (overComplete) State = MatchFlowState.AwaitingBowlerChange;
            else State = MatchFlowState.ReadyForDelivery;
        }

        public bool CompleteBatterChange()
        {
            if (State == MatchFlowState.AwaitingBatterChange) { State = MatchFlowState.ReadyForDelivery; return true; }
            if (State == MatchFlowState.AwaitingBatterAndBowlerChange) { State = MatchFlowState.AwaitingBowlerChange; return true; }
            return false;
        }

        public bool CompleteBowlerChange()
        {
            if (State != MatchFlowState.AwaitingBowlerChange) return false;
            State = MatchFlowState.ReadyForDelivery;
            return true;
        }
    }
}