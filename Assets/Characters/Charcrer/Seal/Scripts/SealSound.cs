using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SealSound : MonoBehaviour
{
    [Header("مقاطع صوت الفقمة")]
    public AudioClip roarClip;      // صوت الفقمة عند بدء الهجوم
    public AudioClip slamClip;      // صوت الارتطام بالأرض (اختياري)
    public AudioClip hurtClip;      // صوت الفقمة عند تلقّي الضربة
    public AudioClip dieClip;       // صوت موت الفقمة (اختياري)

    private AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    public void PlayRoar()
    {
        if (audioSource != null && roarClip != null)
            audioSource.PlayOneShot(roarClip);
    }

    public void PlaySlam()
    {
        if (audioSource != null && slamClip != null)
            audioSource.PlayOneShot(slamClip);
    }

    public void PlayHurt()
    {
        if (audioSource != null && hurtClip != null)
            audioSource.PlayOneShot(hurtClip);
    }

    public void PlayDie()
    {
        if (audioSource != null && dieClip != null)
            audioSource.PlayOneShot(dieClip);
    }
}
