using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BattleResultManager : MonoBehaviour
{
    public static BattleResultManager Instance;

    [Header("شاشات الفوز والخسارة")]
    public GameObject winPanel;
    public GameObject losePanel;

    [Header("توقيت الظهور")]
    public float delayBeforeShow = 1.5f;

    private bool isGameEnded = false;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
    }

    public void ShowWinScreen()
    {
        if (isGameEnded) return;
        isGameEnded = true;
        StartCoroutine(ShowPanelRoutine(winPanel));
    }

    public void ShowLoseScreen()
    {
        if (isGameEnded) return;
        isGameEnded = true;
        StartCoroutine(ShowPanelRoutine(losePanel));
    }

    IEnumerator ShowPanelRoutine(GameObject panel)
    {
        yield return new WaitForSeconds(delayBeforeShow);
        if (panel != null)
        {
            panel.SetActive(true);
        }
    }

    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadNextLevel()
    {
        int nextScene = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextScene < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextScene);
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }
}
