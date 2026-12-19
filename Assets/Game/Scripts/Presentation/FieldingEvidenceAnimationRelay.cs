using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Receives Unity Animation Events and forwards confirmed physical scene facts to the
    /// delivery-scoped evidence adapter. Add this component to batter, fielder and wicket
    /// animation roots; configure the identity/end fields appropriate to that root.
    /// This relay never awards runs or wickets.
    /// </summary>
    public sealed class FieldingEvidenceAnimationRelay : MonoBehaviour
    {
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [SerializeField] private Transform ballTransform;
        [SerializeField] private string fielderId;
        [SerializeField] private string batterId;
        [SerializeField] private BattingEnd attackedEnd = BattingEnd.Striker;
        [SerializeField] private BattingEnd creaseEnd = BattingEnd.Striker;

        public FieldingEvidenceSceneAdapter EvidenceAdapter => evidenceAdapter;
        public string BatterId => batterId;

        public void SetBatterIdentity(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new System.ArgumentException("A batter identity is required.", nameof(playerId));
            batterId = playerId;
        }
        public bool LastRelayAccepted { get; private set; }

        /// <summary>Place at the frame when the batter commits to running.</summary>
        public void AnimationEvent_StartRun()
        {
            LastRelayAccepted = evidenceAdapter != null && evidenceAdapter.ReportRunStarted();
        }

        /// <summary>Place at the frame when the fielder has secured the ball in hand.</summary>
        public void AnimationEvent_ConfirmCollection()
        {
            LastRelayAccepted = evidenceAdapter != null && ballTransform != null &&
                evidenceAdapter.ReportFielderCollection(fielderId, ballTransform.position, true);
        }

        /// <summary>Place at the actual ball-release frame of the throw animation.</summary>
        public void AnimationEvent_ReleaseThrow()
        {
            LastRelayAccepted = evidenceAdapter != null && ballTransform != null &&
                evidenceAdapter.ReportFielderThrow(fielderId, ballTransform.position, true);
        }

        /// <summary>Place only when the fielder has demonstrably completed control of the catch.</summary>
        public void AnimationEvent_SecureCatch()
        {
            LastRelayAccepted = evidenceAdapter != null &&
                evidenceAdapter.ReportCatchControl(batterId, fielderId, true);
        }

        /// <summary>
        /// Invoke from the stump/bail break confirmation event. The bool must come from
        /// an actual break sensor/verified bail-separation state, not a ball-impact event.
        /// </summary>
        public void AnimationEvent_ConfirmWicketBreak(bool physicallyBroken)
        {
            LastRelayAccepted = evidenceAdapter != null &&
                evidenceAdapter.ReportWicketActuallyBroken(fielderId, attackedEnd, physicallyBroken);
        }

        /// <summary>
        /// Invoke from the batter-foot/bat grounding trigger after resolving the correct end.
        /// False means the batter is not safely grounded behind the crease.
        /// </summary>
        public void AnimationEvent_ReportCreaseGrounding(bool groundedBehindCrease)
        {
            LastRelayAccepted = evidenceAdapter != null &&
                evidenceAdapter.ReportCreaseGrounding(batterId, creaseEnd, groundedBehindCrease);
        }
    }
}
