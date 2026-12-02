using System.Collections;
using UnityEngine;

public class PenguinVictoryManager : MonoBehaviour
{
    [Header("المراجع (تُملأ تلقائياً إذا تُركت فارغة)")]
    [Tooltip("اسحبي كائن الفقمة (Seal) هنا")]
    public SealController targetSeal;
    [Tooltip("اسحبي كائن البطريق (penguin) هنا")]
    public Transform penguin;

    [Header("إعدادات شاشة الفوز")]
    [Tooltip("اسحبي لوحة الفوز (WinPanel) من داخل Canvas هنا")]
    public GameObject winPanel;
    [Tooltip("المهلة بالثواني لرؤية أنميشن موت الفقمة قبل ظهور شاشة الفوز")]
    public float winScreenDelay = 1.2f;
    [Tooltip("صوت الفوز (اختياري)")]
    public AudioClip victorySound;
    [Tooltip("إيقاف حركة اللعبة مؤقتاً عند ظهور شاشة الفوز")]
    public bool pauseGameOnWin = false;

    private bool victoryTriggered;
    private bool winShown;

    void Start()
    {
        // البحث التلقائي عن الفقمة إذا لم تُربط في Inspector
        if (targetSeal == null)
            targetSeal = GetComponent<SealController>();
        if (targetSeal == null)
            targetSeal = FindAnyObjectByType<SealController>();

        // البحث التلقائي عن البطريق
        if (penguin == null)
        {
            GameObject penguinObj = GameObject.Find("penguin");
            if (penguinObj == null)
                penguinObj = GameObject.FindGameObjectWithTag("Player");
            if (penguinObj != null)
                penguin = penguinObj.transform;
        }

        // إخفاء شاشة الفوز في بداية المرحلة
        if (winPanel != null)
            winPanel.SetActive(false);
    }

    void Update()
    {
        if (victoryTriggered || targetSeal == null)
            return;

        // رصد هزيمة الفقمة فور وصول صحتها إلى الصفر
        if (targetSeal.currentHealth <= 0)
        {
            victoryTriggered = true;
            PlayPenguinWinAnimation();
            StartCoroutine(ShowVictorySequence());
        }
    }

    private void PlayPenguinWinAnimation()
    {
        if (penguin == null) return;

        Animator penguinAnim = penguin.GetComponent<Animator>();
        if (penguinAnim == null) return;

        foreach (AnimatorControllerParameter param in penguinAnim.parameters)
        {
            if ((param.name == "Win" || param.name == "Victory") &&
                param.type == AnimatorControllerParameterType.Trigger)
            {
                penguinAnim.SetTrigger(param.name);
                break;
            }
        }
    }

    private IEnumerator ShowVictorySequence()
    {
        yield return new WaitForSecondsRealtime(winScreenDelay);
        ActivateWinUI();
    }

    private void ActivateWinUI()
    {
        if (winShown) return;
        winShown = true;

        // البحث التلقائي عن لوحة الفوز إذا لم تُربط يدوياً
        if (winPanel == null)
        {
            Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include);
            foreach (Transform t in allTransforms)
            {
                string objName = t.name.ToLower();
                if (objName.Contains("winpanel") || objName.Contains("victorypanel") ||
                    objName.Contains("winscreen") || objName.Contains("youwin") ||
                    objName == "win" || objName == "victory")
                {
                    winPanel = t.gameObject;
                    break;
                }
            }
        }

        if (winPanel != null)
            winPanel.SetActive(true);

        if (victorySound != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(victorySound, Camera.main.transform.position);

        if (pauseGameOnWin)
            Time.timeScale = 0f;
    }

    // ضمان ظهور شاشة الفوز حتى لو أُضيف السكربت على الفقمة وحُذفت قبل انتهاء المهلة
    private void OnDestroy()
    {
        if (victoryTriggered && !winShown)
            ActivateWinUI();
    }
}