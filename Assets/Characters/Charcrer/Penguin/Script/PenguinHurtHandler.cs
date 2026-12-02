using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public class PenguinHurtHandler : MonoBehaviour
{
    [Header("إعدادات أنميشن تلقي الضربة الأمامية")]
    public string hurtStateName = "penguin_hurt";
    public float detectFrontEnemyRadius = 6.5f;
    public float hurtDuration = 0.35f;
    public float hurtCooldown = 0.9f;

    [Header("اختياري: اسحبي كائن HeartSystem هنا")]
    public GameObject heartSystemObject;

    private Animator anim;
    private float hurtEndTime = 0f;
    private float nextAllowedHurtTime = 0f;
    private int resolvedStateHash = 0;

    private struct NumberTracker
    {
        public MonoBehaviour target;
        public FieldInfo field;
        public bool isFloat;
        public float lastValue;
    }

    private List<NumberTracker> healthTrackers = new List<NumberTracker>();
    private Dictionary<Image, Sprite> lastHeartSprites = new Dictionary<Image, Sprite>();
    private Dictionary<Image, float> lastHeartFills = new Dictionary<Image, float>();
    private int lastActiveHeartVisuals = -1;

    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    void Start()
    {
        SetupHealthTrackers();
        SnapshotHeartUI();
    }

    void Update()
    {
        bool healthDropped = false;

        // 1. مراقبة نقصان متغيرات القلوب أو الصحة فقط
        for (int i = 0; i < healthTrackers.Count; i++)
        {
            NumberTracker tracker = healthTrackers[i];
            if (tracker.target == null) continue;

            float currentVal = tracker.isFloat
                ? (float)tracker.field.GetValue(tracker.target)
                : (int)tracker.field.GetValue(tracker.target);

            if (currentVal < tracker.lastValue - 0.001f)
            {
                healthDropped = true;
            }
            tracker.lastValue = currentVal;
            healthTrackers[i] = tracker;
        }

        // 2. مراقبة نقصان أو تغيّر صور القلوب في الواجهة
        if (CheckHeartUIChanged())
        {
            healthDropped = true;
        }

        if (healthDropped)
        {
            TryPlayFrontHurt();
        }
    }

    void LateUpdate()
    {
        if (Time.time < hurtEndTime && anim != null && resolvedStateHash != 0)
        {
            AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash != resolvedStateHash)
            {
                anim.Play(resolvedStateHash, 0, 0f);
                anim.Update(0f);
            }
        }
    }

    public void OnPenguinHurt() => TryPlayFrontHurt();
    public void TakeDamage() => TryPlayFrontHurt();
    public void TakeDamage(int amount) => TryPlayFrontHurt();
    public void TakeDamage(float amount) => TryPlayFrontHurt();

    private void SetupHealthTrackers()
    {
        healthTrackers.Clear();
        MonoBehaviour[] allScripts = FindObjectsByType<MonoBehaviour>();

        foreach (MonoBehaviour mb in allScripts)
        {
            if (mb == null || mb == this) continue;
            string typeName = mb.GetType().Name.ToLower();
            string objName = mb.gameObject.name.ToLower();

            bool isPlayerScript = (mb.gameObject == gameObject);
            bool isHealthScript = typeName.Contains("heart") || typeName.Contains("health") || typeName.Contains("life") ||
                                  objName.Contains("heart") || objName.Contains("health");

            if (isPlayerScript || isHealthScript)
            {
                if (heartSystemObject == null && (typeName.Contains("heart") || objName.Contains("heart")))
                    heartSystemObject = mb.gameObject;

                FieldInfo[] fields = mb.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                foreach (FieldInfo f in fields)
                {
                    if (f.FieldType != typeof(int) && f.FieldType != typeof(float)) continue;

                    string fname = f.Name.ToLower();
                    if (fname.Contains("max") || fname.Contains("total") || fname.Contains("start") ||
                        fname.Contains("speed") || fname.Contains("time") || fname.Contains("cooldown") || fname.Contains("delay"))
                        continue;

                    // يطابق متغيرات الصحة والقلوب حصراً
                    if (fname.Contains("life") || fname.Contains("live") || fname.Contains("health") ||
                        fname.Contains("heart") || fname.Contains("hp"))
                    {
                        bool isFloat = (f.FieldType == typeof(float));
                        float val = isFloat ? (float)f.GetValue(mb) : (int)f.GetValue(mb);
                        healthTrackers.Add(new NumberTracker
                        {
                            target = mb,
                            field = f,
                            isFloat = isFloat,
                            lastValue = val
                        });
                    }
                }
            }
        }
    }

    private void SnapshotHeartUI()
    {
        lastHeartSprites.Clear();
        lastHeartFills.Clear();
        if (heartSystemObject == null) return;

        int activeCount = 0;
        Image[] uiImages = heartSystemObject.GetComponentsInChildren<Image>(true);
        foreach (Image img in uiImages)
        {
            if (img.gameObject == heartSystemObject) continue;
            lastHeartSprites[img] = img.sprite;
            lastHeartFills[img] = img.fillAmount;
            if (img.gameObject.activeInHierarchy && img.enabled)
                activeCount++;
        }
        lastActiveHeartVisuals = activeCount;
    }

    private bool CheckHeartUIChanged()
    {
        if (heartSystemObject == null) return false;

        bool changed = false;
        int activeCount = 0;
        Image[] uiImages = heartSystemObject.GetComponentsInChildren<Image>(true);

        foreach (Image img in uiImages)
        {
            if (img.gameObject == heartSystemObject) continue;

            if (lastHeartSprites.TryGetValue(img, out Sprite prevSprite) && img.sprite != prevSprite)
                changed = true;

            if (lastHeartFills.TryGetValue(img, out float prevFill) && img.fillAmount < prevFill - 0.01f)
                changed = true;

            lastHeartSprites[img] = img.sprite;
            lastHeartFills[img] = img.fillAmount;

            if (img.gameObject.activeInHierarchy && img.enabled)
                activeCount++;
        }

        if (lastActiveHeartVisuals != -1 && activeCount < lastActiveHeartVisuals)
            changed = true;

        lastActiveHeartVisuals = activeCount;
        return changed;
    }

    private bool IsGroundEnemyNearby()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, detectFrontEnemyRadius);
        foreach (Collider2D hit in hits)
        {
            if (hit.transform.IsChildOf(transform)) continue;

            if (hit.GetComponentInParent<EagleController>() != null ||
                hit.transform.root.name.ToLower().Contains("eagle"))
            {
                continue;
            }

            Transform rootObj = hit.transform.root;
            string objName = rootObj.name.ToLower();

            if (hit.CompareTag("Enemy") ||
                rootObj.CompareTag("Enemy") ||
                objName.Contains("bear") ||
                objName.Contains("seal") ||
                objName.Contains("boss"))
            {
                return true;
            }
        }
        return false;
    }

    private int GetValidHurtStateHash()
    {
        if (anim == null) return 0;

        string[] candidates = { hurtStateName, "penguin_hurt", "penguin_Hurt", "Hurt", "hurt" };
        foreach (string stateName in candidates)
        {
            if (string.IsNullOrEmpty(stateName)) continue;
            int hash = Animator.StringToHash(stateName);
            if (anim.HasState(0, hash))
                return hash;
        }
        return 0;
    }

    public void TryPlayFrontHurt()
    {
        if (Time.time < nextAllowedHurtTime) return;
        if (!IsGroundEnemyNearby()) return;

        resolvedStateHash = GetValidHurtStateHash();
        if (resolvedStateHash == 0) return;

        nextAllowedHurtTime = Time.time + hurtCooldown;
        hurtEndTime = Time.time + hurtDuration;

        anim.Play(resolvedStateHash, 0, 0f);
        anim.Update(0f);
    }
}