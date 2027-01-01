using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Explicit innings-aware adapter for the season fielding-phase schedule.
    /// A session/innings coordinator must call BeginInnings, UpdateLegalBalls and
    /// CompleteInnings from authoritative match events. This component never infers
    /// an innings transition from a score reset.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M34FieldingPhaseInningsBridge : MonoBehaviour
    {
        [SerializeField] private M33FieldingPhaseRuleProvider phaseRules;

        private IPLSeasonRuleProfile seasonProfile;
        private int configuredOvers;
        private int activeInnings;
        private int legalBalls;
        private bool inningsOpen;

        private void Awake()
        {
            if (phaseRules == null) phaseRules = GetComponent<M33FieldingPhaseRuleProvider>();
        }

        public int ActiveInnings => activeInnings;
        public int LegalBalls => legalBalls;
        public bool IsConfigured => seasonProfile != null && phaseRules != null;
        public bool IsInningsOpen => inningsOpen;

        public bool Configure(IPLSeasonRuleProfile profile, int inningsOvers)
        {
            if (profile == null || profile.matchRules == null || phaseRules == null ||
                inningsOvers != 5 && inningsOvers != 10 && inningsOvers != 20 ||
                profile.matchRules.inningsOvers != inningsOvers)
            {
                Clear();
                return false;
            }

            try { profile.Validate(); }
            catch { Clear(); return false; }

            seasonProfile = profile;
            configuredOvers = inningsOvers;
            activeInnings = 0;
            legalBalls = 0;
            inningsOpen = false;
            phaseRules.ClearActivePhase();
            return true;
        }

        /// <summary>Starts innings one, or innings two only after innings one was explicitly closed.</summary>
        public bool BeginInnings(int inningsNumber)
        {
            if (!IsConfigured || inningsOpen ||
                inningsNumber != activeInnings + 1 || inningsNumber > 2 ||
                (inningsNumber == 2 && activeInnings != 1))
                return false;

            activeInnings = inningsNumber;
            legalBalls = 0;
            inningsOpen = true;
            return ApplyPhase();
        }

        /// <summary>Applies authoritative legal-ball progress; stale or regressing updates are rejected.</summary>
        public bool UpdateLegalBalls(int inningsNumber, int newLegalBalls)
        {
            if (!IsConfigured || !inningsOpen || inningsNumber != activeInnings ||
                newLegalBalls < legalBalls || newLegalBalls > configuredOvers * 6)
                return false;

            legalBalls = newLegalBalls;
            return ApplyPhase();
        }

        public bool CompleteInnings(int inningsNumber)
        {
            if (!IsConfigured || !inningsOpen || inningsNumber != activeInnings ||
                legalBalls > configuredOvers * 6)
                return false;

            inningsOpen = false;
            phaseRules.ClearActivePhase();
            return true;
        }

        public void Clear()
        {
            seasonProfile = null;
            configuredOvers = 0;
            activeInnings = 0;
            legalBalls = 0;
            inningsOpen = false;
            if (phaseRules != null) phaseRules.ClearActivePhase();
        }

        private bool ApplyPhase()
        {
            if (!M33FieldingPhaseScheduleResolver.TryResolve(seasonProfile,
                configuredOvers, legalBalls, out string phaseId, out int allowedOutside))
            {
                phaseRules.ClearActivePhase();
                return false;
            }

            // Include innings identity so downstream evidence/debugging can distinguish
            // identical powerplay phases in the two separate innings.
            return phaseRules.SetActivePhase(phaseId + "/innings-" + activeInnings, allowedOutside);
        }

        private void OnEnable()
        {
            if (phaseRules == null) phaseRules = GetComponent<M33FieldingPhaseRuleProvider>();
            if (inningsOpen && IsConfigured) ApplyPhase();
        }

        private void OnDisable()
        {
            if (phaseRules != null) phaseRules.ClearActivePhase();
        }
    }
}
