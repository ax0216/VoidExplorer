using UnityEngine;
using UnityEngine.SceneManagement;

namespace VoidExplorer
{
    /// <summary>
    /// The rocket's physics body. Owns the Rigidbody2D, applies thrust /
    /// boost on behalf of the StageManager, tracks height, and ends the run
    /// cleanly (auto-reloads the active scene) once the rocket has been
    /// airborne and then fallen back to the launch pad.
    ///
    /// This class is intentionally thin: gameplay logic lives in
    /// StageManager. Anything physics-shaped lives here.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RocketController : MonoBehaviour
    {
        [Header("Physics tuning")]
        [Tooltip("Gravity scale applied to the rocket's Rigidbody2D. Space Frontier feels light — ~0.3 reads well.")]
        [SerializeField] private float gravityScale = 0.3f;

        [Tooltip("Damp horizontal drift so the rocket reads as 'going up'. Hard cap, not a spring.")]
        [SerializeField] private float maxHorizontalSpeed = 2.5f;

        [Tooltip("Hard cap on vertical speed so chained Perfects don't slingshot the camera.")]
        [SerializeField] private float maxVerticalSpeed = 35f;

        [Header("Run end")]
        [Tooltip("Minimum height (meters above the launch pad) the rocket must reach before falling back counts as a 'run over'. Stops Game-Over from firing while the rocket is still on the pad.")]
        [SerializeField] private float minPeakBeforeFail = 5f;

        [Tooltip("Once the rocket has cleared minPeakBeforeFail and then fallen back to this height (meters above the launch pad), the run ends.")]
        [SerializeField] private float failHeight = 0f;

        [Tooltip("Delay (seconds) between run-over and scene reload.")]
        [SerializeField] private float autoRestartDelay = 2f;

        private Rigidbody2D rb;
        private float launchPadY;
        private float maxHeight;
        private bool runEnded;

        public float CurrentHeight => Mathf.Max(0f, transform.position.y - launchPadY);
        public float MaxHeight => maxHeight;
        public bool IsAlive => !runEnded;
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
            if (runEnded) return;

            Vector2 v = rb.linearVelocity;
            if (Mathf.Abs(v.x) > maxHorizontalSpeed) v.x = Mathf.Sign(v.x) * maxHorizontalSpeed;
            if (v.y > maxVerticalSpeed) v.y = maxVerticalSpeed;
            rb.linearVelocity = v;

            if (CurrentHeight > maxHeight) maxHeight = CurrentHeight;

            if (maxHeight > minPeakBeforeFail && CurrentHeight <= failHeight)
                EndRun();
        }

        /// <summary>
        /// Continuous thrust applied every FixedUpdate by the currently
        /// burning Stage. Force, not impulse — so the magnitude is in
        /// Newtons, integrated over Time.fixedDeltaTime.
        /// </summary>
        public void ApplyThrust(float force)
        {
            if (runEnded) return;
            rb.AddForce(Vector2.up * force, ForceMode2D.Force);
        }

        /// <summary>
        /// Impulsive vertical kick. Used for jettison boosts. We set a
        /// velocity floor rather than adding force so a Perfect always
        /// feels punchy regardless of current speed.
        /// </summary>
        public void ApplyBoost(float verticalVelocity)
        {
            if (runEnded) return;
            Vector2 v = rb.linearVelocity;
            v.y = Mathf.Max(v.y, verticalVelocity);
            rb.linearVelocity = v;
        }

        private void EndRun()
        {
            if (runEnded) return;
            runEnded = true;
            Debug.Log($"[VoidExplorer] Run ended. Apogee: {Mathf.RoundToInt(maxHeight)} m. Reloading in {autoRestartDelay}s.");
            Invoke(nameof(Restart), autoRestartDelay);
        }

        private void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
