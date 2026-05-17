using UnityEngine;

namespace VoidExplorer
{
    /// <summary>
    /// Smoothly follows the rocket on the Y axis (and only the Y axis — X is
    /// pinned so the camera never side-scrolls). Anchored so it never drops
    /// below its starting Y, which keeps the launch pad framed at the start
    /// even though the rocket sits a couple of units above it.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Transform the camera should follow. Usually the Rocket root.")]
        [SerializeField] private Transform target;

        [Header("Framing")]
        [Tooltip("Vertical offset above the target. Positive = camera sits above the rocket so we can see what's coming.")]
        [SerializeField] private float verticalOffset = 2.5f;

        [Tooltip("How quickly the camera catches up to the target (smaller = snappier).")]
        [SerializeField] private float smoothTime = 0.18f;

        [Tooltip("When true, the camera will never descend below its starting Y. Keeps the launch pad framed at the start.")]
        [SerializeField] private bool clampToStartY = true;

        private float startY;
        private float yVelocity;

        public void SetTarget(Transform t) => target = t;

        private void Awake()
        {
            startY = transform.position.y;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float desiredY = target.position.y + verticalOffset;
            if (clampToStartY && desiredY < startY) desiredY = startY;

            Vector3 p = transform.position;
            p.y = Mathf.SmoothDamp(p.y, desiredY, ref yVelocity, smoothTime);
            transform.position = p;
        }
    }
}
