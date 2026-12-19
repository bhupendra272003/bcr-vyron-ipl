using System;
using UnityEngine;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Simple fielding-chase prototype. Attach to a fielder root with a Rigidbody
    /// or leave it kinematic and move its transform; match logic owns catches/run-outs.
    /// </summary>
    public sealed class FielderChaseController : MonoBehaviour
    {
        [SerializeField] private Transform ballTarget;
        [SerializeField] private Rigidbody body;
        [SerializeField, Min(0.1f)] private float moveSpeed = 5.5f;
        [SerializeField, Min(0.1f)] private float turnSpeed = 8f;
        [SerializeField, Min(0.1f)] private float stoppingDistance = 0.75f;
        [SerializeField] private bool useRigidbodyMovement = true;
        [SerializeField] private string fielderPlayerId;
        private float fieldingMovementMultiplier = 1f;
        private float catchingControlMultiplier = 1f;
        private Vector3 positionTarget;
        private bool hasPositionTarget;

        public string FielderPlayerId => fielderPlayerId;
        public float FieldingMovementMultiplier => fieldingMovementMultiplier;
        public float CatchingControlMultiplier => catchingControlMultiplier;

        public void SetFielderIdentity(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new ArgumentException("A fielder player ID is required.", nameof(playerId));
            fielderPlayerId = playerId;
        }

        public void ConfigurePlayer(PlayerRecord player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (string.IsNullOrWhiteSpace(player.playerId))
                throw new ArgumentException("A fielder player ID is required.", nameof(player));
            fielderPlayerId = player.playerId;
            fieldingMovementMultiplier = PlayerGameplayTuning.FieldingMovementMultiplier(player.attributes);
            catchingControlMultiplier = PlayerGameplayTuning.CatchingControlMultiplier(player.attributes);
        }

        public event Action<Vector3> ReachedBallArea;
        private bool chasing;
        private bool arrivalRaised;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
        }

        public void SetTarget(Transform target)
        {
            ballTarget = target;
            hasPositionTarget = target != null;
            if (target != null) positionTarget = target.position;
            chasing = hasPositionTarget;
            arrivalRaised = false;
        }

        public void SetChasing(bool value)
        {
            chasing = value && (ballTarget != null || hasPositionTarget);
            if (!chasing) arrivalRaised = false;
        }

        public void SetTargetPosition(Vector3 targetPosition)
        {
            if (!hasPositionTarget || (positionTarget - targetPosition).sqrMagnitude > 0.0225f)
                arrivalRaised = false;
            ballTarget = null;
            positionTarget = targetPosition;
            hasPositionTarget = true;
            chasing = true;
        }

        private void FixedUpdate()
        {
            if (!chasing || (ballTarget == null && !hasPositionTarget)) return;
            Vector3 targetPosition = ballTarget != null ? ballTarget.position : positionTarget;
            Vector3 offset = targetPosition - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance <= stoppingDistance)
            {
                if (!arrivalRaised)
                {
                    arrivalRaised = true;
                    ReachedBallArea?.Invoke(targetPosition);
                }
                return;
            }

            Vector3 direction = offset / distance;
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            if (useRigidbodyMovement && body != null && !body.isKinematic)
            {
                body.MoveRotation(Quaternion.Slerp(body.rotation, targetRotation, turnSpeed * fieldingMovementMultiplier * Time.fixedDeltaTime));
                body.MovePosition(body.position + direction * moveSpeed * fieldingMovementMultiplier * Time.fixedDeltaTime);
            }
            else
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * fieldingMovementMultiplier * Time.fixedDeltaTime);
                transform.position += direction * moveSpeed * fieldingMovementMultiplier * Time.fixedDeltaTime;
            }
        }
    }
}
