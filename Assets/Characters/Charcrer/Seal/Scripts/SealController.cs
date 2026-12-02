using System.Collections;
using UnityEngine;

public class SealController : MonoBehaviour
{
    [Header("إعدادات الانتظار والقفز")]
    public float waitDuration = 3f;
    public float jumpForce = 11f;
    public float maxHorizontalJumpSpeed = 7f;
    public bool spriteFacesLeft = true;

    [Header("إعدادات الهجوم والضرر")]
    public float damage = 1f;
    public float slamHitRange = 6f;
    public float knockbackForce = 5f;
    [Range(0.2f, 1.5f)]
    public float attackAnimSpeed = 0.45f;

    [Header("الصحة")]
    public int maxHealth = 5;
    public int currentHealth;

    public int Health
    {
        get => currentHealth;
        set
        {
            currentHealth = value;
            if (heartUI != null) heartUI.UpdateHeartsUI(currentHealth);
            onHealthChangedCallback?.Invoke();
        }
    }

    public int MaxHealth
    {
        get => maxHealth;
        set => maxHealth = value;
    }

    public System.Action onHealthChangedCallback;

    [Header("المراجع (تُملأ تلقائياً)")]
    public Transform player;
    public SealHeartUI heartUI;
    public SealSound sealSound;

    private enum SealState { Waiting, Jumping, Dead }
    private SealState currentState = SealState.Waiting;

    private Rigidbody2D rb;
    private Animator animator;
    private Collider2D sealCollider;
    private SpriteRenderer spriteRenderer;
    private Color originalColor = Color.white;
    private float initialScaleX;
    private float stateTimer;
    private float airTimer;
    private bool hasLandedThisJump;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        sealCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        sealSound = GetComponent<SealSound>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;

        initialScaleX = Mathf.Abs(transform.localScale.x);
        currentHealth = maxHealth;

        if (rb != null)
            rb.freezeRotation = true;

