using UnityEngine;

public class InstructionsMenu : MonoBehaviour
{
    [Header("اسحبي لوحة التعليمات هنا")]
    public GameObject instructionsPanel;

    [Header("إيقاف حركة اللعبة أثناء قراءة التعليمات؟")]
    public bool pauseGameWhileOpen = true;

    // دالة لفتح التعليمات (تُربط بزر التعليمات)
    public void OpenInstructions()
    {
        if (instructionsPanel == null) return;

        instructionsPanel.SetActive(true);

        if (pauseGameWhileOpen)
            Time.timeScale = 0f; // يوقف حركة البطريق والأعداء مؤقتاً
    }

    // دالة لإغلاق التعليمات (تُربط بزر الإغلاق X)
    public void CloseInstructions()
    {
        if (instructionsPanel == null) return;

        instructionsPanel.SetActive(false);

        if (pauseGameWhileOpen)
            Time.timeScale = 1f; // يعيد حركة اللعبة لطبيعتها
    }

    // دالة تبديل (تفتح إذا كانت مغلقة وتغلق إذا كانت مفتوحة - مفيدة لزر واحد)
    public void ToggleInstructions()
    {
        if (instructionsPanel == null) return;

        bool isOpen = !instructionsPanel.activeSelf;
        instructionsPanel.SetActive(isOpen);

        if (pauseGameWhileOpen)
            Time.timeScale = isOpen ? 0f : 1f;
    }
}