using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Stable batter identity plus the physical bat/foot collider used for crease overlap.</summary>
    public sealed class BatterGroundingIdentity : MonoBehaviour
    {
        [SerializeField] private string batterId;
        [SerializeField] private BatterGroundContactSensor groundContact;
        [SerializeField] private Collider[] groundingParts;

        public string BatterId => batterId;

        public void SetBatterIdentity(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new System.ArgumentException("A batter identity is required.", nameof(playerId));
            batterId = playerId;
        }
        public bool IsGrounded => groundContact != null && groundContact.IsGrounded;
        public Collider[] GroundingParts => groundingParts;
    }
}
