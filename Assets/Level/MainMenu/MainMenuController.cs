using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    public Button continueButton; // اسحبي زر Continue هنا في الـ Inspector

    void Start()
    {
        RefreshContinueButton();
    }

    public void RefreshContinueButton()
    {
        if (continueButton != null)
        {
            // يتفعّل فقط إذا كان هناك تقدم محفوظ وأكبر من 0
            int savedScene = PlayerPrefs.GetInt("SavedScene", 0);
            continueButton.interactable = PlayerPrefs.HasKey("SavedScene") && savedScene > 0;
        }
    }

    // 1. زر Start: يصفّر العداد القديم ويبدأ جولة جديدة من Scene_01
    public void StartGame()
    {
        Time.timeScale = 1f;

        // تصفير العداد والتقدم القديم بالكامل
        PlayerPrefs.DeleteKey("SavedScene");
        PlayerPrefs.SetInt("SavedScene", 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene(1);
    }

    // 2. زر Continue: يكمل من آخر مشهد وصلتِ له في الجولة الحالية
    public void ContinueGame()
    {
        Time.timeScale = 1f;
        int savedScene = PlayerPrefs.GetInt("SavedScene", 1);
        if (savedScene > 0 && savedScene < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(savedScene);
        }
    }

    // 3. زر Exit: يغلق اللعبة
    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Game Quit!");
    }
}