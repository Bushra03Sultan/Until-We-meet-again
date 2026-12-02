using System.Collections;
using UnityEngine;

public class EagleController : MonoBehaviour
{
    [Header("إعدادات الطيران والمطاردة")]
    public float chaseRange = 10f;         // المسافة التي يبدأ عندها النسر بملاحقة البطريق
    public float stopChaseRange = 16f;     // المسافة التي إذا تجاوزها البطريق يتوقف النسر عن المطاردة
    public float moveSpeed = 3.8f;         // سرعة طيران النسر
    public float hoverHeight = 2.4f;       // ارتفاع تحليق النسر فوق البطريق
    public float hoverAmplitude = 0.25f;   // مقدار التماوج العمودي أثناء الطيران
    public float hoverFrequency = 3f;      // سرعة التماوج

    [Header("إعدادات الهجوم كل 3 ثواني")]
    public float attackInterval = 3f;      // مدة الطيران قبل كل محاولة هجوم (3 ثواني)
    public int damage = 1;                 // مقدار الضرر على البطريق
    public float diveDuration = 0.35f;     // سرعة النزول للانقضاض
    public float recoverDuration = 0.35f;  // سرعة الارتفاع بعد الهجوم
    public float attackRadius = 0.85f;     // نطاق ضربة المخالب
    public Transform attackPoint;          // نقطة الهجوم عند المخالب
    public LayerMask playerLayer;          // طبقة اللاعب (Player)

    [Header("الهدف")]
    public Transform player;               // كائن البطريق (يتعرف عليه تلقائياً)

    private Rigidbody2D rb;
    private Animator anim;
    private Vector3 startPos;
    private float flyTimer = 0f;
    private bool isChasing = false;
    private bool isAttacking = false;
    private bool facingRight = true;       // رسمة النسر تتجه لليمين افتراضياً

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        startPos = transform.position;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
    }

    void Update()
    {
        if (player == null) return;

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);

        // تفعيل أو إيقاف المطاردة حسب بعد البطريق
        if (distanceToPlayer <= chaseRange)
        {
            isChasing = true;
        }
        else if (distanceToPlayer > stopChaseRange && !isAttacking)
        {
            isChasing = false;
            flyTimer = 0f;
        }

        if (isChasing)
        {
            if (!isAttacking)
            {
                // توجيه النسر ناحية البطريق أثناء الطيران
                if (player.position.x > transform.position.x && !facingRight)
                    Flip();
                else if (player.position.x < transform.position.x && facingRight)
                    Flip();

                // الطيران فوق البطريق وحساب الـ 3 ثواني
                FlyAbovePlayer();
                flyTimer += Time.deltaTime;

                if (flyTimer >= attackInterval)
                {
                    flyTimer = 0f;
                    StartCoroutine(SwoopAttack());
                }
            }
        }
        else if (!isAttacking)
        {
            ReturnAndHover();
        }
    }

    void FlyAbovePlayer()
    {
        float wave = Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
        Vector2 targetPos = new Vector2(player.position.x, player.position.y + hoverHeight + wave);
        transform.position = Vector2.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
    }

    void ReturnAndHover()
    {
        float waveY = startPos.y + Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
        Vector2 homeTarget = new Vector2(startPos.x, waveY);

        if (Mathf.Abs(startPos.x - transform.position.x) > 0.2f)
        {
            if (startPos.x > transform.position.x && !facingRight) Flip();
            else if (startPos.x < transform.position.x && facingRight) Flip();
        }

        transform.position = Vector2.MoveTowards(transform.position, homeTarget, moveSpeed * 0.7f * Time.deltaTime);
    }

    IEnumerator SwoopAttack()
    {
        isAttacking = true;

        if (anim != null)
            anim.SetTrigger("Attack");

        // قفل موقع البطريق لحظة بدء الهجوم حتى يتمكن البطريق من الهروب والمراوغة
        Vector2 diveTarget = new Vector2(player.position.x, player.position.y + 0.2f);
        Vector2 startDivePos = transform.position;
        float elapsed = 0f;

        // النزول السريع نحو البطريق
        while (elapsed < diveDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / diveDuration;
            transform.position = Vector2.Lerp(startDivePos, diveTarget, t);
            yield return null;
        }

        // فحص إصابة البطريق عند المخالب لحظة الوصول
        if (attackPoint != null)
        {
            Collider2D[] hitPlayers = Physics2D.OverlapCircleAll(attackPoint.position, attackRadius, playerLayer);
            foreach (Collider2D p in hitPlayers)
            {
                p.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
            }
        }

        // الارتفاع مجدداً ليبدأ دورة طيران جديدة لمدة 3 ثواني
        Vector2 recoverStart = transform.position;
        Vector2 recoverTarget = new Vector2(transform.position.x, diveTarget.y + hoverHeight);
        float rElapsed = 0f;

        while (rElapsed < recoverDuration)
        {
            rElapsed += Time.deltaTime;
            float t = rElapsed / recoverDuration;
            transform.position = Vector2.Lerp(recoverStart, recoverTarget, t);
            yield return null;
        }

        isAttacking = false;
    }

    void Flip()
    {
        facingRight = !facingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, stopChaseRange);

        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
        }
    }
}