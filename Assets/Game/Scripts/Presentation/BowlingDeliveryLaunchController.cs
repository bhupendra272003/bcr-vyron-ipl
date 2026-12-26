using System;
using UnityEngine;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Converts the touch bowling command into a physics launch.
    /// This is a presentation/gameplay prototype; the authoritative match engine
    /// must still validate the delivery and resolve all cricket rules.
    /// </summary>
    public sealed class BowlingDeliveryLaunchController : MonoBehaviour
    {
        [Header("Scene references")]
        [SerializeField] private CricketBallPhysics ball;
        [SerializeField] private Transform releasePoint;
        [SerializeField] private Transform yorkerEnd;
        [SerializeField] private Transform shortEnd;
        [SerializeField] private Transform pitchRightReference;

        [Header("Flight tuning (metres / seconds)")]
        [SerializeField, Min(0.1f)] private float fastSpeed = 36f;
        [SerializeField, Min(0.1f)] private float swingSpeed = 31f;
        [SerializeField, Min(0.1f)] private float seamSpeed = 33f;
        [SerializeField, Min(0.1f)] private float spinSpeed = 24f;
        [SerializeField, Min(0.05f)] private float minimumFlightTime = 0.42f;
        [SerializeField, Min(0.05f)] private float maximumFlightTime = 0.82f;
        [SerializeField, Min(0f)] private float swingAcceleration = 1.6f;
        [SerializeField, Min(0f)] private float spinStrength = 24f;
        [SerializeField] private bool resetBallOnEnable = true;

        public event Action<BowlingDeliveryCommand> DeliveryLaunched;
        public event Action<Collision> BallContact;
        public event Action<Vector3> BallSettled;

        private float playerSpeedMultiplier = 1f;
        private float playerSwingMultiplier = 1f;
        private float playerSpinMultiplier = 1f;
        private float playerAccuracySpreadMultiplier = 1f;

        public void ConfigurePlayerAttributes(PlayerAttributes attributes)
        {
            playerSpeedMultiplier = PlayerGameplayTuning.BowlingSpeedMultiplier(attributes);
            playerSwingMultiplier = PlayerGameplayTuning.SwingMultiplier(attributes);
            playerSpinMultiplier = PlayerGameplayTuning.SpinMultiplier(attributes);
            playerAccuracySpreadMultiplier = PlayerGameplayTuning.AccuracySpreadMultiplier(attributes);
        }

        private bool isResolving;

        private void OnEnable()
        {
            if (ball != null)
            {
                ball.Bounced += HandleBallContact;
                ball.Stopped += HandleBallStopped;
            }
            if (resetBallOnEnable) ResetBall();
        }

        private void OnDisable()
        {
            if (ball != null)
            {
                ball.Bounced -= HandleBallContact;
                ball.Stopped -= HandleBallStopped;
            }
        }

        public void ResetBall()
        {
            if (ball == null || releasePoint == null) return;
            ball.ResetBall(releasePoint.position);
            isResolving = false;
        }

        public bool TryLaunch(BowlingDeliveryCommand command)
        {
            if (command == null || ball == null || releasePoint == null ||
                yorkerEnd == null || shortEnd == null || pitchRightReference == null ||
                isResolving || ball.IsLaunched)
                return false;

            Vector3 right = pitchRightReference.right;
            right.y = 0f;
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            right.Normalize();

            Vector3 landing = Vector3.Lerp(yorkerEnd.position, shortEnd.position, command.Length01);
            landing += right * command.Line01 * 0.42f * playerAccuracySpreadMultiplier;
            landing.y = yorkerEnd.position.y;

            float baseSpeed = GetBaseSpeed(command.DeliveryType);
            float speed = Mathf.Lerp(baseSpeed * 0.72f, baseSpeed, command.Power01) * playerSpeedMultiplier;
            float distance = Vector3.Distance(releasePoint.position, landing);
            float flightTime = Mathf.Clamp(distance / Mathf.Max(speed, 0.1f), minimumFlightTime, maximumFlightTime);

            Vector3 gravity = Physics.gravity;
            Vector3 initialVelocity = (landing - releasePoint.position - 0.5f * gravity * flightTime * flightTime) / flightTime;

            Vector3 swingDirection = Vector3.Cross(Vector3.up, initialVelocity.normalized).normalized;
            if (command.Line01 < 0f) swingDirection = -swingDirection;
            float swing = command.DeliveryType == BowlingDeliveryType.Swing
                ? swingAcceleration * command.Power01 * playerSwingMultiplier
                : command.DeliveryType == BowlingDeliveryType.Seam ? swingAcceleration * 0.22f * command.Power01 * playerSwingMultiplier : 0f;

            Vector3 spinAxis = command.DeliveryType == BowlingDeliveryType.LegSpin
                ? Vector3.Cross(initialVelocity.normalized, Vector3.up).normalized
                : Vector3.Cross(Vector3.up, initialVelocity.normalized).normalized;
            float spin = command.DeliveryType == BowlingDeliveryType.OffSpin ||
                         command.DeliveryType == BowlingDeliveryType.LegSpin
                ? spinStrength * command.Power01 * playerSpinMultiplier : 0f;

            ball.ResetBall(releasePoint.position);
            ball.ConfigureAerodynamics(swing, swingDirection, spinAxis, spin);
            ball.Launch(initialVelocity, spinAxis * spin * 0.035f);
            isResolving = true;
            DeliveryLaunched?.Invoke(command);
            return true;
        }

        private float GetBaseSpeed(BowlingDeliveryType type)
        {
            switch (type)
            {
                case BowlingDeliveryType.Swing: return swingSpeed;
                case BowlingDeliveryType.Seam: return seamSpeed;
                case BowlingDeliveryType.OffSpin:
                case BowlingDeliveryType.LegSpin: return spinSpeed;
                default: return fastSpeed;
            }
        }

        private void HandleBallContact(Collision collision) => BallContact?.Invoke(collision);

        private void HandleBallStopped(Vector3 position)
        {
            isResolving = false;
            BallSettled?.Invoke(position);
        }
    }
}
