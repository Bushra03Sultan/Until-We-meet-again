using System.Collections;
using UnityEngine;

namespace PenguinGame
{
    /// <summary>
    /// INTEGRATION POINT 2 as a component. Call <see cref="NotifySealDefeated"/> from the team's seal boss code
    /// (or wire it to the boss's "on defeated" UnityEvent) and the ending cutscene loads.
    /// The story order is kept: snow, cave with the polar bear, then the beach (Scene_03_Beach) with the seal.
    /// If gameplay already shows the colony's thank-you or the question about the missing friend, set "Ending Starts At"
    /// so each beat plays once and in order.
    /// </summary>
    public class SealDefeatedHandoff : MonoBehaviour
    {
        [Tooltip("FromThanks = full ending. FromQuestion = gameplay already showed the thank-you. FromReveal = gameplay showed the thank-you and the question.")]
        [SerializeField] private EndingEntry endingStartsAt = EndingEntry.FromThanks;
        [Tooltip("Seconds of game time to wait first, for example to let the seal's defeat animation finish. The wait stops while the game is paused.")]
        [SerializeField, Min(0f)] private float delaySeconds;

        private bool fired;

        public EndingEntry EndingStartsAt
        {
            get => endingStartsAt;
            set => endingStartsAt = value;
        }

        public void NotifySealDefeated()
        {
            if (fired) return;
            fired = true;
            if (delaySeconds > 0f) StartCoroutine(LoadAfterDelay());
            else LoadEnding();
        }

        private IEnumerator LoadAfterDelay()
        {
            yield return new WaitForSeconds(delaySeconds);
            LoadEnding();
        }

        private void LoadEnding()
        {
            if (!SceneFlow.OnSealDefeated(endingStartsAt)) fired = false;
        }
    }
}
