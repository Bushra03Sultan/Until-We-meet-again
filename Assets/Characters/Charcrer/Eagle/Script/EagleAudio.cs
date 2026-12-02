using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class EagleAudio : MonoBehaviour
{
    [Header("إعدادات صوت هجوم النسر")]
    public AudioClip attackSound;          // ملف صوت صرخة أو انقضاض النسر (.wav)
    [Range(0f, 1f)]
    public float attackVolume = 1f;        // مستوى الصوت

    private AudioSource audioSource;
    private Animator anim;
    private bool wasAttacking = false;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        anim = GetComponent<Animator>();

        // ضمان عدم اشتغال الصوت تلقائياً عند بداية المرحلة
        audioSource.playOnAwake = false;
    }

    void Update()
    {
        if (anim == null) return;

        // يشتغل الصوت تلقائياً مرة واحدة لحظة دخول أنميشن Eagle_Attack
        bool isAttackingNow = anim.GetCurrentAnimatorStateInfo(0).IsName("Eagle_Attack");

        if (isAttackingNow && !wasAttacking)
        {
            PlayAttackSound();
        }

        wasAttacking = isAttackingNow;
    }

    public void PlayAttackSound()
    {
        if (attackSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(attackSound, attackVolume);
        }
    }
}
