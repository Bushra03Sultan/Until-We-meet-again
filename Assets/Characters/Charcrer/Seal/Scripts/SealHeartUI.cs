using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SealHeartUI : MonoBehaviour
{
    [Header("إعدادات واجهة القلوب (UI)")]
    public Transform sealHeartsParent;       // اسحبي مكان قلوب الزعيم في الـ Canvas هنا
    public GameObject heartContainerPrefab;  // اسحبي بريفاب HeartContainer هنا

    private List<Image> heartFills = new List<Image>();

    public void CreateHeartsUI(int maxHealth)
    {
        if (sealHeartsParent == null || heartContainerPrefab == null) return;

        sealHeartsParent.gameObject.SetActive(true);

        // تنظيف أي قلوب قديمة قبل الرسم
        foreach (Transform child in sealHeartsParent)
        {
            Destroy(child.gameObject);
        }
        heartFills.Clear();

        for (int i = 0; i < maxHealth; i++)
        {
            GameObject heart = Instantiate(heartContainerPrefab, sealHeartsParent);
            Image[] images = heart.GetComponentsInChildren<Image>();
            if (images.Length > 1)
                heartFills.Add(images[1]);
            else
                heartFills.Add(images[0]);
        }
    }

    public void UpdateHeartsUI(float currentHealth)
    {
        for (int i = 0; i < heartFills.Count; i++)
        {
            if (heartFills[i] != null)
                heartFills[i].fillAmount = Mathf.Clamp01(currentHealth - i);
        }
    }

    public void HideHearts()
    {
        if (sealHeartsParent != null)
        {
            sealHeartsParent.gameObject.SetActive(false);
        }
    }
}