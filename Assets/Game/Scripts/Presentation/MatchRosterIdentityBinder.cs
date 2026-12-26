using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Keeps the two physical batter/crease proxies synchronized with the active
    /// striker and non-striker IDs. The physical ends remain fixed; player identities
    /// move when strike changes or the second innings begins.
    /// </summary>
    public sealed class MatchRosterIdentityBinder : MonoBehaviour
    {
        [SerializeField] private BatterGroundingIdentity strikerEndIdentity;
        [SerializeField] private BatterGroundingIdentity nonStrikerEndIdentity;
        [SerializeField] private FieldingEvidenceAnimationRelay strikerEndRelay;
        [SerializeField] private FieldingEvidenceAnimationRelay nonStrikerEndRelay;

        private MatchFlowCoordinator coordinator;

        public bool Configure(MatchFlowCoordinator matchCoordinator)
        {
            if (matchCoordinator == null || strikerEndIdentity == null ||
                nonStrikerEndIdentity == null || strikerEndRelay == null ||
                nonStrikerEndRelay == null)
                return false;

            if (coordinator != null) coordinator.StateChanged -= HandleStateChanged;
            coordinator = matchCoordinator;
            coordinator.StateChanged -= HandleStateChanged;
            coordinator.StateChanged += HandleStateChanged;
            return ApplyActiveIdentities();
        }

        private void OnDestroy()
        {
            if (coordinator != null) coordinator.StateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(MatchFlowState ignored)
        {
            if (!ApplyActiveIdentities())
                Debug.LogError("Could not synchronize active batter IDs with the fielding/crease proxies.");
        }

        public bool ApplyActiveIdentities()
        {
            if (coordinator == null) return false;
            string strikerId = coordinator.ActiveStrikerId;
            string nonStrikerId = coordinator.ActiveNonStrikerId;
            if (string.IsNullOrWhiteSpace(strikerId) ||
                string.IsNullOrWhiteSpace(nonStrikerId) || strikerId == nonStrikerId)
                return false;

            strikerEndIdentity.SetBatterIdentity(strikerId);
            strikerEndRelay.SetBatterIdentity(strikerId);
            nonStrikerEndIdentity.SetBatterIdentity(nonStrikerId);
            nonStrikerEndRelay.SetBatterIdentity(nonStrikerId);
            return true;
        }
    }
}