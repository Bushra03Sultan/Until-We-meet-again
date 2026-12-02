using System.Collections;
using UnityEngine;

public class BreakablePlatform : MonoBehaviour
{
    [Header("Timing Settings")]
    public float timeBeforeBreak = 2.5f; 
    public float respawnDelay = 3.5f;    
    public bool canRespawn = true;

    [Header("Progressive Shake Settings")]
    public float minShakeAmount = 0.015f; 
    public float maxShakeAmount = 0.08f;  

    private bool isTriggered = false;
    private Vector3 originalPosition;
    private SpriteRenderer spriteRenderer;
    private Collider2D platformCollider;

    void Start()
    {
        originalPosition = transform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();
        platformCollider = GetComponent<Collider2D>();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isTriggered && collision.gameObject.CompareTag("Player"))
        {
            if (collision.contacts[0].normal.y < -0.5f)
            {
                StartCoroutine(BreakRoutine());
            }
        }
    }

    private IEnumerator BreakRoutine()
    {
        isTriggered = true;
        float elapsed = 0f;

        while (elapsed < timeBeforeBreak)
        {
            float progress = elapsed / timeBeforeBreak; 
            
            float currentShake = Mathf.Lerp(minShakeAmount, maxShakeAmount, progress * progress);

            float offsetX = Random.Range(-currentShake, currentShake);
            float offsetY = Random.Range(-currentShake * 0.5f, currentShake * 0.5f);

            transform.position = new Vector3(
                originalPosition.x + offsetX,
                originalPosition.y + offsetY,
                originalPosition.z
            );

            elapsed += Time.deltaTime;
            yield return null;
        }

       
        transform.position = originalPosition;
        spriteRenderer.enabled = false;
        platformCollider.enabled = false;

        if (canRespawn)
        {
            yield return new WaitForSeconds(respawnDelay);
            transform.position = originalPosition;
            spriteRenderer.enabled = true;
            platformCollider.enabled = true;
            isTriggered = false;
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
