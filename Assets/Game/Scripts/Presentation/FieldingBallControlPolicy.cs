using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Pure validation and trajectory helpers for controlled fielder ball handling.</summary>
    public static class FieldingBallControlPolicy
    {
        public static bool CanCollect(Vector3 fielderPosition, Vector3 ballPosition,
            Vector3 ballVelocity, float collectionRadius, float maximumCollectionSpeed)
        {
            if (!IsFinite(fielderPosition) || !IsFinite(ballPosition) || !IsFinite(ballVelocity) ||
                !IsFinite(collectionRadius) || !IsFinite(maximumCollectionSpeed) ||
                collectionRadius <= 0f || maximumCollectionSpeed < 0f)
                return false;

            return (fielderPosition - ballPosition).sqrMagnitude <= collectionRadius * collectionRadius &&
                   ballVelocity.sqrMagnitude <= maximumCollectionSpeed * maximumCollectionSpeed;
        }

        public static bool TryCalculateThrowVelocity(Vector3 origin, Vector3 target,
            float releaseSpeed, float loft, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (!IsFinite(origin) || !IsFinite(target) || !IsFinite(releaseSpeed) ||
                !IsFinite(loft) || releaseSpeed <= 0f || loft < 0f || loft > 1f)
                return false;

            Vector3 direction = target - origin;
            if (direction.sqrMagnitude < 0.0001f) return false;
            direction.Normalize();
            Vector3 launchDirection = (direction + Vector3.up * loft).normalized;
            velocity = launchDirection * releaseSpeed;
            return IsFinite(velocity);
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
    }
}