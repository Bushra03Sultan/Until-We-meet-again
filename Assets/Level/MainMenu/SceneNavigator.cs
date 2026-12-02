using UnityEngine;
using UnityEngine.SceneManagement;
using PenguinGame; // مهم جداً للوصول إلى ProgressSave و SceneFlow

public class SceneNavigator : MonoBehaviour
{
    public void LoadNextScene()
    {
        Time.timeScale = 1f;
        int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;

        if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            PlayerPrefs.SetInt("SavedScene", nextSceneIndex);
            PlayerPrefs.Save();
            SceneManager.LoadScene(nextSceneIndex);
        }
        else
        {
            // تصفير حفظ SceneFlow و ContinueInfo بالكامل بعد Scene_31
            ProgressSave.Clear();
            PlayerPrefs.DeleteKey("SavedScene");
            PlayerPrefs.DeleteKey("SavedHearts");
            PlayerPrefs.Save();

            // العودة للقائمة الرئيسية عبر SceneFlow (أو مباشرة إذا لم يتوفر الإعداد)
            if (!SceneFlow.CompleteSessionAndReturnToMainMenu())
            {
                SceneManager.LoadScene(0);
            }
        }
    }
}