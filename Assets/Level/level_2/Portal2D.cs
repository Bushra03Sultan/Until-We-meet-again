using UnityEngine;

public class Portal2D : MonoBehaviour
{
    [Header("اسحبي البورتال الثاني هنا (Portal_B أو Portal_A)")]
    public Transform destinationPortal;

    [Header("إعدادات النقل")]
    public float cooldown = 0.8f;

    // بدون static حتى يتصفّر تلقائياً مع كل تشغيل للمشهد
    private float nextTeleportTime;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryTeleport(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryTeleport(other);
    }

    private void TryTeleport(Collider2D other)
    {
        if (!other.CompareTag("Player") && !other.transform.root.CompareTag("Player"))
            return;

        if (Time.time < nextTeleportTime)
            return;

        if (destinationPortal == null)
        {
            Debug.LogWarning($"البورتال {gameObject.name} غير مربوط بالبورتال الآخر!");
            return;
        }

        // نمنع البورتال الحالي والبورتال الوجهة من النقل الفوري المرتد
        nextTeleportTime = Time.time + cooldown;
        Portal2D destScript = destinationPortal.GetComponentInParent<Portal2D>() ?? destinationPortal.GetComponentInChildren<Portal2D>();
        if (destScript != null)
        {
            destScript.nextTeleportTime = Time.time + cooldown;
        }

        Rigidbody2D rb = other.GetComponentInParent<Rigidbody2D>();
        Transform playerTarget = (rb != null) ? rb.transform : other.transform.root;

        Collider2D destCol = destinationPortal.GetComponentInChildren<Collider2D>();
        Collider2D playerCol = playerTarget.GetComponent<Collider2D>();

        if (destCol != null && playerCol != null)
        {
            float portalBottomY = destCol.bounds.min.y;
            float playerFeetOffset = playerTarget.position.y - playerCol.bounds.min.y;

            playerTarget.position = new Vector3(
                destCol.bounds.center.x,
                portalBottomY + playerFeetOffset + 0.05f,
                playerTarget.position.z
            );
        }
        else
        {
            playerTarget.position = new Vector3(
                destinationPortal.position.x,
                destinationPortal.position.y + 0.2f,
                playerTarget.position.z
            );
        }

        Physics2D.SyncTransforms();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.WakeUp();
        }
    }
}