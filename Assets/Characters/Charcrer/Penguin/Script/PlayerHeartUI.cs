using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHeartUI : MonoBehaviour
{
    public Transform playerHeartsParent;
    public GameObject heartContainerPrefab;

    private List<Image> heartFills = new List<Image>();
    private PlayerStats stats;

    void Start()
    {
        if (playerHeartsParent == null)
            playerHeartsParent = transform;

        GameObject penguinObj = GameObject.Find("penguin");
        if (penguinObj != null)
            stats = penguinObj.GetComponent<PlayerStats>();

        if (stats == null)
            stats = PlayerStats.Instance;

        if (stats != null)
        {
            stats.onHealthChangedCallback += UpdateHeartsUI;
            CreateHeartsUI((int)stats.MaxHealth);
            UpdateHeartsUI();
        }
    }

    void OnDestroy()
    {
        if (stats != null)
            stats.onHealthChangedCallback -= UpdateHeartsUI;
    }

    public void CreateHeartsUI(int maxHealth)
    {
        if (playerHeartsParent == null || heartContainerPrefab == null) return;

        foreach (Transform child in playerHeartsParent)
            Destroy(child.gameObject);

        heartFills.Clear();

        for (int i = 0; i < maxHealth; i++)
        {
            GameObject heart = Instantiate(heartContainerPrefab, playerHeartsParent);
            Image[] images = heart.GetComponentsInChildren<Image>();
            if (images.Length > 1)
                heartFills.Add(images[1]);
            else if (images.Length == 1)
                heartFills.Add(images[0]);
        }
    }

    public void UpdateHeartsUI()
    {
        if (stats == null) return;

        if (heartFills.Count != (int)stats.MaxHealth)
            CreateHeartsUI((int)stats.MaxHealth);

        for (int i = 0; i < heartFills.Count; i++)
        {
            if (heartFills[i] != null)
                heartFills[i].fillAmount = Mathf.Clamp01(stats.Health - i);
        }
    }
}