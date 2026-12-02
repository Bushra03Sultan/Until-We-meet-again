using UnityEngine;
using UnityEngine.SceneManagement;

public class WaterDeathTrigger : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            // [PenguinMenus integration] level scenes restart through SceneFlow (fade, no double reloads); other scenes reload directly, as before
            if (PenguinGame.SceneFlow.IsLevelScene(SceneManager.GetActiveScene().name))
                PenguinGame.SceneFlow.RestartCurrentLevel();
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
