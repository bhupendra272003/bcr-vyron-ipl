using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Assigns one nearest fielder to the predicted landing point and positions remaining
    /// fielders as nearby support. This is a presentation/AI layer; adjudication remains authoritative.
    /// </summary>
    public sealed class FieldingPositioningCoordinator : MonoBehaviour
    {
        [SerializeField] private Rigidbody ballBody;
        [SerializeField] private FielderChaseController[] fielders;
        [SerializeField] private float groundY;
        [SerializeField, Min(0.1f)] private float predictionHorizon = 3.5f;
        [SerializeField, Min(0.5f)] private float supportRadius = 5f;
        [SerializeField, Min(0.1f)] private float supportAngleDegrees = 42f;
        [SerializeField] private bool positionFieldersOnlyWhileBallMoves = true;

        public int PrimaryFielderIndex { get; private set; } = -1;
        public Vector3 PredictedIntercept { get; private set; }
        public bool HasPredictedIntercept { get; private set; }

        public void Configure(Rigidbody ball, FielderChaseController[] activeFielders, float fieldGroundY)
        {
            ballBody = ball;
            fielders = activeFielders;
            groundY = fieldGroundY;
            HasPredictedIntercept = false;
            PrimaryFielderIndex = -1;
        }

        private void FixedUpdate()
        {
            if (ballBody == null || fielders == null || fielders.Length == 0) return;
            Vector3 velocity = ballBody.velocity;
            if (positionFieldersOnlyWhileBallMoves && velocity.sqrMagnitude < 0.04f) return;

            if (!FieldingTrajectoryPredictor.TryPredictGroundIntercept(ballBody.position, velocity,
                groundY, Physics.gravity.y, predictionHorizon, out Vector3 landing))
            {
                HasPredictedIntercept = false;
                return;
            }

            PredictedIntercept = landing;
            HasPredictedIntercept = true;
            int nearest = -1;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < fielders.Length; i++)
            {
                FielderChaseController fielder = fielders[i];
                if (fielder == null) continue;
                float distance = (fielder.transform.position - landing).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = i;
                }
            }

            PrimaryFielderIndex = nearest;
            if (nearest < 0) return;
            for (int i = 0; i < fielders.Length; i++)
            {
                FielderChaseController fielder = fielders[i];
                if (fielder == null) continue;
                if (i == nearest)
                {
                    fielder.SetTargetPosition(landing);
                    continue;
                }

                int supportSlot = i < nearest ? i : i - 1;
                float angle = supportSlot * supportAngleDegrees * Mathf.Deg2Rad;
                Vector3 supportOffset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * supportRadius;
                fielder.SetTargetPosition(landing + supportOffset);
            }
        }

        public void StopFieldingMovement()
        {
            if (fielders == null) return;
            foreach (FielderChaseController fielder in fielders)
                if (fielder != null) fielder.SetChasing(false);
            PrimaryFielderIndex = -1;
            HasPredictedIntercept = false;
        }
    }
}