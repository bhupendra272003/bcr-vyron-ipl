using System;
using UnityEngine;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    public enum ShotTimingGrade { Early, Good, Perfect, Late }

    public struct ShotContactResult
    {
        public BattingShotType ShotType { get; }
        public ShotDirection Direction { get; }
        public ShotTimingGrade TimingGrade { get; }
        public float TimingQuality01 { get; }
        public float IncomingSpeed { get; }
        public Vector3 OutgoingVelocity { get; }

        public ShotContactResult(BattingShotCommand command, ShotTimingGrade grade, float quality, float incomingSpeed, Vector3 outgoingVelocity)
        {
            ShotType = command.ShotType;
            Direction = command.Direction;
            TimingGrade = grade;
            TimingQuality01 = quality;
            IncomingSpeed = incomingSpeed;
            OutgoingVelocity = outgoingVelocity;
        }
    }

    /// <summary>
    /// Place on the bat collider object. The bat collider must be non-trigger and
    /// participate in physics collisions with the cricket ball.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BattingContactController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchInputRouter inputRouter;
        [SerializeField] private Transform shotDirectionReference;
        [Header("Shot tuning")]
        [SerializeField, Min(0.01f)] private float idealInputLeadSeconds = 0.14f;
        [SerializeField, Min(0.01f)] private float timingToleranceSeconds = 0.22f;
        [SerializeField, Min(0f)] private float minimumOutgoingSpeed = 5f;
        [SerializeField, Min(0f)] private float maximumOutgoingSpeed = 42f;
        [SerializeField, Range(0f, 1f)] private float defensivePower = 0.28f;
        [SerializeField, Range(0f, 1f)] private float groundPower = 0.72f;
        [SerializeField, Range(0f, 1f)] private float loftPower = 0.9f;
        [SerializeField, Min(0f)] private float loftLaunchAngle = 42f;
        [SerializeField, Min(0f)] private float groundLaunchAngle = 7f;
        [SerializeField] private bool requireShotInput = true;

        public void ConfigurePlayerAttributes(PlayerAttributes attributes)
        {
            playerPowerMultiplier = PlayerGameplayTuning.BattingPowerMultiplier(attributes);
            playerTimingToleranceMultiplier = PlayerGameplayTuning.TimingToleranceMultiplier(attributes);
        }

        public event Action<ShotContactResult> ShotContactResolved;
        public event Action<Collision> NonBallCollision;

        private float playerPowerMultiplier = 1f;
        private float playerTimingToleranceMultiplier = 1f;
        private BattingShotCommand pendingCommand;
        private bool contactConsumed;

        private void OnEnable()
        {
            if (inputRouter != null) inputRouter.ShotRequested += QueueShot;
        }

        private void OnDisable()
        {
            if (inputRouter != null) inputRouter.ShotRequested -= QueueShot;
        }

        public void QueueShot(BattingShotCommand command)
        {
            if (command == null) return;
            pendingCommand = command;
            contactConsumed = false;
        }

        public void ClearPendingShot()
        {
            pendingCommand = null;
            contactConsumed = false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (contactConsumed) return;
            CricketBallPhysics cricketBall = collision.collider.GetComponentInParent<CricketBallPhysics>();
            if (cricketBall == null)
            {
                NonBallCollision?.Invoke(collision);
                return;
            }

            if (requireShotInput && pendingCommand == null) return;
            BattingShotCommand command = pendingCommand ??
                new BattingShotCommand(BattingShotType.Defensive, ShotDirection.Straight, Time.unscaledTime);

            Rigidbody ballBody = cricketBall.Body;
            if (ballBody == null) return;

            float incomingSpeed = collision.relativeVelocity.magnitude;
            float elapsed = Time.unscaledTime - command.InputTime;
            float quality = ShotTimingEvaluator.EvaluateQuality(elapsed, idealInputLeadSeconds, timingToleranceSeconds * playerTimingToleranceMultiplier);
            ShotTimingGrade grade = ShotTimingEvaluator.GetGrade(elapsed, idealInputLeadSeconds, timingToleranceSeconds * playerTimingToleranceMultiplier);

            Vector3 forward = shotDirectionReference != null ? shotDirectionReference.forward : transform.forward;
            Vector3 right = shotDirectionReference != null ? shotDirectionReference.right : transform.right;
            forward.y = 0f;
            right.y = 0f;
            forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
            right = right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;

            Vector3 direction = GetShotDirection(command.Direction, forward, right);
            float launchAngle = command.ShotType == BattingShotType.Loft ? loftLaunchAngle :
                command.ShotType == BattingShotType.Ground ? groundLaunchAngle : 2f;
            float power = command.ShotType == BattingShotType.Loft ? loftPower :
                command.ShotType == BattingShotType.Ground ? groundPower : defensivePower;

            float baseSpeed = Mathf.Clamp(incomingSpeed * power, minimumOutgoingSpeed, maximumOutgoingSpeed);
            float timingMultiplier = Mathf.Lerp(0.45f, 1.15f, quality);
            float outgoingSpeed = Mathf.Clamp(baseSpeed * timingMultiplier * playerPowerMultiplier, minimumOutgoingSpeed, maximumOutgoingSpeed);
            Vector3 outgoing = Quaternion.AngleAxis(launchAngle, Vector3.Cross(direction, Vector3.up).normalized) * direction;
            outgoing = outgoing.normalized * outgoingSpeed;

            ballBody.isKinematic = false;
            ballBody.velocity = outgoing;
            contactConsumed = true;
            pendingCommand = null;

            ShotContactResolved?.Invoke(new ShotContactResult(command, grade, quality, incomingSpeed, outgoing));
        }

        private static Vector3 GetShotDirection(ShotDirection shot, Vector3 forward, Vector3 right)
        {
            float yaw;
            switch (shot)
            {
                case ShotDirection.Point: yaw = 70f; break;
                case ShotDirection.Cover: yaw = 35f; break;
                case ShotDirection.MidOn: yaw = -35f; break;
                case ShotDirection.MidWicket: yaw = -70f; break;
                case ShotDirection.SquareLeg: yaw = -110f; break;
                case ShotDirection.FineLeg: yaw = 180f; break;
                case ShotDirection.ThirdMan: yaw = 110f; break;
                default: yaw = 0f; break;
            }
            float radians = yaw * Mathf.Deg2Rad;
            return (forward * Mathf.Cos(radians) + right * Mathf.Sin(radians)).normalized;
        }
    }

    public static class ShotTimingEvaluator
    {
        public static float EvaluateQuality(float elapsedSeconds, float idealLeadSeconds, float toleranceSeconds)
        {
            float tolerance = Mathf.Max(0.001f, toleranceSeconds);
            float error = Mathf.Abs(elapsedSeconds - idealLeadSeconds);
            return Mathf.Clamp01(1f - error / tolerance);
        }

        public static ShotTimingGrade GetGrade(float elapsedSeconds, float idealLeadSeconds, float toleranceSeconds)
        {
            float error = elapsedSeconds - idealLeadSeconds;
            float tolerance = Mathf.Max(0.001f, toleranceSeconds);
            if (Mathf.Abs(error) <= tolerance * 0.2f) return ShotTimingGrade.Perfect;
            if (Mathf.Abs(error) <= tolerance * 0.65f) return ShotTimingGrade.Good;
            return error < 0f ? ShotTimingGrade.Early : ShotTimingGrade.Late;
        }
    }
}
