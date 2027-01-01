using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Predicts the first ground-plane intersection of a ball under constant gravity.</summary>
    public static class FieldingTrajectoryPredictor
    {
        public static bool TryPredictGroundIntercept(Vector3 position, Vector3 velocity,
            float groundY, float gravityY, float maximumHorizon, out Vector3 intercept)
        {
            intercept = position;
            if (maximumHorizon <= 0f || float.IsNaN(maximumHorizon) ||
                float.IsInfinity(maximumHorizon) || float.IsNaN(gravityY) || float.IsInfinity(gravityY))
                return false;

            float height = position.y - groundY;
            if (height <= 0f)
            {
                intercept.y = groundY;
                return true;
            }

            float time;
            if (Mathf.Abs(gravityY) < 0.0001f)
            {
                if (velocity.y >= -0.0001f) return false;
                time = -height / velocity.y;
            }
            else
            {
                float a = 0.5f * gravityY;
                float b = velocity.y;
                float c = height;
                float discriminant = b * b - 4f * a * c;
                if (discriminant < 0f) return false;
                float root = Mathf.Sqrt(discriminant);
                float t1 = (-b - root) / (2f * a);
                float t2 = (-b + root) / (2f * a);
                time = float.PositiveInfinity;
                if (t1 > 0f) time = t1;
                if (t2 > 0f && t2 < time) time = t2;
            }

            if (time <= 0f || time > maximumHorizon || float.IsInfinity(time)) return false;
            intercept = position + velocity * time + Vector3.up * (0.5f * gravityY * time * time);
            intercept.y = groundY;
            return true;
        }
    }
}