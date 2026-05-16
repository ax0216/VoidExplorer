using UnityEngine;

namespace VoidExplorer.Rocket
{
    /// <summary>
    /// Owns the rocket's Rigidbody2D and exposes the minimal API the rest of the
    /// game needs: apply continuous thrust from the current burning stage,
    /// apply impulsive boosts when a stage is jettisoned, and report height.
    /// All gameplay state lives elsewhere (StageManager, GameManager); this
    /// class is intentionally a thin physics wrapper.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RocketController : MonoBehaviour
    {
        [Header("Physics tuning")]
        [Tooltip("Gravity scale while the rocket is alive. Space Frontier feels light, ~0.3 reads well.")]
        [SerializeField] private float gravityScale = 0.3f;

        [Tooltip("Maximum horizontal drift the rocket can build up before we damp it. Keeps the trajectory readable.")]
        [SerializeField] private float maxHorizontalSpeed = 2.5f;

        [Tooltip("Hard cap on vertical speed so perfect chains do not slingshot the camera.")]
        [SerializeField] private float maxVerticalSpeed = 35f;

        [Header("Launch")]
        [Tooltip("Y position recorded at Awake; height is measured relative to this.")]
        [SerializeField] private float launchPadY;

        private Rigidbody2D rb;
        private bool isAlive = true;
        private float maxHeightMeters;

        public float CurrentHeightMeters => Mathf.Max(0f, transform.position.y - launchPadY);
        public float MaxHeightMeters => maxHeightMeters;
        public bool IsAlive => isAlive;
        public Rigidbody2D Body => rb;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = gravityScale;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            launchPadY = transform.position.y;
        }

        private void FixedUpdate()
        {
            if (!isAlive) return;

            // Damp horizontal drift so the rocket reads as "going up".
            Vector2 v = rb.linearVelocity;
            if (Mathf.Abs(v.x) > maxHorizontalSpeed)
                v.x = Mathf.Sign(v.x) * maxHorizontalSpeed;
            if (v.y > maxVerticalSpeed)
                v.y = maxVerticalSpeed;
            rb.linearVelocity = v;

            if (CurrentHeightMeters > maxHeightMeters)
                maxHeightMeters = CurrentHeightMeters;
        }

        /// <summary>
        /// Continuous thrust applied every FixedUpdate by the currently burning Stage.
        /// </summary>
        public void ApplyThrust(float force)
        {
            if (!isAlive) return;
            rb.AddForce(Vector2.up * force, ForceMode2D.Force);
        }

        /// <summary>
        /// Impulsive vertical kick. Used for jettison boosts (perfect/good).
        /// We set the velocity floor rather than adding force so the boost
        /// always feels punchy regardless of current speed.
        /// </summary>
        public void ApplyBoost(float verticalVelocity)
        {
            if (!isAlive) return;
            Vector2 v = rb.linearVelocity;
            v.y = Mathf.Max(v.y, verticalVelocity);
            rb.linearVelocity = v;
        }

        /// <summary>
        /// Called by StageManager when every stage has been spent. The rocket
        /// keeps coasting under gravity; the GameManager decides when to
        /// declare the run over (typically once vertical velocity goes negative
        /// for a sustained moment).
        /// </summary>
        public void OnAllStagesSpent()
        {
            // Intentionally empty for now — coast under gravity.
        }

        public void Kill()
        {
            if (!isAlive) return;
            isAlive = false;
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = gravityScale * 2f;
        }
    }
}