        if (sealCollider != null)
            sealCollider.isTrigger = false;
    }

    void Start()
    {
        currentHealth = maxHealth;

        if (sealSound == null)
            sealSound = GetComponent<SealSound>();

        if (heartUI == null)
            heartUI = GetComponent<SealHeartUI>();
        if (heartUI == null)
            heartUI = FindAnyObjectByType<SealHeartUI>(FindObjectsInactive.Include);

        if (heartUI != null)
        {
            heartUI.CreateHeartsUI(maxHealth);
            heartUI.UpdateHeartsUI(currentHealth);
        }

        onHealthChangedCallback?.Invoke();

        if (player == null)
        {
            GameObject penguinObj = GameObject.Find("penguin");
            if (penguinObj == null)
                penguinObj = GameObject.FindGameObjectWithTag("Player");
            if (penguinObj != null)
                player = penguinObj.transform;
        }

        currentState = SealState.Waiting;
        stateTimer = waitDuration;
    }

    void Update()
    {
        if (currentState == SealState.Dead || player == null)
            return;

        if (currentState == SealState.Waiting)
        {
            FacePlayer();

            if (animator != null)
            {
                animator.speed = 1f;
                SetBoolSafe("isJumping", false);
            }

            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                StartJump();
            }
        }
        else if (currentState == SealState.Jumping)
        {
            airTimer += Time.deltaTime;

            if (airTimer > 0.25f && rb != null && rb.linearVelocity.y <= 0.05f && IsTouchingGround())
            {
                OnJumpFinished();
            }
        }
    }

    private void StartJump()
    {
        currentState = SealState.Jumping;
        airTimer = 0f;
        hasLandedThisJump = false;

        FacePlayer();

        // تشغيل صوت هجوم الفقمة
        if (sealSound != null)
            sealSound.PlayRoar();

        if (animator != null)
        {
            animator.speed = attackAnimSpeed;
            SetTriggerSafe("Attack");
            SetBoolSafe("isJumping", true);
        }

        if (rb != null && player != null)
        {
            float gravity = Mathf.Abs(Physics2D.gravity.y * rb.gravityScale);
            if (gravity < 0.01f) gravity = 9.81f;

            float flightTime = (2f * jumpForce) / gravity;
            float deltaX = player.position.x - transform.position.x;
            float vx = Mathf.Clamp(deltaX / Mathf.Max(flightTime, 0.2f), -maxHorizontalJumpSpeed, maxHorizontalJumpSpeed);

            rb.linearVelocity = new Vector2(vx, jumpForce);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CheckGroundLanding(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        CheckGroundLanding(collision);
    }

    private void CheckGroundLanding(Collision2D collision)
    {
        if (currentState != SealState.Jumping || hasLandedThisJump || airTimer < 0.25f)
            return;

        if (player != null && collision.transform == player)
            return;

        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                OnJumpFinished();
                break;
            }
        }
    }

    private bool IsTouchingGround()
    {
        if (sealCollider == null) return false;

        Vector2 boxCenter = new Vector2(sealCollider.bounds.center.x, sealCollider.bounds.min.y - 0.05f);
        Vector2 boxSize = new Vector2(sealCollider.bounds.size.x * 0.8f, 0.1f);

        Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);
        foreach (Collider2D hit in hits)
        {
            if (hit.gameObject != gameObject && !hit.isTrigger && (player == null || hit.transform != player))
            {
                return true;
            }
        }
        return false;
    }

    private void OnJumpFinished()
    {
        if (hasLandedThisJump) return;
        hasLandedThisJump = true;

        if (rb != null)
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        if (animator != null)
        {
            animator.speed = 1f;
            SetBoolSafe("isJumping", false);
        }

        // تشغيل صوت الارتطام بالأرض
        if (sealSound != null)
            sealSound.PlaySlam();

        HurtPenguin();

        currentState = SealState.Waiting;
        stateTimer = waitDuration;
    }

    private void HurtPenguin()
    {
        if (player == null) return;

        // 1. قياس موضع القدمين على الأرض بدقة من قاع الكولايدر
        Collider2D playerCol = player.GetComponentInParent<Collider2D>();
        float sealFeetY = (sealCollider != null) ? sealCollider.bounds.min.y : transform.position.y;
        float playerFeetY = (playerCol != null) ? playerCol.bounds.min.y : player.position.y;

        // فرق الارتفاع بين مستوى قدمي الفقمة ومستوى قدمي البطريق
        float verticalDifference = Mathf.Abs(sealFeetY - playerFeetY);

        // إذا كان البطريق قافزاً في الهواء أو كانت الفقمة في منصة مرتفعة فوقه -> لا يتضرر
        if (verticalDifference > 0.7f)
        {
            StartCoroutine(ShakeCamera(0.18f, 0.12f));
            return;
        }

        // 2. الاثنان على نفس الأرضية وضمن مدى الضربة -> يتلقى البطريق الضرر
        float horizontalDistance = Mathf.Abs(transform.position.x - player.position.x);
        if (horizontalDistance <= slamHitRange)
        {
            PlayerStats stats = player.GetComponentInParent<PlayerStats>();
            if (stats == null)
                stats = PlayerStats.Instance;

            if (stats != null)
            {
                stats.TakeDamage(damage);
            }

            Rigidbody2D playerRb = player.GetComponentInParent<Rigidbody2D>();
            if (playerRb != null)
            {
                float pushDir = Mathf.Sign(player.position.x - transform.position.x);
                if (pushDir == 0) pushDir = 1f;
                playerRb.AddForce(new Vector2(pushDir * knockbackForce, 2f), ForceMode2D.Impulse);
            }
        }

        StartCoroutine(ShakeCamera(0.18f, 0.12f));
    }

    private void FacePlayer()
    {
        if (player == null) return;

        bool playerIsRight = player.position.x > transform.position.x;
        float targetSign = spriteFacesLeft ? (playerIsRight ? -1f : 1f) : (playerIsRight ? 1f : -1f);

        transform.localScale = new Vector3(targetSign * initialScaleX, transform.localScale.y, transform.localScale.z);
    }

    public void TakeDamage(int dmg) => TakeDamage((float)dmg);
    public void Damage(float dmg) => TakeDamage(dmg);
    public void Damage(int dmg) => TakeDamage((float)dmg);

    public void TakeDamage(float dmg)
    {
        if (currentState == SealState.Dead) return;

        currentHealth = Mathf.Max(0, currentHealth - Mathf.RoundToInt(dmg));

        if (heartUI != null)
            heartUI.UpdateHeartsUI(currentHealth);

        onHealthChangedCallback?.Invoke();
        StartCoroutine(HitFlash());

        if (currentHealth <= 0)
        {
            Die();
        }
        else if (sealSound != null)
        {
            // تشغيل صوت تألم الفقمة
            sealSound.PlayHurt();
        }
    }

    private IEnumerator HitFlash()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 1f);
        yield return new WaitForSeconds(0.12f);
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    private void Die()
    {
        if (currentState == SealState.Dead) return;
        currentState = SealState.Dead;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        if (sealCollider != null)
            sealCollider.enabled = false;

        if (heartUI != null)
            heartUI.HideHearts();

        // تشغيل صوت موت الفقمة
        if (sealSound != null)
            sealSound.PlayDie();

        if (animator != null)
        {
            animator.speed = 1f;
            SetBoolSafe("isJumping", false);
            SetTriggerSafe("Die");
        }

        Destroy(gameObject, 1.5f);
    }

    private IEnumerator ShakeCamera(float duration, float magnitude)
    {
        Camera cam = Camera.main;
        if (cam == null) yield break;

        Vector3 originalPos = cam.transform.localPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;
            cam.transform.localPosition = new Vector3(originalPos.x + x, originalPos.y + y, originalPos.z);
            elapsed += Time.deltaTime;
            yield return null;
        }

        cam.transform.localPosition = originalPos;
    }

    private void SetTriggerSafe(string paramName)
    {
        if (animator == null) return;
        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == paramName && param.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(paramName);
                return;
            }
        }
    }

    private void SetBoolSafe(string paramName, bool value)
    {
        if (animator == null) return;
        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == paramName && param.type == AnimatorControllerParameterType.Bool)
            {
                animator.SetBool(paramName, value);
                return;
            }
        }
    }
}