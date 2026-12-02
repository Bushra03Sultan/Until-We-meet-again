using UnityEngine;

namespace PenguinGame.Integration
{
    /// <summary>
    /// Keeps the camera on the penguin inside the level's bounds. The team's level scenes have a fixed camera, so the
    /// integration adds this to their Main Camera. It uses scaled time, so the camera also freezes while the game is paused.
    /// Replace it with the team's own camera script if they have one.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("Left, bottom, right and top edge of the area the camera may show, in world units.")]
        [SerializeField] private Rect bounds = new Rect(-20f, -10f, 40f, 20f);
        [Tooltip("How far above the target the camera looks, in world units.")]
        [SerializeField] private float lookAhead = 1.5f;
        [SerializeField] private float smoothing = 8f;
        [SerializeField] private bool snapOnStart = true;
        [Tooltip("Physics moves the target in fixed steps, while the camera moves every frame. Without interpolation on the target's " +
                 "Rigidbody2D, the target visibly shakes against the following camera. This turns it on at runtime if it is off.")]
        [SerializeField] private bool smoothTargetMotion = true;

        private Camera cam;

        public Transform Target { get => target; set => target = value; }
        public Rect Bounds { get => bounds; set => bounds = value; }

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void Start()
        {
            if (smoothTargetMotion && target != null && target.TryGetComponent<Rigidbody2D>(out var body) &&
                body.interpolation == RigidbodyInterpolation2D.None)
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (snapOnStart && target != null) transform.position = Goal();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float t = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, Goal(), t);
        }

        private Vector3 Goal()
        {
            Vector3 goal = target.position + Vector3.up * lookAhead;
            if (cam != null && cam.orthographic)
            {
                float halfHeight = cam.orthographicSize;
                float halfWidth = halfHeight * cam.aspect;
                goal.x = ClampAxis(goal.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth);
                goal.y = ClampAxis(goal.y, bounds.yMin + halfHeight, bounds.yMax - halfHeight);
            }
            goal.z = transform.position.z;
            return goal;
        }

        // When the level is narrower than the view, centre the camera on it instead of clamping.
        private static float ClampAxis(float value, float min, float max) => min > max ? (min + max) * 0.5f : Mathf.Clamp(value, min, max);
    }
}
