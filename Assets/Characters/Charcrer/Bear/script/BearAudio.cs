using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class BearAudio : MonoBehaviour
{
    [Header("ملفات أصوات الدب")]
    public AudioClip attackSound;       // صوت هجوم الدب
    public AudioClip hurtSound;         // صوت تألم الدب عند الضرب
    public AudioClip dieSound;          // صوت موت الدب
    public AudioClip walkSound;         // صوت خطوات الدب (اختياري)

    [Header("إعدادات الصوت")]
    [Range(0f, 1f)]
    public float volume = 1f;
    public float stepInterval = 0.45f;  // الوقت بالثواني بين كل خطوة وخطوة

    private AudioSource audioSource;
    private Animator anim;
    private Collider2D bearCollider;
    private BearController bearController;

    private bool isDead = false;
    private float stepTimer = 0f;

    // لمراقبة انتقال الأنميشن تلقائياً
    private int idleStateHash;
    private int walkStateHash;
    private int lastStateHash;
    private bool hasRecordedIdle = false;

    // لمراقبة نقص القلوب تلقائياً
    private List<Image> heartFills = new List<Image>();
    private float lastTotalHealth = -1f;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        anim = GetComponent<Animator>();
        bearCollider = GetComponent<Collider2D>();
        bearController = GetComponent<BearController>();

        if (anim != null)
        {
            AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
            idleStateHash = state.fullPathHash;
            lastStateHash = state.fullPathHash;
            hasRecordedIdle = true;
        }
    }

    void Update()
    {
        if (isDead) return;

        // 1. مراقبة موت الدب (يتفعل أول ما يتعطل الكولايدر في دالة Die)
        if (bearCollider != null && !bearCollider.enabled)
        {
            isDead = true;
            PlayClip(dieSound);
            return;
        }

        // 2. مراقبة نقص دم الدب لتشغيل صوت التألم
        CheckHealthForHurtSound();

        // 3. مراقبة المشي والهجوم من الأنميتر
        if (anim != null)
        {
            bool isWalking = anim.GetBool("IsWalking");
            AnimatorStateInfo currentState = anim.GetCurrentAnimatorStateInfo(0);

            if (isWalking)
            {
                walkStateHash = currentState.fullPathHash;
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    PlayClip(walkSound);
                    stepTimer = stepInterval;
                }
            }
            else
            {
                stepTimer = 0f;
            }

            // إذا انتقل الأنميشن لحالة جديدة ليست الوقوف ولا المشي (فهو الهجوم)
            if (hasRecordedIdle && currentState.fullPathHash != lastStateHash)
            {
                if (currentState.fullPathHash != idleStateHash && currentState.fullPathHash != walkStateHash && !isWalking)
                {
                    PlayClip(attackSound);
                }
                lastStateHash = currentState.fullPathHash;
            }
        }
    }

    private void CheckHealthForHurtSound()
    {
        if (bearController == null || bearController.bearHeartsParent == null) return;

        // ربط صور القلوب مرة واحدة بعد رسمها
        if (heartFills.Count == 0 && bearController.bearHeartsParent.childCount > 0)
        {
            foreach (Transform child in bearController.bearHeartsParent)
            {
                Image[] images = child.GetComponentsInChildren<Image>();
                if (images.Length > 1)
                    heartFills.Add(images[1]);
                else if (images.Length == 1)
                    heartFills.Add(images[0]);
            }
            lastTotalHealth = GetCurrentHeartsFill();
            return;
        }

        if (heartFills.Count > 0)
        {
            float currentTotal = GetCurrentHeartsFill();
            if (currentTotal < lastTotalHealth && currentTotal > 0f)
            {
                PlayClip(hurtSound);
            }
            lastTotalHealth = currentTotal;
        }
    }

    private float GetCurrentHeartsFill()
    {
        float sum = 0f;
        for (int i = 0; i < heartFills.Count; i++)
        {
            if (heartFills[i] != null)
                sum += heartFills[i].fillAmount;
        }
        return sum;
    }

    public void PlayClip(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip, volume);
        }
    }
}