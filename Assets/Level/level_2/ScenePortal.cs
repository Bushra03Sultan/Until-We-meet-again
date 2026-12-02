using UnityEngine;
using UnityEngine.SceneManagement;

public class ScenePortal : MonoBehaviour
{
    [SerializeField] private string sceneToLoad;
    private bool isLoading;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isLoading || !other.CompareTag("Player")) return;

        isLoading = true;
        // [PenguinMenus integration] level scenes load through SceneFlow (fade, save for Continue, no double loads);
        // any other scene still loads directly, as before
        if (PenguinGame.SceneFlow.IsLevelScene(sceneToLoad))
            isLoading = PenguinGame.SceneFlow.LoadLevelForScene(sceneToLoad);
        else
            SceneManager.LoadScene(sceneToLoad);
    }
}
