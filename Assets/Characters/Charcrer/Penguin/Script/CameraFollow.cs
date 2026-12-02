using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;          // البطريق اللي بتلحقه الكاميرا
    public float smoothSpeed = 5f;    // نعومة حركة الكاميرا
    public Vector3 offset = new Vector3(0f, 1.5f, -10f); // إزاحة الكاميرا (مهم Z يكون -10)

    void LateUpdate()
    {
        if (target == null) return;

        // المكان المطلوب للكاميرا
        Vector3 desiredPosition = target.position + offset;

        // تحريك الكاميرا بنعومة نحو البطريق
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition;
    }
}