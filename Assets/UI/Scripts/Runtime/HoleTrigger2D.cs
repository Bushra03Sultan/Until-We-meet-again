using UnityEngine;

namespace PenguinGame
{
    /// <summary>
    /// INTEGRATION POINT 1 as a component. Put it on a trigger collider inside the hole at the end of Level 1.
    /// When the player falls in, Level 2 loads from its beginning. The team's snow level ends at an igloo door instead,
    /// whose ScenePortal goes through SceneFlow too, so this component is only needed if the team adds a hole.
    /// Code can also call <see cref="PlayerFellIntoHole"/> (for example from a UnityEvent) or call SceneFlow.OnPlayerFellIntoHole() directly.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HoleTrigger2D : MonoBehaviour
    {
        [Tooltip("Tag of the player object (or of its Rigidbody2D owner).")]
        [SerializeField] private string playerTag = "Player";

        private bool fired;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (fired) return;
            bool isPlayer = other.CompareTag(playerTag) ||
                            (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(playerTag));
            if (isPlayer) PlayerFellIntoHole();
        }

        public void PlayerFellIntoHole()
        {
            if (fired) return;
            fired = SceneFlow.OnPlayerFellIntoHole();
        }
    }
}
