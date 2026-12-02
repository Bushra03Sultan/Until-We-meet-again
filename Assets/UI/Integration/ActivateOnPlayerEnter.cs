using UnityEngine;

namespace PenguinGame.Integration
{
    /// <summary>
    /// Turns on the listed behaviours (for example the seal's SealController) when the player enters this trigger.
    /// The team's seal hops toward the penguin from any distance, so the integration only wakes it once the penguin
    /// reaches its part of the beach. Replace it with the team's own boss-arena setup if they make one.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ActivateOnPlayerEnter : MonoBehaviour
    {
        [SerializeField] private Behaviour[] activate = new Behaviour[0];
        [SerializeField] private string playerTag = "Player";

        public bool Activated { get; private set; }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Activated || !other.CompareTag(playerTag)) return;
            Activated = true;
            foreach (var behaviour in activate)
                if (behaviour != null) behaviour.enabled = true;
        }
    }
}
