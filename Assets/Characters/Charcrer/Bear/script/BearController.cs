using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; // ضروري عشان نتحكم بصور القلوب

public class BearController : MonoBehaviour
{
    [Header("إعدادات الحركة والمسافات")]
    public float chaseRange = 6f;
    public float attackRange = 1.8f;
    public float moveSpeed = 1.2f;

    [Header("إعدادات الهجوم والضرر")]
    public float damage = 1f;
    public float attackDelay = 0.5f;       // وقت انتظار نزول اليد على الأرض
    public float attackCooldown = 1.5f;    // وقت الراحة قبل لا يتحرك أو يضرب ثاني
    public Transform attackPoint;
    public LayerMask playerLayer;

    [Header("الصحة وواجهة القلوب (UI)")]
    public int maxHealth = 5;
    public Transform bearHeartsParent;      // اسحبي مكان قلوب الدب في الـ Canvas هنا
    public GameObject heartContainerPrefab; // اسحبي الـ HeartContainer هنا
    public Transform player;

    // [PenguinMenus integration] off in Level02_IceCave: the bear is a mid-level fight there, and only the seal's defeat ends the level
    [Tooltip("Show BattleResultManager's \"You Win!\" panel when the bear dies. Turn it off when the bear is not the last fight of the level.")]
    public bool showWinScreenOnDeath = true;

    private float currentHealth;
    private bool isDead = false;
    private bool isAttackingRoutine = false;
    private List<Image> heartFills = new List<Image>();

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        currentHealth = maxHealth;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (player == null && GameObject.Find("penguin") != null)
        {
            player = GameObject.Find("penguin").transform;
        }

        // رسم القلوب في الشاشة أول ما تبدأ اللعبة
        CreateHeartsUI();
        UpdateHeartsUI();
    }

    void Update()
    {
        if (isDead || player == null) return;

        float distanceX = Mathf.Abs(player.position.x - transform.position.x);

        // توجيه وجه الدب للبطريق إذا لم يكن يهاجم
        if (distanceX > 0.2f && !isAttackingRoutine)
        {
            spriteRenderer.flipX = player.position.x < transform.position.x;
        }

        // إذا كان الدب في حالة هجوم، نمنعه من الحركة تماماً
        if (isAttackingRoutine)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        // 1. وصل لمسافة الهجوم
        if (distanceX <= attackRange)
        {
            StartCoroutine(AttackRoutine());
        }
        // 2. يلاحق البطريق
        else if (distanceX <= chaseRange)
        {
            float direction = Mathf.Sign(player.position.x - transform.position.x);
            rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
            anim.SetBool("IsWalking", true);
        }
        // 3. بعيد وواقف مكانه
        else
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            anim.SetBool("IsWalking", false);
        }
    }

    IEnumerator AttackRoutine()
    {
        isAttackingRoutine = true;
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        anim.SetBool("IsWalking", false);

        anim.SetTrigger("Attack");
        yield return new WaitForSeconds(attackDelay);

        if (attackPoint != null)
        {
            Collider2D hitPlayer = Physics2D.OverlapCircle(attackPoint.position, attackRange, playerLayer);
            if (hitPlayer != null && PlayerStats.Instance != null)
            {
                PlayerStats.Instance.TakeDamage(damage);
            }
        }

        yield return new WaitForSeconds(attackCooldown);
        isAttackingRoutine = false;
    }

    // --- دوال الصحة والقلوب المدمجة ---

    void CreateHeartsUI()
    {
        if (bearHeartsParent == null || heartContainerPrefab == null) return;

        // تنظيف أي قلوب قديمة قبل الرسم
        foreach (Transform child in bearHeartsParent)
        {
            Destroy(child.gameObject);
        }
        heartFills.Clear();

        for (int i = 0; i < maxHealth; i++)
        {
            GameObject heart = Instantiate(heartContainerPrefab, bearHeartsParent);
            Image[] images = heart.GetComponentsInChildren<Image>();
            if (images.Length > 1)
                heartFills.Add(images[1]);
            else
                heartFills.Add(images[0]);
        }
    }

    void UpdateHeartsUI()
    {
        for (int i = 0; i < heartFills.Count; i++)
        {
            if (heartFills[i] != null)
                heartFills[i].fillAmount = Mathf.Clamp01(currentHealth - i);
        }
    }

    public void TakeDamage(float damageAmount)
    {
        if (isDead) return;

        currentHealth -= damageAmount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        // تحديث القلوب في الشاشة مع كل ضربة
        UpdateHeartsUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        isDead = true;
        StopAllCoroutines();
        rb.linearVelocity = Vector2.zero;
        anim.SetBool("IsWalking", false);
        anim.SetTrigger("Die");
        GetComponent<Collider2D>().enabled = false;
        rb.bodyType = RigidbodyType2D.Kinematic;

        // إخفاء شريط قلوب الدب بالكامل من الشاشة لما يموت
        if (bearHeartsParent != null)
        {
            bearHeartsParent.gameObject.SetActive(false);
        }

        // إظهار شاشة الفوز
        // [PenguinMenus integration] skipped when showWinScreenOnDeath is off (the bear is not the last fight)
        if (showWinScreenOnDeath && BattleResultManager.Instance != null)
        {
            BattleResultManager.Instance.ShowWinScreen();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRange);
    }
}