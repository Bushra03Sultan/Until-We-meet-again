using UnityEngine;

public class HeartCollectible : MonoBehaviour
{
    public float healthToAdd = 1f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            // يتأكد أولاً إذا كانت قلوب البطريق ناقصة
            if (PlayerStats.Instance != null && PlayerStats.Instance.Health < PlayerStats.Instance.MaxHealth)
            {
                PlayerStats.Instance.Heal(healthToAdd);
                Destroy(gameObject); // تختفي السمكة بعد أخذها
            }
        }
    }
}
