/*
-  Author: ariel oliveira [o.arielg@gmail.com]
-  Modified for I-Frames System (3 Seconds Invincibility)
 */

using UnityEngine;
using System.Collections; // مهم عشان نقدر نستخدم المؤقت الزمني

public class PlayerStats : MonoBehaviour
{
    public delegate void OnHealthChangedDelegate();
    public OnHealthChangedDelegate onHealthChangedCallback;

    #region Sigleton
    private static PlayerStats instance;
    public static PlayerStats Instance
    {
        get
        {
            if (instance == null)
                instance = FindAnyObjectByType<PlayerStats>(); // تم حل التحذير هنا
            return instance;
        }
    }
    #endregion

    [SerializeField]
    private float health;
    [SerializeField]
    private float maxHealth;
    [SerializeField]
    private float maxTotalHealth;

    public float Health { get { return health; } }
    public float MaxHealth { get { return maxHealth; } }
    public float MaxTotalHealth { get { return maxTotalHealth; } }

    [Header("إعدادات الحماية (I-Frames)")]
    public float iFrameDuration = 3f;      // مدة الحماية 3 ثواني
    public int numberOfFlashes = 8;        // كم مرة يومض البطريق
    private bool isInvincible = false;     // هل هو محمي الآن؟

    private SpriteRenderer spriteRend;

    void Awake()
    {
        instance = this;
    }
    void Start()
    {
    
        ClampHealth();
        spriteRend = GetComponent<SpriteRenderer>();
    }

    public void Heal(float health)
    {
        this.health += health;
        ClampHealth();
    }

    // هنا عدلنا دالة تلقي الضرر عشان تدعم الحماية
    public void TakeDamage(float dmg)
    {
        // 1. إذا كان محمي، تجاهل الضربة تماماً
        if (isInvincible) return;

        // 2. إذا مو محمي، انقص من دمه
        health -= dmg;
        ClampHealth(); // هذا السطر يحدث الواجهة (القلوب)

        // 3. إذا لسه عايش، شغل نظام الحماية
        if (health > 0)
        {
            StartCoroutine(InvulnerabilityRoutine());
        }
        else
        {
            // 4. إذا وصل الدم صفر، مات البطريق
            Debug.Log("البطريق مات!");

            // إيقاف حركة وتحكم البطريق
            PlayerController controller = GetComponent<PlayerController>();
            if (controller != null) controller.enabled = false;

            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;

            // إظهار شاشة الخسارة
            if (BattleResultManager.Instance != null)
            {
                BattleResultManager.Instance.ShowLoseScreen();
            }
        }
    }

    public void AddHealth()
    {
        if (maxHealth < maxTotalHealth)
        {
            maxHealth += 1;
            health = maxHealth;

            if (onHealthChangedCallback != null)
                onHealthChangedCallback.Invoke();
        }
    }

    void ClampHealth()
    {
        health = Mathf.Clamp(health, 0, maxHealth);

        if (onHealthChangedCallback != null)
            onHealthChangedCallback.Invoke();
    }

    // كود الحماية والوميض
    private IEnumerator InvulnerabilityRoutine()
    {
        isInvincible = true;

        // حساب سرعة الوميض
        float flashDuration = iFrameDuration / (numberOfFlashes * 2);

        for (int i = 0; i < numberOfFlashes; i++)
        {
            // نخليه شفاف ومايل للأحمر
            if (spriteRend != null) spriteRend.color = new Color(1f, 0.5f, 0.5f, 0.5f);
            yield return new WaitForSeconds(flashDuration);

            // نرجعه طبيعي
            if (spriteRend != null) spriteRend.color = Color.white;
            yield return new WaitForSeconds(flashDuration);
        }

        // انتهاء الحماية
        if (spriteRend != null) spriteRend.color = Color.white;
        isInvincible = false;
    }
}