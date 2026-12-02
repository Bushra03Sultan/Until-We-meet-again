using UnityEngine;

public class DeathZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
        {
            if (PlayerStats.Instance != null)
            {
                // يخصم كامل الصحة ليموت البطريق فوراً وتظهر شاشة الموت
                PlayerStats.Instance.TakeDamage(PlayerStats.Instance.MaxHealth);
            }
        }
    }
}
