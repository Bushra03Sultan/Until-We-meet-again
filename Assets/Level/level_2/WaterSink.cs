using UnityEngine;

public class WaterSink : MonoBehaviour
{
    [Header("Sinking Settings")]
    public float sinkSpeed = 1.8f;       
    public float horizontalDrag = 3f;    

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Rigidbody2D rb = other.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                float slowedX = Mathf.Lerp(rb.linearVelocity.x, 0f, horizontalDrag * Time.fixedDeltaTime);
                rb.linearVelocity = new Vector2(slowedX, -sinkSpeed);
            }
        }
    }
}
