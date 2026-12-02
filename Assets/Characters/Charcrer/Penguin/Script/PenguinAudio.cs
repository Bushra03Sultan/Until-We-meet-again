using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PenguinAudio : MonoBehaviour
{
    [Header("ملفات أصوات البطريق (.wav)")]
    public AudioClip jumpSound;            // صوت القفز
    public AudioClip slideSound;           // صوت التزحلق (يوقف فور انتهاء التزحلق)
    public AudioClip attackSound;          // صوت ضربة البطريق
    public AudioClip hurtSound;            // صوت التألم عند الإصابة
    public AudioClip collectSound;         // صوت أكل السمكة أو أخذ قلب
    public AudioClip stepSound;            // صوت المشي (يوقف فور توقف البطريق)

    [Header("مستوى الصوت")]
    [Range(0f, 1f)]
    public float sfxVolume = 1f;

    [Header("أسماء الحالات في نافذة Animator")]
    public string walkStateName = "penguin_walk";
    public string jumpStateName = "penguin_jump";
    public string slideStateName = "penguin_slide";
    public string attackStateName = "penguin_atack";
    public string hurtStateName = "";

    private AudioSource sfxSource;         // للأصوات اللحظية (قفز، هجوم، ألم)
    private AudioSource loopSource;        // للأصوات المستمرة القابلة للإيقاف الفوري (مشي، تزحلق)
    private Animator anim;

    private bool wasJumping = false;
    private bool wasAttacking = false;
    private bool wasHurting = false;
    private float lastHurtTime = -1f;

    void Awake()
    {
        sfxSource = GetComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        // إنشاء قناة صوتية ثانية تلقائياً للمشي والتزحلق حتى يمكن إيقافهما فوراً
        loopSource = gameObject.AddComponent<AudioSource>();
        loopSource.playOnAwake = false;
        loopSource.loop = true;
        loopSource.spatialBlend = sfxSource.spatialBlend;

        anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (anim == null) return;

        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);

        bool isWalkingNow = !string.IsNullOrEmpty(walkStateName) && stateInfo.IsName(walkStateName);
        bool isJumpingNow = !string.IsNullOrEmpty(jumpStateName) && stateInfo.IsName(jumpStateName);
        bool isSlidingNow = !string.IsNullOrEmpty(slideStateName) && stateInfo.IsName(slideStateName);
        bool isAttackingNow = !string.IsNullOrEmpty(attackStateName) && stateInfo.IsName(attackStateName);
        bool isHurtingNow = !string.IsNullOrEmpty(hurtStateName) && stateInfo.IsName(hurtStateName);

        // 1. الأصوات المستمرة (التزحلق والمشي) - تقف فوراً عند انتهاء الحركة
        AudioClip targetLoopClip = null;
        if (isSlidingNow)
            targetLoopClip = slideSound;
        else if (isWalkingNow)
            targetLoopClip = stepSound;

        if (targetLoopClip != null)
        {
            if (loopSource.clip != targetLoopClip || !loopSource.isPlaying)
            {
                loopSource.clip = targetLoopClip;
                loopSource.volume = sfxVolume;
                loopSource.Play();
            }
        }
        else if (loopSource.isPlaying)
        {
            loopSource.Stop();
            loopSource.clip = null;
        }

        // 2. صوت القفز
        if (isJumpingNow && !wasJumping)
            PlayJump();
        wasJumping = isJumpingNow;

        // 3. صوت الهجوم
        if (isAttackingNow && !wasAttacking)
            PlayAttack();
        wasAttacking = isAttackingNow;

        // 4. صوت التألم
        if (isHurtingNow && !wasHurting)
            PlayHurt();
        wasHurting = isHurtingNow;
    }

    public void TakeDamage(int amount)
    {
        PlayHurt();
    }

    public void PlayJump()
    {
        PlayClip(jumpSound);
    }

    public void PlayAttack()
    {
        PlayClip(attackSound);
    }

    public void PlayHurt()
    {
        if (Time.time - lastHurtTime < 0.2f) return;
        lastHurtTime = Time.time;

        PlayClip(hurtSound);
        SendMessage("OnPenguinHurt", SendMessageOptions.DontRequireReceiver);
    }

    public void PlayCollect()
    {
        PlayClip(collectSound);
    }

    private void PlayClip(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, sfxVolume);
        }
    }

    void OnDisable()
    {
        if (loopSource != null && loopSource.isPlaying)
            loopSource.Stop();
    }
}