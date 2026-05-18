using UnityEngine;

namespace VoidExplorer
{
    /// <summary>
    /// Owns the rocket's Rigidbody2D and exposes the minimum surface the
    /// gameplay needs: a one-shot Launch trigger, continuous thrust while a
    /// stage burns, and impulsive boosts on jettison.
    ///
    /// Gravity is kept at zero until Launch() fires, so the rocket sits
    /// perfectly still on the pad no matter where you parked it in the
    /// scene. After launch it falls under the configured gravityScale and
    /// the thrust from the active stage keeps it climbing.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RocketController : MonoBehaviour
    {
        [Header("Physics")]
        [Tooltip("Gravity scale applied to the rocket AFTER launch. Space Frontier feels light around 0.3.")]
        [SerializeField] private float gravityScale = 0.3f;

        [Tooltip("Hard cap on horizontal drift so the rocket reads as 'going up'.")]
        [SerializeField] private float maxHorizontalSpeed = 2.5f;

        [Tooltip("Hard cap on vertical speed so chained Perfects don't slingshot past the camera.")]
        [SerializeField] private float maxVerticalSpeed = 35f;

        private Rigidbody2D rb;
        private bool launched;

        public bool Launched => launched;
        public Rigidbody2D Body => rb;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;                                   // frozen on the pad
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        /// <summary>
        /// Begin the run. Enables gravity so the rocket can be acted on by
        /// thrust and falls back when its stages are spent. Idempotent.
        /// </summary>
        public void Launch()
        {
            if (launched) return;
            launched = true;
            rb.gravityScale = gravityScale;
        }

        private void FixedUpdate()
        {
            if (!launched) return;

            Vector2 v = rb.linearVelocity;
            if (Mathf.Abs(v.x) > maxHorizontalSpeed) v.x = Mathf.Sign(v.x) * maxHorizontalSpeed;
            if (v.y > maxVerticalSpeed) v.y = maxVerticalSpeed;
            rb.linearVelocity = v;
        }

        /// <summary>
        /// Continuous upward force from the currently burning stage. Called
        /// every FixedUpdate by the StageManager — must be ForceMode2D.Force
        /// (Newtons) so the integration is rate-independent.
        /// </summary>
        public void ApplyThrust(float force)
        {
            if (!launched) return;
            rb.AddForce(Vector2.up * force, ForceMode2D.Force);
        }

        /// <summary>
        /// Impulsive jettison boost. We set a velocity floor instead of
        /// adding force so a Perfect always feels punchy, even at top speed.
        /// </summary>
        public void ApplyBoost(float verticalVelocity)
        {
            if (!launched) return;
            Vector2 v = rb.linearVelocity;
            v.y = Mathf.Max(v.y, verticalVelocity);
            rb.linearVelocity = v;
        }
    }
}
