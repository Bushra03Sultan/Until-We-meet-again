using UnityEngine;
using UnityEngine.SceneManagement;
using System.Reflection;

public class AutoHeartTransfer : MonoBehaviour
{
    private const string SavedHealthKey = "PenguinSavedHealth";
    private const string HasSavedKey = "PenguinHasSavedHealth";

    private FieldInfo healthField;
    private MethodInfo clampMethod;

    void Start()
    {
        // إذا كنا في الماين منيو (رقم 0)، يصفر الحفظ عشان اللعبة الجديدة تبدأ كاملة
        if (SceneManager.GetActiveScene().buildIndex == 0)
        {
            PlayerPrefs.DeleteKey(HasSavedKey);
            PlayerPrefs.DeleteKey(SavedHealthKey);
            return;
        }

        if (PlayerStats.Instance == null) return;

        // الوصول لمتغير health ودالة تحديث القلوب في PlayerStats
        healthField = typeof(PlayerStats).GetField("health", BindingFlags.NonPublic | BindingFlags.Instance);
        clampMethod = typeof(PlayerStats).GetMethod("ClampHealth", BindingFlags.NonPublic | BindingFlags.Instance);

        // إذا كان فيه قلوب محفوظة من اللفل السابق، يطبقها ويحدث واجهة القلوب فوراً
        if (healthField != null && PlayerPrefs.GetInt(HasSavedKey, 0) == 1)
        {
            float savedHealth = PlayerPrefs.GetFloat(SavedHealthKey);
            healthField.SetValue(PlayerStats.Instance, savedHealth);

            if (clampMethod != null)
                clampMethod.Invoke(PlayerStats.Instance, null);
        }
    }

    void Update()
    {
        if (PlayerStats.Instance == null) return;

        float current = PlayerStats.Instance.Health;
        if (current > 0f)
        {
            // يحفظ عدد القلوب الحالي باستمرار
            PlayerPrefs.SetFloat(SavedHealthKey, current);
            PlayerPrefs.SetInt(HasSavedKey, 1);
        }
        else
        {
            // إذا مات البطريق، يمسح الحفظ عشان لما يعيد المحاولة يرجع بقلوب كاملة
            PlayerPrefs.DeleteKey(HasSavedKey);
            PlayerPrefs.DeleteKey(SavedHealthKey);
        }
    }
}