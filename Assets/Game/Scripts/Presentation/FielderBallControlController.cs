using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Handles physical possession and release for one fielder. It reports scene evidence
    /// to FieldingEvidenceSceneAdapter; it never adjudicates or changes match scoring.
    /// </summary>
    public sealed class FielderBallControlController : MonoBehaviour
    {
        [SerializeField] private CricketBallPhysics ball;
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [SerializeField] private FielderChaseController fielder;
        [SerializeField] private Transform handAnchor;
        [SerializeField, Min(0.1f)] private float collectionRadius = 1.15f;
        [SerializeField, Min(0f)] private float maximumCollectionSpeed = 8f;
        [SerializeField, Min(1f)] private float throwReleaseSpeed = 22f;
        [SerializeField, Range(0f, 1f)] private float throwLoft = 0.12f;

        public bool HasPossession { get; private set; }

        public bool TryCollectBall()
        {
            if (HasPossession || ball == null || evidenceAdapter == null ||
                fielder == null || handAnchor == null || !evidenceAdapter.HasActiveDelivery ||
                string.IsNullOrWhiteSpace(fielder.FielderPlayerId))
                return false;

            Rigidbody body = ball.Body;
            if (body == null || !FieldingBallControlPolicy.CanCollect(
                transform.position, body.position, body.velocity,
                collectionRadius, maximumCollectionSpeed))
                return false;

            if (!evidenceAdapter.ReportFielderCollection(
                fielder.FielderPlayerId, body.position, true))
                return false;

            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            ball.transform.SetParent(handAnchor, false);
            ball.transform.localPosition = Vector3.zero;
            ball.transform.localRotation = Quaternion.identity;
            HasPossession = true;
            return true;
        }

        public bool TryThrowAt(Transform target)
        {
            if (!HasPossession || target == null || ball == null ||
                evidenceAdapter == null || fielder == null ||
                !evidenceAdapter.HasActiveDelivery)
                return false;

            Vector3 releasePosition = ball.transform.position;
            if (!FieldingBallControlPolicy.TryCalculateThrowVelocity(
                releasePosition, target.position, throwReleaseSpeed, throwLoft,
                out Vector3 releaseVelocity))
                return false;

            if (!evidenceAdapter.ReportFielderThrow(
                fielder.FielderPlayerId, releasePosition, true))
                return false;

            ball.transform.SetParent(null, true);
            Rigidbody body = ball.Body;
            body.isKinematic = false;
            ball.Launch(releaseVelocity, Vector3.zero);
            HasPossession = false;
            return true;
        }

        public void CancelPossession()
        {
            if (!HasPossession || ball == null) return;
            ball.transform.SetParent(null, true);
            Rigidbody body = ball.Body;
            if (body != null)
            {
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = false;
            }
            HasPossession = false;
        }

        private void OnDisable()
        {
            CancelPossession();
        }
    }
}