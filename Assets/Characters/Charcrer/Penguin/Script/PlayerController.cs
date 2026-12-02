using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float slideSpeed = 8f;
    public float jumpForce = 10f;

    [Header("Ground Check")]
    public Transform groundCheckPoint;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Attack Settings")]
    public Transform attackPoint;
    public float attackRange = 0.8f;
    public float attackDamage = 1f;
    public float attackCooldown = 0.5f;
    public LayerMask enemyLayer;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;

    private bool isGrounded;
    private bool isSliding; // نستخدمها للانحناء والتزحلق
    private float horizontalInput;
    private float nextAttackTime = 0f;
    private float attackPointOffsetX;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (attackPoint != null)
        {
            attackPointOffsetX = Mathf.Abs(attackPoint.localPosition.x);
        }
    }

    void Update()
    {
        // 1. استقبال مدخلات الحركة الأفقية (A/D أو الأسهم)
        horizontalInput = Input.GetAxisRaw("Horizontal");

        // 2. القفز (زر المسافة Space) يشتغل فقط إذا مو منحنِ
        if (Input.GetButtonDown("Jump") && isGrounded && !isSliding)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        // 3. الهجوم (زر الفأرة الأيسر أو حرف E)
        // [PenguinMenus integration] a mouse click on a UI button (for example the pause button) must not also attack
        bool clickOnUI = UnityEngine.EventSystems.EventSystem.current != null &&
                         UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        if (((Input.GetMouseButtonDown(0) && !clickOnUI) || Input.GetKeyDown(KeyCode.E)) && Time.time >= nextAttackTime)
        {
            Attack();
            nextAttackTime = Time.time + attackCooldown;
        }

        // 4. الانحناء (Crouch / Slide) - معدل ليعمل مع حرف S أو السهم للأسفل
        if ((Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) && isGrounded)
        {
            isSliding = true;
        }
        else
        {
            isSliding = false;
        }

        // 5. قلب اتجاه البطريق ونقطة الهجوم حسب اتجاه الحركة
        if (horizontalInput > 0)
        {
            spriteRenderer.flipX = false;
            if (attackPoint != null)
                attackPoint.localPosition = new Vector3(attackPointOffsetX, attackPoint.localPosition.y, attackPoint.localPosition.z);
        }
        else if (horizontalInput < 0)
        {
            spriteRenderer.flipX = true;
            if (attackPoint != null)
                attackPoint.localPosition = new Vector3(-attackPointOffsetX, attackPoint.localPosition.y, attackPoint.localPosition.z);
        }

        // 6. تحديث متغيرات الـ Animator
        anim.SetFloat("Speed", Mathf.Abs(horizontalInput));
        anim.SetBool("IsGrounded", isGrounded);
        anim.SetBool("IsSliding", isSliding); // يشغل أنميشن النزول على البطن
    }

    void FixedUpdate()
    {
        // التحقق من ملامسة الأرض
        isGrounded = Physics2D.OverlapCircle(groundCheckPoint.position, groundCheckRadius, groundLayer);

        // تطبيق السرعة: إذا كان منحنياً ولا تضغطين يمين/يسار، سيقف مكانه
        float currentSpeed = isSliding ? slideSpeed : moveSpeed;
        rb.linearVelocity = new Vector2(horizontalInput * currentSpeed, rb.linearVelocity.y);
    }

    void Attack()
    {
        anim.SetTrigger("Attack");

        if (attackPoint == null) return;

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayer);
        foreach (Collider2D enemy in hitEnemies)
        {
            // إذا كان العدو هو الدب
            BearController bear = enemy.GetComponent<BearController>();
            if (bear != null)
            {
                bear.TakeDamage(Mathf.RoundToInt(attackDamage));
            }

            // الإضافة المطلوبة: إذا كان العدو هو الفقمة
            SealController seal = enemy.GetComponent<SealController>();
            if (seal != null)
            {
                seal.TakeDamage(Mathf.RoundToInt(attackDamage));
            }
        }
    }

    // رسم دوائر التحقق في نافذة Scene
    private void OnDrawGizmosSelected()
    {
        if (groundCheckPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheckPoint.position, groundCheckRadius);
        }

        if (attackPoint != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(attackPoint.position, attackRange);
        }
    }
}